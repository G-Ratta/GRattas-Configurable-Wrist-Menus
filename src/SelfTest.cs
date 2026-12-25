using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using BepInEx.Configuration;
using Footlong;
using TubeKit;
using UnityEngine;

namespace Gratta.WristMenus
{
    public partial class WristMenusPlugin
    {
        void AddSelfTests()
        {
            Mod.SelfTest.Suite("main", Main, new SelfTestOptions { TimeLimitSeconds = 300 });
            Mod.SelfTest.Suite("api", Api, new SelfTestOptions { TimeLimitSeconds = 120 });
        }

        static SettingsRow Row(SettingsPage page, string label)
        {
            foreach (var row in page.Rows)
                if (row.Label == label)
                    return row;
            return null;
        }

        static bool SameColor(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) < 0.01f && Mathf.Abs(a.g - b.g) < 0.01f && Mathf.Abs(a.b - b.b) < 0.01f;
        }

        IEnumerator Main(SelfTestRun run)
        {
            run.Stage("two panels on one wrist", 120);
            yield return run.WaitGame(2f);
            var first = WristMenus.Add("test_one", "First Panel");
            first.Line("a", "A line", () => "Hello from a line", true);
            var second = WristMenus.Add("test_two", "Second Panel");
            second.Line("b", "B line", () => "Another panel", true);
            first.Show = second.Show = "look";
            first.LookSideEntry.Value = "any";
            second.LookSideEntry.Value = "any";
            first.WristEntry.Value = "left";
            second.WristEntry.Value = "left";
            first.PlaceEntry.Value = "above";
            second.PlaceEntry.Value = "above";
            first.SizeEntry.Value = 100;
            first.WidthEntry.Value = 100;
            first.HeightEntry.Value = 10;
            first.BackgroundEntry.Value = 80;
            first.ColorEntry.Value = "Orange";
            second.SizeEntry.Value = 100;
            second.WidthEntry.Value = 100;
            second.HeightEntry.Value = 10;
            second.BackgroundEntry.Value = 80;
            second.ColorEntry.Value = "Orange";
            first.Preview(0f);
            second.Preview(0f);
            yield return run.WaitGame(0.4f);
            run.Check("look panels stay hidden on the desktop", !first.IsVisible && !second.IsVisible);

            first.Preview(1f);
            second.Preview(1f);
            yield return run.WaitGame(0.3f);
            run.Check("Preview shows a look panel without looking", first.IsVisible && second.IsVisible);
            yield return run.WaitGame(0.9f);
            run.Check("a preview ends by itself", !first.IsVisible && !second.IsVisible);

            first.Show = "off";
            second.Show = "off";
            yield return run.WaitGame(0.3f);
            run.Check("Show Off keeps a panel hidden", !first.IsVisible && !second.IsVisible);
            first.Show = "always";
            second.Show = "always";
            yield return run.WaitGame(0.7f);
            run.Check("Always panels show on the wrist", first.IsVisible && second.IsVisible);
            run.Check("a line is on its panel", first.CurrentText.Contains("Hello from a line") && first.CurrentText.Contains("<color=#ff9a3c>"),
                first.CurrentText);
            run.Check("the same ID gives the same panel", WristMenus.Add("test_one", "x") == first && first.Title == "First Panel");
            run.Check("the default card is 420 px wide at 80% opacity",
                Mathf.Abs(first.LayoutWidth - 420f) < 0.1f && Mathf.Abs(first.BackgroundAlpha - 0.8f) < 0.02f,
                first.LayoutWidth + " px, alpha " + first.BackgroundAlpha);

            var one = (RectTransform)first.Transform;
            var two = (RectTransform)second.Transform;
            float apart = Vector3.Dot(two.position - one.position, one.up);
            float needed = (one.rect.height * one.localScale.y + two.rect.height * two.localScale.y) / 2f;
            float gap = apart - needed;
            run.Check("panels are stacked without overlapping", gap >= 0.004f && gap < 0.03f, gap.ToString("0.0000") + " m gap");

            var mid = (one.position + two.position) * 0.5f;
            yield return run.Picture("panels", mid - one.forward * 0.55f, mid, 45f);
            run.Check("the panel picture is not black", run.LastPictureBrightness > 10f, "brightness " + run.LastPictureBrightness);
            yield return run.Picture("closeup", one.position - one.forward * 0.30f, one.position, 38f);
            run.Check("the close-up picture is not black", run.LastPictureBrightness > 10f, "brightness " + run.LastPictureBrightness);

            run.Stage("layout controls", 120);
            second.HeightEntry.Value = 20;
            yield return run.WaitGame(0.4f);
            float oneTop = Vector3.Dot(one.position, one.up) + one.rect.height * one.localScale.y / 2f;
            float twoBottom = Vector3.Dot(two.position, two.up) - two.rect.height * two.localScale.y / 2f;
            run.Check("a higher Height lifts a panel in the stack", twoBottom - oneTop > 0.02f, (twoBottom - oneTop).ToString("0.0000") + " m clear");
            run.Check("a lifted panel still clears the one below", twoBottom - oneTop >= 0.004f, (twoBottom - oneTop).ToString("0.0000") + " m");
            second.HeightEntry.Value = 10;
            yield return run.WaitGame(0.35f);
            gap = Vector3.Dot(two.position - one.position, one.up) - needed;
            run.Check("lowering Height closes the gap again", gap >= 0.004f && gap < 0.03f, gap.ToString("0.0000") + " m gap");

            first.HeightEntry.Value = 25;
            yield return run.WaitGame(0.4f);
            var wrist = Singleton<Player>.I.LeftInteractionHand.transform.position;
            float bottom = Vector3.Dot(one.position - wrist, one.up) - one.rect.height * one.localScale.y / 2f;
            run.Check("Height places the pile above the wrist", bottom > 0.235f && bottom < 0.265f, bottom.ToString("0.0000") + " m above the wrist");
            first.HeightEntry.Value = 10;
            yield return run.WaitGame(0.35f);

            first.WidthEntry.Value = 140;
            yield return run.WaitGame(0.35f);
            run.Check("Width 140 makes the card 1.4 times as wide", Mathf.Abs(first.LayoutWidth - 588f) < 0.5f, first.LayoutWidth + " px");
            first.WidthEntry.Value = 60;
            yield return run.WaitGame(0.35f);
            run.Check("Width 60 makes the card 0.6 times as wide", Mathf.Abs(first.LayoutWidth - 252f) < 0.5f, first.LayoutWidth + " px");
            first.WidthEntry.Value = 100;
            yield return run.WaitGame(0.35f);

            second.SizeEntry.Value = 150;
            yield return run.WaitGame(0.35f);
            run.Check("Size 150 scales the whole card", Mathf.Abs(two.localScale.x - 0.0006f) < 0.00002f, two.localScale.x.ToString("0.00000"));
            second.SizeEntry.Value = 100;
            yield return run.WaitGame(0.35f);

            var third = WristMenus.Add("test_three", "Third Panel");
            third.LookSideEntry.Value = "any";
            third.WristEntry.Value = "left";
            third.PlaceEntry.Value = "above";
            third.Show = "always";
            third.Line("long", "Long line",
                () => "This is a deliberately long line of text that should wrap onto more than one row when the card is narrow, and it keeps going so even a wide card wraps it.",
                true);
            yield return run.WaitGame(0.6f);
            float tall100 = third.LayoutHeight;
            third.WidthEntry.Value = 140;
            yield return run.WaitGame(0.35f);
            float tall140 = third.LayoutHeight;
            third.WidthEntry.Value = 60;
            yield return run.WaitGame(0.35f);
            float tall60 = third.LayoutHeight;
            run.Check("narrow cards wrap long text and grow taller", tall140 < tall100 && tall100 < tall60,
                "heights " + tall140 + ", " + tall100 + ", " + tall60);
            third.WidthEntry.Value = 100;
            yield return run.WaitGame(0.35f);

            first.BackgroundEntry.Value = 40;
            yield return run.WaitGame(0.35f);
            run.Check("Background 40 sets the card to 40% opacity", Mathf.Abs(first.BackgroundAlpha - 0.4f) < 0.02f, first.BackgroundAlpha.ToString("0.00"));
            first.BackgroundEntry.Value = 0;
            yield return run.WaitGame(0.35f);
            run.Check("Background 0 leaves the card clear", Mathf.Abs(first.BackgroundAlpha) < 0.02f, first.BackgroundAlpha.ToString("0.00"));
            yield return run.Picture("clear", one.position - one.forward * 0.30f, one.position, 38f);
            first.BackgroundEntry.Value = 80;
            yield return run.WaitGame(0.35f);

            Color teal;
            ColorUtility.TryParseHtmlString("#45d6c4", out teal);
            first.ColorEntry.Value = "Teal";
            yield return run.WaitGame(0.35f);
            run.Check("Color changes the title, accent bar and Accent value",
                first.Accent == "#45d6c4" && SameColor(first.TitleColor, teal) && first.CurrentText.Contains("<color=#45d6c4>"),
                first.Accent);
            first.ColorEntry.Value = "Orange";
            yield return run.WaitGame(0.35f);

            var right = WristMenus.Add("test_right", "Right Panel");
            right.Line("r", "R line", () => "On the right wrist", true);
            right.LookSideEntry.Value = "any";
            right.WristEntry.Value = "right";
            right.PlaceEntry.Value = "above";
            right.Show = "always";
            yield return run.WaitGame(0.6f);
            var rt = (RectTransform)right.Transform;
            var player = Singleton<Player>.I;
            // On the desktop the left and right hand share a pose, so check the hand the setting names.
            Vector3 rightHand = player.RightInteractionHand.transform.position;
            float height = Vector3.Dot(rt.position - rightHand, rt.up) - rt.rect.height * rt.localScale.y / 2f;
            run.Check("the Wrist setting places a panel on the other hand",
                right.IsVisible && right.WristEntry.Value == "right" && Mathf.Abs(height - 0.10f) < 0.03f,
                "height " + height.ToString("0.000") + " m above the right hand");

            right.PlaceEntry.Value = "front";
            right.HeightEntry.Value = 0;
            yield return run.WaitGame(0.45f);
            Vector3 towardHead = (player.Head.position - rightHand).normalized;
            Vector3 offset = rt.position - rightHand;
            float frontVertical = Vector3.Dot(offset, rt.up);
            float frontForward = Vector3.Dot(offset, towardHead);
            run.Check("In front placement centers the card in front of the wrist",
                Mathf.Abs(frontVertical) < 0.02f && frontForward > 0.04f && frontForward < 0.08f,
                "vertical " + frontVertical.ToString("0.000") + " m, toward player " + frontForward.ToString("0.000") + " m");
            right.HeightEntry.Value = 8;
            yield return run.WaitGame(0.45f);
            frontVertical = Vector3.Dot(rt.position - rightHand, rt.up);
            run.Check("In front placement uses Height as the card's center", Mathf.Abs(frontVertical - 0.08f) < 0.02f,
                "center " + frontVertical.ToString("0.000") + " m above the wrist");
            right.PlaceEntry.Value = "above";
            right.HeightEntry.Value = 10;
            right.Show = "off";
            right.Preview(0f);
            yield return run.WaitGame(0.35f);

            run.Stage("overhead labels", 120);
            var overheadA = new GameObject("overhead target A");
            overheadA.transform.position = player.Head.position + player.Head.forward * 3f + Vector3.up * 0.1f;
            var overheadB = new GameObject("overhead target B");
            overheadB.transform.position = player.Head.position + player.Head.forward * 4f + player.Head.right * 1f + Vector3.up * 0.1f;
            var overheadTargets = new List<Transform>();
            var world = WristMenus.AddWorld("test_world", "Test Labels");
            world.Show = "always";
            world.Distance = 10;
            world.Height = 30;
            world.SizeEntry.Value = 100;
            world.WidthEntry.Value = 100;
            world.BackgroundEntry.Value = 80;
            world.ColorEntry.Value = "Teal";
            world.Targets(() => overheadTargets);
            overheadTargets.Add(overheadA.transform);
            world.Line("name", "Name", t => "Target " + t.name, true);
            yield return run.WaitGame(0.6f);
            run.Check("an overhead label appears above its target", world.PanelCount == 1 && world.PanelRoot(overheadA.transform) != null);
            var overheadRoot = world.PanelRoot(overheadA.transform);
            run.Check("the overhead label sits Height above the target",
                overheadRoot != null && Mathf.Abs(Vector3.Dot(overheadRoot.position - overheadA.transform.position, Vector3.up) - 0.30f) < 0.03f,
                overheadRoot == null ? "no card" : Vector3.Dot(overheadRoot.position - overheadA.transform.position, Vector3.up).ToString("0.000") + " m");
            run.Check("the overhead label shows the line for its target",
                world.TextFor(overheadA.transform).Contains("Target overhead target A"), world.TextFor(overheadA.transform));
            run.Check("the overhead label faces the player",
                overheadRoot != null && Vector3.Dot(overheadRoot.forward, (overheadRoot.position - player.Head.position).normalized) > 0.9f);
            run.Check("the overhead settings page lists its rows",
                Row(world.Page, "Show") != null && Row(world.Page, "Distance") != null && Row(world.Page, "Height") != null && Row(world.Page, "Name") != null);
            run.Check("the same world ID gives the same set", WristMenus.AddWorld("test_world", "x") == world && world.Title == "Test Labels");
            bool worldRejected = false;
            try { WristMenus.AddWorld("test_one", "x"); }
            catch (ArgumentException) { worldRejected = true; }
            run.Check("a world ID cannot reuse a wrist panel ID", worldRejected);

            overheadA.transform.position = player.Head.position + player.Head.forward * 20f;
            yield return run.WaitGame(0.5f);
            run.Check("a target past Distance is hidden", !overheadRoot.gameObject.activeSelf);
            world.DistanceEntry.Value = 50;
            yield return run.WaitGame(0.5f);
            run.Check("raising Distance shows the target again", overheadRoot.gameObject.activeSelf);

            world.Where(t => false);
            yield return run.WaitGame(0.4f);
            run.Check("Where false hides a target", !overheadRoot.gameObject.activeSelf);
            world.Where(null);
            yield return run.WaitGame(0.4f);
            run.Check("Where null shows the target", overheadRoot.gameObject.activeSelf);

            overheadTargets.Add(overheadB.transform);
            yield return run.WaitGame(0.5f);
            run.Check("every target gets its own label", world.PanelCount == 2 && world.PanelRoot(overheadB.transform) != null);
            overheadTargets.RemoveAt(1);
            UnityEngine.Object.Destroy(overheadB);
            yield return run.WaitGame(0.5f);
            run.Check("a removed or destroyed target loses its label", world.PanelCount == 1);

            WorldEnabledEntry.Value = false;
            yield return run.WaitGame(0.4f);
            run.Check("the Overhead labels master switch hides labels", !overheadRoot.gameObject.activeSelf);
            WorldEnabledEntry.Value = true;
            yield return run.WaitGame(0.4f);
            run.Check("the Overhead labels master switch shows them again", overheadRoot.gameObject.activeSelf);

            world.HeightEntry.Value = 100;
            yield return run.WaitGame(0.5f);
            run.Check("Height sets the distance above the target",
                Mathf.Abs(Vector3.Dot(overheadRoot.position - overheadA.transform.position, Vector3.up) - 1.0f) < 0.05f,
                Vector3.Dot(overheadRoot.position - overheadA.transform.position, Vector3.up).ToString("0.000") + " m");
            overheadTargets.Clear();
            yield return run.WaitGame(0.5f);
            run.Check("an empty target list removes the labels", world.PanelCount == 0);
            UnityEngine.Object.Destroy(overheadA);

            run.Stage("dynamic text and faults", 120);
            int version = 0, calls = 0, badCalls = 0;
            third.Line("tick", "Tick", () => { calls++; return "Count " + version; }, true);
            third.Line("empty", "Empty label", () => "", true);
            third.Line("bad", "Broken line", () => { badCalls++; throw new InvalidOperationException("test failure"); }, true);
            third.Line("rich", "Rich line", () => "<color=#62e07a>Ready</color>", true);
            third.Show = "always";
            third.ShowWhen(null);
            yield return run.WaitGame(0.8f);
            run.Check("dynamic lines are drawn", third.RenderedBody.Contains("Count 0") && third.RenderedBody.Contains("<color=#62e07a>Ready</color>"),
                third.RenderedBody);
            run.Check("empty text leaves its line out", !third.CurrentText.Contains("Empty label"));
            run.Check("a failing line shows its label and the rest keep working",
                third.RenderedBody.Contains("Broken line") && third.RenderedBody.Contains("Ready"), third.RenderedBody);

            third.Refresh();
            yield return run.WaitGame(0.25f);
            calls = 0;
            badCalls = 0;
            third.Preview(1f);
            yield return run.WaitGame(0.65f);
            run.Check("showing a preview does not poll every frame", calls >= 1 && calls <= 6, calls + " calls in 0.65 s");
            run.Check("a failing line is not polled every frame", badCalls >= 1 && badCalls <= 6, badCalls + " calls in 0.65 s");

            third.Refresh();
            yield return run.WaitGame(0.03f);
            version = 7;
            yield return run.WaitGame(0.04f);
            bool beforeRefresh = third.RenderedBody.Contains("Count 7");
            third.Refresh();
            yield return run.WaitGame(0.04f);
            run.Check("Refresh updates the drawn text before the next poll", !beforeRefresh && third.RenderedBody.Contains("Count 7"),
                third.RenderedBody);

            bool gate = false;
            third.ShowWhen(() => gate);
            third.Preview(0f);
            yield return run.WaitGame(0.35f);
            run.Check("ShowWhen false hides the panel", !third.IsVisible);
            third.Preview(1f);
            yield return run.WaitGame(0.25f);
            run.Check("a preview while ShowWhen is false shows labels, not live text",
                third.IsVisible && third.RenderedBody.Contains("Tick") && !third.RenderedBody.Contains("Count 7"), third.RenderedBody);
            third.Preview(0f);
            yield return run.WaitGame(0.3f);
            gate = true;
            yield return run.WaitGame(0.4f);
            run.Check("ShowWhen true brings the panel back", third.IsVisible && third.RenderedBody.Contains("Count 7"), third.RenderedBody);

            third.ShowWhen(() => { throw new InvalidOperationException("no answer"); });
            third.Preview(0f);
            yield return run.WaitGame(0.3f);
            run.Check("a failing ShowWhen keeps the panel away", !third.IsVisible);
            third.ShowWhen(null);
            yield return run.WaitGame(0.4f);
            run.Check("ShowWhen null removes the condition", third.IsVisible && third.RenderedBody.Contains("Count 7"), third.RenderedBody);

            run.Stage("ordering and API checks", 60);
            run.Check("lower orders are inserted first in the stack",
                WristMenus.All.IndexOf(third) >= 0 && WristMenus.All.IndexOf(first) < WristMenus.All.IndexOf(second) &&
                WristMenus.All.IndexOf(second) < WristMenus.All.IndexOf(third));
            var low = WristMenus.Add("test_low", "Low Panel", -5);
            var high = WristMenus.Add("test_high", "High Panel", 5);
            run.Check("an ordered panel is placed before order 0", WristMenus.All.IndexOf(low) == 0 && WristMenus.All[1] == first);
            run.Check("a higher order is placed after order 0", WristMenus.All.IndexOf(high) == WristMenus.All.Count - 1);
            run.Check("the page order follows the panel order", low.Page.Order == -5 && high.Page.Order == 5);
            int rowsBefore = low.Page.Rows.Count;
            var flagA = low.Toggle("flag", "Example switch", true);
            var flagB = low.Toggle("flag", "Example switch", false);
            run.Check("a Toggle key is added once and returns the same value",
                low.Page.Rows.Count == rowsBefore + 1 && flagA() && flagB(), low.Page.Rows.Count + " rows");
            bool rejected = false;
            try { WristMenus.Add("bad[id]", "Bad"); }
            catch (ArgumentException) { rejected = true; }
            run.Check("a bad panel ID is refused with a clear error", rejected);
            Vector3 wristOrigin = Vector3.zero, headAbove = Vector3.up, headBelow = Vector3.down;
            float backUp = WristPanel.BackFacingDot(Quaternion.identity, wristOrigin, headAbove);
            float backTurnedOver = WristPanel.BackFacingDot(Quaternion.Euler(180f, 0f, 0f), wristOrigin, headAbove);
            float backSideways = WristPanel.BackFacingDot(Quaternion.Euler(0f, 0f, 180f), wristOrigin, headAbove);
            float backToHeadBelow = WristPanel.BackFacingDot(Quaternion.identity, wristOrigin, headBelow);
            run.Check("the back-of-wrist test is +1 with the back toward the head and -1 when turned over or palm-first",
                Mathf.Abs(backUp - 1f) < 0.001f && Mathf.Abs(backTurnedOver + 1f) < 0.001f &&
                Mathf.Abs(backSideways + 1f) < 0.001f && Mathf.Abs(backToHeadBelow + 1f) < 0.001f,
                backUp.ToString("0.00") + ", " + backTurnedOver.ToString("0.00") + ", " +
                backSideways.ToString("0.00") + ", " + backToHeadBelow.ToString("0.00"));

            run.Stage("settings pages", 120);
            SettingsPage global = null;
            foreach (var page in Mod.Settings.Pages)
                if (page.Title == "Wrist Menus")
                    global = page;
            run.Check("the master page and panel page are registered",
                global != null && global.Status.IsAvailable && first.Page.Status.IsAvailable,
                (global == null ? "no master page" : global.Status.ToString()) + ", " + first.Page.Status);
            if (global == null)
                yield break;

            yield return run.OpenSettings(first.Page);
            run.Check("the panel page opens in ConfiguR", first.Page.ShownIn > 0, "shown in " + first.Page.ShownIn);
            run.Check("the tab says First Panel", run.SettingsTabText(first.Page) == "First Panel", run.SettingsTabText(first.Page));
            run.Check("every row of the panel page was built", run.SettingsRowCount(first.Page) == first.Page.Rows.Count,
                run.SettingsRowCount(first.Page) + " of " + first.Page.Rows.Count);
            var labels = new StringBuilder();
            foreach (var row in first.Page.Rows)
                labels.Append(labels.Length == 0 ? "" : ", ").Append(row.Label);
            run.Check("the panel page lists show, look, layout, colour and line rows",
                labels.ToString() == "Show, Look side, Wrist, Placement, Size, Width, Height, Background, Color, A line", labels.ToString());

            var showRow = Row(first.Page, "Show");
            var lookSideRow = Row(first.Page, "Look side");
            var wristRow = Row(first.Page, "Wrist");
            var placementRow = Row(first.Page, "Placement");
            var sizeRow = Row(first.Page, "Size");
            var widthRow = Row(first.Page, "Width");
            var heightRow = Row(first.Page, "Height");
            var backgroundRow = Row(first.Page, "Background");
            var colorRow = Row(first.Page, "Color");
            var lineRow = Row(first.Page, "A line");
            run.Check("the page shows the current values",
                showRow != null && run.SettingShown(showRow) == "Always" &&
                lookSideRow != null && run.SettingShown(lookSideRow) == "Any" &&
                wristRow != null && run.SettingShown(wristRow) == "Left" &&
                placementRow != null && run.SettingShown(placementRow) == "Above wrist" &&
                sizeRow != null && run.SettingShown(sizeRow) == "100%" &&
                widthRow != null && run.SettingShown(widthRow) == "100%" &&
                heightRow != null && run.SettingShown(heightRow) == "10 cm" &&
                backgroundRow != null && run.SettingShown(backgroundRow) == "80%" &&
                colorRow != null && run.SettingShown(colorRow) == "Orange" &&
                lineRow != null && run.SettingShown(lineRow) == "On" &&
                !run.SettingDimmed(showRow),
                (showRow == null ? "no Show row" : run.SettingShown(showRow)) + ", " +
                (sizeRow == null ? "no Size row" : run.SettingShown(sizeRow)) + ", " +
                (heightRow == null ? "no Height row" : run.SettingShown(heightRow)));

            if (showRow != null && lookSideRow != null && wristRow != null && placementRow != null && sizeRow != null &&
                widthRow != null && heightRow != null && backgroundRow != null && colorRow != null && lineRow != null)
            {
                run.Check("Show can be set to Off on the page", run.SetSetting(showRow, "Off") && first.Show == "off", first.Show);
                yield return run.WaitGame(0.3f);
                run.Check("Show Off from the page hides the panel", !first.IsVisible);
                run.Check("Show can be set back to Always on the page", run.SetSetting(showRow, "Always") && first.Show == "always", first.Show);
                yield return run.WaitGame(0.35f);
                run.Check("Show Always from the page shows the panel", first.IsVisible);

                run.Check("Look side can be set to Back of wrist on the page",
                    run.SetSetting(lookSideRow, "Back of wrist") && first.LookSideEntry.Value == "back" && first.LookSide == "back",
                    first.LookSideEntry.Value);
                run.SetSetting(lookSideRow, "Any");

                run.Check("Wrist can be changed on the page", run.SetSetting(wristRow, "Right") && first.WristEntry.Value == "right", first.WristEntry.Value);
                run.SetSetting(wristRow, "Left");

                run.Check("Placement can be set to In front on the page",
                    run.SetSetting(placementRow, "In front") && first.PlaceEntry.Value == "front" && first.Place == "front", first.PlaceEntry.Value);
                first.HeightEntry.Value = 0;
                yield return run.WaitGame(0.4f);
                var oneRt = (RectTransform)first.Transform;
                var leftHand = Singleton<Player>.I.LeftInteractionHand.transform.position;
                Vector3 lookOffset = oneRt.position - leftHand;
                float lookVertical = Vector3.Dot(lookOffset, oneRt.up);
                float lookForward = Vector3.Dot(lookOffset, (Singleton<Player>.I.Head.position - leftHand).normalized);
                run.Check("the In front placement centers the card in front of the wrist",
                    Mathf.Abs(lookVertical) < 0.02f && lookForward > 0.04f && lookForward < 0.08f,
                    "vertical " + lookVertical.ToString("0.000") + " m, toward player " + lookForward.ToString("0.000") + " m");
                run.SetSetting(placementRow, "Above wrist");
                first.HeightEntry.Value = 10;
                yield return run.WaitGame(0.35f);

                run.Check("Size can be dragged on the page", run.SetSetting(sizeRow, "150%") && first.SizeEntry.Value == 150, first.SizeEntry.Value.ToString());
                yield return run.WaitGame(0.3f);
                run.Check("the Size slider resizes the card", Mathf.Abs(((RectTransform)first.Transform).localScale.x - 0.0006f) < 0.00002f,
                    ((RectTransform)first.Transform).localScale.x.ToString("0.00000"));
                run.SetSetting(sizeRow, "100%");

                run.Check("Width can be dragged on the page", run.SetSetting(widthRow, "120%") && first.WidthEntry.Value == 120, first.WidthEntry.Value.ToString());
                yield return run.WaitGame(0.3f);
                run.Check("the Width slider resizes the card", Mathf.Abs(first.LayoutWidth - 504f) < 0.5f, first.LayoutWidth + " px");
                run.SetSetting(widthRow, "100%");

                run.Check("Height can be dragged on the page", run.SetSetting(heightRow, "15 cm") && first.HeightEntry.Value == 15, first.HeightEntry.Value.ToString());
                run.SetSetting(heightRow, "10 cm");

                run.Check("Background can be dragged on the page", run.SetSetting(backgroundRow, "40%") && first.BackgroundEntry.Value == 40,
                    first.BackgroundEntry.Value.ToString());
                run.SetSetting(backgroundRow, "80%");

                run.Check("Color can be chosen on the page", run.SetSetting(colorRow, "Purple") && first.ColorEntry.Value == "Purple" && first.Accent == "#c792ea",
                    first.ColorEntry.Value);
                run.SetSetting(colorRow, "Orange");

                run.Check("a line can be switched off on the page", run.PressSetting(lineRow) && !first.CurrentText.Contains("Hello from a line"));
                run.Check("a line can be switched back on", run.PressSetting(lineRow) && first.CurrentText.Contains("Hello from a line"));
            }

            yield return run.OpenSettings(global);
            var masterRow = Row(global, "Wrist panels");
            var worldRow = Row(global, "Overhead labels");
            var previewRow = Row(global, "Preview all panels");
            run.Check("the master page lists both switches, preview button and note",
                run.SettingsRowCount(global) == 4 && masterRow != null && worldRow != null && previewRow != null &&
                Row(global, "Each mod adds its own panel page.") != null,
                run.SettingsRowCount(global) + " rows");
            if (worldRow != null)
            {
                run.Check("the Overhead labels switch shows On", run.SettingShown(worldRow) == "On", run.SettingShown(worldRow));
                run.Check("the Overhead labels switch can be set to Off",
                    run.SetSetting(worldRow, "Off") && !WorldEnabledEntry.Value, WorldEnabledEntry.Value.ToString());
                run.Check("the Overhead labels switch can be set back to On",
                    run.SetSetting(worldRow, "On") && WorldEnabledEntry.Value, WorldEnabledEntry.Value.ToString());
            }
            if (masterRow != null)
            {
                run.Check("the master switch shows On", run.SettingShown(masterRow) == "On", run.SettingShown(masterRow));
                run.Check("the master switch can be set to Off", run.SetSetting(masterRow, "Off") && !EnabledEntry.Value, EnabledEntry.Value.ToString());
                yield return run.WaitGame(0.3f);
                run.Check("the master switch hides every panel", !first.IsVisible && !second.IsVisible && !third.IsVisible);
                run.Check("the master switch can be set back to On", run.SetSetting(masterRow, "On") && EnabledEntry.Value, EnabledEntry.Value.ToString());
                yield return run.WaitGame(0.35f);
                run.Check("the master switch brings the panels back", first.IsVisible && second.IsVisible && third.IsVisible);
            }
            if (previewRow != null)
            {
                first.Show = "look";
                second.Show = "look";
                third.Show = "look";
                first.Preview(0f);
                second.Preview(0f);
                third.Preview(0f);
                yield return run.WaitGame(0.35f);
                run.Check("look panels hide on the desktop before Preview all", !first.IsVisible && !second.IsVisible && !third.IsVisible);
                run.Check("the Preview all button presses", run.PressSetting(previewRow));
                yield return run.WaitGame(0.35f);
                run.Check("Preview all shows every panel", first.IsVisible && second.IsVisible && third.IsVisible);
            }

            first.Show = "off";
            second.Show = "off";
            third.Show = "off";
            first.Preview(0f);
            second.Preview(0f);
            third.Preview(0f);
            yield return run.WaitGame(0.3f);
        }

        static string LineAt(WristPanel panel, int index)
        {
            var lines = panel.CurrentText.Split('\n');
            return index >= 0 && index < lines.Length ? lines[index].Trim() : "";
        }

        IEnumerator Api(SelfTestRun run)
        {
            run.Stage("example plugin through WristMenuApi", 60);
            yield return run.WaitGame(2f);
            WristPanel example = null;
            foreach (var panel in WristMenus.All)
                if (panel.Id == "yourname.wristexample")
                    example = panel;
            run.Check("the example plugin added its panel through WristMenuApi",
                example != null && example.Title == "Example" && example.Order == 10,
                example == null ? "no panel" : example.Title + ", order " + example.Order);
            if (example == null)
                yield break;

            run.Check("the example page has its switch and four lines",
                Row(example.Page, "24-hour clock") != null && Row(example.Page, "Clock") != null &&
                Row(example.Page, "Date") != null && Row(example.Page, "FPS") != null && Row(example.Page, "Rich text") != null);
            example.Show = "always";
            yield return run.WaitGame(0.6f);
            run.Check("the example panel shows and draws with the player's accent color",
                example.IsVisible && example.RenderedBody.Contains("Uses your title color") &&
                example.CurrentText.Contains("<color=" + example.Accent + ">"),
                example.RenderedBody);

            var switchRow = Row(example.Page, "24-hour clock");
            var entry = switchRow == null ? null : switchRow.Entry as ConfigEntry<bool>;
            if (entry != null)
            {
                entry.Value = false;
                yield return run.WaitGame(0.3f);
                string twelveHour = LineAt(example, 1);
                entry.Value = true;
                yield return run.WaitGame(0.3f);
                string twentyFourHour = LineAt(example, 1);
                run.Check("the Toggle read through the API copy changes a line",
                    twelveHour.Length > 0 && twentyFourHour.Length > 0 && twelveHour != twentyFourHour,
                    twelveHour + " vs " + twentyFourHour);
            }
            example.Show = "off";
            example.Preview(0f);

            WorldMenu sosigLabels = null;
            foreach (var menu in WristMenus.WorldMenus)
                if (menu.Id == "yourname.sosiglabels")
                    sosigLabels = menu;
            run.Check("the sosig example added an overhead set through WorldMenuApi",
                sosigLabels != null && sosigLabels.Title == "Sosig Labels" &&
                Row(sosigLabels.Page, "Team") != null && Row(sosigLabels.Page, "Name") != null,
                sosigLabels == null ? "no set" : sosigLabels.Title);
            run.Check("WorldMenuApi set the example's height and distance",
                sosigLabels != null && sosigLabels.Height == 35 && sosigLabels.Distance == 40,
                sosigLabels == null ? "" : sosigLabels.Height + " cm, " + sosigLabels.Distance + " m");
            yield return run.WaitGame(0.3f);
        }
    }
}
