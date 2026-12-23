# MaxGodotUI

[简体中文](README.md) | **English**

A general-purpose UI control, interactive card motion, and American-comic / TCG VFX plugin for Godot 4.7+ .NET. Built cleanly around a strict boundary — the host owns game rules, timing, themes, and assets, while the plugin supplies reusable components and single-pass Compatibility shaders. Works from both C# and GDScript with no editor plugin activation required at runtime.

## Feature Overview

| Module | Capabilities | Key Components |
|---|---|---|
| Cards & Interactive Containers | Arc-fan hand dock & aiming, animated grid tiles, true-perspective 3D tilt-on-hover, tearable booster pouch, holographic foil & misprint glitch | [UiCardHand](runtime/UiCardHand.cs), [UiCardFace](runtime/UiCardFace.cs), [UiHandFan](runtime/UiHandFan.cs), [UiCardMotionTile](runtime/UiCardMotionTile.cs), [UiCardTilt3D](runtime/UiCardTilt3D.cs), [UiPackPouch](runtime/UiPackPouch.cs), [UiCardFx](runtime/UiCardFx.cs) |
| Comic Controls & Panels | Skew/starburst/cut/blade vector buttons, comic frames & speech bubbles, halftone panels, cel energy bars, magma fracture panels | [UiComicButton](runtime/UiComicButton.cs), [UiComicFrame](runtime/UiComicFrame.cs), [UiComicPanel](runtime/UiComicPanel.cs), [UiEnergyBar](runtime/UiEnergyBar.cs), [UiFracturePanel](runtime/UiFracturePanel.cs) |
| Guidance, Hover & Highlights | Multi-cutout spotlight guide, safe-zone hover inspector & details, SDF outline glow, curved/ribbon arrows, drop surface | [UiSpotlightGuide](runtime/UiSpotlightGuide.cs), [HoverInspector](runtime/HoverInspector.cs), [HoverDetails](runtime/HoverDetails.cs), [UiHighlight](runtime/UiHighlight.cs), [UiArrow](runtime/UiArrow.cs) |
| Timelines & Tactile Motion | Explicit-clock transition scheduler with effect budgets, interruptible panel transitions, inertial float/drag motion, juice & tween helpers | [UiTimeline](runtime/UiTimeline.cs), [UiPanelTransition](runtime/UiPanelTransition.cs), [SurfaceMotion](runtime/SurfaceMotion.cs), [UiJuice](runtime/UiJuice.cs), [UiMotion](runtime/UiMotion.cs) |
| Impact & 2D/3D VFX | Crossed 3D beams & shockwave rings, projectiles, crescent slashes, starburst callouts, diagonal banners, speedlines & aura flames | [UiBeam3D](runtime/UiBeam3D.cs), [UiProjectile](runtime/UiProjectile.cs), [UiSlashArc](runtime/UiSlashArc.cs), [UiComicCallout](runtime/UiComicCallout.cs), [UiShowcaseAura](runtime/UiShowcaseAura.cs) |
| Procedural Backdrops & Stages | Five crossfading procedural backgrounds, 2.5D multi-depth parallax stages, comic print layer styling & atmospheric lighting | [ShaderBackground](runtime/ShaderBackground.cs), [UiParallaxBackdrop](runtime/UiParallaxBackdrop.cs), [UiRitualStage](runtime/UiRitualStage.cs), [UiBackdropStage](runtime/UiBackdropStage.cs), [UiSceneAtmosphere](runtime/UiSceneAtmosphere.cs) |
| Base UI, AA Vectors & Helpers | Control factories, theme builders, reactive text binding, anti-aliased polygons without 2D MSAA, shared halftone textures | [UiControls](runtime/UiControls.cs), [UiStyles](runtime/UiStyles.cs), [UiTextBinding](runtime/UiTextBinding.cs), [UiVector](runtime/UiVector.cs), [UiHalftone](runtime/UiHalftone.cs) |
| Shader Library (50 files) | GL Compatibility shaders covering backdrops, 3D surfaces and occlusion, cards/sleeves, comic panels/auras, highlights & spotlight masks | [UiShaders](runtime/UiShaders.cs) & `shaders/` |

## Shared 3D controls

Call `UiStage3D.Configure(canvasSize)`, add models to `World` and place them with `At(pixel, depth)`. The transparent orthographic viewport uses one world unit per logical pixel. Positive Z faces the camera. Native controls retain labels and input.

- `UiRelief3D.Build(contour, thickness, offset, front, sides)` extrudes a simple polygon around its local pivot. Supply points and offset in canvas coordinates. Change `Fill` and `Side` independently. Enable `UiComicButton.ExternalSurface` to drive geometry with `HoverAmount` and `PressAmount` while keeping the hit area stationary.
- Call `UiSolidCard3D.Configure(size, thickness, edge, glint)` and `SetFaces(frontTexture, backTexture)`. Sample the back, edge and front with `SampleFlip` at 0, 0.5 and 1. To drive a custom wrapper with the original tear gesture, set `UiPackPouch.InputOnly` before adding it to the tree.
- Masked and solid energy surfaces accept a positive `stone_scale` for world-aligned mineral bands. Use `inlay_strength` to control the metallic channels. The original field remains available at the default scale of zero.

## Installation & Requirements

- **Environment**: Godot 4.7.2 .NET and .NET 8 SDK, targeting the GL Compatibility renderer.
- **Setup**: Place this repository at `addons/max_godot_ui/` inside your host project. Keep Godot's default source inclusion and `<EnableDynamicLoading>true</EnableDynamicLoading>` in the host `.csproj`.
- **Self-Contained**: Zero dependency on other plugins, external packages, or specific game frameworks.

## Quick Start

### 1. Crossfading Procedural Backgrounds (C# / GDScript)

```csharp
var style = new BackgroundStyle {
    Shader = GD.Load<Shader>("res://addons/max_godot_ui/shaders/background_nebula.gdshader"),
    PrimaryColor = new Color("55bbcc"),
    SecondaryColor = new Color("665599")
};
var background = new ShaderBackground { Size = new Vector2(1280, 720) };
AddChild(background);
background.SetStyle(style, 0.18);
// Drive from your host clock; hold clock steady and pass delta = 0 when paused
background.UpdateSurface(clock, delta, pointerNorm, GetViewportRect().Size);
```

```gdscript
var style = load("res://addons/max_godot_ui/runtime/BackgroundStyle.cs").new()
style.Shader = load("res://addons/max_godot_ui/shaders/background_starmap.gdshader")
var background = load("res://addons/max_godot_ui/runtime/ShaderBackground.cs").new()
add_child(background)
background.size = Vector2(1280, 720)
background.SetStyle(style, 0.18)
background.UpdateSurface(clock, delta, Vector2.ZERO, Vector2(1280, 720))
```

### 2. SDF Outline Glow & Explicit Timeline

```csharp
var outline = new UiHighlight { Source = cardVisual, Radius = 6f };
decorationLayer.AddChild(outline);
outline.SetStyle(new HighlightStyle { Ink = Colors.Cyan, GlowWidth = 8f, CornerLength = 14f, FlowSpeed = 1.2f });
outline.UpdateSurface(clock, delta);

var timeline = new UiTimeline();
AddChild(timeline);
timeline.Animate(panel, 0.18, p => panel.Modulate = new Color(1, 1, 1, p), channel: 0);
timeline.Advance(0, delta);
```

### 3. True-Perspective 3D Card Tilt

```csharp
var tilt = new UiCardTilt3D { Size = new Vector2(240f, 336f) };
tilt.Configure(new Vector2(240f, 336f), oversampleScale: 1.25f);
tilt.MountContent(cardFaceControl);
AddChild(tilt);
tilt.RequestCapture(3);
// Pass normalized [0, 1] pointer coordinates so the hovered edge tilts downward with depth shadow
tilt.SetTiltTarget(active: true, normPointer: new Vector2(0.25f, 0.30f));
```

### 4. A ready-to-bind hand and 5:7 portrait cards

[UiCardHand](runtime/UiCardHand.cs) extends [UiHandFan](runtime/UiHandFan.cs) with incremental dealing, drag previews, tilt and surface motion. Each [UiHandCard](runtime/UiHandCard.cs) owns a face, a front layer for flips and an optional marker. Use `UiHandFan` directly if you already have a custom item control.

```csharp
var hand = new UiCardHand();
AddChild(hand);
hand.DisplayFace = (face, id) =>
{
    if (!face.BeginFace(id.ToString())) return;
    face.PaperFrame(null, Colors.SteelBlue, Colors.Black, Colors.Gold, false);
    face.AddTitlePlate(UiCardFace.Finish.Matte, Colors.White, Colors.Gray,
        Colors.White, Colors.Black, false);
    face.TitleText($"Card {id}", new(24, 8, 310, 50), 22, Colors.Black, false);
    face.RulesBody("[b]Example[/b]");
};
hand.ShowCards([10, 11], true);
hand.SetInteraction(true, true, true);
hand.CardClicked = id => GD.Print(id);
```

- [UiCardFace](runtime/UiCardFace.cs) lays out art, a title plate, badges, rules text and print overlays on a 360×504 canvas. `BeginFace` skips unchanged render keys. Include all visual inputs in the key. Pass fonts and colors through [UiCardStyle](runtime/UiCardStyle.cs) and art as a `Texture2D`. [UiRoundedFrame](runtime/UiRoundedFrame.cs) also works independently with per-edge border widths.
- `ShowCards` synchronizes unique IDs. `ChangeCards(ids, destination, played, redraw)` waits for outgoing cards before dealing. Use `-1` for no played card and `redraw: true` for a full redraw. `CreateCardBack` returns a back attached to the hand item. An external timeline can supply synchronized seconds through `GetTransitionClock`. `GetCard(id).SetMarker` mounts a marker that tilts with the face.
- In GDScript, call `BindFaces(Callable(self, "make_face"), Callable(self, "paint_face"))` with a zero-argument factory returning a new `UiCardFace` each time and a `(face, id)` renderer. `ShowCards` takes a `PackedInt64Array` and an initial-deal flag. Connect the `CardPressed` signal for clicks.

---

## Feature Modules

### Cards & Interactive Containers

- [UiHandFan](runtime/UiHandFan.cs): General-purpose 2D arc-fan hand container supporting incremental `Synchronize`, curved deck draw/flip-in, `AnimateDiscarded` arcs, continuous spring relayout, hover expansion, selection highlights, and native drag-and-aim with `UiArrow`.
- [UiCardMotionTile](runtime/UiCardMotionTile.cs): Interactive grid tile container for decks, archives, or reward pickers with staggered entrance animations, pointer-driven 3D tilt via `UiCardTilt3D`, Z-lifted hover scale, and rim highlight.
- [UiCardTilt3D](runtime/UiCardTilt3D.cs): Captures arbitrary 2D card controls inside a `SubViewport` and renders them through `card_tilt_3d` so whichever corner the pointer touches pitches away with subtle sheen and drop shadow.
- [UiPackPouch](runtime/UiPackPouch.cs): Foil booster pouch powered by `comic_pack_tear`, supporting both drag-across swipe tearing and quick click-to-rip with spark trails and split animation.
- [UiCardFx](runtime/UiCardFx.cs): 2D card surface VFX utilities including diagonal holo foil overlays (`AddHoloOverlay` / `holo_foil_2d`), misprint glitch materials (`CreateGlitchMaterial` / `glitch_shift_2d`), chromatic ghost text (`AddChromaticGhostLabel`), and `UiGlitchOverlay`.

### Stylized Comic Controls & Panels

- [UiComicButton](runtime/UiComicButton.cs): Subclasses `Godot.Button` while rendering `"skew"`, `"starburst"` (24-point dual-layer burst), `"cut"`, and `"blade"` / `"blade_left"` / `"blade_right"` shapes with dual chromatic drop shadows, halftone dots, sheen sweep, and spring hover/idle pulse.
- [UiComicFrame](runtime/UiComicFrame.cs): Input-transparent comic panel frame and speech bubble with customizable skew, white gutters, dual hard shadows, Ben-Day halftone pattern, header divider lip, and seamless inked tail.
- [UiComicPanel](runtime/UiComicPanel.cs): Single-pass GPU panel backed by `comic_panel` featuring chamfered ink borders, top highlights, corner halftones, sheen sweep, and optional pop skew (`ConfigurePop`).
- [UiEnergyBar](runtime/UiEnergyBar.cs): Hard-edged cel-shaded plasma progress bar with overcharge state and leading four-point flare.
- [UiFlameRibbon](runtime/UiFlameRibbon.cs): Jagged crimson hazard banner with animated cel flame wisps.
- [UiFracturePanel](runtime/UiFracturePanel.cs): Dark obsidian hazard frame veined with procedural glowing Voronoi magma fissures.
- [UiDiamondCrest](runtime/UiDiamondCrest.cs): Faceted diamond crest badge with obsidian ink rim and gilded filigree wings.

### Guidance, Hover & Highlights

- [UiSpotlightGuide](runtime/UiSpotlightGuide.cs): Input-transparent tutorial spotlight overlay using `spotlight_mask` for up to 4 live cutout targets, animated corner brackets, ribbon arrows, and a compact coach card with confirm/skip controls.
- [HoverInspector](runtime/HoverInspector.cs): Content-sized explanation column anchored within a host-defined safe canvas region, flipping horizontally when space runs low, clamping vertically, and scrolling tall lists automatically.
- [HoverDetails](runtime/HoverDetails.cs): Lightweight `PanelContainer` popup positioning caller-built content near an anchor with 8px edge padding.
- [UiHighlight](runtime/UiHighlight.cs) & [HighlightStyle](runtime/HighlightStyle.cs): Input-transparent `highlight_outline` SDF rim glow tracking source transforms across reparenting, with smooth transitions, corner brackets, flowing perimeter shimmer, and `Pulse` flash overrides.
- [UiArrow](runtime/UiArrow.cs) supports curved and straight arrows, transformed border-to-border `PointBetween` connections, and high-contrast `ComicRibbon` trails. Each of the three tapered ribbon layers draws in one pass regardless of the number of curve samples.
- [UiDropSurface](runtime/UiDropSurface.cs): Rule-free click and native drag-drop surface delegating legality to a host `ValidateDrop` callback.

### Animation Timelines & Tactile Motion

- [UiTimeline](runtime/UiTimeline.cs): Bounded, host-stepped transition queue with integer channels, `MaxEffects` / `MaxParticles` budget caps, `CancelTarget`, `FinishAll`, and time-scale multipliers.
- [UiPanelTransition](runtime/UiPanelTransition.cs): Interruptible enter/exit slide-and-fade presentation driven by a host `UiTimeline`, emitting `Completed(bool shown)`.
- [SurfaceMotion](runtime/SurfaceMotion.cs): Visual-child motion rig computing idle bob/tilt, pointer hover pitch, velocity drag banking, reading-zone settling, and `JuiceUp` / `Shake` without moving input hitboxes.
- [UiJuice](runtime/UiJuice.cs): Synchronized idle/hover sibling coordinator (`UiFloatRig`) plus lightweight tactile helpers (`Punch`, `RollInt`, `SlamStamp`, `EnterElastic`).
- [UiMotion](runtime/UiMotion.cs): Scene-tree `Tween` helper (`Move`, `Flash`, `Shake`, `StopShake`) respecting tree pause and cleaning up offsets automatically.

### Impact & 2D/3D VFX

- [UiBeam3D](runtime/UiBeam3D.cs): Manages crossed 3D spatial energy beams and expanding landing shockwave rings driven by `energy_beam_3d`.
- [UiFacetMesh3D](runtime/UiFacetMesh3D.cs) streams flat-shaded triangles through a single dynamic surface. Call `Configure(capacity, bounds)` once with the maximum triangle count and bounds covering all poses. Call `BeginFaces()`, zero or more `AddFace(a, b, c, tint, gains, path)`, then `EndFaces()` per frame. Use clockwise vertices. The three gains (0–1) apply to BC, CA and AB. Path components give the phase in cycles at A, B and C. Keep phases equal at shared vertices. Set the clock and colors of `seam_light_3d` on `SurfaceMaterial`. Shorter and empty batches automatically retire unused triangles.
- [UiProjectile](runtime/UiProjectile.cs): Progress-sampled directional trajectories supporting `"beam"`, `"bolt"`, `"slash"`, `"lightning"`, and `"shockwave"`.
- [UiSlashArc](runtime/UiSlashArc.cs): Stylized graphic crescent slash with dual-color ink splashes.
- [UiBurst](runtime/UiBurst.cs): Deterministic starbursts and rings (`"cross"`, `"rays"`, `"segments"`, `"ring"`, `ComicStyle`) declaring particle budgets to `UiTimeline`.
- [UiComicCallout](runtime/UiComicCallout.cs): Pop-in jagged starburst + tilted outlined impact word with optional chromatic ghosting.
- [UiBannerSlash](runtime/UiBannerSlash.cs): Non-blocking diagonal announcement ribbon with ease-in / hold / slide-out pacing.
- [UiFloatingText](runtime/UiFloatingText.cs): Detail-aware floating score/status popups with optional `UiBurst` accents.
- [UiSpeedlines](runtime/UiSpeedlines.cs): Radial comic action speedlines with alternating dual colors and controllable focus point.
- [UiEdgeFlame](runtime/UiEdgeFlame.cs): Polygonal-SDF rising flame contours and micro-sparks hugging buttons or panels.
- [UiShowcaseAura](runtime/UiShowcaseAura.cs): Six-mode additive procedural spotlight, ritual ring, arc, and flame aura behind shop cards or stands.

### Procedural Backdrops & 2.5D Stages

- [ShaderBackground](runtime/ShaderBackground.cs) & [BackgroundStyle](runtime/BackgroundStyle.cs): Dual-surface crossfading procedural background host paired with five textureless single-pass shaders.
- [UiParallaxBackdrop](runtime/UiParallaxBackdrop.cs), [UiParallaxFx](runtime/UiParallaxFx.cs) & [ComicLayerStyle](runtime/ComicLayerStyle.cs): Multi-depth 2.5D parallax container with automatic overscan padding, deterministic prop motions (bob/swing/slide/cruise/pulse), per-layer Ben-Day halftone & ink outline shaders (`comic_layer`), and animated holographic ring, energy plume, and beacon props.
- [UiRitualStage](runtime/UiRitualStage.cs): Single-pass procedural stage featuring an astrolabe star-gate, hard-edged light beams, clouds, and embers.
- [UiBackdropStage](runtime/UiBackdropStage.cs): Augments static painted or comic artwork with subtle pointer parallax, sweeping cel shafts, and embers.
- [UiSceneAtmosphere](runtime/UiSceneAtmosphere.cs): Soft volumetric light cone, deterministic dust motes, corner halftones, and vignette overlay.
- [AmbientView](runtime/AmbientView.cs): Subtle low-contrast parallax and sheen breath over a caller-provided texture.

### Base Controls, AA Vectors & Helpers

- [UiControls](runtime/UiControls.cs): Minimal control builders (`Label`, `Button`, `Panel`, `Texture`, `Rule`, `PadScroll`) plus `BindPress` input-barrier guarding.
- In C#, `UiControls.FitSingleLine(font, text, availableWidth, minSize, maxSize)` returns the largest integer font size that fits on one line and the measured width as `(Size, Width)`. The bounds are inclusive and require `1 <= minSize <= maxSize`. If the minimum still overflows, the method returns that size and its full width. Subtract padding before calling and handle wrapping or ellipses in the control. Pass the original maximum each time so shorter text can grow back to its intended size.
- [UiStyles](runtime/UiStyles.cs): Builds clean Godot themes and smooth `StyleBoxFlat` borders from host-supplied palettes and metrics.
- [UiTextBinding](runtime/UiTextBinding.cs): Reactive label/button text refresher with safe disable-on-exit (`Enabled = false`).
- [UiVector](runtime/UiVector.cs): Pixel-scale adaptive edge-feathered polygon and polyline drawing (`DrawPolygonAA`, `DrawPolylineAA`, `DrawLineAA`) for crisp rotated/skewed shapes without 2D MSAA.
- [UiHalftone](runtime/UiHalftone.cs): Reference-counted seamless 45-degree Ben-Day halftone texture shared across controls and freed automatically.
- [UiShaders](runtime/UiShaders.cs): Caches compiled `Shader` programs by name and yields isolated `ShaderMaterial` instances.

---

## Shader Library (`shaders/`)

All shaders target the GL Compatibility rendering path with zero screen-reading or built-in `TIME` dependencies. Load via `UiShaders.Material("<name>")`:

| Category | File | Purpose |
|---|---|---|
| **Backdrops & Atmosphere (10)** | [background_common.gdshaderinc](shaders/background_common.gdshaderinc) | Shared noise, stars, geometry & color-grading helpers |
| | [background_nebula](shaders/background_nebula.gdshader) | Flowing color ribbons nebula backdrop |
| | [background_starmap](shaders/background_starmap.gdshader) | Starmap grid and orbital tracks |
| | [background_warp](shaders/background_warp.gdshader) | Radial warp light streaks |
| | [background_field](shaders/background_field.gdshader) | Outer energy field pulses |
| | [background_halo](shaders/background_halo.gdshader) | Expanding resonance halo rings |
| | [ambient](shaders/ambient.gdshader) | Subtle parallax and breath sheen over textures |
| | [scene_atmosphere](shaders/scene_atmosphere.gdshader) | Volumetric light shaft, motes, halftones & vignette |
| | [comic_ritual_stage](shaders/comic_ritual_stage.gdshader) | Astrolabe star-gate, hard cel beams & corner clouds |
| | [comic_backdrop_fx](shaders/comic_backdrop_fx.gdshader) | Comic backdrop parallax, light sweeps & embers |
| **Cards, Packs & 3D Surfaces (21)** | [card_surface](shaders/card_surface.gdshader) | 2D card sweep sheen, foil, reveal & diagonal dissolve |
| | [card_tilt_3d](shaders/card_tilt_3d.gdshader) | True perspective ray-plane 3D press-down card tilt |
| | [holo_foil_2d](shaders/holo_foil_2d.gdshader) | Diagonal rainbow foil reflection overlay for 2D cards |
| | [glitch_shift_2d](shaders/glitch_shift_2d.gdshader) | Scanline slice shifts & RGB chromatic misprint |
| | [comic_pack_tear](shaders/comic_pack_tear.gdshader) | Metallic foil pouch seam deformation, glints & split |
| | [holo_foil_3d](shaders/holo_foil_3d.gdshader) | Diagonal holo sheen overlay for 3D card meshes |
| | [slot_pocket_3d](shaders/slot_pocket_3d.gdshader) | 3D binder pocket glass reflection & pulsing target rim |
| | [lock_seal_3d](shaders/lock_seal_3d.gdshader) | Pulsing electromagnetic lock lattice on 3D slots |
| | [card_shadow_3d](shaders/card_shadow_3d.gdshader) | Soft floating contact shadow under 3D cards |
| | [table_mat_3d](shaders/table_mat_3d.gdshader) | 3D tabletop grid mat with stitched rim & spotlight |
| | [table_wood_3d](shaders/table_wood_3d.gdshader) | 3D table frame woodgrain & metallic inlay lines |
| | [table_floor_3d](shaders/table_floor_3d.gdshader) | Radial floor vignette beneath the 3D table |
| | [energy_surface_3d](shaders/energy_surface_3d.gdshader) | Lit solid surface with continuous world-space light ribbons and optional dots |
| | [solid_energy_surface_3d](shaders/solid_energy_surface_3d.gdshader) | Always-opaque version of the same surface without fragment discard |
| | [faceted_energy_surface_3d](shaders/faceted_energy_surface_3d.gdshader) | Object-space ribbons with per-face pulse phase and period |
| | [seam_light_3d](shaders/seam_light_3d.gdshader) | A moving highlight restricted to selected triangle edges |
| | [mist_particle_3d](shaders/mist_particle_3d.gdshader) | Soft sphere particles with local 3D noise and view-dependent falloff |
| | [energy_common_3d](shaders/energy_common_3d.gdshaderinc) | Shared light ribbon and color calculations |
| | [occlusion_3d](shaders/occlusion_3d.gdshaderinc) | Shared depth-limited screen masks |
| | [masked_surface_3d](shaders/masked_surface_3d.gdshader) | Masked lit vertex colors with optional albedo texture and self lighting |
| | [masked_overlay_3d](shaders/masked_overlay_3d.gdshader) | Masked translucent two-sided vertex colors |
| **Comic Controls & VFX (14)** | [comic_panel](shaders/comic_panel.gdshader) | Inked chamfered panel, hard shadow, halftones & sheen |
| | [comic_layer](shaders/comic_layer.gdshader) | Per-layer 45° halftone dots, outline ink & grading |
| | [comic_logo_sheen](shaders/comic_logo_sheen.gdshader) | Alpha-masked metallic sweep highlights |
| | [comic_energy_bar](shaders/comic_energy_bar.gdshader) | Cel-shaded stepped plasma progress bar |
| | [comic_flame_ribbon](shaders/comic_flame_ribbon.gdshader) | Jagged banner ribbon with animated flame wisps |
| | [comic_fracture_panel](shaders/comic_fracture_panel.gdshader) | Glowing Voronoi magma fissure panel |
| | [comic_edge_flame](shaders/comic_edge_flame.gdshader) | Polygonal-SDF rising flame aura around UI edges |
| | [comic_showcase_aura](shaders/comic_showcase_aura.gdshader) | Six-mode additive spotlight, rune, arc & fire aura |
| | [comic_slash_arc](shaders/comic_slash_arc.gdshader) | Stylized crescent slash stroke |
| | [comic_speedlines](shaders/comic_speedlines.gdshader) | Dual-color radial comic action speedlines |
| | [comic_holo_ring](shaders/comic_holo_ring.gdshader) | Rotating holo rings, scan arcs & hex locks |
| | [comic_energy_fx](shaders/comic_energy_fx.gdshader) | Ion thruster plumes, vertical beams, strips & scanlines |
| | [comic_beacon_spark](shaders/comic_beacon_spark.gdshader) | Breathing stars, twinkle clusters, radar ripples & arcs |
| | [energy_beam_3d](shaders/energy_beam_3d.gdshader) | 3D spatial energy beam & expanding shockwave ring |
| **Outlines, Shapes & Masks (5)** | [highlight_outline](shaders/highlight_outline.gdshader) | Derivative-AA SDF outline glow, brackets & shimmer |
| | [spotlight_mask](shaders/spotlight_mask.gdshader) | Soft feathered scrim supporting up to 4 cutout rects |
| | [rounded_frame](shaders/rounded_frame.gdshader) | Single-pass AA rounded border & solid fill |
| | [rectangle_edges](shaders/rectangle_edges.gdshader) | Soft edge feathering or rim highlight for rectangles |
| | [ripple](shaders/ripple.gdshader) | Localized shockwave / water ripple distortion |

---

### Continuous 3D energy surfaces

Use `UiShaders.Material("energy_surface_3d")` as the `MaterialOverride` on neighboring meshes. World position anchors the pattern without UVs or textures. Vertex RGB modulates both albedo and emission. Surfaces remain opaque and receive light and shadows.

- Set `base_color` and `wash_color` for the facets, `flow_color` and `core_color` for ribbons, and `intensity` for brightness.
- Supply a nonzero XZ `direction`, `speed` in world units per second and `scale_world` for pattern size. Match these parameters and the explicit `clock` in seconds across materials. Only `detail = 2` animates.
- `point_spacing` defaults to 0. A positive value adds antialiased dots on horizontal surfaces offset by half the spacing from the world origin. Set opacity with `point_color` alpha.

For moving meshes, use `UiShaders.Material("faceted_energy_surface_3d")`. Speed and scale use local units. Split vertices between faces and assign the same `UV2` to every corner of a face. X is the phase in cycles and Y is the period in seconds (4 if nonpositive). Set `pulse_strength` to zero for steady brightness. Rim strength uses `rim_color` alpha. Increase `rim_power` for a narrower rim. A `detail` level below 2 freezes ribbons and pulses.

For `seam_light_3d`, assign UV (1,0), (0,1), (0,0) to the three triangle corners. Repeat the edge mask in UV2.x at all corners. Bits 1, 2 and 4 enable the edges opposite those corners respectively. UV2.y gives position in cycles along the path. Match the values at shared endpoints. Drive `clock` in seconds, `speed` in cycles per second and `half_width_px` in pixels. Zero intensity or `detail` below 2 disables the light.

Apply `mist_particle_3d` to a sphere with smooth normals. Particle color and opacity multiply `tint`. Use `INSTANCE_CUSTOM.xyz` to vary the noise offset per particle and `grain_scale` to set the local noise frequency.

### Local occlusion fading

Create one [UiOcclusionMask3D](runtime/UiOcclusionMask3D.cs) per viewport. Call `Bind(material, minWorldY)` for `energy_surface_3d`, `masked_surface_3d` and `masked_overlay_3d`. Use `solid_energy_surface_3d` for surfaces that never fade. The base below that world height stays solid. Unbound materials retain their normal appearance.

When the camera or targets change, call `Clear()`, then `AddEllipse(center, radii, depth, strength, feather)` for each target and finish with `Upload()`. Supply center and radii in viewport pixels from the top left and use negative camera-local Z for depth. Strength and feather are fractions from 0 to 1, with feather relative to the radius. The host owns selection and timing. Only foreground fragments fade, taking the strongest eligible region at each pixel. Upload after clearing as well.

Call `Release()` when the viewport exits to detach the materials and free the parameter texture.

## Design Conventions & Interop

- **Host-Owned Explicit Clocks**: Components never poll system time or advance during pause on their own. Pass your host `clock` and `delta` each frame; freeze `clock` and pass `delta = 0` when paused.
- **Three-Tier Quality (`Detail = 2 / 1 / 0`)**: Controls and shaders degrade smoothly from full live VFX (`2`) to static accents (`1`) to minimal crisp outlines (`0`), keeping readability intact when effects are disabled.
- **Zero-Leak Cleanup**: Internally created `ShaderMaterial`, `SubViewport`, and shared halftone texture references are released cleanly in `_ExitTree()`.
- **GDScript Interop Notes**: All runtime classes are exposed as `[GlobalClass]` Godot objects. Remember C# optional parameters do not become GDScript default parameters — pass all arguments explicitly in GDScript (`Callable()` for empty callbacks, `null` for empty nodes). Also pass `Callable(self, "method_name")` rather than GDScript lambdas or `.bind()` due to Godot `.NET` issue #97358.
- **Strict Scope**: `MaxGodotUI` intentionally knows nothing about cards, combat, shops, saves, audio, or bundled palettes/assets.

## Form controls

[UiForms](runtime/UiForms.cs) offers C# helpers for `LabeledRow`, `IntSpin`, `DoubleSpin`, `EnumDropdown`, `ActionButton` and `ClearChildren`. `TexturePicker` accepts the resource directory, filters, preview size and labels. Pass an optional confirmation callback to `Message` to show a confirmation dialog. Use `Matches` to filter text and `Populate` to rebuild an ItemList from (source index, stable key, label) rows. It returns the retained key, the first available key, or null. The host supplies data, validation and actions.

## License

Released under the [MIT License](LICENSE). Keep Godot-generated `.cs.uid` and `.gdshader.uid` metadata files alongside source files.
