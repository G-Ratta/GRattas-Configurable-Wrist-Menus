// Example: overhead team and name labels above every living sosig.
// Copy api\WristMenuApi.cs beside this file and build it like any BepInEx 5 plugin.
// Without Configurable Wrist Menus installed the plugin still loads and adds nothing.
using System.Collections.Generic;
using BepInEx;
using Footlong;
using Footlong.AI;
using UnityEngine;

[BepInPlugin("yourname.sosiglabels", "Sosig Team Labels", "1.0.0")]
[BepInDependency("gratta.wristmenus", BepInDependency.DependencyFlags.SoftDependency)]
public class SosigTeamLabels : BaseUnityPlugin
{
    WorldMenuApi labels;

    void Start()
    {
        // One settings page covers every sosig. Players choose height, distance, size, opacity,
        // color and which lines show in the wrist menu's MODS tab or in ConfiguR.
        labels = WristMenuApi.AddWorld("yourname.sosiglabels", "Sosig Labels");
        labels.Targets(Heads);
        labels.Line("team", "Team", TeamLine, true);
        labels.Line("name", "Name", NameLine, false);
        labels.Height = 35;
        labels.Distance = 40;
    }

    static IEnumerable<Transform> Heads()
    {
        var heads = new List<Transform>();
        var manager = Singleton<AIManager>.I;
        if (manager == null)
            return heads;
        foreach (var sosig in manager.sosigs)
        {
            if (sosig == null || !sosig.Alive || sosig.body == null)
                continue;
            var head = sosig.body.HeadLink;
            if (head != null)
                heads.Add(head.transform);
        }
        return heads;
    }

    static Sosig SosigOf(Transform head)
    {
        var link = head.GetComponent<SosigLink>();
        return link == null || link.body == null ? null : link.body.sosig;
    }

    static string TeamLine(Transform head)
    {
        var sosig = SosigOf(head);
        if (sosig == null)
            return "";
        string color = sosig.team == AIManager.Team.Friendly ? "#62e07a"
            : sosig.team == AIManager.Team.Hostile ? "#ff5c5c"
            : "#ffd166";
        return "<b><color=" + color + ">" + sosig.team + "</color></b>";
    }

    static string NameLine(Transform head)
    {
        var sosig = SosigOf(head);
        return sosig == null || sosig.identity == null ? "" : sosig.identity.Name;
    }
}
