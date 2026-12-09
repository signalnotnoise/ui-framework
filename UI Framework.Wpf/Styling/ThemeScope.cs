using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using UI_Framework;

namespace UI_Framework.Wpf;

/// <summary>Dispatcher-bound theme coordinator that maps High Contrast and propagates updates to attached hosts.</summary>
public sealed class ThemeScope : IDisposable
{
    private static readonly object Gate = new();
    private static readonly List<WeakReference<ThemeScope>> Scopes = [];

    private readonly Dispatcher dispatcher = Dispatcher.CurrentDispatcher;
    private readonly State<ThemeTokens> effective;
    private readonly List<(WeakReference<FrameworkElement> Target, bool IncludeNativeChrome)> targets = [];
    private ThemeTokens baseTheme;
    private ThemeTokens currentEffective;
    private bool isHighContrast;
    private bool disposed;

    static ThemeScope()
    {
        SystemParameters.StaticPropertyChanged += (_, args) =>
        {
            if (args.PropertyName is null or nameof(SystemParameters.HighContrast)) RefreshAll();
        };
        SystemEvents.UserPreferenceChanged += (_, _) => RefreshAll();
    }

    public ThemeScope(ThemeTokens initialTheme)
    {
        ArgumentNullException.ThrowIfNull(initialTheme);
        isHighContrast = SystemParameters.HighContrast;
        currentEffective = ThemeStyles.WithSystemHighContrast(initialTheme, isHighContrast);
        baseTheme = initialTheme;
        effective = new(currentEffective);
        lock (Gate)
        {
            Scopes.RemoveAll(reference => !reference.TryGetTarget(out _));
            Scopes.Add(new(this));
        }
    }

    public ThemeTokens Theme
    {
        get
        {
            dispatcher.VerifyAccess();
            return baseTheme;
        }
        set
        {
            dispatcher.VerifyAccess();
            ObjectDisposedException.ThrowIf(disposed, this);
            var nextEffective = ThemeStyles.WithSystemHighContrast(value, isHighContrast);
            if (Equals(baseTheme, value)) return;
            baseTheme = value;
            ApplyUpdate(nextEffective);
        }
    }

    /// <summary>Tracks a reactive dependency when read inside a ViewHost or Component body.</summary>
    public ThemeTokens Effective => effective.Value;

    public bool IsHighContrast
    {
        get
        {
            dispatcher.VerifyAccess();
            return isHighContrast;
        }
    }

    public void Attach(FrameworkElement target, bool includeNativeChrome = false)
    {
        dispatcher.VerifyAccess();
        ObjectDisposedException.ThrowIf(disposed, this);
        ArgumentNullException.ThrowIfNull(target);
        targets.RemoveAll(entry => !entry.Target.TryGetTarget(out _));
        var updated = false;
        for (var i = 0; i < targets.Count; i++)
        {
            if (targets[i].Target.TryGetTarget(out var existing) && ReferenceEquals(existing, target))
            {
                targets[i] = (targets[i].Target, includeNativeChrome);
                updated = true;
                break;
            }
        }
        if (!updated) targets.Add((new(target), includeNativeChrome));
        ThemeStyles.Apply(target, currentEffective);
        if (includeNativeChrome) ThemeStyles.ApplyNativeChrome(target, currentEffective);
    }

    public void Detach(FrameworkElement target)
    {
        dispatcher.VerifyAccess();
        ArgumentNullException.ThrowIfNull(target);
        targets.RemoveAll(entry => !entry.Target.TryGetTarget(out var existing) || ReferenceEquals(existing, target));
    }

    public void Dispose()
    {
        dispatcher.VerifyAccess();
        if (disposed) return;
        disposed = true;
        targets.Clear();
    }

    internal void RefreshContrast(bool highContrast)
    {
        dispatcher.VerifyAccess();
        if (disposed || isHighContrast == highContrast) return;
        isHighContrast = highContrast;
        ApplyUpdate(ThemeStyles.WithSystemHighContrast(baseTheme, highContrast));
    }

    private void ApplyUpdate(ThemeTokens nextEffective)
    {
        currentEffective = nextEffective;
        targets.RemoveAll(entry => !entry.Target.TryGetTarget(out _));
        foreach (var (reference, includeNativeChrome) in targets)
        {
            if (!reference.TryGetTarget(out var target)) continue;
            ThemeStyles.Apply(target, nextEffective);
            if (includeNativeChrome) ThemeStyles.ApplyNativeChrome(target, nextEffective);
        }
        effective.Value = nextEffective;
        foreach (var (reference, _) in targets)
            if (reference.TryGetTarget(out var target) && target is ViewHost host)
                host.ScheduleRefresh();
    }

    private static void RefreshAll()
    {
        lock (Gate)
        {
            Scopes.RemoveAll(reference => !reference.TryGetTarget(out _));
            foreach (var reference in Scopes)
                if (reference.TryGetTarget(out var scope) && !scope.dispatcher.HasShutdownStarted)
                    scope.dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(() =>
                    {
                        if (reference.TryGetTarget(out var current)) current.RefreshContrast(SystemParameters.HighContrast);
                    }));
        }
    }
}
