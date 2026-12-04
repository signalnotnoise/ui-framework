using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using UI_Framework;

namespace UI_Framework.Wpf;

/// <summary>One mounted frame's native clocks. Never captured in logical snapshots.</summary>
internal sealed class NodeAnimation : IDisposable
{
    private static readonly DependencyProperty ControllerProperty = DependencyProperty.RegisterAttached(
        "Controller", typeof(NodeAnimation), typeof(NodeAnimation));
    private static readonly QuadraticEase easeOut = CreateEase();
    private readonly Border frame;
    private readonly EventHandler completed;
    private TranslateTransform? translation;
    private AnimationClock? opacityClock, xClock, yClock;
    private ViewMotion? current;
    private double opacityAlternate = 1, xAlternate, yAlternate;
    private bool opacityAlternateRecorded, xAlternateRecorded, yAlternateRecorded;
    private bool subscribed, disposed;

    internal NodeAnimation(Border frame)
    {
        this.frame = frame;
        completed = Completed;
        frame.SetValue(ControllerProperty, this);
        frame.Loaded += Loaded;
        frame.Unloaded += Unloaded;
    }

    internal static NodeAnimation? GetController(DependencyObject element) => (NodeAnimation?)element.GetValue(ControllerProperty);
    // Keep clock/policy setup out of the ordinary reconciliation method's JIT path.
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static void Patch(Border frame, ViewMotion? previous, ViewMotion? next, bool created)
    {
        var controller = GetController(frame) ?? new NodeAnimation(frame);
        controller.Update(previous, next, !created && frame.IsLoaded
            && AnimationSettings.GetIsEnabled(frame) && SystemParameters.ClientAreaAnimation);
    }
    internal bool HasClocks => opacityClock is not null || xClock is not null || yClock is not null;
    internal bool IsObservingSystemPreference => subscribed;
    internal AnimationClock? OpacityClock => opacityClock;
    internal AnimationClock? XClock => xClock;
    internal AnimationClock? YClock => yClock;

    private static QuadraticEase CreateEase()
    {
        var ease = new QuadraticEase { EasingMode = EasingMode.EaseOut };
        ease.Freeze();
        return ease;
    }

    internal void Update(ViewMotion? previous, ViewMotion? next, bool animate)
    {
        var old = previous ?? ViewMotion.Default;
        var target = next ?? ViewMotion.Default;
        current = next;
        var spec = target.Animation;
        var properties = animate && spec is { Duration.Ticks: > 0 } ? target.Properties : AnimationProperties.None;
        Change(frame, UIElement.OpacityProperty, old.Opacity, target.Opacity,
            (properties & AnimationProperties.Opacity) != 0, spec, old.Animation, ref opacityClock, ref opacityAlternate, ref opacityAlternateRecorded);
        if (translation is null && (target.X != 0 || target.Y != 0))
            frame.RenderTransform = translation = new TranslateTransform();
        if (translation is not null)
        {
            var move = (properties & AnimationProperties.Translation) != 0;
            Change(translation, TranslateTransform.XProperty, old.X, target.X, move, spec, old.Animation, ref xClock, ref xAlternate, ref xAlternateRecorded);
            Change(translation, TranslateTransform.YProperty, old.Y, target.Y, move, spec, old.Animation, ref yClock, ref yAlternate, ref yAlternateRecorded);
        }
        else if (spec is { IsLooping: true })
        {
            // A translation loop toward (0,0) still needs its alternate endpoint for load/resume.
            if (old.X != target.X) { xAlternate = old.X; xAlternateRecorded = true; }
            if (old.Y != target.Y) { yAlternate = old.Y; yAlternateRecorded = true; }
        }
        ObserveSystemPreference();
    }

    private void Change(DependencyObject owner, DependencyProperty property, double previous, double target,
        bool animate, AnimationSpec? spec, AnimationSpec? previousSpec, ref AnimationClock? clock, ref double alternate, ref bool alternateRecorded)
    {
        var looping = spec is { IsLooping: true };
        if (looping && previous != target) { alternate = previous; alternateRecorded = true; }
        if (!animate)
        {
            Stop(owner, property, ref clock);
            if ((double)owner.GetValue(property) != target) owner.SetValue(property, target);
            return;
        }
        if (previous == target)
        {
            // Refreshes and timing-only edits do not restart a one-shot clock. A change in
            // playback semantics (repeat/auto-reverse) restarts or ends a loop instead of
            // letting the old playback run under the new specification.
            if (clock is null || spec == previousSpec) return;
            if (!looping && previousSpec is not { IsLooping: true }) return;
            var displayed = (double)owner.GetValue(property);
            // A loop adopted mid-flight may have no recorded alternate endpoint yet
            // (the in-flight clock was one-shot); fall back to the displayed value
            // instead of degenerating to the destination and never starting. Field
            // defaults are not endpoints: only a recorded alternate counts.
            var restartFrom = looping && alternateRecorded && alternate != target ? alternate : displayed;
            if (looping) { alternate = restartFrom; alternateRecorded = true; }
            Stop(owner, property, ref clock);
            if ((double)owner.GetValue(property) != target) owner.SetValue(property, target);
            if (restartFrom != target) Start(owner, property, restartFrom, target, spec!, ref clock);
            return;
        }
        var from = looping ? previous : (double)owner.GetValue(property);
        Stop(owner, property, ref clock);
        owner.SetValue(property, target); // The destination survives clock removal and FillBehavior.Stop.
        if (from == target) return;
        Start(owner, property, from, target, spec!, ref clock);
    }

    private void Start(DependencyObject owner, DependencyProperty property, double from, double target,
        AnimationSpec spec, ref AnimationClock? clock)
    {
        var timeline = new DoubleAnimation(from, target, new Duration(spec.Duration))
        {
            FillBehavior = FillBehavior.Stop,
            EasingFunction = spec.Easing == AnimationEasing.EaseOut ? easeOut : null
        };
        if (spec.AutoReverse) timeline.AutoReverse = true;
        if (spec.RepeatCount == AnimationSpec.RepeatForever) timeline.RepeatBehavior = RepeatBehavior.Forever;
        else if (spec.RepeatCount != 1) timeline.RepeatBehavior = new RepeatBehavior(spec.RepeatCount);
        timeline.Freeze();
        clock = (AnimationClock)timeline.CreateClock(true);
        clock.Completed += completed;
        Apply(owner, property, clock);
    }

    /// <summary>Starts ambient loops that could not run at mount, after unload, or while motion
    /// was suppressed. One-shot transitions never replay here.</summary>
    internal void ResumeLoops()
    {
        if (disposed || !frame.IsLoaded) return;
        if (current is not { } target || target.Animation is not { IsLooping: true } spec || spec.Duration.Ticks <= 0) return;
        // Observe before the policy gate: a first load under reduced motion must
        // still hear the preference being re-enabled.
        ObserveSystemPreference();
        if (!AnimationSettings.GetIsEnabled(frame) || !SystemParameters.ClientAreaAnimation) return;
        if ((target.Properties & AnimationProperties.Opacity) != 0)
            StartLoop(frame, UIElement.OpacityProperty, opacityAlternate, target.Opacity, spec, ref opacityClock);
        if ((target.Properties & AnimationProperties.Translation) != 0)
        {
            if (translation is null && (xAlternate != 0 || target.X != 0 || yAlternate != 0 || target.Y != 0))
                frame.RenderTransform = translation = new TranslateTransform();
            if (translation is not null)
            {
                StartLoop(translation, TranslateTransform.XProperty, xAlternate, target.X, spec, ref xClock);
                StartLoop(translation, TranslateTransform.YProperty, yAlternate, target.Y, spec, ref yClock);
            }
        }
        ObserveSystemPreference();
    }

    private void StartLoop(DependencyObject owner, DependencyProperty property, double from, double target,
        AnimationSpec spec, ref AnimationClock? clock)
    {
        if (clock is not null || from == target) return;
        if ((double)((IAnimatable)owner).GetAnimationBaseValue(property) != target) owner.SetValue(property, target);
        Start(owner, property, from, target, spec, ref clock);
    }

    private static void Apply(DependencyObject owner, DependencyProperty property, AnimationClock? clock)
    {
        if (owner is UIElement element) element.ApplyAnimationClock(property, clock, HandoffBehavior.SnapshotAndReplace);
        else ((Animatable)owner).ApplyAnimationClock(property, clock, HandoffBehavior.SnapshotAndReplace);
    }

    private void Stop(DependencyObject owner, DependencyProperty property, ref AnimationClock? clock)
    {
        if (clock is null) return;
        var old = clock;
        clock = null;
        old.Completed -= completed;
        Apply(owner, property, null);
        old.Controller?.Remove();
    }

    private void Completed(object? sender, EventArgs args)
    {
        if (ReferenceEquals(sender, opacityClock)) Stop(frame, UIElement.OpacityProperty, ref opacityClock);
        if (ReferenceEquals(sender, xClock)) Stop(translation!, TranslateTransform.XProperty, ref xClock);
        if (ReferenceEquals(sender, yClock)) Stop(translation!, TranslateTransform.YProperty, ref yClock);
        ObserveSystemPreference();
    }

    internal void Settle()
    {
        Stop(frame, UIElement.OpacityProperty, ref opacityClock);
        if (translation is not null)
        {
            Stop(translation, TranslateTransform.XProperty, ref xClock);
            Stop(translation, TranslateTransform.YProperty, ref yClock);
        }
        ObserveSystemPreference();
    }

    private void ObserveSystemPreference()
    {
        // A loaded controller with a looping destination stays subscribed after its
        // clocks settle under reduced motion so re-enabling the preference can resume
        // the loop. An unloaded controller never stays subscribed: the static event
        // would root the frame and its host after the visual tree lets go of them.
        var want = !disposed && frame.IsLoaded && (HasClocks || current?.Animation is { IsLooping: true });
        if (subscribed == want) return;
        subscribed = want;
        if (subscribed) SystemParameters.StaticPropertyChanged += SystemPreferenceChanged;
        else SystemParameters.StaticPropertyChanged -= SystemPreferenceChanged;
    }

    private void UnsubscribeSystemPreference()
    {
        if (!subscribed) return;
        subscribed = false;
        SystemParameters.StaticPropertyChanged -= SystemPreferenceChanged;
    }

    private void SystemPreferenceChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName != nameof(SystemParameters.ClientAreaAnimation)) return;
        if (!frame.Dispatcher.CheckAccess())
        {
            frame.Dispatcher.BeginInvoke(new Action(() => SystemPreferenceChanged(sender, args)));
            return;
        }
        if (disposed) return;
        if (!SystemParameters.ClientAreaAnimation) Settle();
        else ResumeLoops();
    }

    private void Loaded(object sender, RoutedEventArgs args) => ResumeLoops();
    private void Unloaded(object sender, RoutedEventArgs args)
    {
        Settle();
        UnsubscribeSystemPreference();
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        current = null;
        Settle();
        frame.Loaded -= Loaded;
        frame.Unloaded -= Unloaded;
        frame.ClearValue(ControllerProperty);
    }
}
