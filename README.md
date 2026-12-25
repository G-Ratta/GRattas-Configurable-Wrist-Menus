# Configurable Wrist Menus

Panels of live text on your wrist, for any mod. Needs [TubeKit](https://github.com/TimBuckrue/TubeKit).

![Two wrist panels stacked](images/panels.png)

Each panel is a compact card that faces you: a colored accent bar and title, a divider, and the lines its mod supplies.
Players choose the wrist, placement, size, width, height, background opacity and accent color, and which lines show.
A panel can sit above the wrist or be centered in front of it, and several panels on one wrist stack upward without
overlapping.

## Players

1. Install RETUBED, TubeKit, and the mods whose panels you want. Configurable Wrist Menus adds no panels by itself.
2. Turn the inside of your wrist toward your face with that hand empty. A panel set to **When looked at** appears.
   **Always** panels stay up even while that hand holds something; **Off** hides a panel.
3. To change a panel, open the wrist menu, press **MODS**, and choose **Wrist Menus** or the panel's own page. The same
   pages are in ConfiguR on a VendO. Changes apply at once, and the panel previews for six seconds after a change.

### The Wrist Menus master page

| Row | What it does |
| --- | --- |
| Wrist panels | Turns every wrist panel on or off, without losing anyone's settings. |
| Preview all panels | Shows every enabled panel for six seconds. |
| Note | Every mod adds its own panel page after this one. |

If only **Wrist Menus** is listed, none of your installed mods has added a panel yet.

### A panel's page

| Row | Range | What it does |
| --- | --- | --- |
| Show | When looked at, Always, Off | When the panel appears. Looking only counts while that hand is empty. |
| Look side | Any, Back of wrist | In **When looked at** mode, **Back of wrist** only shows the panel while the back of that wrist faces you. **Any** accepts looking at either side. Has no effect in Always mode. |
| Wrist | Left, Right | Which wrist the panel floats over. |
| Placement | Above wrist, In front | **Above wrist** puts the bottom edge of the card at Height. **In front** centers the card at Height and floats it 6 cm toward you from the wrist, so Height 0 makes the card level with the wrist instead of above it. |
| Size | 50 to 200% | Scales the whole card. At 100% the card is 168 mm wide. |
| Width | 60 to 140%, steps of 5% | Wider cards wrap long lines less; narrower cards take less room on your wrist. |
| Height | 0 to 30 cm | Vertical placement. Its exact meaning depends on Placement (see above). |
| Background | 0 to 100%, steps of 5% | Card opacity. At 0% the text still has a dark drop shadow. |
| Color | Orange, White, Green, Blue, Red, Purple, Teal, Yellow, Pink | Title and accent bar color. |
| Lines and switches | On, Off | Added by the panel's mod. |

Panels on one wrist are drawn bottom to top in their order. A panel with order 0 comes before one with order 10; pages
in ConfiguR follow the same order. Each visible panel's **Height** is the lowest it will sit above the wrist when
Placement is Above wrist. A panel after it in the stack sits 6 mm above the one below, or at its own Height if that is
higher. A panel with In front placement centers itself at Height and floats 6 cm toward you; if it is first on the
wrist its center is at wrist level when Height is 0, and later panels still stack above it without overlapping.

Settings are saved in `BepInEx\config\gratta.wristmenus.cfg`. Each panel's section is its ID, so a mod changing a
panel's ID starts those settings fresh.

## Overhead labels

A mod can also put text cards **above targets in the world**, such as every sosig's head link. One settings page covers
a whole set of labels, so a mod labels every team member, enemy or prop without adding a page per target.

| Row | Range | What it does |
| --- | --- | --- |
| Show | Always, Off | Turns that mod's overhead labels on or off. |
| Distance | 5 to 50 m | Labels beyond this distance from your head are hidden. |
| Height | 0 to 100 cm | How far above each target the card floats. |
| Size | 50 to 200% | Scales the whole card. |
| Width | 60 to 140% | Card width. |
| Background | 0 to 100% | Card opacity. |
| Color | Orange, White, Green, Blue, Red, Purple, Teal, Yellow, Pink | Title and accent bar color. |
| Lines and switches | On, Off | Added by the mod: team, name, health, and so on. |

The master **Wrist Menus** page also has an **Overhead labels** switch that turns every mod's overhead labels on or off
at once.

A mod can label sosigs with team and name in a few lines; a complete example is in
`examples\SosigTeamLabels.cs`:

```csharp
var labels = WristMenuApi.AddWorld("yourname.sosiglabels", "Sosig Labels");
labels.Targets(Heads);                                  // head links of living sosigs
labels.Line("team", "Team", TeamLine, true);            // the Transform is passed in
labels.Line("name", "Name", NameLine, false);
labels.Height = 35;
labels.Distance = 40;
```

## Modders

Copy `api\WristMenuApi.cs` into your mod's source folder. No DLL reference is needed, and without Configurable Wrist
Menus installed every call does nothing, so your mod still works alone. Declare the soft dependency so load order is
right when both are installed:

```csharp
[BepInDependency("gratta.wristmenus", BepInDependency.DependencyFlags.SoftDependency)]
public class MyMod : BaseUnityPlugin
{
    void Awake()
    {
        var panel = WristMenuApi.Add("yourname.stats", "My Stats");
        var use24Hour = panel.Toggle("clock_24h", "24-hour clock", true);
        panel.Line("clock", "Clock", () => DateTime.Now.ToString(use24Hour() ? "HH:mm" : "h:mm tt"));
        panel.Line("fps", "FPS", () => "FPS " + (int)(1f / Mathf.Max(0.0001f, Time.smoothDeltaTime)), false);
        panel.Line("accent", "Accent", () => "<color=" + panel.Accent + ">Uses the player's color</color>", false);
    }
}
```

A complete compilable plugin is in `examples\ExampleStatsMod.cs`, and a sosig team/name label example is in
`examples\SosigTeamLabels.cs`.

| Member | What it does |
| --- | --- |
| `Add(id, title)` | Adds a panel with its own settings page, or returns the panel already made with that ID. Use an ID with your mod's name in it and keep it stable; existing settings belong to it. Keep titles under 20 characters. |
| `Add(id, title, order)` | The same, with a stack and page order. Lower orders sit first (at the bottom) in a wrist stack and their pages come first. Default 0. |
| `AddWorld(id, title)` / `AddWorld(id, title, order)` | Adds a set of overhead labels above targets you name, with one settings page. Returns a `WorldMenuApi`. |
| `Line(key, label, text, shownByDefault)` | Adds a line the player can switch on or off. `text` is polled about five times a second only while the panel is drawn. Null or empty leaves the line out. |
| `Toggle(key, label, default)` | Adds a switch of your own to the panel's page and returns a `Func<bool>` that reads it. |
| `ShowWhen(condition)` | Keeps the panel away while `condition()` returns false. Pass null to remove the condition. |
| `Refresh()` | Reads the lines again at the next frame instead of waiting for the next poll. |
| `Preview(seconds)` | Shows the panel briefly even without looking, unless Show is Off. `Preview(0)` clears it. |
| `Show` | Read or set the player's choice: `"look"`, `"always"` or `"off"`. |
| `LookSide` | Read or set `"any"` or `"back"`. `"back"` makes look mode require the back of the wrist to face the player. |
| `Wrist` | Read or set `"left"` or `"right"`. |
| `Place` | Read or set `"above"` or `"front"`. `"front"` centers the card at `Height` and floats it 6 cm toward the player. |
| `Height` | Read or set 0 to 30 cm. In `"above"` it is the bottom edge; in `"front"` it is the card's vertical center. |
| `Accent` | The player's title color, such as `"#ff9a3c"`, for use in your rich text. |
| `CurrentText` | The title and the lines currently switched on, as rich text. This calls your line functions. |
| `IsVisible`, `Transform` | Whether the panel is being drawn this frame, and its world transform (null before it first shows). |
| `Id`, `Title`, `Order` | What the panel was created with. |
| `Installed` | True when Configurable Wrist Menus is installed and the panel is live. |

A `WorldMenuApi` (from `AddWorld`) adds overhead labels:

| Member | What it does |
| --- | --- |
| `Targets(() => ...)` | Returns the transforms to draw above, such as every living sosig's head link. Called a few times a second. |
| `Where(condition)` | Optional: draws a target only while `condition(target)` is true. Pass null to remove it. |
| `Line(key, label, text, shownByDefault)` | Adds a line; `text` receives the target `Transform` so you can look up the sosig or prop. |
| `Toggle(key, label, default)` | A switch of your own on the set's page. |
| `Show` | `"always"` or `"off"`. |
| `Distance`, `Height` | Read or set the target distance in metres and the height above each target in centimetres. |
| `Refresh()` | Reads every target's lines again at the next frame. |
| `Accent`, `Id`, `Title`, `Order`, `Installed` | As on a wrist panel. |

Good to know:

- **Text only.** Panels have no buttons, colliders or pointer input. The player controls their placement; your mod
  supplies lines and switches.
- **Back-of-wrist look.** With `LookSide = "back"`, look mode checks the direction out of the back of the worn glove's
  wrist bone (bone 1) against the line to the player's head, with a small lean allowance so it does not flicker. If that
  hand has no glove or skeleton, the side check is skipped rather than hiding the panel forever. Always mode and
  `Preview` ignore the side check.
- **Rich text.** Line text is TextMeshPro rich text (`<color=#ff9a3c>`, `<b>`, `<i>`, `<size=80%>`, and so on). Titles
  and labels are plain text. The player's accent color may change while playing, so read `panel.Accent` inside the line
  function if you use it.
- **Failures stay contained.** If a line's function throws, that line shows its label instead, the rest of the panel
  keeps working, and the error is logged at most once every 20 seconds. A throwing `ShowWhen` hides only that panel,
  with the same rate limit. A null line function is reported once and stays empty.
- **Repeated calls are safe.** The same panel ID returns the same panel; the same line key or switch key is added once.
  A bad ID (empty, line breaks, `[` or `]`) is refused with an `ArgumentException`.
- **Ordering and placement.** Lower `Order` values come first in a shared wrist stack and earlier in ConfiguR's page
  list. The master page uses order -100. Programmatically setting `Show`, `LookSide`, `Wrist`, `Place` or `Height`
  writes the panel's config and starts its usual six-second preview; call `Preview(0)` after changing defaults in
  `Awake` if the panel should stay hidden until looked at.
- **Call on the main thread.** Add panels and their lines in `Awake` or `Start`, and change panel setup from Unity's
  main thread. Line functions are called from the main thread, so reading Unity objects in them is safe.
- **Applying the API copy.** `WristMenuApi.cs` reaches this mod by reflection and caches what it finds. Missing members
  or errors are logged once under `WristMenuApi` rather than crashing your mod, and an unloaded or older framework
  degrades to an inert panel.

## Self-tests

`src\SelfTest.cs` is left out of release builds. The `main` suite runs on the desktop against the Hub and covers card
layout, stacking, all appearance settings, text polling, failure containment, ordering, the master page and a real
ConfiguR panel page. The `api` suite runs with `examples\ExampleStatsMod.cs` built as a second plugin and checks that a
mod using the copied API can add, configure and draw a panel.
