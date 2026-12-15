# SignalNotNoise.UI

Declarative C# components, reactive state and native WPF rendering. Requires .NET 10; v1 acceptance covers Windows 11 x64. Supported source, binary and documented behavioral contracts are preserved within major version 1. See the repository API contract for ownership, threading and virtualization rules.

- `SignalNotNoise.UI`: platform-independent view descriptions, components, state, and bindings.
- `SignalNotNoise.UI.Wpf`: WPF renderer and `ViewHost`; automatically references the core package.

## Get started

In a .NET 10 WPF application, install the package:

```powershell
dotnet add package SignalNotNoise.UI.Wpf --version 1.6.0
```

In your WPF window constructor, after `InitializeComponent()`:

```csharp
var count = new UI_Framework.State<int>(0);
var host = new UI_Framework.Wpf.ViewHost(() => UI_Framework.UI.VStack(
    UI_Framework.UI.Text($"Count: {count.Value}").FontSize(24),
    UI_Framework.UI.Button("Increment", () => count.Value++)
).Spacing(12).Padding(20));
Content = host;
Closed += (_, _) => host.Dispose();
```

Create and access state on the UI thread. State reads during view builds become subscriptions; updates are batched. Dispose the host when its window closes. Use stable `.Id(...)` keys for dynamic sibling components.

For applications with substantial WPF text editing, install one cleanup owner
before constructing controls and close it after disposing windows and native
hosts:

```csharp
var app = new Application();
using var cleanup = new UI_Framework.Wpf.WpfComCleanupPolicy(
    app.Dispatcher, error => Trace.WriteLine(error));
app.Run(window);
```

The policy changes CLR COM-wrapper cleanup for the lifetime of that STA and
cannot restore eager cleanup. The application owns failure reporting and shutdown
ordering.

## Supported scope and limits

V1 acceptance covers Windows 11 x64 / .NET 10 and the documented source, binary
and behavioral contracts. Historical physical focus/IME and contrast acceptance
has recorded environment limits; renewed physical Narrator verification after
peer-cache cleanup remains a post-v1 follow-up. Rendering does not roll back
arbitrary native mutations. Virtualization bounds native realization, not all
description processing or visited-row logical state. Native provider recovery
and application shutdown remain application-owned. Non-Windows renderers are
not included. See the repository API contract and release evidence for scope.

See the [source and examples](https://github.com/signalnotnoise/ui-framework), [documentation](https://github.com/signalnotnoise/ui-framework/tree/main/docs), and [issue tracker](https://github.com/signalnotnoise/ui-framework/issues). Licensed under MIT.

## Text submission, themed controls, fill-height virtualization, placeholders and typography (1.6.0)

`TextField.OnSubmit(Action?)` handles unmodified Enter submission with IME
composition awareness. `ThemeStyles.Apply` now styles `UI.Tabs`, `UI.Progress`/
`UI.ProgressIndeterminate`, and `UI.Link` (`Hyperlink` also honors explicit
`.Foreground(...)` overrides and `PreserveNative` isolation). `UI.VirtualList(rows)`
adds a parent-filled overload for `Dock`/`FlexColumn`/`SplitPane` viewports.
Inputs add `.Placeholder(string?)`, text and links add `.SingleLine(bool)`, and
views gain `FontWeightKind`/`.FontWeight(FontWeightKind?)`, `.FontFamily(string?)`,
and `.Monospace(bool)`. See the repository editor, control, virtualization, and
layout/styling guides for full contracts.

## Theme propagation, borders, compact/tab buttons, split panes, native chrome and focus (1.5.0)

`ThemeTokens.Status` adds semantic `StatusTokens`, `ThemeStyles.WithSystemHighContrast`
maps colors to OS `SystemColors`, and `ThemeScope` propagates reactive and
High Contrast theme updates over weak element references. Views gain
`.Border(color, thickness = 1)` and `UI.Box()`; buttons gain `.Compact()`,
`ButtonStyleKind.Tab`, and `.IsSelected()`; `UI.SplitPane` adds
`.CollapseSecond()` and `.SplitSizedPane(SplitPaneTarget.Second)`; opt-in
`ThemeStyles.ApplyNativeChrome(root, theme)` styles WPF `ScrollBar`, `Menu`,
`ContextMenu`, `MenuItem`, and `ListBoxItem`; and `FocusHandle` / `.Focus(...)`
delivers declarative keyboard focus and optional text selection. See the
repository design-token, layout-styling, icon, workspace-layout, and editor
guides for contracts and limits.

## Reusable controls and repeating playback (1.4.0)

`UI.Tabs`, `UI.Progress`/`UI.ProgressIndeterminate`, `UI.Link` and `UI.Overlay`
compose over native WPF TabControl, ProgressBar, Hyperlink and single-cell
layout; `TextAlign` aligns Text/Link content while `Align` places the frame.
Trees and menus remain native interop. Animation specs gain `RepeatCount`
(including `AnimationSpec.RepeatForever`) and `AutoReverse` with
`AnimationSpec.Loop`/`Pulse` factories, so a status halo can pulse declaratively:
`.Opacity(active ? .85 : 0).Animate(AnimationProperties.Opacity, active ? AnimationSpec.Pulse(TimeSpan.FromSeconds(1.7)) : null)`.
Existing one-shot specs are unchanged. See the repository control and animation
guides for lifecycle, interruption and reduced-motion rules.

## Button hints (1.3.0)

Use `Button("Save", Save).Tooltip("Save document (Ctrl+S)")` for an independent hint.
Null restores automatic hints; empty text suppresses them. Accessible names stay
separate. WPF owns presentation and timing; the hint does not bind a shortcut.
Frame Width differs from native icon-button sizing and padding; see the repository
icon guide and compiled compact toolbar recipe.
