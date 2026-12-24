using System;
using System.Collections;
using TubeKit;

namespace Gratta.WristMenus
{
    public partial class WristMenusPlugin
    {
        void AddSelfTests()
        {
            Mod.SelfTest.Suite("main", Main, new SelfTestOptions { TimeLimitSeconds = 300 });
        }

        IEnumerator Main(SelfTestRun run)
        {
            run.Stage("two panels on one wrist", 120);
            yield return run.WaitGame(2f);
            var first = WristMenus.Add("test_one", "First Panel");
            first.Line("a", "A line", () => "Hello from a line", true);
            var second = WristMenus.Add("test_two", "Second Panel");
            second.Line("b", "B line", () => "Another panel", true);
            first.Show = second.Show = "always";
            yield return run.WaitGame(7f);
            run.Check("both show", first.IsVisible && second.IsVisible);
            run.Check("a line is on its panel", first.CurrentText.Contains("Hello from a line"), first.CurrentText);
            var one = (UnityEngine.RectTransform)first.Transform;
            var two = (UnityEngine.RectTransform)second.Transform;
            float apart = UnityEngine.Vector3.Dot(two.position - one.position, one.up);
            float needed = (one.rect.height * one.localScale.y + two.rect.height * two.localScale.y) / 2f;
            run.Check("they are stacked without overlapping", apart >= needed, apart + " m apart, " + needed + " m needed");
            run.Check("the same ID gives the same panel", WristMenus.Add("test_one", "x") == first);
            var at = first.Transform;
            yield return run.Picture("panels", at.position - at.forward * 0.5f, at.position, 45f);
            first.ShowWhen(() => false);
            yield return run.WaitGame(0.5f);
            run.Check("ShowWhen hides a panel", !first.IsVisible);
            first.Show = second.Show = "off";
        }
    }
}
