using System;
using System.Collections.Generic;
using System.Text;
using BepInEx.Configuration;
using Footlong;
using TMPro;
using TubeKit;
using UnityEngine;
using UnityEngine.UI;

namespace Gratta.WristMenus
{
    public sealed class WristPanel
    {
        const float Width = 420f, Edge = 18f, Scale = 0.0004f;
        static readonly string[] Colors = { "Orange", "White", "Green", "Blue", "Red" };
        static readonly string[] Hex = { "#ff9a3c", "#ffffff", "#62e07a", "#5ab4ff", "#ff5c5c" };

        sealed class Row
        {
            public string Key, Label;
            public ConfigEntry<bool> On;
            public Func<string> Text;
        }

        readonly List<Row> rows = new List<Row>();
        readonly SettingsPage page;
        readonly ConfigEntry<string> show, wrist, color;
        readonly ConfigEntry<int> size, height, background;
        Func<bool> available;
        float previewUntil, nextText;
        bool looking;

        RectTransform panel;
        Image back;
        TextMeshProUGUI label;

        public string Id { get; private set; }
        public string Title { get; private set; }
        public bool IsVisible { get { return panel != null && panel.gameObject.activeSelf; } }
        /// <summary>The panel in the world, or null while none has been made.</summary>
        public Transform Transform { get { return panel; } }
        /// <summary>The player's title color, such as "#ff9a3c", for rich text in your lines.</summary>
        public string Accent { get { return Hex[Mathf.Max(0, Array.IndexOf(Colors, color.Value))]; } }
        internal bool OnLeft { get { return wrist.Value == "left"; } }

        internal WristPanel(string id, string title)
        {
            Id = id;
            Title = title;
            show = Bind("Show", "look", new AcceptableValueList<string>("look", "always", "off"), "When it shows.");
            wrist = Bind("Wrist", "left", new AcceptableValueList<string>("left", "right"), "Which wrist.");
            size = Bind("Size", 100, new AcceptableValueRange<int>(50, 200), "Size in percent.");
            height = Bind("Height", 10, new AcceptableValueRange<int>(0, 30), "Centimetres above the wrist.");
            background = Bind("Background", 80, new AcceptableValueRange<int>(0, 100), "Background opacity.");
            color = Bind("Color", Colors[0], new AcceptableValueList<string>(Colors), "Title color.");

            page = WristMenusPlugin.Mod.Settings.AddPage(title, new SettingsPageOptions { Key = "wrist_" + id });
            page.Choice(show, "Show", new List<string> { "look", "always", "off" },
                new List<string> { "When looked at", "Always", "Off" });
            page.Choice(wrist, "Wrist", new List<string> { "left", "right" }, new List<string> { "Left", "Right" });
            page.Slider(size, "Size (%)");
            page.Slider(height, "Height (cm)");
            page.Slider(background, "Background (%)");
            page.Choice(color, "Color", new List<string>(Colors));
        }

        ConfigEntry<T> Bind<T>(string key, T value, AcceptableValueBase allowed, string description)
        {
            var entry = WristMenusPlugin.Settings.Bind(Id, key, value, new ConfigDescription(description, allowed));
            // a change shows the panel for a moment, so it can be set up at any time
            entry.SettingChanged += (sender, args) => Preview(6f);
            return entry;
        }

        /// <summary>Adds a line the player can turn on and off. Its text is asked for a few times a
        /// second; null or empty leaves it out.</summary>
        public void Line(string key, string label, Func<string> text, bool shownByDefault)
        {
            if (rows.Exists(r => r.Key == key))
                return;
            var on = Bind("line_" + key, shownByDefault, null, "Show: " + label);
            page.Toggle(on, label);
            rows.Add(new Row { Key = key, Label = label, On = on, Text = text });
        }

        /// <summary>A switch of your own on the panel's page. Returns how to read it.</summary>
        public Func<bool> Toggle(string key, string label, bool defaultValue)
        {
            var entry = Bind("option_" + key, defaultValue, null, label);
            page.Toggle(entry, label);
            return () => entry.Value;
        }

        /// <summary>The panel stays away while this returns false (a match panel with no match).</summary>
        public void ShowWhen(Func<bool> condition) { available = condition; }

        /// <summary>"look", "always", or "off": the player's Show setting.</summary>
        public string Show
        {
            get { return show.Value; }
            set { show.Value = value; }
        }

        public void Preview(float seconds) { previewUntil = Time.time + seconds; }

        bool Available()
        {
            try { return available == null || available(); }
            catch (Exception e)
            {
                WristMenusPlugin.Mod.Log.Warning("Wrist menus: " + Id + ": " + e.Message);
                return false;
            }
        }

        public string CurrentText
        {
            get
            {
                var text = new StringBuilder();
                text.Append("<b><color=").Append(Accent).Append('>').Append(Title).Append("</color></b>");
                bool live = Available();
                foreach (var row in rows)
                {
                    if (!row.On.Value)
                        continue;
                    string line = row.Label;
                    if (live)
                    {
                        try { line = row.Text(); }
                        catch (Exception e)
                        {
                            line = null;
                            WristMenusPlugin.Mod.Log.Warning("Wrist menus: " + Id + "/" + row.Key + ": " + e.Message);
                        }
                    }
                    if (!string.IsNullOrEmpty(line))
                        text.Append('\n').Append(line);
                }
                return text.ToString();
            }
        }

        /// <summary>Places the panel for this frame, on top of those already on its wrist.</summary>
        internal void Frame(Player player, Stack stack)
        {
            bool preview = Time.time < previewUntil;
            var hand = player == null ? null : OnLeft ? player.LeftInteractionHand : player.RightInteractionHand;
            if (hand == null || show.Value == "off" || (!preview && !Available()))
            {
                Hide();
                return;
            }
            var head = player.Head;
            var basePoint = stack.Started ? stack.Base : hand.transform.position + Vector3.up * (height.Value / 100f);
            var toBoard = basePoint - head.position;
            // not while that hand is busy: a hand supporting a gun would raise it over the sights;
            // wider to stay up than to come up, so it does not flicker at the edge
            looking = !hand.IsHoldingSomething && toBoard.magnitude < 0.75f &&
                      Vector3.Angle(head.forward, toBoard) < (looking ? 40f : 26f);
            if (!preview && show.Value != "always" && !looking)
            {
                Hide();
                return;
            }

            bool appeared = !IsVisible;
            if (panel == null)
                Build();
            panel.gameObject.SetActive(true);
            float scale = Scale * size.Value / 100f;
            panel.localScale = Vector3.one * scale;
            if (appeared || preview || Time.time >= nextText)
            {
                nextText = Time.time + 0.2f;
                Write();
            }
            float tall = panel.sizeDelta.y * scale;
            // stacked along the panels' own up: world up would hide one behind another from above
            var facing = Quaternion.LookRotation(toBoard, Vector3.up);
            float centre = stack.Started ? stack.Top + 0.01f + tall / 2f : 0f;
            panel.position = basePoint + facing * Vector3.up * centre;
            panel.rotation = facing;
            stack.Started = true;
            stack.Base = basePoint;
            stack.Top = centre + tall / 2f;
        }

        void Hide()
        {
            if (panel != null)
                panel.gameObject.SetActive(false);
        }

        void Write()
        {
            label.text = CurrentText;
            var tall = label.GetPreferredValues(label.text, Width - Edge * 2f, 0f).y;
            panel.sizeDelta = new Vector2(Width, tall + Edge * 2f);
            back.color = new Color(0.05f, 0.05f, 0.07f, background.Value / 100f);
        }

        void Build()
        {
            var canvas = new GameObject("wrist panel " + Id, typeof(Canvas));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            panel = (RectTransform)canvas.transform;

            back = new GameObject("back", typeof(Image)).GetComponent<Image>();
            Stretch(back.rectTransform, 0f);
            label = new GameObject("text", typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            Stretch(label.rectTransform, Edge);
            var fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            if (label.font == null && fonts.Length > 0)
                label.font = fonts[0];
            label.fontSize = 30f;
            label.richText = true;
            label.color = Color.white;
        }

        void Stretch(RectTransform rect, float margin)
        {
            rect.SetParent(panel, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(margin, margin);
            rect.offsetMax = new Vector2(-margin, -margin);
        }
    }
}
