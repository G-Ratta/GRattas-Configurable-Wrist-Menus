# GRatta's Configurable Wrist Menus

**Beta (0.1.0):** expect bugs, and things may change between versions.

![Two panels stacked](images/panels.png)

CWM is a framework for modders to add different menu and gui types around the player's hands

this is just a framework and does not add anything by itself


to create a menu, create a script and include it in your dll

below is a code example

```csharp
[BepInDependency("gratta.wristmenus", BepInDependency.DependencyFlags.SoftDependency)]
public class MyMod : BaseUnityPlugin
{
    void Start()
    {
        var panel = WristMenuApi.Add("yourname.stats", "My Stats");
        panel.Line("clock", "Clock", () => System.DateTime.Now.ToShortTimeString());
        panel.Line("fps", "FPS", () => "FPS " + (int)(1f / Time.smoothDeltaTime), false);
    }
}
```

| Member | What it does |
| --- | --- |
| `Add(id, title)` | A panel with its settings page. Use an ID with your name in it. |
| `Line(key, label, text, shownByDefault)` | A line the player can switch. Empty text leaves it out. |
| `ShowWhen(condition)` | Keeps the panel away while false. |
| `Toggle(key, label, default)` | Your own switch on the page. |
| `Accent` | The player's title color, for rich text. |
| `Show`, `Preview(seconds)` | Read or set when it shows; show it briefly. |
| `CurrentText`, `IsVisible`, `Transform`, `Installed` | For checking and testing. |

Panels show text only; they have no buttons to press.
