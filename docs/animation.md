# Opacity and translation (1.1.0; repeating playback 1.4.0)

Version 1.1.0 adds visual targets and retained-update animation; 1.0.0 does not
include these APIs. Repeating playback (FW-014) requires 1.4.0 and is not in
the 1.3.0 NuGet package. Core descriptions contain no WPF
types. Publication and acceptance status are recorded in
[the release record](releases/1.1.0.md).

```csharp
private static readonly AnimationSpec feedbackMotion =
    new(TimeSpan.FromMilliseconds(160), AnimationEasing.EaseOut);

public override View Body() => Text("Saved")
    .Opacity(saved.Value ? 1 : 0)
    .Translate(0, saved.Value ? 0 : 6)
    .Animate(AnimationProperties.Opacity | AnimationProperties.Translation,
        feedbackMotion);
```

`saved` is retained application/component state. State stores the destination;
WPF clocks produce intermediate values without state notifications or Body calls.
The property mask is explicit. Easing supports Linear and quadratic EaseOut.
Durations must be non-negative; zero settles immediately. Opacity must be finite
and in [0,1]; X/Y must be finite and may be negative. Modifiers and renderer
validation reject invalid values, including direct record construction.

## Repeating playback (FW-014)

`AnimationSpec` keeps its shipped constructor and gains init playback
properties, so existing calls stay one-shot (`RepeatCount = 1`,
`AutoReverse = false`):

- `RepeatCount`: 1 plays once, higher finite values repeat, and
  `AnimationSpec.RepeatForever` (-1) never completes on its own. Other values
  are invalid. Zero duration still settles immediately.
- `AutoReverse`: each iteration plays to the destination and back to the value
  it started from, lasting twice `Duration`.
- `AnimationSpec.Loop(duration, easing, autoReverse)` and
  `AnimationSpec.Pulse(cycle, easing)` build never-completing specs. A pulse's
  full out-and-back cycle is the given time span; each pass takes half of it.

```csharp
private static readonly AnimationSpec pulse =
    AnimationSpec.Pulse(TimeSpan.FromSeconds(1.7));

// Steady center; halo fades out and back every 1.7 seconds while active.
Overlay(
    Text("").Width(44).Height(44).CornerRadius(22).Background("#2E7D32")
        .Align(ViewAlignment.Center, ViewAlignment.Center)
        .Opacity(active.Value ? .85 : 0)
        .Animate(AnimationProperties.Opacity, active.Value ? pulse : null),
    Text("").Width(18).Height(18).CornerRadius(9).Background("#2E7D32")
        .Align(ViewAlignment.Center, ViewAlignment.Center))
```

Playback semantics keep the destination model:

- A loop alternates between the previous logical destination and the current
  destination. On first mount the previous destination is the motion default
  (opacity 1, translation 0,0). Toggling state to a new destination starts the
  loop between the two destinations; toggling back with a null/one-shot spec
  ends it.
- A looping spec is ambient: it starts when its destination takes effect on a
  loaded view, including a view mounted directly in its active state, and
  resumes after unload/reload or after reduced motion is re-enabled. One-shot
  transitions still never replay in those situations.
- Interruption matches one-shot behavior: a new destination replaces the
  clock; a null spec, zero duration or removing the property from the mask
  settles at the new destination. Changing only duration/easing still does not
  restart an in-flight one-shot, but changing repeat/auto-reverse semantics
  restarts or ends the affected clock so old playback never runs under a new
  specification. Adopting a loop while a one-shot is in flight uses the
  currently displayed value as the alternate endpoint when no earlier loop
  recorded one.
- Finite repeats and auto-reverse complete onto the destination: completion
  removes the clock and the logical destination remains. A finished finite
  loop does not replay on an unchanged refresh.
- Removal detaches and disposes the controller before user cleanup callbacks,
  so no clock, handler or transform animation survives the view (verified by
  `PulseIndicatorExamplePulsesWhileCenterStaysSteadyAndCleansUpOnRemoval`).

## Ownership and behavior

- `View.Motion` is optional immutable metadata. Ordinary views allocate no motion
  record, controller, transform, clock or event subscription. View carries one
  additional reference field; controller storage uses an optional attached value
  on the existing frame, with no additional Node field.
- WPF lazily creates one `NodeAnimation` for a view using motion. It animates the
  existing outer frame. Translation allocates one reusable TranslateTransform
  only when a nonzero translation is requested. Native child transforms remain
  application-owned. The controller may stay allocated until node disposal.
- Mount, restoration and unloaded updates apply targets immediately. There is
  no automatic one-shot entry animation; only an explicitly looping spec
  starts ambient playback once the view loads. Translation changes visual placement in DIPs,
  not measured size, sibling layout or reserved space; ancestors may clip it.
- A retained target change starts from its currently displayed value. An
  unchanged target does not restart, even when the specification is reconstructed
  or duration/easing changes. New timing applies to the next target change.
  Interruption preserves position, not velocity.
- Each property has at most one owned clock. Replacement captures the effective
  value, removes its previous clock, commits the base destination and applies a
  new native clock using SnapshotAndReplace and FillBehavior.Stop. Completion
  removes clocks and handlers; the base destination remains.
- Removing a property from the mask, passing a null specification, or setting
  zero duration cancels affected clocks and settles targets. Setting Motion to
  null restores opacity 1 and translation (0,0).
- Detach cancels clocks before user cleanup callbacks. Unload also settles;
  reload does not replay one-shot transitions, but resumes an ambient loop
  whose destination is still in effect. Keyed reuse follows existing node identity rules, but
  a move that causes native unload settles rather than preserving motion.
- Virtual-row recycling discards native motion. Re-realization uses the latest
  logical target. Navigation and row snapshots never retain clocks/transforms.
- Opacity zero does not hide, disable, remove from automation or change Tab
  eligibility. Applications must manage actual visibility/removal and input
  behavior explicitly. Translation is not a layout transition.

## Reduced motion

```csharp
AnimationSettings.SetIsEnabled(host, false);
```

This WPF attached property inherits to descendants. Disabling it settles active
property animations immediately, without a rebuild. Re-enabling allows future
target changes and does not replay a one-shot transition; an ambient loop
whose destination is still in effect resumes. Windows
`SystemParameters.ClientAreaAnimation` also gates public animation the same
way. Loaded controllers subscribe to its changes while clocks are active — or
while a looping destination is in effect, so re-enabling can resume it — and
unsubscribe otherwise, on unload and on disposal, so the static preference
event never roots an unloaded frame or its host.

Existing navigation entry transitions retain their separate
`NavigationTransition.None` switch and Windows preference check. This slice
does not change navigation timing or add outgoing-screen retention.

## Limits and verification

No width/height animation, layout transitions, exit retention, springs,
sequencing, completion callbacks or arbitrary dependency-property targets are
introduced. Looping is limited to repeat/auto-reverse playback of the same
opacity/translation destinations. HWND-backed native islands retain their existing airspace/composition
limitations; frame opacity/translation is not a promise to animate embedded HWND
pixels. Ordinary WPF child transform ownership is regression-tested.

`AnimationTests` covers sparse defaults, initial/unloaded targets, interruption,
unchanged/timing-only updates, selective cancellation, zero duration, inherited
motion suppression, unload, completion cleanup, rapid retargeting, invalid direct
descriptions, native transforms/input eligibility, collectability with an old
clock retained, row regeneration and public loaded-host removal.
`AnimationLoopTests` covers pulse values across repeated cycles, finite
repeat/auto-reverse completion at the destination, loop retargeting and
specification changes, suppression without unloaded resume, invalid playback
values, and the compiled `PulseIndicatorExample` through a loaded window:
halo values over time, a steady center, suppression/resume, and cleanup on
removal.

Run the ordinary before/after comparison with the same harness and SDK:

```powershell
tools/Test-Performance.ps1 -BaselineRef <pre-animation-commit> -Samples 7 `
    -OutputDirectory artifacts/animation-disabled-path -ReportOnly
tools/Test-AnimationPerformance.ps1 -Samples 7 `
    -OutputDirectory artifacts/animation-retarget
```

The first command retains full-list, virtualized and themed-full-list workloads.
The second alternates fresh enabled/disabled processes after discarded warmups:
32 retained text frames, 240 retargets, 160 ms duration, requested 8 ms interval.
It deliberately invokes the internal controller to isolate native-clock cost
even if Windows motion is disabled, without changing the user's preference.
It is not an end-to-end public-policy benchmark or a pre-feature speedup claim.
Both modes perform identical host refreshes and target updates. Raw update
latencies, UI-thread allocations, Body counts and rendering callback intervals
are preserved. Rendering callbacks from an offscreen HWND do not establish
presented-frame FPS, visual smoothness or physical accessibility acceptance.
No component bodies are used in this isolated workload; the ordinary comparison
retains its existing component-work measurements.

See [November 19 implementation and measurement evidence](animation-performance-2026-11-19.md)
for the retained initial regression, focused optimization and rapid-retargeting costs.
