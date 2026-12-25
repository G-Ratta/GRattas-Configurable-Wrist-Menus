using System;
using System.Collections.Generic;
using System.Text;
using BepInEx.Configuration;
using Footlong;
using TubeKit;
using UnityEngine;

namespace Gratta.WristMenus
{
    public sealed class WristPanel
    {
        const float StackGap = 0.006f, FrontOffset = 0.06f;
        const float LookEnter = 26f, LookLeave = 40f, LookDistance = 0.75f;
        const float SideEnter = 0.25f, SideLeave = 0.12f;
        const float TextInterval = 0.2f, PreviewSeconds = 6f, WarningInterval = 20f;

        static readonly string[] Colors = { "Orange", "White", "Green", "Blue", "Red", "Purple", "Teal", "Yellow", "Pink" };
        static readonly string[] Hex = { "#ff9a3c", "#ffffff", "#62e07a", "#5ab4ff", "#ff5c5c", "#c792ea", "#45d6c4", "#ffd166", "#ff7eb6" };

        sealed class Row
        {
            public string Key, Label;
            public ConfigEntry<bool> On;
            public Func<string> Text;
            public float NextWarning;
        }

        readonly List<Row> rows = new List<Row>();
        readonly Dictionary<string, ConfigEntry<bool>> options = new Dictionary<string, ConfigEntry<bool>>();
        readonly SettingsPage page;
        readonly ConfigEntry<string> show, lookSide, wrist, place, color;
        readonly ConfigEntry<int> size, width, height, background;
        Func<bool> available;
        float availableWarning, frameWarning, previewUntil, nextText;
        bool looking, dirty = true;
        PanelCard card;

        public string Id { get; private set; }
        public string Title { get; private set; }
        /// <summary>Lower panels sit lower in a shared wrist stack and their pages come first.</summary>
        public int Order { get; private set; }
        public bool IsVisible { get { return card != null && card.Built && card.Root.gameObject.activeSelf; } }
        /// <summary>The panel in the world, or null while none has been made.</summary>
        public Transform Transform { get { return card == null ? null : card.Root; } }
        /// <summary>The player's title color, such as "#ff9a3c", for rich text in your lines.</summary>
        public string Accent
        {
            get
            {
                int index = Array.IndexOf(Colors, color.Value ?? "");
                return Hex[index < 0 ? 0 : index];
            }
        }
        internal bool OnLeft { get { return WristValue != "right"; } }
        internal SettingsPage Page { get { return page; } }
        internal ConfigEntry<string> ShowEntry { get { return show; } }
        internal ConfigEntry<string> LookSideEntry { get { return lookSide; } }
        internal ConfigEntry<string> WristEntry { get { return wrist; } }
        internal ConfigEntry<string> PlaceEntry { get { return place; } }
        internal ConfigEntry<string> ColorEntry { get { return color; } }
        internal ConfigEntry<int> SizeEntry { get { return size; } }
        internal ConfigEntry<int> WidthEntry { get { return width; } }
        internal ConfigEntry<int> HeightEntry { get { return height; } }
        internal ConfigEntry<int> BackgroundEntry { get { return background; } }
        internal float LayoutWidth { get { return card == null ? 0f : card.LayoutWidth; } }
        internal float LayoutHeight { get { return card == null ? 0f : card.LayoutHeight; } }
        internal float BackgroundAlpha { get { return card == null ? 0f : card.BackgroundAlpha; } }
        internal Color TitleColor { get { return card == null ? Color.white : card.TitleColor; } }
        internal string RenderedBody { get { return card == null ? "" : card.RenderedBody; } }

        string ShowValue
        {
            get
            {
                string value = show.Value;
                return value == "always" || value == "off" ? value : "look";
            }
        }

        string LookSideValue { get { return lookSide.Value == "back" ? "back" : "any"; } }
        string WristValue { get { return wrist.Value == "right" ? "right" : "left"; } }
        string PlaceValue { get { return place.Value == "front" ? "front" : "above"; } }

        internal WristPanel(string id, string title, int order)
        {
            Id = id;
            Title = title;
            Order = order;

            show = Bind("Show", "look", new AcceptableValueList<string>("look", "always", "off"), "When it shows.");
            lookSide = Bind("LookSide", "any", new AcceptableValueList<string>("any", "back"),
                "When looked at: any side of the wrist counts, or only the back of the wrist facing you.");
            wrist = Bind("Wrist", "left", new AcceptableValueList<string>("left", "right"), "Which wrist.");
            place = Bind("Place", "above", new AcceptableValueList<string>("above", "front"), "Where the card sits.");
            size = Bind("Size", 100, new AcceptableValueRange<int>(50, 200), "Size in percent.");
            width = Bind("Width", 100, new AcceptableValueRange<int>(60, 140), "Width in percent.");
            height = Bind("Height", 10, new AcceptableValueRange<int>(0, 30), "Centimetres above the wrist. In front placement the card is centered at this height.");
            background = Bind("Background", 80, new AcceptableValueRange<int>(0, 100), "Background opacity.");
            color = Bind("Color", Colors[0], new AcceptableValueList<string>(Colors), "Color of the title and accent bar.");

            page = WristMenusPlugin.Mod.Settings.AddPage(title, new SettingsPageOptions { Key = "wrist_" + id, Order = order });
            page.Choice(show, "Show", new List<string> { "look", "always", "off" },
                new List<string> { "When looked at", "Always", "Off" }, ChoiceStyle.Labels);
            page.Choice(lookSide, "Look side", new List<string> { "any", "back" },
                new List<string> { "Any", "Back of wrist" }, ChoiceStyle.Labels);
            page.Choice(wrist, "Wrist", new List<string> { "left", "right" }, new List<string> { "Left", "Right" }, ChoiceStyle.Labels);
            page.Choice(place, "Placement", new List<string> { "above", "front" }, new List<string> { "Above wrist", "In front" }, ChoiceStyle.Labels);
            page.Slider(size, "Size", new SliderOptions { Format = v => v.ToString("0") + "%" });
            page.Slider(width, "Width", new SliderOptions { Step = 5, Format = v => v.ToString("0") + "%" });
            page.Slider(height, "Height", new SliderOptions { Format = v => v.ToString("0") + " cm" });
            page.Slider(background, "Background", new SliderOptions { Step = 5, Format = v => v.ToString("0") + "%" });
            page.Choice(color, "Color");
        }

        ConfigEntry<T> Bind<T>(string key, T value, AcceptableValueBase allowed, string description)
        {
            var entry = WristMenusPlugin.Settings.Bind(Id, key, value, new ConfigDescription(description, allowed));
            // a change shows the panel for a moment, so it can be set up at any time
            entry.SettingChanged += (sender, args) =>
            {
                dirty = true;
                Preview(PreviewSeconds);
            };
            return entry;
        }

        /// <summary>Adds a line the player can turn on and off. Its text is asked for five times a
        /// second while the panel is on screen; null or empty leaves it out. Exceptions show the
        /// label instead and are logged at most once every 20 seconds.</summary>
        public void Line(string key, string label, Func<string> text, bool shownByDefault)
        {
            if (string.IsNullOrEmpty(key) || key.Trim().Length == 0)
                throw new ArgumentException("A line needs a key.", "key");
            if (rows.Exists(r => r.Key == key))
                return;
            if (string.IsNullOrEmpty(label) || label.Trim().Length == 0)
                label = key;
            if (text == null)
            {
                WristMenusPlugin.Mod.Log.Warning("Wrist menus: " + Id + ": line '" + key + "' has no text function; it stays empty.");
                text = () => null;
            }
            var on = Bind("line_" + key, shownByDefault, null, "Show: " + label);
            page.Toggle(on, label);
            rows.Add(new Row { Key = key, Label = label, On = on, Text = text });
            dirty = true;
        }

        /// <summary>A switch of your own on the panel's page. Returns how to read it.</summary>
        public Func<bool> Toggle(string key, string label, bool defaultValue)
        {
            if (string.IsNullOrEmpty(key) || key.Trim().Length == 0)
                throw new ArgumentException("A switch needs a key.", "key");
            if (string.IsNullOrEmpty(label) || label.Trim().Length == 0)
                label = key;
            ConfigEntry<bool> entry;
            if (!options.TryGetValue(key, out entry))
            {
                entry = Bind("option_" + key, defaultValue, null, label);
                options.Add(key, entry);
                page.Toggle(entry, label);
            }
            return () => entry.Value;
        }

        /// <summary>The panel stays away while this returns false (a match panel with no match).</summary>
        public void ShowWhen(Func<bool> condition) { available = condition; }

        /// <summary>"look", "always", or "off": the player's Show setting.</summary>
        public string Show
        {
            get { return ShowValue; }
            set
            {
                if (value != "look" && value != "always" && value != "off")
                    throw new ArgumentException("Show must be \"look\", \"always\", or \"off\".", "value");
                show.Value = value;
            }
        }

        /// <summary>"any" or "back": in When looked at mode, "back" only shows the panel while the
        /// back of the wrist faces the player. Has no effect in Always mode.</summary>
        public string LookSide
        {
            get { return LookSideValue; }
            set
            {
                if (value != "any" && value != "back")
                    throw new ArgumentException("LookSide must be \"any\" or \"back\".", "value");
                lookSide.Value = value;
            }
        }

        /// <summary>"left" or "right": which wrist the panel floats over.</summary>
        public string Wrist
        {
            get { return WristValue; }
            set
            {
                if (value != "left" && value != "right")
                    throw new ArgumentException("Wrist must be \"left\" or \"right\".", "value");
                wrist.Value = value;
            }
        }

        /// <summary>"above" or "front": Above wrist puts the bottom of the card at Height. In front
        /// centers the card at Height and floats it 6 cm toward the player.</summary>
        public string Place
        {
            get { return PlaceValue; }
            set
            {
                if (value != "above" && value != "front")
                    throw new ArgumentException("Place must be \"above\" or \"front\".", "value");
                place.Value = value;
            }
        }

        /// <summary>Height in centimetres above the wrist, from 0 to 30. In Above wrist placement it
        /// is where the bottom of the card sits; In front placement centers the card at this height.</summary>
        public int Height
        {
            get { return Mathf.Clamp(height.Value, 0, 30); }
            set
            {
                if (value < 0 || value > 30)
                    throw new ArgumentOutOfRangeException("value", "Height must be from 0 to 30 cm.");
                height.Value = value;
            }
        }

        /// <summary>Shows the panel for a few seconds even when it is not being looked at. Zero hides
        /// it at the next frame.</summary>
        public void Preview(float seconds)
        {
            if (!WristMenusPlugin.Enabled)
                return;
            previewUntil = Time.time + Mathf.Max(0f, seconds);
        }

        /// <summary>Reads the lines again at the next frame instead of waiting for the next poll.</summary>
        public void Refresh()
        {
            dirty = true;
            nextText = 0f;
        }

        bool Available()
        {
            try { return available == null || available(); }
            catch (Exception e)
            {
                Warn(ref availableWarning, "ShowWhen: " + e.Message);
                return false;
            }
        }

        internal void Warn(string message)
        {
            Warn(ref frameWarning, message);
        }

        void Warn(ref float next, string message)
        {
            float now = Time.unscaledTime;
            if (now < next)
                return;
            next = now + WarningInterval;
            var mod = WristMenusPlugin.Mod;
            if (mod != null)
                mod.Log.Warning("Wrist menus: " + Id + ": " + message);
        }

        string Compose(bool live, out string body)
        {
            var text = new StringBuilder();
            text.Append("<b><color=").Append(Accent).Append('>').Append(PanelCard.RichSafe(Title)).Append("</color></b>");
            var lines = new StringBuilder();
            foreach (var row in rows)
            {
                if (!row.On.Value)
                    continue;
                string line = row.Label;
                if (live)
                {
                    try { line = row.Text == null ? null : row.Text(); }
                    catch (Exception e)
                    {
                        line = PanelCard.RichSafe(row.Label);
                        Warn(ref row.NextWarning, "line " + row.Key + ": " + e.Message);
                    }
                }
                else
                    line = PanelCard.RichSafe(row.Label);
                if (!string.IsNullOrEmpty(line))
                    lines.Append('\n').Append(line);
            }
            body = lines.Length == 0 ? "" : lines.ToString(1, lines.Length - 1);
            return text.Append(lines).ToString();
        }

        public string CurrentText
        {
            get
            {
                string body;
                return Compose(Available(), out body);
            }
        }

        /// <summary>Places the panel for this frame, on top of those already on its wrist.</summary>
        internal void Frame(Player player, Stack stack)
        {
            bool preview = Time.time < previewUntil;
            var hand = player == null ? null : OnLeft ? player.LeftInteractionHand : player.RightInteractionHand;
            var head = player == null ? null : player.Head;
            if (hand == null || head == null || ShowValue == "off" || !WristMenusPlugin.Enabled)
            {
                Hide();
                return;
            }
            bool live = Available();
            if (!preview && !live)
            {
                Hide();
                return;
            }
            var handTransform = hand.transform;
            var headTransform = head;
            if (handTransform == null || headTransform == null)
            {
                Hide();
                return;
            }

            float elevation = Mathf.Clamp(height.Value, 0, 30) / 100f;
            bool front = PlaceValue == "front";
            Vector3 wrist = handTransform.position;
            Vector3 basePoint = wrist + Vector3.up * elevation;
            Vector3 lookPoint = basePoint;
            if (front)
            {
                Vector3 towardHead = headTransform.position - basePoint;
                if (towardHead.sqrMagnitude > 0.0001f)
                    lookPoint = basePoint + towardHead.normalized * FrontOffset;
            }
            Vector3 toBoard = lookPoint - headTransform.position;

            // "back" look side: the panel only appears while the back of the wrist faces the player.
            // The worn glove's wrist bone has +Y out of the back of the hand; its up axis is that normal.
            bool sideOk = true;
            if (LookSideValue == "back")
            {
                float backDot;
                if (TryBackOfWristDot(hand, headTransform, out backDot))
                    sideOk = backDot >= (looking ? SideLeave : SideEnter);
            }

            // Not while that hand is busy: a hand supporting a gun would raise it over the sights.
            // Wider to stay up than to come up, so it does not flicker at the edge.
            looking = !hand.IsHoldingSomething && toBoard.sqrMagnitude < LookDistance * LookDistance &&
                      Vector3.Angle(headTransform.forward, toBoard) < (looking ? LookLeave : LookEnter) && sideOk;
            if (!preview && ShowValue != "always" && !looking)
            {
                Hide();
                return;
            }

            bool appeared = !IsVisible;
            if (card == null)
                card = new PanelCard();
            if (!card.Built)
                card.Build("wrist panel " + Id);
            card.SetVisible(true);
            float scale = PanelCard.Scale * Mathf.Clamp(size.Value, 50, 200) / 100f;
            card.SetScale(scale);
            if (appeared || dirty || Time.time >= nextText)
            {
                dirty = false;
                nextText = Time.time + TextInterval;
                Write(live);
            }

            bool firstOnWrist = !stack.Started;
            if (firstOnWrist)
                stack.Begin(wrist, PanelCard.Facing(headTransform, lookPoint));
            Vector3 up = stack.Facing * Vector3.up;
            float tall = card.LayoutHeight * scale;
            // Above wrist: Height is where the bottom edge sits. In front: Height is the card's
            // vertical center, so at 0 cm it is level with and 6 cm toward the player from the wrist.
            float wantedBottom = front ? elevation - tall / 2f : elevation;
            float bottom = firstOnWrist ? wantedBottom : Mathf.Max(wantedBottom, stack.Top + StackGap);
            float centre = bottom + tall / 2f;
            float forward = front ? FrontOffset : 0f;

            card.SetPose(stack.Base + up * centre - (stack.Facing * Vector3.forward) * forward, stack.Facing);
            stack.Top = bottom + tall;
        }

        internal static float BackFacingDot(Quaternion wristRotation, Vector3 wristPosition, Vector3 headPosition)
        {
            Vector3 toHead = headPosition - wristPosition;
            if (toHead.sqrMagnitude < 0.0001f)
                return 1f;
            return Vector3.Dot(wristRotation * Vector3.up, toHead.normalized);
        }

        static bool TryBackOfWristDot(InteractionHand hand, UnityEngine.Transform head, out float dot)
        {
            dot = 1f;
            try
            {
                var animator = hand.animator;
                var gloves = animator == null ? null : animator.WearingGloves;
                // Bone 1 is XRHand_Wrist. Its local +Y points out of the back of the hand.
                var bone = gloves == null ? null : gloves.GetBone(hand.xrHand, 1);
                if (bone == null)
                    return false;
                dot = BackFacingDot(bone.rotation, bone.position, head.position);
                return true;
            }
            catch (Exception)
            {
                // No glove or no skeleton on this hand: do not block the panel.
                dot = 1f;
                return false;
            }
        }

        internal void Hide()
        {
            if (card != null)
                card.SetVisible(false);
        }

        void Write(bool live)
        {
            string body;
            Compose(live, out body);
            card.Apply(Title, body, width.Value, background.Value, Accent);
        }
    }
}
