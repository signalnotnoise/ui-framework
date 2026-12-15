---
name: ui-framework
description: Build and refine clean native C# interfaces with SignalNotNoise.UI and its WPF renderer. Use for UI Framework views, components, bindings, themes, and workspace layouts; not unrelated .NET UI stacks or web interfaces.
---

# UI Framework

Build a deliberate native interface using the kit's declarative C# views. Preserve the user's workflow and data while improving hierarchy, spacing, interaction and code ownership. This kit currently targets Windows/WPF on .NET 10; the core has no WPF dependency. Do not promise cross-platform rendering.

## Establish the contract

Use the version-labelled [generated shipped API reference](references/api-surface.md)
to check declared methods and overloads. Do not invent a declared API absent from
that baseline for the matching package version; inherited and compiler-generated
members require assembly inspection. For another version, its installed metadata
takes precedence. Unshipped repository additions are not released APIs.

Read the [compiled behavioral examples](references/behavior-examples.md) for
finite layout, field-owned state and keyed rows. Their complete source types are
compiled and exercised by `SkillContractTests`; signatures alone do not prove behavior.

Inspect the application's project references and resolved package version before writing code. Package IDs are `SignalNotNoise.UI` and `SignalNotNoise.UI.Wpf`; namespaces are `UI_Framework` and `UI_Framework.Wpf`. Do not replace the user's UI stack or upgrade packages merely to use an example.

In a framework checkout, consult `docs/knowledge-graph.json`, bounded graph neighborhoods, and the relevant guide before changing a subsystem. Verify signatures against `UI Framework/UI.cs`, `View.cs`, and the consumer's actual assembly version; source docs can describe APIs newer than its package. The source repository is https://github.com/signalnotnoise/ui-framework. For a consumer without the checkout, inspect its installed package/API metadata and fetch only needed upstream guides if access is available. Report unavailable evidence rather than inventing APIs.

Read [the composition recipe](references/composition.md) for a concrete component and host pattern. In the source tree, route by task:

- State, identity, props: `docs/components.md`, `docs/bindings.md`.
- Proportional layout, themes: `docs/layout-styling.md`, `docs/workspace-layout.md`.
- Large editable lists: `docs/virtualization.md`, `docs/performance.md`.
- Native controls and shutdown: `docs/native-interop.md`, `docs/application-cleanup-policy-2026-09-25.md`.
- Navigation: `docs/navigation.md`. Accessibility: `docs/accessibility.md`.
- Vector icons: in a source checkout read `docs/icons.md`. `VectorIcon`, `UI.Icon`,
  `UI.Button(icon, text, click)` and `UI.IconButton` require 1.2.0 or later and are absent
  from 1.1.0. Verify consumer metadata before using them; otherwise use the existing
  WPF native boundary for vector drawing. Reuse application-owned icon definitions.
- Independent button hints: read `docs/tooltips.md` in the source checkout.
  FW-040's `.Tooltip(string?)` requires 1.3.0 and is absent from 1.2.0;
  verify the installed API before using it. Nonempty text overrides the hint,
  null restores automatic behavior and empty text suppresses it. Accessible
  names remain separate; WPF owns tooltip presentation and timing.
- Reusable controls: in a source checkout read `docs/controls.md`. `UI.Tabs`,
  `UI.Progress`/`ProgressIndeterminate`, `UI.Link`, `UI.Overlay` and `.TextAlign`
  require 1.4.0 or later and are absent from 1.3.0; trees and menus stay on the
  WPF native boundary.
- Opacity/translation: read [animation guidance](references/animation.md) and,
  in the source checkout, `docs/animation.md`. These APIs require version 1.1.0 or later;
  repeating playback (`RepeatCount`, `AutoReverse`, `Loop`/`Pulse`) requires 1.4.0.
  Verify the consumer has them before using the example.
- Semantic status colors, High Contrast mapping, reactive theme scope, borders/Box,
  compact/tab buttons, second-pane SplitPane collapse/sizing, opt-in WPF interop
  chrome, and focus handles: `StatusTokens`, `ThemeStyles.WithSystemHighContrast`,
  `ThemeScope`, `ThemeStyles.ApplyNativeChrome`, `.Border(...)`, `UI.Box()`,
  `.Compact()`, `ButtonStyleKind.Tab`/`.IsSelected()`,
  `SplitPaneTarget`/`.CollapseSecond()`/`.SplitSizedPane()`, and
  `FocusHandle`/`.Focus()` require 1.5.0 or later and are absent from 1.4.0 and
  earlier. Check consumer package version before using them.
- Text submission, themed 1.4.0 controls, fill-height virtualization, input
  placeholders, and typography modifiers: `TextField.OnSubmit(Action?)`, scoped
  `ThemeStyles.Apply` styling for `TabControl`/`TabItem`, `ProgressBar`, and
  `Hyperlink` (with explicit `Link.Foreground(...)` and `PreserveNative`
  `Hyperlink` isolation), parent-filled `UI.VirtualList(rows)`,
  `.Placeholder(string?)`, `FontWeightKind`/`.FontWeight(FontWeightKind?)`,
  `.FontFamily(string?)`/`.Monospace()` (`TypographyTokens.MonospaceFontFamily`),
  and `.SingleLine()` require 1.6.0 or later and are absent from 1.5.0 and
  earlier. Check consumer metadata before using them.

## Design the screen

Start from its primary task, main action and reading order. Reuse the application's visual language. For a new surface, choose a small type scale (for example 12/16/24/32 DIP), a spacing rhythm (4/8/12/16/24/32), restrained corner radii, neutral surfaces and one accent. These are starting values, not framework requirements.

Use a clear title, short supporting copy and a dominant next action. Group related controls; use whitespace before adding borders or nesting more cards. Keep dense tools compact and reading surfaces comfortable. Show status in words as well as color. Use realistic long labels and empty/loading/error content when relevant to the requested workflow. Avoid ornamental metrics and inert controls added only to make a screenshot look complete.

Reuse existing design tokens and named defaults for colors, spacing, typography, icon sizes and timing. When the consumer supports them, use `theme.Spacing`, `theme.Typography`, `theme.Radii` and `theme.Icons`; these groups require 1.2.0 or later and are absent from 1.1.0. In source checkouts read `docs/design-tokens.md`. Pass one theme through component props and apply it at the native boundary; recompose numeric values when replacing the theme. For older packages, use one application-owned design object. Define shared values once at their owning layer; keep component-specific constants beside the component. Do not scatter repeated literals or duplicate shared values into several local constants. Keep intrinsic vector path coordinates in reusable icon definitions; ordinary zero/one values do not need token wrappers.

- Prefer vector icons wherever practical, using the application's existing icon set and a consistent visual style. At the WPF boundary, use supported vector geometry/drawing resources or an existing SVG integration; do not assume the framework renders SVG directly. Avoid emoji, Unicode symbol substitutes and raster icons when a suitable vector is available. Keep icons crisp at the intended size and DPI, use theme-aware colors, and give icon-only actions accessible names. Preserve required brand assets or raster artwork when vector equivalents are unsuitable.

- `VStack`/`HStack` size to content. They are not CSS flexbox.
- `FlexRow`/`FlexColumn` distribute finite available space. Explicit dimensions override weights; `Flex(0)` uses content size. Use `Dock` for fixed edges and a filling center, `SplitPane` for user-resizable workspaces.
- `AdaptiveGrid(minimumColumnWidth, children)` reflows mounted children; it does not virtualize them. Use `VirtualList(rows, height)` with stable keys and a finite viewport for large lists.
- Text wraps only when measured with finite width. Prefer a constrained `FlexRow` over a long description inside an unbounded `HStack`. Do not hard-code the whole screen to the screenshot dimensions.
- Use immutable `ThemeTokens` and `ThemeStyles.Apply(host, tokens)` at the WPF boundary. Set root `.Foreground(tokens.Ink).Background(tokens.Canvas)` explicitly: applying styles does not color standalone text or the root surface.
- `.Width`, `.Height`, `.Padding` and `.Align` describe the outer view frame, not the native button's dimensions, padding or alignment. Declarative non-compact Buttons have renderer-local padding and left alignment; an ordinary style padding setter cannot override that local value. When targeting 1.5.0 or later, add `.Compact()` for zero native padding and stretch alignment inside the frame (`IconButton(...).ButtonStyle(ButtonStyleKind.Quiet).Compact().Width(32).Height(32)`). For 1.2.0–1.4.0 compact/flat icon actions, use the compiled `SkillIconToolbarExample` in the [behavioral examples](references/behavior-examples.md), and in a source checkout read `docs/icons.md`. Keep hit-target size separate from icon size, scope any padding handoff to owned buttons, retain the native template's Quiet/focus/hover feedback, and let the application theme owner reapply system surface colors on contrast changes. Allow room for native chrome. Do not invent CSS properties, arbitrary rich-button content factories, unsupported animation APIs or responsive visibility modifiers.
- When supported by the consumer, animate explicit opacity/translation destinations
  with a property mask and reusable immutable timing specification. Keep targets
  in state; let WPF clocks interpolate. Mount/recycle settles immediately, opacity
  does not disable input, and translation does not reserve layout space. Follow
  the animation reference for motion suppression, lifecycle and measured costs.

## Keep behavior and ownership clean

Use one declared C# type per file, named after its type. Group components, models and platform hosting by responsibility. Keep WPF types and application lifetime out of core components.

Keep local `State<T>` in retained component fields, never recreate it in `Body()`. Use ordinary properties for parent inputs and `Binding<T>` for child edits. Describe children with `Component<T>(configure)` so the renderer owns instances. Build/configure functions must not mutate observable state.

Use `.Id(stableDomainKey)` for dynamic siblings; keys must be unique within the parent. Indices and random keys destroy the identity contract when lists reorder. Removal releases state; re-adding the same key creates fresh state. Virtualized offscreen logical state has a distinct retention policy: read its guide before relying on it.

`StateList<T>` observes structural changes, not arbitrary item mutations. Use observable item fields or replace items. Create/read/write state on its owning UI thread; marshal async results through the application's dispatcher. Pair external subscriptions with unmount cleanup. Keep async cancellation, native initialization and shutdown application-owned.

Add `.Memo(immutableInputs)` only with a demonstrated need; include every changing prop and callback input. Fewer body builds are not evidence of lower latency.

Dispose `ViewHost` when its owner closes. For substantial WPF editing, follow the application's single-STA `WpfComCleanupPolicy` lifecycle; this is an application-wide decision, not a component-local helper. Configure DPI policy before creating windows; large initial trees benefit from `WindowInteropHelper(window).EnsureHandle()` before host construction.

## Verify the result

Build against the real consumer references. Check edits, normalized binding readback, retained state after reorder/navigation, and cleanup for behaviors you changed. Inspect actual native renders at wide and narrow widths; exercise Tab order, focus visibility, disabled controls and readable contrast. Label automation names on inputs with `.AccessibilityLabel(...)`; keep visible labels too. Static captures do not prove keyboard, screen-reader or IME acceptance.

For a visual comparison, keep content, viewport and DPI constant. Capture actual WPF before/after frames and retain the source and generation command. Describe the GIF as a presentation sequence, not a runtime animation or a performance result.

When changing the framework itself, follow its backlog, graph and regression workflow. Runtime/rendering/layout/style/virtualization changes require `tools/Test-Performance.ps1` before/after with repeated alternating runs, full-list comparison, themed controls where relevant, and unchanged accepted budgets. Consumer-only visual edits should use checks appropriate to that application; do not claim a framework release gate passed from a screenshot. Report build/test evidence and any manual acceptance still outstanding.
