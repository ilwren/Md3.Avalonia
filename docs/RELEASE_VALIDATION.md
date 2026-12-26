# Release validation record

Validated package baseline: `0.4.5-preview.1` (historical; publication status is not asserted here)
Automated baseline date: 2026-10-12

> This record describes the six-package `0.4.5-preview.1` validation baseline, not the current `0.5.6-preview.1` source baseline. The new standalone Notifications package and any later code are not covered by the automated evidence below; the Notifications manual checks in the matrix are still pending for `0.4.6-preview.1`.

## Automated gates

| Gate | Command or evidence | Expected |
|---|---|---|
| Font provenance | `python3 scripts/verify-fonts.py` | Pinned complete Google variable TTF and real Lite subset pass SHA/table/glyph gates |
| Restore | `dotnet restore Md3.Avalonia.sln` | Success |
| Release compile | CI `Build Gallery Desktop` plus multi-platform Gallery workflow | 0 warnings, 0 errors for .NET 10 release projects |
| Tests | `dotnet test tests/Md3.Avalonia.HeadlessTests/Md3.Avalonia.HeadlessTests.csproj -c Release` | 0 failed; no unexplained skipped tests |
| Package | `bash scripts/build-nuget.sh` or `scripts/build-nuget.ps1` for Core, Icons, Icons.Lite, Extra, DataGrid and RichEditor (the six packages in this historical baseline; requires the Android workload) | Six `.nupkg` and six `.snupkg`; `0.4.5-preview.1` metadata/readme/notices/XML docs and one-way dependencies present |
| Immediate artifact cleanup | after every build/test/pack, scan and remove `bin`, `obj`, `TestResults`, DLL/PDB and packages before continuing | No generated workspace artifacts |
| Dynamic color | golden seed vectors, arbitrary seed/variant, contrast pairs, JSON round-trip | Pass |
| Trim analysis | CI/package build with `EnableTrimAnalyzer` on the six `0.4.5-preview.1` baseline packages | 0 IL2xxx warnings; every suppression carries a written justification |
| Native AOT file-system picker | `bash scripts/publish-gallery-aot.sh --rid linux-x64 --smoke-scenario file-system-picker` | Native executable stays alive and its in-process scenario verifies the real Gallery page, picker template, directory filtering, selection and path confirmation before writing the required success marker |
| Native AOT emoji picker | `bash scripts/publish-gallery-aot.sh --rid linux-x64 --smoke-scenario emoji-picker` | Native Gallery loads the real emoji picker, filters a sample and verifies selection, recents and the Gallery host callback; a success marker is required |
| Trim escape hatches | `MdTrimmingTests` | Selector delegates on `MdDataGrid`, `MdAsyncSelect` and `MdSearchView` return without reflection; `IsTrimmable` present on shipped assemblies |
| Responsive Gallery | 599/600/839/840/1199/1200/1599/1600 boundary behavior | Pass |
| Visual directions/themes | LTR/RTL, Light/Dark, Standard/Medium/High | Render without exception |
| Virtualization | large `MdList` and `MdCarousel` data sets | Bounded realized containers |
| Lifecycle | repeated theme replacement and attach/detach | No resource-count/timer growth |

## Automated result for the 0.4.5-preview.1 baseline (historical)

Automated evidence for code commit [`258abb6`](https://github.com/ilwren/Md3.Avalonia/commit/258abb666c63df7cac051f6119bc53dc0dbd84e6):

- [CI run `38224349059`](https://github.com/ilwren/Md3.Avalonia/actions/runs/38224349059) passed static checks, Gallery/test builds and the full headless suite, including the interaction regressions below.
- [NuGet run `38224348930`](https://github.com/ilwren/Md3.Avalonia/actions/runs/38224348930) passed the six-package build, pack and artifact upload. It also verified embedded fonts.
- [Multi-platform Gallery run `38224348901`](https://github.com/ilwren/Md3.Avalonia/actions/runs/38224348901) passed Linux, Windows and macOS desktop publish plus Android APK build/upload. APK compilation is not physical-device sign-off.
- [Linux x64 AOT probe `38224348903`](https://github.com/ilwren/Md3.Avalonia/actions/runs/38224348903) passed native executable verification and xvfb smoke test. It reported `Binding(String)` trim/dynamic-code warnings in `gallery/Md3.Avalonia.Gallery/Pages/DataGridGalleryPage.axaml.cs:23–25`; this is not a zero-diagnostic result and does not sign off other platforms or consuming-app behavior.

## Pending validation for `0.5.6-preview.1`

The current source baseline has not been validated by the historical CI evidence above. Before publishing, confirm:

- [ ] All eighteen NuGet packages build and pack against Avalonia 12.1.2: the five core-family packages as `net8.0` and `net10.0`, the twelve opt-in theme packages as `net10.0`, plus the standalone Notifications package.
- [ ] `python3 scripts/check-api-doc-coverage.py` and `dotnet docfx docfx.json --warningsAsErrors` pass for all eighteen packable projects, well-formed XML comments and bilingual public-interface summaries.
- [ ] `Md3.Avalonia.Notifications` additionally packs `net8.0-windows10.0.19041.0`, `net10.0-windows10.0.19041.0` and, with `-p:IncludeAndroidTarget=true`, `net10.0-android` assets; the Android target retains minimum API 23.
- [ ] Desktop Gallery, Android Gallery host and headless test project remain .NET 10 targets; the Gallery does not gain a `net8.0` target.
- [ ] Inspect each `.nupkg` asset group and compile a minimal .NET 8 consumer against the five core-family packages. The twelve `net10.0`-only theme packages cannot be consumed from .NET 8; verify those against a .NET 10 consumer instead.

## Interaction regression acceptance

Keep these scenarios in the headless suite; a generic focused-control drag or a layout-property assertion is not a substitute for the actual regression:

- `MdReportedIssuesTests.Carousel_Clicking_A_Collapsed_Card_Makes_It_The_Focal_Keyline`: the first click on a collapsed Carousel keyline focuses and expands that card.
- `MdDialogAndSnackbarHostTests.Gallery_Simple_Dialog_Scrim_Covers_The_Whole_Desktop_Window`: headless assertion that the SimpleDialog scrim spans the Gallery root, including the app bar and navigation rail. This does not prove that the black mask covers the full native desktop window.
- `MdDialogAndSnackbarHostTests.Gallery_Simple_Dialog_Scrim_Covers_The_Whole_Android_Shell`: verifies the Android single-view shell resolves the shared viewport-level host and its scrim spans both app bars, not only the current page.
- `MdDialogAndSnackbarHostTests.Gallery_License_Dialog_Uses_A_Compact_Full_Screen_Android_Layout`: constrains the license task to a 360×640 viewport, requires `MdDialogVariant.FullScreen`, and checks the compact license layout stays within the host.
- `MdFileSystemPickerTests`: enumerates temporary real paths without a storage provider, checks pattern/hidden filtering and file/folder results, and verifies visible navigation errors preserve the last valid directory.
- `MdMotionLifecycleTests.Rich_Tooltip_Uses_Owner_Overlay_And_Remains_Open_While_Attended`: verify the tooltip popup actually uses the owner's overlay layer and shares its `TopLevel`, move onto the interactive action, then leave both trigger and tooltip to check the grace period. The root-cause fix targets native-popup owner deactivation; physical desktop verification remains pending.
- `MdDesktopPopupAndComparisonTests.Comparison_First_Arrange_Uses_Final_Size_For_Initial_Position`: before any pointer input or Position change, check that the default 0.5 handle is centered after the first arrange in both orientations.
- `MdComparisonDragTests.First_Gallery_Drag_From_Left_And_Top_Edges_Does_Not_Focus_Or_Scroll_During_Drag`: exercise the first inward-and-return drag from clipped left/top handles in both orientations, while checking the Gallery ScrollViewer stays fixed and restores its focus behavior. The focus/scroll guard in `22488b5` still failed on the reported Windows 11 / 150% setup; the initial-geometry correction now has headless coverage, but physical desktop confirmation remains pending.
- `MdAcceptanceRegressionTests.Numeric_Box_Mouse_Wheel_Spins_Only_When_Focused_And_Unfocused_Wheel_Scrolls_Page`: a focused numeric field may step; when it is not focused, the wheel must reach the outer page ScrollViewer. This is headless coverage only until the desktop event-routing behavior is confirmed.
- `MdRichEditorTreeVisualRegressionTests.RichEditor_Gallery_Starts_With_Rasterized_Sample_Content` and `TreeView_Chevron_Painted_Ink_Is_Centered_In_The_Transparent_State_Target`: verify actual rendered pixels and the chevron's rasterized-ink centroid inside its transparent state area.

Picker stale-field behavior and Cascader label/dropdown clipping have headless/CI coverage, but their actual desktop appearance still requires manual confirmation. The SimpleDialog black scrim must still be checked against the full native window, and the NumericBox wheel contract must still be checked with real desktop event routing. Do not infer desktop sign-off from any of these headless results.

The Gallery's custom window-parts example also needs a physical desktop check: drag the client
region, use each caption action, and resize from the marked bottom-right grip. The headless test
exercises the parts' adapter calls with targeted routed events; headless hit-testing reported the
outer `PART_WindowFrame` instead of the nested region and therefore does **not** establish that
real platform pointer hit-testing works. Record the OS, window system, scaling and result below.

The Cupertino-inspired adaptive switch needs real iOS/macOS and desktop validation: check mouse,
touch, keyboard, focus, RTL, light/dark and high-contrast themes, dynamic motion settings and a
system screen reader. The Gallery is not evidence of native Apple control parity or iOS delivery.

The integer wheel picker needs physical mouse, touch and pen validation on desktop and Android:
check slow drag, flick, pause, reverse, boundaries, mid-flight re-grab and interference from the
parent scroll view. Check Reduced/None motion and screen-reader value announcements. Deterministic
headless gesture and timer tests cannot establish native touch routing or subjective feel.

The slide-to-confirm inertia also needs a physical mouse and touch check on desktop and Android:
compare quick/slow drags, a pause before release, direction reversals and RTL; verify the thumb can
be re-grabbed while returning, stays inside the track, and a below-threshold flick never confirms.
Check that Reduced/None motion snaps and that confirming produces one immediate action. Record device,
OS and results; timestamped headless routed-event tests do not establish physical feel or touch routing.

## Manual platform matrix — not signed in this environment

Do not mark an item complete without recording device/OS, assistive technology version, tester and date. The System notifications item is a follow-up gate for the new `0.4.6-preview.1` Notifications package; it is not evidence from the historical `0.4.5-preview.1` release.

- [ ] Windows x64: pointer, keyboard-only, 100/150/200% scale, Narrator. Recheck BorderlessWindow maximize/restore and `WindowDecorations.Full` state changes on Avalonia 12.0.0 (the fix described for 12.1 is not in this baseline). Specifically recheck `MdBeforeAfter` at 150%: the latest report on `22488b5` showed Position 0.5 with the horizontal/vertical handle at the left/top and a first-drag jump; no desktop sign-off yet. Also verify the SimpleDialog black scrim covers the entire native window, and that `MdNumericBox` steps only while focused while an unfocused wheel scrolls the outer page.
- [ ] System notifications: verify the Windows 11 24H2 Gallery's first-run per-user shortcut/AUMID registration, toast delivery, and notification settings; macOS delivery/attribution; Linux X11 and Wayland using the direct `libnotify` backend; Android API 32 vs 33+ with permission denied/granted, repeat attempts and activity recreation, channel settings, and app-specific small icon. The Gallery now requests Android 13+ runtime permission on send and resolves the Android-specific backend, but build and headless coverage do not prove device delivery. This package still needs platform sign-off.
- [ ] Windows ARM64: launch, Gallery navigation, popup/picker/dialog smoke.
- [ ] macOS Apple Silicon: keyboard, trackpad, VoiceOver, Light/Dark/System.
- [ ] Linux x64: Wayland/X11 launch, keyboard, Orca, font fallback.
- [ ] Android ARM64 physical device on minimum API 23 and the current target API: touch targets, scroll, IME, password reveal, popup light-dismiss, back, rotation, resume, low-memory recreation. Recheck the SimpleDialog scrim across the entire single-view shell, the license page in portrait/landscape, and direct-path picker behavior in app-private versus permission-denied locations; the picker must report access failures and must not imply that scoped storage was bypassed.
- [ ] Android emulator compact/medium/expanded widths: theme switch and dynamic seed.
- [ ] High-contrast/forced-color platform settings where exposed by the OS.
- [ ] Localization review for English and Simplified Chinese, including picker culture behavior.

## Embedded official font gate

The repository contains the complete Google Material Symbols Rounded variable TTF and a real-outline Lite subset. `scripts/verify-fonts.py` pins upstream commit `737e3324305806514d7909874fa1818ae1808232`, the full-font SHA-256, the deterministic Lite SHA-256, required variable-font tables, and minimum glyph counts. CI and both packaging scripts run this check; missing, placeholder, or substituted fonts fail before compilation. Both icon packages embed the applicable font and Apache-2.0 license. No look-alike Unicode fallback is used.

### Adaptive progress device checks

Validate the Cupertino-inspired indeterminate spokes on actual iOS/macOS and the Material fallback
on other platforms, including theme contrast, size, reduced motion, hide/show and reattachment.
Switch to determinate mode and verify the numeric value and ring; with screen readers check that
indeterminate loading has no misleading numeric value and determinate progress is announced.
This is an Avalonia approximation, not a native Apple widget or pixel-exact Flutter rendering.
