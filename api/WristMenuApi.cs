// Copy this file into your mod to put a panel on the player's wrist with Configurable Wrist Menus.
// No DLL reference is needed. Without Configurable Wrist Menus installed, every call does nothing.
//
// In your plugin class:
//   [BepInDependency("gratta.wristmenus", BepInDependency.DependencyFlags.SoftDependency)]
//   var panel = WristMenuApi.Add("yourname.ammo", "My Panel");
//   panel.Line("hello", "Greeting", () => "Hello!");
//   panel.Line("clock", "Clock", () => System.DateTime.Now.ToShortTimeString(), false);
//
// A panel is text only. Its lines are polled five times a second only while the panel is on screen.
using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Logging;
using UnityEngine;

internal sealed class WristMenuApi
{
    const string PluginGuid = "gratta.wristmenus";
    const BindingFlags Instance = BindingFlags.Public | BindingFlags.Instance;
    const BindingFlags Static = BindingFlags.Public | BindingFlags.Static;

    static readonly Dictionary<string, MethodInfo> Methods = new Dictionary<string, MethodInfo>();
    static readonly Dictionary<string, PropertyInfo> Properties = new Dictionary<string, PropertyInfo>();
    static readonly HashSet<string> Reported = new HashSet<string>();
    static ManualLogSource log;

    readonly object panel;

    WristMenuApi(object panel) { this.panel = panel; }

    /// <summary>True when Configurable Wrist Menus is installed and this panel is live.</summary>
    public bool Installed { get { return panel != null; } }

    /// <summary>Adds a panel with its settings page. The same ID returns the same panel. Keep titles
    /// under 20 characters. Lower orders sit first (at the bottom) in a shared wrist stack.</summary>
    public static WristMenuApi Add(string id, string title)
    {
        return Create(id, title, 0, false);
    }

    /// <summary>Adds a panel with an order: lower orders sit at the bottom of a shared wrist stack
    /// and their settings pages come before pages with higher orders.</summary>
    public static WristMenuApi Add(string id, string title, int order)
    {
        return Create(id, title, order, true);
    }

    /// <summary>Adds a set of overhead labels above the targets a mod names, such as sosig heads.
    /// The same ID returns the same set. One settings page covers the whole set.</summary>
    public static WorldMenuApi AddWorld(string id, string title)
    {
        return WorldMenuApi.Create(id, title, 0, false);
    }

    /// <summary>Adds a set of overhead labels with a settings-page order.</summary>
    public static WorldMenuApi AddWorld(string id, string title, int order)
    {
        return WorldMenuApi.Create(id, title, order, true);
    }

    /// <summary>Adds a line the player can switch on and off. Empty text leaves the line out.
    /// Exceptions in <paramref name="text"/> show the label instead and are logged by the framework.</summary>
    public void Line(string key, string label, Func<string> text, bool shownByDefault = true)
    {
        Call("Line", key, label, text, shownByDefault);
    }

    /// <summary>A switch of your own on the panel's settings page.</summary>
    public Func<bool> Toggle(string key, string label, bool defaultValue)
    {
        return Call("Toggle", key, label, defaultValue) as Func<bool> ?? (() => defaultValue);
    }

    /// <summary>Keeps the panel hidden while this returns false. Return to normal with null.</summary>
    public void ShowWhen(Func<bool> condition) { Call("ShowWhen", condition); }

    /// <summary>Shows the panel for a few seconds even when it is not being looked at.</summary>
    public void Preview(float seconds) { Call("Preview", seconds); }

    /// <summary>Reads the lines again at the next frame instead of waiting for the next poll.</summary>
    public void Refresh() { Call("Refresh"); }

    /// <summary>"look", "always", or "off".</summary>
    public string Show
    {
        get { return Get("Show") as string ?? "off"; }
        set { Set("Show", value); }
    }

    /// <summary>"any" or "back": in When looked at mode, "back" only shows the panel while the back
    /// of the wrist faces the player. Always mode ignores it.</summary>
    public string LookSide
    {
        get { return Get("LookSide") as string ?? "any"; }
        set { Set("LookSide", value); }
    }

    /// <summary>"left" or "right": which wrist the panel floats over.</summary>
    public string Wrist
    {
        get { return Get("Wrist") as string ?? "left"; }
        set { Set("Wrist", value); }
    }

    /// <summary>"above" or "front". "above" puts the bottom of the card at Height. "front" centers
    /// the card at Height and floats it 6 cm toward the player, so Height 0 sits level with the wrist.</summary>
    public string Place
    {
        get { return Get("Place") as string ?? "above"; }
        set { Set("Place", value); }
    }

    /// <summary>Height in centimetres above the wrist, from 0 to 30.</summary>
    public int Height
    {
        get { return Get("Height") is int height ? height : 10; }
        set { Set("Height", value); }
    }

    /// <summary>The panel's ID as given to Add.</summary>
    public string Id { get { return Get("Id") as string ?? ""; } }

    /// <summary>The panel's title as given to Add.</summary>
    public string Title { get { return Get("Title") as string ?? ""; } }

    /// <summary>The panel's stack and settings-page order.</summary>
    public int Order { get { return Get("Order") is int order ? order : 0; } }

    /// <summary>The player's title color, such as "#ff9a3c", for rich text in your lines.</summary>
    public string Accent { get { return Get("Accent") as string ?? "#ffffff"; } }

    /// <summary>The title and the lines that are currently switched on, as rich text.</summary>
    public string CurrentText { get { return Get("CurrentText") as string ?? ""; } }

    /// <summary>True while the panel is being drawn in the world this frame.</summary>
    public bool IsVisible { get { return Get("IsVisible") is bool visible && visible; } }

    /// <summary>The panel's transform in the world, or null before it first shows.</summary>
    public Transform Transform { get { return Get("Transform") as Transform; } }

    static WristMenuApi Create(string id, string title, int order, bool withOrder)
    {
        try
        {
            PluginInfo info;
            if (!Chainloader.PluginInfos.TryGetValue(PluginGuid, out info) || info.Instance == null)
                return new WristMenuApi(null);
            var host = info.Instance.GetType().Assembly.GetType("Gratta.WristMenus.WristMenus", false);
            if (host == null)
            {
                Report("the WristMenus type was not found; update Configurable Wrist Menus.");
                return new WristMenuApi(null);
            }
            var types = withOrder ? new[] { typeof(string), typeof(string), typeof(int) } : new[] { typeof(string), typeof(string) };
            var args = withOrder ? new object[] { id, title, order } : new object[] { id, title };
            var method = host.GetMethod("Add", Static, null, types, null);
            if (method == null)
            {
                Report("WristMenus.Add was not found; update Configurable Wrist Menus.");
                return new WristMenuApi(null);
            }
            return new WristMenuApi(method.Invoke(null, args));
        }
        catch (Exception e)
        {
            Report("Add failed: " + Unwrap(e).Message);
            return new WristMenuApi(null);
        }
    }

    object Call(string method, params object[] args)
    {
        if (panel == null)
            return null;
        if (args == null)
            args = new object[0];
        try
        {
            var type = panel.GetType();
            string key = type.FullName + "." + method + "/" + args.Length;
            MethodInfo info;
            if (!Methods.TryGetValue(key, out info) || info == null)
            {
                info = FindMethod(type, method, args);
                if (info != null)
                    Methods[key] = info;
            }
            if (info == null)
            {
                Report("WristPanel." + method + " was not found; update Configurable Wrist Menus.");
                return null;
            }
            return info.Invoke(panel, args);
        }
        catch (Exception e)
        {
            Report(method + " failed: " + Unwrap(e).Message);
            return null;
        }
    }

    static MethodInfo FindMethod(Type type, string name, object[] args)
    {
        foreach (var method in type.GetMethods(Instance))
        {
            if (method.Name != name)
                continue;
            var parameters = method.GetParameters();
            if (parameters.Length != args.Length)
                continue;
            bool fits = true;
            for (int i = 0; i < args.Length; i++)
            {
                var wanted = parameters[i].ParameterType;
                if (args[i] == null)
                {
                    if (wanted.IsValueType && Nullable.GetUnderlyingType(wanted) == null)
                    {
                        fits = false;
                        break;
                    }
                }
                else if (!wanted.IsInstanceOfType(args[i]))
                {
                    fits = false;
                    break;
                }
            }
            if (fits)
                return method;
        }
        return null;
    }

    object Get(string property)
    {
        if (panel == null)
            return null;
        try
        {
            var propertyInfo = Property(panel.GetType(), property);
            if (propertyInfo == null)
            {
                Report("WristPanel." + property + " was not found; update Configurable Wrist Menus.");
                return null;
            }
            return propertyInfo.GetValue(panel, null);
        }
        catch (Exception e)
        {
            Report(property + " failed: " + Unwrap(e).Message);
            return null;
        }
    }

    void Set(string property, object value)
    {
        if (panel == null)
            return;
        try
        {
            var type = panel.GetType();
            var propertyInfo = Property(type, property);
            if (propertyInfo == null)
            {
                Report("WristPanel." + property + " was not found; update Configurable Wrist Menus.");
                return;
            }
            propertyInfo.SetValue(panel, value, null);
        }
        catch (Exception e)
        {
            Report(property + " failed: " + Unwrap(e).Message);
        }
    }

    static PropertyInfo Property(Type type, string name)
    {
        string key = type.FullName + "." + name;
        PropertyInfo info;
        if (!Properties.TryGetValue(key, out info) || info == null)
        {
            info = type.GetProperty(name, Instance);
            if (info != null)
                Properties[key] = info;
        }
        return info;
    }

    static Exception Unwrap(Exception e)
    {
        while (e is TargetInvocationException && e.InnerException != null)
            e = e.InnerException;
        return e;
    }

    static void Report(string message)
    {
        if (!Reported.Add(message))
            return;
        if (log == null)
            log = BepInEx.Logging.Logger.CreateLogSource("WristMenuApi");
        log.LogWarning(message);
    }
}

/// <summary>Overhead text labels above targets a mod names, such as sosig head links. Make one with
/// <see cref="WristMenuApi.AddWorld(string, string)"/>.</summary>
internal sealed class WorldMenuApi
{
    const string PluginGuid = "gratta.wristmenus";
    const BindingFlags Instance = BindingFlags.Public | BindingFlags.Instance;
    const BindingFlags Static = BindingFlags.Public | BindingFlags.Static;

    static readonly Dictionary<string, MethodInfo> Methods = new Dictionary<string, MethodInfo>();
    static readonly Dictionary<string, PropertyInfo> Properties = new Dictionary<string, PropertyInfo>();
    static readonly HashSet<string> Reported = new HashSet<string>();
    static ManualLogSource log;

    readonly object menu;

    WorldMenuApi(object menu) { this.menu = menu; }

    /// <summary>True when Configurable Wrist Menus is installed and this set is live.</summary>
    public bool Installed { get { return menu != null; } }

    internal static WorldMenuApi Create(string id, string title, int order, bool withOrder)
    {
        try
        {
            PluginInfo info;
            if (!Chainloader.PluginInfos.TryGetValue(PluginGuid, out info) || info.Instance == null)
                return new WorldMenuApi(null);
            var host = info.Instance.GetType().Assembly.GetType("Gratta.WristMenus.WristMenus", false);
            if (host == null)
            {
                Report("the WristMenus type was not found; update Configurable Wrist Menus.");
                return new WorldMenuApi(null);
            }
            var types = withOrder ? new[] { typeof(string), typeof(string), typeof(int) } : new[] { typeof(string), typeof(string) };
            var args = withOrder ? new object[] { id, title, order } : new object[] { id, title };
            var method = host.GetMethod("AddWorld", Static, null, types, null);
            if (method == null)
            {
                Report("WristMenus.AddWorld was not found; update Configurable Wrist Menus.");
                return new WorldMenuApi(null);
            }
            return new WorldMenuApi(method.Invoke(null, args));
        }
        catch (Exception e)
        {
            Report("AddWorld failed: " + Unwrap(e).Message);
            return new WorldMenuApi(null);
        }
    }

    /// <summary>Sets the function that returns the targets to draw above, such as the head links of
    /// every living sosig. It is called a few times a second.</summary>
    public void Targets(Func<IEnumerable<Transform>> targets) { Call("Targets", targets); }

    /// <summary>When set, a target is drawn only while this returns true. Pass null to remove it.</summary>
    public void Where(Func<Transform, bool> condition) { Call("Where", condition); }

    /// <summary>Adds a line the player can switch on and off. The line function receives the target
    /// Transform, so it can look up the sosig, player or prop it belongs to.</summary>
    public void Line(string key, string label, Func<Transform, string> text, bool shownByDefault = true)
    {
        Call("Line", key, label, text, shownByDefault);
    }

    /// <summary>A switch of your own on the set's settings page.</summary>
    public Func<bool> Toggle(string key, string label, bool defaultValue)
    {
        return Call("Toggle", key, label, defaultValue) as Func<bool> ?? (() => defaultValue);
    }

    /// <summary>Reads every target's lines again at the next frame instead of waiting for the next poll.</summary>
    public void Refresh() { Call("Refresh"); }

    /// <summary>"always" or "off".</summary>
    public string Show
    {
        get { return Get("Show") as string ?? "off"; }
        set { Set("Show", value); }
    }

    /// <summary>Furthest target distance in metres, from 5 to 50.</summary>
    public int Distance
    {
        get { return Get("Distance") is int distance ? distance : 25; }
        set { Set("Distance", value); }
    }

    /// <summary>Centimetres above each target, from 0 to 100.</summary>
    public int Height
    {
        get { return Get("Height") is int height ? height : 30; }
        set { Set("Height", value); }
    }

    /// <summary>The set's ID as given to AddWorld.</summary>
    public string Id { get { return Get("Id") as string ?? ""; } }

    /// <summary>The set's title as given to AddWorld.</summary>
    public string Title { get { return Get("Title") as string ?? ""; } }

    /// <summary>The set's settings-page order.</summary>
    public int Order { get { return Get("Order") is int order ? order : 0; } }

    /// <summary>The player's title color, such as "#ff9a3c", for rich text in your lines.</summary>
    public string Accent { get { return Get("Accent") as string ?? "#ffffff"; } }

    object Call(string method, params object[] args)
    {
        if (menu == null)
            return null;
        if (args == null)
            args = new object[0];
        try
        {
            var type = menu.GetType();
            string key = type.FullName + "." + method + "/" + args.Length;
            MethodInfo info;
            if (!Methods.TryGetValue(key, out info) || info == null)
            {
                info = FindMethod(type, method, args);
                if (info != null)
                    Methods[key] = info;
            }
            if (info == null)
            {
                Report("WorldMenu." + method + " was not found; update Configurable Wrist Menus.");
                return null;
            }
            return info.Invoke(menu, args);
        }
        catch (Exception e)
        {
            Report(method + " failed: " + Unwrap(e).Message);
            return null;
        }
    }

    static MethodInfo FindMethod(Type type, string name, object[] args)
    {
        foreach (var method in type.GetMethods(Instance))
        {
            if (method.Name != name)
                continue;
            var parameters = method.GetParameters();
            if (parameters.Length != args.Length)
                continue;
            bool fits = true;
            for (int i = 0; i < args.Length; i++)
            {
                var wanted = parameters[i].ParameterType;
                if (args[i] == null)
                {
                    if (wanted.IsValueType && Nullable.GetUnderlyingType(wanted) == null)
                    {
                        fits = false;
                        break;
                    }
                }
                else if (!wanted.IsInstanceOfType(args[i]))
                {
                    fits = false;
                    break;
                }
            }
            if (fits)
                return method;
        }
        return null;
    }

    object Get(string property)
    {
        if (menu == null)
            return null;
        try
        {
            var propertyInfo = Property(menu.GetType(), property);
            if (propertyInfo == null)
            {
                Report("WorldMenu." + property + " was not found; update Configurable Wrist Menus.");
                return null;
            }
            return propertyInfo.GetValue(menu, null);
        }
        catch (Exception e)
        {
            Report(property + " failed: " + Unwrap(e).Message);
            return null;
        }
    }

    void Set(string property, object value)
    {
        if (menu == null)
            return;
        try
        {
            var type = menu.GetType();
            var propertyInfo = Property(type, property);
            if (propertyInfo == null)
            {
                Report("WorldMenu." + property + " was not found; update Configurable Wrist Menus.");
                return;
            }
            propertyInfo.SetValue(menu, value, null);
        }
        catch (Exception e)
        {
            Report(property + " failed: " + Unwrap(e).Message);
        }
    }

    static PropertyInfo Property(Type type, string name)
    {
        string key = type.FullName + "." + name;
        PropertyInfo info;
        if (!Properties.TryGetValue(key, out info) || info == null)
        {
            info = type.GetProperty(name, Instance);
            if (info != null)
                Properties[key] = info;
        }
        return info;
    }

    static Exception Unwrap(Exception e)
    {
        while (e is TargetInvocationException && e.InnerException != null)
            e = e.InnerException;
        return e;
    }

    static void Report(string message)
    {
        if (!Reported.Add(message))
            return;
        if (log == null)
            log = BepInEx.Logging.Logger.CreateLogSource("WristMenuApi");
        log.LogWarning(message);
    }
}
