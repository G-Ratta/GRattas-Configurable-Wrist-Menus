using System;
using System.Collections.Generic;
using System.Text;
using BepInEx.Configuration;
using Footlong;
using TubeKit;
using UnityEngine;

namespace Gratta.WristMenus
{
    /// <summary>A set of overhead text cards, one above each target a mod names: sosig heads, players,
    /// props. The player configures the whole set once; the mod supplies the targets and the lines.</summary>
    public sealed class WorldMenu
    {
        const float ScanInterval = 0.25f, TextInterval = 0.2f, WarningInterval = 20f, Smoothing = 12f;

        static readonly string[] Colors = { "Orange", "White", "Green", "Blue", "Red", "Purple", "Teal", "Yellow", "Pink" };
        static readonly string[] Hex = { "#ff9a3c", "#ffffff", "#62e07a", "#5ab4ff", "#ff5c5c", "#c792ea", "#45d6c4", "#ffd166", "#ff7eb6" };

        sealed class Row
        {
            public string Key, Label;
            public ConfigEntry<bool> On;
            public Func<Transform, string> Text;
            public float NextWarning;
        }

        sealed class TargetPanel
        {
            public PanelCard Card;
            public Vector3 Smoothed;
            public bool HasSmoothed;
            public float NextText;
        }

        readonly List<Row> rows = new List<Row>();
        readonly Dictionary<string, ConfigEntry<bool>> options = new Dictionary<string, ConfigEntry<bool>>();
        readonly Dictionary<Transform, TargetPanel> panels = new Dictionary<Transform, TargetPanel>();
        readonly HashSet<Transform> seen = new HashSet<Transform>();
        readonly List<Transform> stale = new List<Transform>();
        readonly SettingsPage page;
        readonly ConfigEntry<string> show, color;
        readonly ConfigEntry<int> distance, height, size, width, background;
        Func<IEnumerable<Transform>> targets;
        Func<Transform, bool> filter;
        float nextScan, availableWarning, frameWarning;
        bool dirty = true;

        public string Id { get; private set; }
        public string Title { get; private set; }
        /// <summary>Where the set's settings page goes among the mods' pages.</summary>
        public int Order { get; private set; }
        /// <summary>The player's title color, such as "#ff9a3c", for rich text in your lines.</summary>
        public string Accent
        {
            get
            {
                int index = Array.IndexOf(Colors, color.Value ?? "");
                return Hex[index < 0 ? 0 : index];
            }
        }
        internal SettingsPage Page { get { return page; } }
        internal ConfigEntry<string> ShowEntry { get { return show; } }
        internal ConfigEntry<string> ColorEntry { get { return color; } }
        internal ConfigEntry<int> DistanceEntry { get { return distance; } }
        internal ConfigEntry<int> HeightEntry { get { return height; } }
        internal ConfigEntry<int> SizeEntry { get { return size; } }
        internal ConfigEntry<int> WidthEntry { get { return width; } }
        internal ConfigEntry<int> BackgroundEntry { get { return background; } }
        internal int PanelCount { get { return panels.Count; } }

        string ShowValue { get { return show.Value == "off" ? "off" : "always"; } }

        internal WorldMenu(string id, string title, int order)
        {
            Id = id;
            Title = title;
            Order = order;

            show = Bind("Show", "always", new AcceptableValueList<string>("always", "off"), "When the overhead labels show.");
            distance = Bind("Distance", 25, new AcceptableValueRange<int>(5, 50), "Furthest target distance in metres.");
            height = Bind("Height", 30, new AcceptableValueRange<int>(0, 100), "Centimetres above each target.");
            size = Bind("Size", 100, new AcceptableValueRange<int>(50, 200), "Size in percent.");
            width = Bind("Width", 100, new AcceptableValueRange<int>(60, 140), "Width in percent.");
            background = Bind("Background", 80, new AcceptableValueRange<int>(0, 100), "Background opacity.");
            color = Bind("Color", Colors[0], new AcceptableValueList<string>(Colors), "Color of the title and accent bar.");

            page = WristMenusPlugin.Mod.Settings.AddPage(title, new SettingsPageOptions { Key = "world_" + id, Order = order });
            page.Choice(show, "Show", new List<string> { "always", "off" }, new List<string> { "Always", "Off" }, ChoiceStyle.Labels);
            page.Slider(distance, "Distance", new SliderOptions { Step = 5, Format = v => v.ToString("0") + " m" });
            page.Slider(height, "Height", new SliderOptions { Step = 5, Format = v => v.ToString("0") + " cm" });
            page.Slider(size, "Size", new SliderOptions { Format = v => v.ToString("0") + "%" });
            page.Slider(width, "Width", new SliderOptions { Step = 5, Format = v => v.ToString("0") + "%" });
            page.Slider(background, "Background", new SliderOptions { Step = 5, Format = v => v.ToString("0") + "%" });
            page.Choice(color, "Color");
        }

        ConfigEntry<T> Bind<T>(string key, T value, AcceptableValueBase allowed, string description)
        {
            var entry = WristMenusPlugin.Settings.Bind(Id, key, value, new ConfigDescription(description, allowed));
            entry.SettingChanged += (sender, args) =>
            {
                dirty = true;
                nextScan = 0f;
            };
            return entry;
        }

        /// <summary>Sets the function that returns the targets to draw above, such as the head links
        /// of every living sosig. It is called a few times a second.</summary>
        public void Targets(Func<IEnumerable<Transform>> targets)
        {
            this.targets = targets;
            dirty = true;
            nextScan = 0f;
        }

        /// <summary>When set, a target is drawn only while this returns true. Pass null to remove it.</summary>
        public void Where(Func<Transform, bool> condition)
        {
            filter = condition;
            dirty = true;
        }

        /// <summary>Adds a line the player can turn on and off. Its text is asked for five times a
        /// second while the target is on screen; the target is passed in. Null or empty leaves the
        /// line out. Exceptions show the label instead and are logged at most once every 20 seconds.</summary>
        public void Line(string key, string label, Func<Transform, string> text, bool shownByDefault)
        {
            if (string.IsNullOrEmpty(key) || key.Trim().Length == 0)
                throw new ArgumentException("A line needs a key.", "key");
            if (rows.Exists(r => r.Key == key))
                return;
            if (string.IsNullOrEmpty(label) || label.Trim().Length == 0)
                label = key;
            if (text == null)
            {
                WristMenusPlugin.Mod.Log.Warning("World menus: " + Id + ": line '" + key + "' has no text function; it stays empty.");
                text = t => null;
            }
            var on = Bind("line_" + key, shownByDefault, null, "Show: " + label);
            page.Toggle(on, label);
            rows.Add(new Row { Key = key, Label = label, On = on, Text = text });
            dirty = true;
        }

        /// <summary>A switch of your own on the set's page. Returns how to read it.</summary>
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

        /// <summary>"always" or "off": the player's Show setting.</summary>
        public string Show
        {
            get { return ShowValue; }
            set
            {
                if (value != "always" && value != "off")
                    throw new ArgumentException("Show must be \"always\" or \"off\".", "value");
                show.Value = value;
            }
        }

        /// <summary>Furthest target distance in metres, from 5 to 50.</summary>
        public int Distance
        {
            get { return Mathf.Clamp(distance.Value, 5, 50); }
            set
            {
                if (value < 5 || value > 50)
                    throw new ArgumentOutOfRangeException("value", "Distance must be from 5 to 50 m.");
                distance.Value = value;
            }
        }

        /// <summary>Centimetres above each target, from 0 to 100.</summary>
        public int Height
        {
            get { return Mathf.Clamp(height.Value, 0, 100); }
            set
            {
                if (value < 0 || value > 100)
                    throw new ArgumentOutOfRangeException("value", "Height must be from 0 to 100 cm.");
                height.Value = value;
            }
        }

        /// <summary>Reads every target's lines again at the next frame instead of waiting for the next poll.</summary>
        public void Refresh()
        {
            dirty = true;
            nextScan = 0f;
            foreach (var panel in panels.Values)
                panel.NextText = 0f;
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
                mod.Log.Warning("World menus: " + Id + ": " + message);
        }

        internal void Update(Player player)
        {
            if (!WristMenusPlugin.WorldEnabled || ShowValue == "off")
            {
                HidePanels();
                return;
            }
            float now = Time.time;
            if (dirty || now >= nextScan)
            {
                dirty = false;
                nextScan = now + ScanInterval;
                RefreshTargets();
            }
            UpdatePanels(player);
        }

        void RefreshTargets()
        {
            seen.Clear();
            IEnumerable<Transform> list = null;
            bool failed = false;
            try { list = targets == null ? null : targets(); }
            catch (Exception e)
            {
                failed = true;
                Warn(ref availableWarning, "Targets: " + e.Message);
            }
            if (list != null)
            {
                foreach (var target in list)
                {
                    if (target == null || !target.gameObject.activeInHierarchy)
                        continue;
                    seen.Add(target);
                }
            }
            // A mod's target list that throws once should not make every label disappear.
            if (failed)
                foreach (var target in panels.Keys)
                    seen.Add(target);
            stale.Clear();
            foreach (var pair in panels)
                if (!seen.Contains(pair.Key))
                    stale.Add(pair.Key);
            foreach (var target in stale)
            {
                TargetPanel panel;
                if (panels.TryGetValue(target, out panel))
                {
                    if (panel.Card != null)
                        panel.Card.Destroy();
                    panels.Remove(target);
                }
            }
            foreach (var target in seen)
                if (!panels.ContainsKey(target))
                    panels.Add(target, new TargetPanel());
        }

        void UpdatePanels(Player player)
        {
            var head = player == null ? null : player.Head;
            if (head == null)
            {
                HidePanels();
                return;
            }
            float max = Mathf.Clamp(distance.Value, 5, 50);
            foreach (var pair in panels)
            {
                var target = pair.Key;
                if (target == null)
                    continue;
                bool allowed = true;
                if (filter != null)
                {
                    try { allowed = filter(target); }
                    catch (Exception e)
                    {
                        allowed = false;
                        Warn(ref availableWarning, "Where: " + e.Message);
                    }
                }
                if (!allowed || Vector3.Distance(head.position, target.position) > max)
                {
                    pair.Value.Card.SetVisible(false);
                    continue;
                }
                Frame(pair.Value, head, target);
            }
        }

        void Frame(TargetPanel panel, Transform head, Transform target)
        {
            if (panel.Card == null)
                panel.Card = new PanelCard();
            if (!panel.Card.Built)
                panel.Card.Build("world panel " + Id);
            float scale = PanelCard.Scale * Mathf.Clamp(size.Value, 50, 200) / 100f;
            panel.Card.SetScale(scale);
            Vector3 wanted = target.position + Vector3.up * (Mathf.Clamp(height.Value, 0, 100) / 100f);
            if (!panel.HasSmoothed)
            {
                panel.Smoothed = wanted;
                panel.HasSmoothed = true;
            }
            else
                panel.Smoothed = Vector3.Lerp(panel.Smoothed, wanted, Mathf.Clamp01(Time.deltaTime * Smoothing));
            panel.Card.SetPose(panel.Smoothed, PanelCard.Facing(head, panel.Smoothed));
            if (Time.time >= panel.NextText)
            {
                panel.NextText = Time.time + TextInterval;
                string body;
                Compose(target, out body);
                panel.Card.Apply(Title, body, width.Value, background.Value, Accent);
            }
            panel.Card.SetVisible(true);
        }

        internal void HidePanels()
        {
            foreach (var panel in panels.Values)
                if (panel.Card != null)
                    panel.Card.SetVisible(false);
        }

        string Compose(Transform target, out string body)
        {
            var text = new StringBuilder();
            text.Append("<b><color=").Append(Accent).Append('>').Append(PanelCard.RichSafe(Title)).Append("</color></b>");
            var lines = new StringBuilder();
            foreach (var row in rows)
            {
                if (!row.On.Value)
                    continue;
                string line = row.Label;
                try { line = row.Text == null ? null : row.Text(target); }
                catch (Exception e)
                {
                    line = PanelCard.RichSafe(row.Label);
                    Warn(ref row.NextWarning, "line " + row.Key + ": " + e.Message);
                }
                if (!string.IsNullOrEmpty(line))
                    lines.Append('\n').Append(line);
            }
            body = lines.Length == 0 ? "" : lines.ToString(1, lines.Length - 1);
            return text.Append(lines).ToString();
        }

        internal Transform PanelRoot(Transform target)
        {
            TargetPanel panel;
            return panels.TryGetValue(target, out panel) && panel.Card != null ? panel.Card.Root : null;
        }

        internal string TextFor(Transform target)
        {
            string body;
            return Compose(target, out body);
        }
    }
}
