# Reusable controls (1.4.0; scoped theme styles in 1.6.0)

Tabs, progress, links, overlay layout and text content alignment require 1.4.0
and are not in the 1.3.0 NuGet package. Scoped `ThemeStyles.Apply` styling for
`Tabs`, `Progress`, and `Link` plus explicit `Link.Foreground(...)` and
`PreserveNative` isolation for `Hyperlink` target `1.6.0` (prepared in source;
not in published `1.5.0`). Core descriptions
contain no WPF types; each control maps to the native WPF control named below,
so templates, keyboard interaction and UI Automation peers come from WPF.

## Tabs

```csharp
private readonly State<int> tab = new(0);

Tabs(
[
    new("Files", FileList()),
    new("History", HistoryList())
], tab)
```

`UI.Tabs` renders a native TabControl. Selection is a two-way positional index
binding with the same read-back reconciliation as Picker: a binding that
normalizes or rejects a native selection wins. Selection changes from nested
controls inside a page (a Picker, or nested Tabs) never invoke the outer Tabs
binding, even though the native routed event bubbles. Out-of-range values display no
page without changing the binding, including through first presentation, where
the native control would otherwise auto-select the first page. Pages stay mounted when not selected, so
component and control state inside a page is retained across tab switches;
the native presenter only loads the selected page's visuals. Page identity follows the content view's key, or position when unkeyed. At least one page
with a non-null title is required.

With `ThemeStyles.Apply` (`1.6.0`, not in published `1.5.0`), `TabControl` and `TabItem` receive
scoped templates (`TabStyles`) styled from `ThemeTokens` (`Surface`, `Ink`, `Muted`,
`Border`, `Hover`, `Accent`, `Focus`) while retaining native keyboard navigation,
selection state, and disabled foregrounds; `WpfUI.Native(..., NativeStyleScope.PreserveNative)`
isolates both `TabControl` and `TabItem`. See `ReusableControlThemeTests`.

## Progress

```csharp
Progress(done.Value, total)        // determinate, native ProgressBar
ProgressIndeterminate()            // activity display without a value
```

The value is read when the body builds, like other displayed state. Maximum
must be finite and positive and the value must be within [0, maximum]; invalid
descriptions are rejected before the retained tree changes. The native
automation peer exposes the RangeValue pattern. Give the view an
AccessibilityLabel when the surrounding text does not name what is progressing.

With `ThemeStyles.Apply` (`1.6.0`, not in published `1.5.0`), `ProgressBar` receives a scoped
template (`ProgressBarStyles`) preserving `PART_Track`, `PART_Indicator`, and
`PART_GlowRect` while driving track, border, fill, indeterminate glow, and disabled
states from `ThemeTokens`; `PreserveNative` isolates `ProgressBar`.

## Link

```csharp
Link("Open the full report", OpenReport)
```

A Link is a native WPF Hyperlink inside its text element: hyperlink
presentation, keyboard focus/activation and the automation Invoke pattern are
native. Use a Button for a primary command and a Link for navigation-style
actions. `IsEnabled(false)` disables it through the frame like other views.

With `ThemeStyles.Apply` (`1.6.0`, not in published `1.5.0`), `Hyperlink` receives a scoped
style (`LinkStyles`) using `Accent`, `AccentHover`, `Muted` when disabled, and
underline decoration. Explicit `.Foreground(color)` overrides the scoped link brush
and clearing it restores theme precedence. `Link` also honors `.SingleLine()` and
font modifiers (`FontWeight`, `FontFamily`, `Monospace`), and `PreserveNative`
isolates `Hyperlink`.

## Overlay

```csharp
Overlay(halo, centerDot)   // declaration order is z-order
```

Overlay places every child in one shared cell. Children keep their own
Width/Height and Align placement inside the cell; later children draw above
earlier ones. This is the composition used by the pulsing status indicator in
[animation](animation.md#repeating-playback-fw-014): a steady centered dot above
a centered halo whose opacity pulses.

## Text content alignment

`Align` positions a view's frame; `TextAlign` aligns the text inside a Text or
Link view (`ContentAlignment` Start/Center/End). The two are independent: a
stretched Text frame can center its glyphs without shrinking the frame.

## Trees and menus stay native

FW-013 evaluated trees and menus and found no reusable retained contract that
beats the platform controls yet: keyed node identity, expansion/focus
restoration, popup ownership and native keyboard handling are already specified
by WPF TreeView/Menu/ContextMenu. Use [native interop](native-interop.md)
(`WpfUI.Native<TreeView>(...)` and friends) so those behaviors stay native.
Promote one only when a consumer need demonstrates a gap the native island
cannot meet.
