---
name: timberborn-window-cover
description: >-
  Documents the WindowsAtlas pane recipe that closed Assembler Mk. I belt
  holes (Impermeable Conveyor Cover + Lumber Mill illuminator). Use when
  adding belt or pipe port covers, workplace-colored glass, or when a wall
  hole is see-through, hashed, or shows an interior tunnel.
---

# Timberborn window cover

Close a belt or pipe port with a **solid WindowsAtlas pane**, then tint it the same way workplace doors light up. Copy Impermeable Conveyor `Cover`. Do not invent a frame UV.

## When

- Belt or pipe port covers on a factory hull.
- Workplace-colored glass (input yellow / output blue, or one building color).
- A hole is see-through, hashed, or the interior tunnel is still visible.

## Don't

- Do **not** use WindowsAtlas UV **v 0.5949–0.9462** (the window-*frame* island). The game shader treats that as hashed / see-through.
- Do **not** merge the plate into the hull as extra hull faces with that frame UV.
- Do **not** cut a wall hole larger than the pane. Interior tunnel stays visible around it.
- Do **not** invent a frame, unwrap, or pick a homemade UV rectangle.
- Do **not** leave inner wood tunnel plates behind the hole.

## Do

- Material: `WindowsAtlas.Folktails`.
- UV: **`u 0.112–0.3674`, `v 0.0538–0.4051`** — the **solid pane** island, not the frame.
- Plate **0.28 × 0.31**. Unity `x 0.36–0.64`, `y 0.03–0.34`.
- Wall cutout is **the same rectangle**.
- Pane sits in the cutout ~1.5 cm deep (front z ~0.014–0.015).
- Four double-sided quads.
- `Cover` is a **sibling of `Shell`**, not a child. Name timbermesh objects `#Cover.B0`–`#Cover.B3` (`#` prefix so they stay separate nodes on Timbermesh export).
- Tint with `_LightingColor` + `MaterialLightingEnabler` / `MaterialColorer.EnableLighting`. Same shader path as `WorkplaceIlluminator`.

## Vanilla refs

**Lumber Mill.** `WindowsAtlas.Folktails` is a **submesh of the hull**, not a spawned prefab. `WorkplaceIlluminatorSpec` + `Illuminator` / `MaterialColorer.SetLightingColor` / `EnableLighting` on `_LightingColor`. One color for the whole building.

**Impermeable Conveyor (Folktails).** `Cover` sibling of `Shell`. Material `WindowsAtlas.Folktails`. Four double-sided quads, plate 0.28 × 0.31, UV above. Copy this mesh, not Lumber Mill’s submesh layout.

**AF Assembler Mk. I.** Four separate `#Cover.B0`–`B3` objects copied from Impermeable (same verts size, same UV, same material). Wall cutouts match 0.28 × 0.31, y 0.03–0.34. Inner wood tunnel plates removed. `AutonomousFactoryPortGlass` tints `_LightingColor` only on renderers whose name starts with `#Cover` (input yellow / output blue). Default-color panes (chimney holes) use a sibling `#Pane.*` node, not `#Cover` and not a hull WindowsAtlas submesh (WorkplaceIlluminator would recolor the whole hull).

## Measure

```powershell
tmesh2glb dump -i <model> -o D:\Temp\TimbermeshModel -f --decode-vertices
```

Compare cover bbox to wall hole bbox. They must match. Edit in JSON dump/pack (`.cursor/skills/timbermesh-json/SKILL.md`). Use Blender (`look`, `shading: material`) only to check the packed glb.

## Verify

1. Front view: pane fills the hole. No gap, no interior tunnel, no hashed glass.
2. Material Preview: solid pane island, not the frame at v 0.59–0.95.
3. Dump JSON: cover and hole share 0.28 × 0.31, y 0.03–0.34; UV is `u 0.112–0.3674`, `v 0.0538–0.4051`.
4. In-game: input ports yellow, output ports blue (or one workplace color on a hull submesh).
