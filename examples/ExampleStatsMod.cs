// Example plugin for Configurable Wrist Menus.
// Copy api\WristMenuApi.cs beside this file in your mod's source folder and build it like any
// BepInEx 5 plugin. Without Configurable Wrist Menus installed, the plugin still loads and every
// API call does nothing.
using System;
using BepInEx;
using UnityEngine;

[BepInPlugin("yourname.wristexample", "Wrist Example", "1.0.0")]
[BepInDependency("gratta.wristmenus", BepInDependency.DependencyFlags.SoftDependency)]
public class ExampleStatsMod : BaseUnityPlugin
{
    WristMenuApi panel;

    void Start()
    {
        // Lower orders sit first in a shared wrist stack and list earlier in ConfiguR.
        panel = WristMenuApi.Add("yourname.wristexample", "Example", 10);

        // A switch of the mod's own on the panel's settings page.
        var use24Hour = panel.Toggle("clock_24h", "24-hour clock", true);

        panel.Line("clock", "Clock", () => DateTime.Now.ToString(use24Hour() ? "HH:mm" : "h:mm tt"));
        panel.Line("date", "Date", () => DateTime.Now.ToString("ddd d MMM"), false);
        panel.Line("fps", "FPS", () => Mathf.RoundToInt(1f / Mathf.Max(0.0001f, Time.smoothDeltaTime)) + " FPS", false);
        panel.Line("accent", "Rich text", () => "<color=" + panel.Accent + ">Uses your title color</color>");

        // Show the panel briefly when the player loads in, even without looking at the wrist.
        panel.Preview(6f);
    }
}
