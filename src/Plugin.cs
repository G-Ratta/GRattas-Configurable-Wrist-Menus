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

        void Awake()
        {
            I = this;
            Mod = TubeMod.Register(this);
#if !RELEASE
            AddSelfTests();
#endif
        }

        void LateUpdate()
        {
            var player = Singleton<Player>.I;
            Stack left = new Stack(), right = new Stack();
            foreach (var panel in WristMenus.All)
            {
                try
                {
                    panel.Frame(player, panel.OnLeft ? left : right);
                }
                catch (Exception e)
                {
                    Mod.Log.Warning("Wrist menus: " + panel.Id + ": " + e.Message);
                }
            }
        }
    }

    /// <summary>The panels already placed on one wrist this frame: the first one sets where the
    /// pile stands, the others sit on top of it.</summary>
    internal sealed class Stack
    {
        public bool Started;
        public Vector3 Base;
        public float Top;
    }

    public static class WristMenus
    {
        internal static readonly List<WristPanel> All = new List<WristPanel>();

        /// <summary>Adds a panel, with its own settings page on the wrist menu's MODS tab. The same
        /// ID again returns the panel already made. Keep titles under 20 characters.</summary>
        public static WristPanel Add(string id, string title)
        {
            var panel = All.Find(p => p.Id == id);
            if (panel == null)
            {
                panel = new WristPanel(id, title);
                All.Add(panel);
            }
            return panel;
        }
    }
}
