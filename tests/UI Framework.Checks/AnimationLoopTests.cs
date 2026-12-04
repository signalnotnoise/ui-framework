using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UI_Framework;
using UI_Framework.Wpf;
using static UI_Framework.UI;

namespace UI_Framework.Checks;

[TestClass]
public sealed class AnimationLoopTests
{
    private static readonly AnimationSpec pulse = AnimationSpec.Pulse(TimeSpan.FromSeconds(2), AnimationEasing.Linear);
    private static ViewMotion OpacityTarget(double opacity, AnimationSpec? spec) =>
        new(opacity, 0, 0, AnimationProperties.Opacity, spec);

    private static void Seek(NodeAnimation controller, double seconds) =>
        controller.OpacityClock!.Controller!.SeekAlignedToLastTick(TimeSpan.FromSeconds(seconds), TimeSeekOrigin.BeginTime);

    [TestMethod]
    public void PulseOscillatesBetweenPreviousAndDestinationAcrossCycles() => StaTestRunner.Run(() =>
    {
        var frame = new Border();
        using var controller = new NodeAnimation(frame);
        var off = OpacityTarget(0, null);
        controller.Update(null, off, true);
        Assert.IsFalse(controller.HasClocks);
        var on = OpacityTarget(.8, pulse);
        controller.Update(off, on, true);
        var timeline = (DoubleAnimation)controller.OpacityClock!.Timeline;
        Assert.AreEqual(RepeatBehavior.Forever, timeline.RepeatBehavior);
        Assert.IsTrue(timeline.AutoReverse);
        Assert.AreEqual(0d, timeline.From!.Value);
        Assert.AreEqual(.8, timeline.To!.Value);
        Seek(controller, .5); Assert.AreEqual(.4, frame.Opacity, .01);
        Seek(controller, 1); Assert.AreEqual(.8, frame.Opacity, .01);
        Seek(controller, 1.5); Assert.AreEqual(.4, frame.Opacity, .01);
        Seek(controller, 2); Assert.AreEqual(0d, frame.Opacity, .01);
        Seek(controller, 2.5); Assert.AreEqual(.4, frame.Opacity, .01);
        Assert.IsTrue(controller.HasClocks);
        // An unchanged refresh keeps the same looping clock.
        var clock = controller.OpacityClock;
        controller.Update(on, on, true);
        Assert.AreSame(clock, controller.OpacityClock);
    });

    [TestMethod]
    public void FiniteRepeatAndAutoReverseCompleteAtDestination() => StaTestRunner.Run(() =>
    {
        var frame = new Border();
        using var controller = new NodeAnimation(frame);
        var twice = new AnimationSpec(TimeSpan.FromSeconds(1), AnimationEasing.Linear) { RepeatCount = 2 };
        controller.Update(null, OpacityTarget(0, twice), true);
        Seek(controller, 1.5);
        Assert.AreEqual(.5, frame.Opacity, .01);
        Seek(controller, 2.1);
        AnimationTestPump.Until(() => !controller.HasClocks);
        Assert.AreEqual(0d, frame.Opacity);
        Assert.IsFalse(frame.HasAnimatedProperties);
        // A finished loop does not replay on an unchanged refresh.
        controller.Update(OpacityTarget(0, twice), OpacityTarget(0, twice), true);
        Assert.IsFalse(controller.HasClocks);
        var thereAndBack = new AnimationSpec(TimeSpan.FromSeconds(1), AnimationEasing.Linear) { AutoReverse = true };
        controller.Update(OpacityTarget(0, twice), OpacityTarget(1, thereAndBack), true);
        Seek(controller, 1.5);
        Assert.AreEqual(.5, frame.Opacity, .01);
        Seek(controller, 2.1);
        AnimationTestPump.Until(() => !controller.HasClocks);
        Assert.AreEqual(1d, frame.Opacity);
    });

    [TestMethod]
    public void LoopInterruptionRetargetsEndsOrSettles() => StaTestRunner.Run(() =>
    {
        var frame = new Border();
        using var controller = new NodeAnimation(frame);
        var off = OpacityTarget(0, null);
        var on = OpacityTarget(.8, pulse);
        controller.Update(null, off, true);
        controller.Update(off, on, true);
        Seek(controller, .5);
        // Retargeting a loop moves the alternate endpoint to the previous destination.
        var retargeted = OpacityTarget(.3, pulse);
        controller.Update(on, retargeted, true);
        var timeline = (DoubleAnimation)controller.OpacityClock!.Timeline;
        Assert.AreEqual(.8, timeline.From!.Value);
        Assert.AreEqual(.3, timeline.To!.Value);
        // Switching to a one-shot specification ends the loop from the displayed value.
        Seek(controller, .5);
        var displayed = frame.Opacity;
        var oneShot = new AnimationSpec(TimeSpan.FromSeconds(10), AnimationEasing.Linear);
        controller.Update(retargeted, OpacityTarget(.3, oneShot), true);
        timeline = (DoubleAnimation)controller.OpacityClock!.Timeline;
        Assert.AreNotEqual(RepeatBehavior.Forever, timeline.RepeatBehavior);
        Assert.AreEqual(displayed, timeline.From!.Value, .001);
        // A null specification settles immediately at the new destination.
        controller.Update(OpacityTarget(.3, oneShot), OpacityTarget(.25, null), true);
        Assert.IsFalse(controller.HasClocks);
        Assert.AreEqual(.25, frame.Opacity);
    });

    [TestMethod]
    public void SwitchingInFlightOneShotToPulseLoopsFromDisplayedOpacityAndTranslation() => StaTestRunner.Run(() =>
    {
        var oneShot = new AnimationSpec(TimeSpan.FromSeconds(10), AnimationEasing.Linear);
        var frame = new Border();
        using var controller = new NodeAnimation(frame);
        var start = new ViewMotion(.2, 20, 0, AnimationProperties.Opacity | AnimationProperties.Translation, null);
        controller.Update(null, start, true);
        // Destinations differ from the alternate-endpoint defaults (opacity 1, translation 0),
        // so an uninitialized alternate cannot masquerade as the displayed value.
        var flight = start with { Opacity = .8, X = 8, Animation = oneShot };
        controller.Update(start, flight, true);
        controller.OpacityClock!.Controller!.SeekAlignedToLastTick(TimeSpan.FromSeconds(5), TimeSeekOrigin.BeginTime);
        controller.XClock!.Controller!.SeekAlignedToLastTick(TimeSpan.FromSeconds(5), TimeSeekOrigin.BeginTime);
        Assert.AreEqual(.5, frame.Opacity, .01);
        var displayedX = ((System.Windows.Media.TranslateTransform)frame.RenderTransform).X;
        Assert.AreEqual(14d, displayedX, .01);
        var pulsed = flight with { Animation = pulse };
        controller.Update(flight, pulsed, true);
        Assert.IsTrue(controller.HasClocks);
        var opacityTimeline = (DoubleAnimation)controller.OpacityClock!.Timeline;
        Assert.AreEqual(RepeatBehavior.Forever, opacityTimeline.RepeatBehavior);
        Assert.IsTrue(opacityTimeline.AutoReverse);
        Assert.AreEqual(.5, opacityTimeline.From!.Value, .01);
        Assert.AreEqual(.8, opacityTimeline.To!.Value);
        var xTimeline = (DoubleAnimation)controller.XClock!.Timeline;
        Assert.AreEqual(RepeatBehavior.Forever, xTimeline.RepeatBehavior);
        Assert.AreEqual(displayedX, xTimeline.From!.Value, .01);
        Assert.AreEqual(8d, xTimeline.To!.Value);
        Seek(controller, 0);
        Assert.AreEqual(.5, frame.Opacity, .01);
        Seek(controller, .5);
        Assert.AreEqual(.65, frame.Opacity, .02);
    });

    [TestMethod]
    public void UnloadedLoopHostCollectsWithoutExplicitDisposal() => StaTestRunner.Run(() =>
    {
        var (frame, controller) = CreateUnloadedLoop();
        TestVisualTree.Flush();
        for (var i = 0; i < 3; i++) { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }
        Assert.IsFalse(frame.IsAlive);
        Assert.IsFalse(controller.IsAlive);
    });

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference, WeakReference) CreateUnloadedLoop()
    {
        var active = false;
        var host = new ViewHost(() => Text("loop").Opacity(active ? .8 : 0)
            .Animate(AnimationProperties.Opacity, active ? pulse : null));
        var window = new Window { Content = host, Width = 200, Height = 200, ShowInTaskbar = false };
        window.Show();
        active = true;
        host.Refresh();
        TestVisualTree.Layout(host);
        var frame = (Border)host.Content;
        var controller = NodeAnimation.GetController(frame)!;
        window.Close();
        TestVisualTree.Flush();
        return (new(frame), new(controller));
    }

    [TestMethod]
    public void PolicyOffFirstLoadStillObservesPreferenceUntilUnload() => StaTestRunner.Run(() =>
    {
        var active = false;
        using var host = new ViewHost(() => Text("loop").Opacity(active ? .8 : 0)
            .Animate(AnimationProperties.Opacity, active ? pulse : null));
        AnimationSettings.SetIsEnabled(host, false);
        active = true; host.Refresh();
        var window = new Window { Content = host, Width = 200, Height = 200, ShowInTaskbar = false };
        try
        {
            window.Show(); TestVisualTree.Layout(host);
            var frame = (Border)host.Content;
            var controller = NodeAnimation.GetController(frame)!;
            Assert.IsFalse(controller.HasClocks);
            Assert.IsTrue(controller.IsObservingSystemPreference);
            window.Content = null; TestVisualTree.Flush();
            Assert.IsFalse(controller.IsObservingSystemPreference);
        }
        finally { window.Close(); }
    });

    [TestMethod]
    public void LoopResumesOnReloadUnlessMotionIsSuppressed() => StaTestRunner.Run(() =>
    {
        // Windows motion policy is machine state: assert the exact expected value either way.
        var policy = SystemParameters.ClientAreaAnimation;
        var active = false;
        using var host = new ViewHost(() => Text("loop").Opacity(active ? .8 : 0)
            .Animate(AnimationProperties.Opacity, active ? pulse : null));
        var window = new Window { Content = host, Width = 200, Height = 200, ShowInTaskbar = false };
        try
        {
            window.Show();
            active = true; host.Refresh(); TestVisualTree.Layout(host);
            var frame = (Border)host.Content;
            var controller = NodeAnimation.GetController(frame)!;
            Assert.AreEqual(policy, controller.HasClocks);
            window.Content = null; TestVisualTree.Flush();
            Assert.IsFalse(controller.HasClocks);
            AnimationSettings.SetIsEnabled(host, false);
            window.Content = host; TestVisualTree.Layout(host);
            Assert.IsFalse(controller.HasClocks);
            AnimationSettings.SetIsEnabled(host, true);
            Assert.AreEqual(policy, controller.HasClocks);
            window.Content = null; TestVisualTree.Flush();
            Assert.IsFalse(controller.HasClocks);
            window.Content = host; TestVisualTree.Layout(host);
            Assert.AreEqual(policy, controller.HasClocks);
        }
        finally { window.Close(); }
    });

    [TestMethod]
    public void SuppressionSettlesLoopAndUnloadedFrameDoesNotResumeIt() => StaTestRunner.Run(() =>
    {
        var frame = new Border();
        var parent = new Border { Child = frame };
        using var controller = new NodeAnimation(frame);
        var off = OpacityTarget(0, null);
        controller.Update(null, off, true);
        controller.Update(off, OpacityTarget(.8, pulse), true);
        Assert.IsTrue(controller.HasClocks);
        AnimationSettings.SetIsEnabled(parent, false);
        Assert.IsFalse(controller.HasClocks);
        Assert.AreEqual(.8, frame.Opacity);
        AnimationSettings.SetIsEnabled(parent, true);
        Assert.IsFalse(controller.HasClocks);
    });

    [TestMethod]
    public void InvalidPlaybackValuesAreRejected() => StaTestRunner.Run(() =>
    {
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => AnimationSpec.Pulse(TimeSpan.Zero));
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => AnimationSpec.Loop(TimeSpan.FromTicks(-1)));
        View view = Text("valid");
        using var host = new ViewHost(() => view);
        var content = host.Content;
        foreach (var repeat in new[] { 0, -2 })
        {
            var spec = new AnimationSpec(TimeSpan.FromSeconds(1)) { RepeatCount = repeat };
            // The fluent modifiers reject the same description eagerly.
            Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                Text("invalid").Animate(AnimationProperties.Opacity, spec));
            view = Text("invalid") with { Motion = new(0, 0, 0, AnimationProperties.Opacity, spec) };
            Assert.ThrowsException<ArgumentOutOfRangeException>(host.Refresh);
            Assert.AreSame(content, host.Content);
        }
    });

    [TestMethod]
    public void PulseIndicatorExamplePulsesWhileCenterStaysSteadyAndCleansUpOnRemoval() => StaTestRunner.Run(() =>
    {
        PulseIndicatorExample? example = null;
        using var host = new ViewHost(() => Component<PulseIndicatorExample>(instance => example = instance));
        var window = new Window { Content = host, Width = 200, Height = 200, ShowInTaskbar = false };
        try
        {
            window.Show(); TestVisualTree.Layout(host);
            Assert.IsNotNull(example);
            var halo = TestVisualTree.Find<Border>(host).Single(frame => NodeAnimation.GetController(frame) is not null);
            var controller = NodeAnimation.GetController(halo)!;
            Assert.AreEqual(0d, halo.Opacity);
            Assert.IsFalse(controller.HasClocks);
            example!.SetActive(true); host.Refresh(); TestVisualTree.Layout(host);
            Assert.AreEqual(SystemParameters.ClientAreaAnimation, controller.HasClocks);
            var center = TestVisualTree.Find<Border>(host).Single(frame =>
                frame.Child is TextBlock text && AutomationProperties.GetName(text) == "Active");
            Assert.AreEqual(1d, center.Opacity);
            if (SystemParameters.ClientAreaAnimation)
            {
                Seek(controller, .425);
                Assert.AreEqual(.425, halo.Opacity, .02);
                Assert.AreEqual(1d, center.Opacity);
                Seek(controller, .85);
                Assert.AreEqual(.85, halo.Opacity, .02);
                Seek(controller, 1.275);
                Assert.AreEqual(.425, halo.Opacity, .02);
                AnimationSettings.SetIsEnabled(host, false);
                Assert.IsFalse(controller.HasClocks);
                Assert.AreEqual(.85, halo.Opacity, .001);
                AnimationSettings.SetIsEnabled(host, true);
                Assert.IsTrue(controller.HasClocks);
            }
            example.SetActive(false); host.Refresh();
            Assert.IsFalse(controller.HasClocks);
            Assert.AreEqual(0d, halo.Opacity);
            example.SetActive(true); host.Refresh();
            example.SetPresent(false); host.Refresh(); TestVisualTree.Layout(host);
            Assert.IsFalse(controller.HasClocks);
            Assert.IsNull(NodeAnimation.GetController(halo));
            Assert.IsFalse(halo.HasAnimatedProperties);
        }
        finally { window.Close(); }
    });

    [TestMethod]
    public void PulseIndicatorMountedActiveStartsLoopWhenLoaded() => StaTestRunner.Run(() =>
    {
        PulseIndicatorExample? example = null;
        using var host = new ViewHost(() => Component<PulseIndicatorExample>(instance => example = instance));
        example!.SetActive(true); host.Refresh(); TestVisualTree.Layout(host);
        var halo = TestVisualTree.Find<Border>(host).Single(frame => NodeAnimation.GetController(frame) is not null);
        var controller = NodeAnimation.GetController(halo)!;
        Assert.AreEqual(.85, halo.Opacity);
        Assert.IsFalse(controller.HasClocks);
        var window = new Window { Content = host, Width = 200, Height = 200, ShowInTaskbar = false };
        try
        {
            window.Show(); TestVisualTree.Layout(host);
            Assert.AreEqual(SystemParameters.ClientAreaAnimation, controller.HasClocks);
            if (SystemParameters.ClientAreaAnimation)
                Assert.AreEqual(0d, ((DoubleAnimation)controller.OpacityClock!.Timeline).From!.Value);
        }
        finally { window.Close(); }
    });
}
