---
description: "Where Md3.Avalonia matches Flutter's Material widgets, where it deliberately diverges, and why."
canonical: "https://ilwren.github.io/Md3.Avalonia/docs/FLUTTER_PARITY_STATUS.html"
hreflang_en: "https://ilwren.github.io/Md3.Avalonia/docs/FLUTTER_PARITY_STATUS.html"
hreflang_zh: "https://ilwren.github.io/Md3.Avalonia/docs/FLUTTER_PARITY_STATUS.zh-CN.html"
hreflang_x_default: "https://ilwren.github.io/Md3.Avalonia/docs/FLUTTER_PARITY_STATUS.html"
comments: true
---

# Flutter behavior boundaries

[English](FLUTTER_PARITY_STATUS.md) | [简体中文](FLUTTER_PARITY_STATUS.zh-CN.md)

Last reviewed: 2026-10-22  
Comparison target: Flutter stable public API documentation (see `spec-snapshot/manifest.json`).

Md3.Avalonia uses Avalonia controls, properties, and lifecycles. Similar type names do not imply identical Flutter APIs, rendering, routing, platform adaptation, or accessibility. `Md3.Avalonia.Extra` is an optional extension package, not part of the official Material component catalog.

| API family | Status | Supported behavior | Known boundary |
|---|---|---|---|
| `MdHero` | Implemented subset | Snapshot overlay, source/destination interpolation, cancellation, Reduced Motion fallback, `RectTween`/`MdRectTweens` flight shapes, `FlightShuttleBuilder`, `PlaceholderBuilder`, `TransitionOnUserGestures` | Not certified for multi-window, every clip/elevation case, or Flutter pixel parity; gesture-driven flights start only when both heroes opt in |
| `MdReorderableList` | Implemented subset | Pointer reorder, auto-scroll, keyboard alternative, Reduced Motion | No claim of every Flutter delegate/drag decorator API |
| `MdDismissible` | Implemented subset | Axis-aware pointer drag, velocity-preserving spring settle, logical-direction backgrounds, confirmation and collapse lifecycle, `Vertical`/`Up`/`Down` directions, per-direction `DismissThresholds`, `ResizeDuration`, `CrossAxisEndOffset`, and the `UpdateOffset` frame callback | Keyboard action and announcement coverage remains partial |
| `MdFocusTraversalGroup` | Implemented subset | Visual-order, TabIndex and geometric reading-order traversal; cycle and skip modes | It maps to Avalonia focus primitives rather than accepting Flutter `FocusTraversalPolicy` objects |
| `MdKeyboardAvoidingHost` | Implemented subset | Subscribes to Avalonia `TopLevel.InputPane`, applies occluded height and scrolls focused content | Floating keyboards that report no occlusion intentionally produce zero avoidance |
| `MdSimpleDialog` | Partial | Scrim, Escape, focus containment/restoration, selectable list and cancel action | It must be placed in a full-size overlay host; it is not a Navigator route or a clone of `showDialog<T>` |
| `MdPaginatedDataTable` | Implemented subset | List-row paging, optional equal-width column headers, host-handled sort requests, header actions and first/last navigation | Rows and cell alignment remain host-supplied via `ItemTemplate`; no generated cells, row-selection API or automatic sorting; not Flutter DataTable parity |
| `MdAdaptiveSwitch` | Implemented subset | Material and Cupertino-inspired track/thumb, pointer/keyboard/automation and motion schemes | Material theme colors and Avalonia behavior, not a native iOS widget or Flutter pixel/gesture/animation parity; physical accessibility validation pending |
| `MdAdaptiveProgressIndicator` | Partial | Cupertino-inspired indeterminate spokes, Material ring for determinate progress, motion and progress automation | Avalonia/Material colors, not native or pixel-exact; device and screen-reader validation pending |
| `MdAboutDialog` | API shell | About metadata surface and license callback | No built-in dialog route or complete Flutter license flow |
| `MdContainerTransform`, `MdAnimatedVisibility` (Extra) | Implemented subset | Bounds and shape morph on Material's 30/70 cross-fade; clip-based enter/exit that never reflows content; `ClosedElevation`/`OpenElevation` shadow morph | A mid-flight reversal retargets from the current progress with a proportionally scaled duration; the release velocity at the flip is approximated by that scaling, and the shadow is an approximation of M3 umbra/penumbra values |
| `MdSharedAxis`, `MdFadeThrough` (Extra) | Implemented subset | Phased entrance with slide/scale, retained exit for templated, view-model and `Control` content | A `Control` exit shows a frozen `MdVisualSnapshot` image - it carries no live bindings, hit testing or accessibility tree, and when no snapshot can be captured the exit phase is skipped and only the entrance animates |
| `MdStepper` | Implemented subset | Vertical and horizontal (`Orientation`) step flows; per-step `State` styling, index navigation and `ActiveStepChanged`; `ControlsBuilder`, `StepIconBuilder`, `ConnectorBrush`/`ConnectorThickness` | No Flutter `controlsStep`/`currentStep` animation-timing parity; horizontal step content placement is simplified versus Flutter's; builders re-run on navigation, not on every per-step state change |
| `MdDraggableScrollableSheet` | Implemented subset | Drag-handle resize with snap sizes and flick snapping, `ExtentChanged`/`AnimationCompleted`, `ShouldCloseOnMinExtent`/`MinExtentReached`, `SnapAnimationDuration`, `MdDraggableScrollableController` | Not Flutter scroll-physics or `ScrollController` injection parity; min-extent close requests surface as an event, the host decides to close |
| `MdSlideToConfirm` (Extra) | Implemented subset | One-shot logical-direction drag and release, spring return, two-way state, keyboard and accessible Invoke | Independent implementation; no command, async busy state, custom template or security/authorization guarantee |
| `MdEmojiPicker` (Extra) | Implemented subset | Small replaceable sample, search, categories, in-memory recents, two-way selection and accessible buttons | Independent implementation; no comprehensive Unicode/CLDR catalog, tone picker, persistence, glyph-availability detection, insertion or virtualized grid |
| `MdWheelPicker` (Extra) | Implemented subset | Bounded integer steps, continuous pointer drag, velocity-based settling, row tap, focused mouse wheel, keyboard and range automation | Independent implementation; no decimal values, wrapping, horizontal layout, custom item templates or Flutter scroll-physics parity |
| `MdConfetti` (Extra) | Implemented subset | Finite clipped particle burst, direction/spread, speed, gravity/damping, theme brushes, render-frame lifecycle and reduced-motion suppression | Documentation-informed independent implementation; no continuous emission, looping controller, custom paths, arbitrary palettes, sound or haptics |
| `MdMarquee` (Extra) | Implemented subset | Horizontal overflow scrolling, direction, speed, gap, round pause, RTL, static reduced-motion fallback and full text automation | Documentation-informed independent implementation; no vertical scrolling, finite loops, acceleration curves, rich or interactive text |
| `MdExpandableText` (Extra) | Implemented subset | Plain-text line or Unicode-text-element limits, separate localized expand/collapse button, two-way state and RTL | Documentation-informed independent implementation; no rich spans, annotations, selection, inline toggle or expansion animation |
| `MdAutoSizeText` (Extra) | Implemented subset | Bounded plain-text fitting, minimum and step, max lines, wrapping, trimming, RTL and text automation | Documentation-informed independent implementation; no rich inlines, selection, groups, presets or replacement content |
| `MdMediaProgressBar` (Extra) | Implemented subset | Host-fed seconds, played/buffered segments, time labels, pointer/keyboard/automation seek and RTL | Documentation-informed independent implementation; no playback, decoding, streaming or autonomous timer; host handles seek requests |
| `MdPageIndicator` (Extra) | Implemented subset | Host-driven fractional page position, slide/worm geometry, horizontal/vertical and RTL layout, pointer/keyboard/automation requests | Independent implementation informed by smooth_page_indicator documentation; host owns paging and motion; no automatic controller binding, self-animation, scrolling-dot virtualization or other effects |
| `MdPagination` | No Flutter counterpart | Numbered and dot display modes, previous/next paging over `NumberOfPages`, two-way `SelectedPageIndex` | Flutter has no first-party pagination widget; the control is based on Avalonia `PipsPager`, not a Flutter port |
| `MdMaskedTextBox` | No Flutter counterpart | Input constrained to a mask with auto-filled literals, `PromptChar`, `HidePromptOnLeave`, and the `MdTextBox` field-state surface | Flutter masks input with `TextInputFormatter` (no first-party widget); the control extends Avalonia `MaskedTextBox` |
| `MdCommitGraph` | No Flutter counterpart | Lane-based commit history with branch/merge connectors, head marker, per-lane Material colors, `HeadId` and read-only `LaneCount` | No first-party Flutter commit graph; layout is a custom GitHub-style lane algorithm, items are plain `MdCommitNode` models supplied by the host |
| `MdCarousel` | Mapped to `PageView` | Weighted, hero, center-aligned and uncontained carousel variants with controller and autoplay | Not certified for Flutter `PageView` physics/scroll-position parity |


Types marked `[MdExperimental]` are not evidence of completed Flutter parity. The project does not publish an overall parity percentage; every compatibility claim must be limited to the APIs, tested cases, and boundaries listed here.
