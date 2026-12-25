// Configurable Wrist Menus: panels of live text on the player's wrist, set up by the player.
// Everything public takes plain types and delegates, so a mod can use it through api\WristMenuApi.cs
// without referencing this DLL.
using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using Footlong;
using TubeKit;
using UnityEngine;

namespace Gratta.WristMenus
{
    [BepInPlugin(ModInfo.Guid, ModInfo.Name, ModInfo.Version)]
    [BepInDependency(TubeKitInfo.Guid, ModInfo.TubeKit)]
    public partial class WristMenusPlugin : BaseUnityPlugin
    {
        internal static WristMenusPlugin I;
        internal static TubeMod Mod;
        internal static ConfigFile Settings { get { return I.Config; } }
        internal static ConfigEntry<bool> EnabledEntry;
        internal static ConfigEntry<bool> WorldEnabledEntry;

        readonly Stack leftStack = new Stack(), rightStack = new Stack();

        internal static bool Enabled { get { return EnabledEntry == null || EnabledEntry.Value; } }
        internal static bool WorldEnabled { get { return WorldEnabledEntry == null || WorldEnabledEntry.Value; } }

        void Awake()
        {
            I = this;
            Mod = TubeMod.Register(this);

            EnabledEntry = Config.Bind("Wrist Menus", "Enabled", true, "Show wrist panels.");
            WorldEnabledEntry = Config.Bind("Overhead Labels", "Enabled", true, "Show overhead labels above sosigs and other targets.");
            var general = Mod.Settings.AddPage("Wrist Menus", new SettingsPageOptions { Key = "wristmenus_general", Order = -100 });
            general.Toggle(EnabledEntry, "Wrist panels", "Off", "On");
            general.Toggle(WorldEnabledEntry, "Overhead labels", "Off", "On");
            general.Button("Preview all panels", () => WristMenus.PreviewAll(6f));
            general.Label("Each mod adds its own panel page.");

#if !RELEASE
            AddSelfTests();
#endif
        }

        void LateUpdate()
        {
            var player = Singleton<Player>.I;
            if (!Enabled)
                WristMenus.HideAll();
            else
            {
                leftStack.Reset();
                rightStack.Reset();
                for (int i = 0; i < WristMenus.All.Count; i++)
                {
                    var panel = WristMenus.All[i];
                    try
                    {
                        panel.Frame(player, panel.OnLeft ? leftStack : rightStack);
                    }
                    catch (Exception e)
                    {
                        panel.Warn("frame: " + e.Message);
                    }
                }
            }

            if (!WorldEnabled)
                WristMenus.HideWorld();
            else
            {
                for (int i = 0; i < WristMenus.WorldMenus.Count; i++)
                {
                    var menu = WristMenus.WorldMenus[i];
                    try
                    {
                        menu.Update(player);
                    }
                    catch (Exception e)
                    {
                        menu.Warn("frame: " + e.Message);
                    }
                }
            }
        }
    }

    /// <summary>The panels already placed on one wrist this frame: the first visible one sets where
    /// the pile stands and faces, the others sit above it without overlapping.</summary>
    internal sealed class Stack
    {
        public bool Started;
        public Vector3 Base;
        public Quaternion Facing = Quaternion.identity;
        public float Top;

        public void Reset()
        {
            Started = false;
            Base = Vector3.zero;
            Facing = Quaternion.identity;
            Top = 0f;
        }

        public void Begin(Vector3 basePoint, Quaternion facing)
        {
            Started = true;
            Base = basePoint;
            Facing = facing;
            Top = 0f;
        }
    }

    public static class WristMenus
    {
        internal static readonly List<WristPanel> All = new List<WristPanel>();
        internal static readonly List<WorldMenu> WorldMenus = new List<WorldMenu>();
        static readonly char[] BadIdChars = { '\r', '\n', '[', ']' };

        /// <summary>Adds a panel, with its own settings page on the wrist menu's MODS tab. The same
        /// ID again returns the panel already made. Keep titles under 20 characters.</summary>
        public static WristPanel Add(string id, string title)
        {
            return Add(id, title, 0);
        }

        /// <summary>Adds a panel with an order: lower orders sit at the bottom of a shared wrist
        /// stack and their settings pages come first. The default order is 0.</summary>
        public static WristPanel Add(string id, string title, int order)
        {
            if (string.IsNullOrEmpty(id) || id.Trim().Length == 0)
                throw new ArgumentException("A wrist panel needs an ID.", "id");
            if (id.IndexOfAny(BadIdChars) >= 0)
                throw new ArgumentException("A wrist panel ID cannot contain line breaks or square brackets.", "id");
            if (string.IsNullOrEmpty(title) || title.Trim().Length == 0)
                title = id;

            var existing = All.Find(p => p.Id == id);
            if (existing != null)
                return existing;

            var panel = new WristPanel(id, title, order);
            int at = All.Count;
            while (at > 0 && All[at - 1].Order > panel.Order)
                at--;
            All.Insert(at, panel);
            return panel;
        }

        /// <summary>Adds a set of overhead labels above the targets a mod names, with one settings
        /// page for the whole set. The same ID again returns the set already made.</summary>
        public static WorldMenu AddWorld(string id, string title)
        {
            return AddWorld(id, title, 0);
        }

        /// <summary>Adds a set of overhead labels with a page order. Lower orders come first.</summary>
        public static WorldMenu AddWorld(string id, string title, int order)
        {
            if (string.IsNullOrEmpty(id) || id.Trim().Length == 0)
                throw new ArgumentException("An overhead label set needs an ID.", "id");
            if (id.IndexOfAny(BadIdChars) >= 0)
                throw new ArgumentException("An overhead label set ID cannot contain line breaks or square brackets.", "id");
            if (All.Find(p => p.Id == id) != null)
                throw new ArgumentException("The ID '" + id + "' is already used by a wrist panel.", "id");
            if (string.IsNullOrEmpty(title) || title.Trim().Length == 0)
                title = id;

            var existing = WorldMenus.Find(m => m.Id == id);
            if (existing != null)
                return existing;

            var menu = new WorldMenu(id, title, order);
            int at = WorldMenus.Count;
            while (at > 0 && WorldMenus[at - 1].Order > menu.Order)
                at--;
            WorldMenus.Insert(at, menu);
            return menu;
        }

        internal static void HideAll()
        {
            foreach (var panel in All)
                panel.Hide();
        }

        internal static void HideWorld()
        {
            foreach (var menu in WorldMenus)
                menu.HidePanels();
        }

        internal static void PreviewAll(float seconds)
        {
            foreach (var panel in All)
                panel.Preview(seconds);
        }
    }
}
