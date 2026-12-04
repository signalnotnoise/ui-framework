namespace UI_Framework;

/// <summary>Immutable timing and playback policy. Zero duration settles immediately.
/// The default playback is a single one-shot transition to the destination.</summary>
public sealed record AnimationSpec(TimeSpan Duration, AnimationEasing Easing = AnimationEasing.EaseOut)
{
    /// <summary>RepeatCount value that plays without completing until retargeted, suppressed or removed.</summary>
    public const int RepeatForever = -1;

    /// <summary>Playback iterations: 1 (default) plays once, higher finite values repeat, and
    /// <see cref="RepeatForever"/> never completes on its own. Any other value is invalid.</summary>
    public int RepeatCount { get; init; } = 1;

    /// <summary>Each iteration plays forward to the destination and then back to the value it
    /// started from, so one iteration lasts twice <see cref="Duration"/>.</summary>
    public bool AutoReverse { get; init; }

    internal bool IsLooping => AutoReverse || RepeatCount != 1;

    internal bool IsValid => Duration >= TimeSpan.Zero && (RepeatCount == RepeatForever || RepeatCount >= 1);

    /// <summary>A never-completing loop. Each pass through the destination takes
    /// <paramref name="duration"/>; auto-reverse doubles each iteration as described on
    /// <see cref="AutoReverse"/>.</summary>
    public static AnimationSpec Loop(TimeSpan duration, AnimationEasing easing = AnimationEasing.EaseOut, bool autoReverse = true)
    {
        if (duration < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(duration));
        return new(duration, easing) { RepeatCount = RepeatForever, AutoReverse = autoReverse };
    }

    /// <summary>A never-completing oscillation whose full out-and-back cycle takes
    /// <paramref name="cycle"/>. It starts from the value displayed before the current
    /// destination and alternates between that value and the destination.</summary>
    public static AnimationSpec Pulse(TimeSpan cycle, AnimationEasing easing = AnimationEasing.EaseOut)
    {
        if (cycle <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(cycle));
        return new(cycle / 2, easing) { RepeatCount = RepeatForever, AutoReverse = true };
    }
}
