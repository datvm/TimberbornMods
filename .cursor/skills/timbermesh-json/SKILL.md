---
name: timbermesh-json
description: >-
  Edit Timberborn .timbermesh models with tmesh2glb dump/pack JSON. Use when
  changing mesh shape, holes, covers, chimneys, materials, UVs, or copying a
  vanilla building. Do not edit meshes in Blender; pack a glb and look there.
---

# Timbermesh JSON

All geometry, materials, and UVs stay in `*.timbermesh.json`. Blender is a viewport after you pack a preview glb. Do not join, boolean, or rebuild faces in `bpy`.

Assembler Mk I is the lesson: Blender glb import (X-flip), join, and homemade cubes replaced mill faces, stretched UVs, inverted winding, dropped the mill wheel, and crashed on `.001` material names. Dump/pack keeps original verts, UVs, and winding.

## Commands

Working directory: **`D:\Temp\TimbermeshModel`**. Use the installed `tmesh2glb`. It does not have the Debug override. `dotnet run` on `Timbermesh2Blender` is only for when that tool is missing, and then `-c Release` is required: the Debug build replaces the arguments with a hardcoded Forester path.

```powershell
tmesh2glb dump -i <model-or-folder> -o D:\Temp\TimbermeshModel -f
# Edit the produced *.timbermesh.json
tmesh2glb pack -i D:\Temp\TimbermeshModel\<name>.timbermesh.json -o D:\Temp\TimbermeshModel -f
```

- Default dump keeps vertex attributes as **base64** (lossless). Use `--decode-vertices` only when you need numeric position, normal, or uv arrays.
- Preview: `tmesh2glb glb -i ... -r "D:\Personal\Mods\Timberborn\V1Data\ExportedProject\Assets\Resources" -o D:\Temp\TimbermeshModel -f`. Then import that glb in Blender and `look`. If something is wrong, fix JSON and pack again. Do not round-trip glTF back into `.timbermesh`.
- Dump JSON is already in timbermesh / game space. Do not apply extra X-flips. The glb importer flips X for the viewport only.

A Python helper in `D:\Temp\TimbermeshModel` is fine for large decoded meshes. Write vertices back in the schema the packer accepts.

## Materials

Exact vanilla names (`BaseWood_Brown.Folktails`, `WindowsAtlas.Folktails`, `IrregularPlanks_Brown.Folktails`, `BaseMetal.Folktails`, …). Never write `Something.Folktails.001`. Do not invent new names. `#` on an object name keeps it a separate node on pack (`#Cover.B0`, `#Pane.Chimney0`, `#CogAnimated`).

## Look

After pack, import the glb and follow `.cursor/skills/blender/SKILL.md` (`look`, `shading: material`, backface culling on, front / back / left / right / top / 3/4). Numbers come from dump JSON, not from Blender transforms.

## UV mapping

Do not unwrap. A clipped face is a wrong `uv0` rectangle: chopped board, pale patch, hole, metal trim cut in half. A pale or white face is the same bug. Fix every material, not only the worst one.

The material picture is a collage in one square. `uv0` picks a spot. `(0,0)`–`(1,1)` stretches the whole collage across one face.

Two fixes that still look clipped:

- Any rectangle you invent, even one inside the square.
- Shrinking coordinates yourself for the faction atlas. The game already does `uv * UVScale + UVOffset` in `AutoAtlasingPrefabOptimizer`. Write coordinates against the original picture.

What works is one vanilla face's rectangle, copied unchanged, per face:

- Dump a vanilla mesh that uses the same material with `--decode-vertices`. Read one face's `uv0` and use that exact box.
- Wood (`BaseWood_*`, both factions): `Platform.Full.Folktails` on `BaseWood_Brown.Folktails`. One board is `u 0.7504–0.8128`, `v 0.5001–0.8753`. The next boards on that platform are the same height, stepped across in `u` (`0.8129–0.8753`, `0.8754–0.9378`, `0.9379–0.998`).
- Metal (`BaseMetal.Folktails`): `MetalPlatform3x3.Full.Folktails`. The repeated small plate is `u 0.595–0.656`, `v 0.008–0.242`.
- One face, one rectangle. A wider surface is several faces, each with the next vanilla rectangle.
- Stay on the copied numbers. `0.5001` instead of `0.5000` is already in them so the face does not pick up the neighbor.

Before packing, dump with `--decode-vertices` and check every material. A triangle whose `uv0` runs `0–1`, or whose box is larger than the vanilla face you copied, is still clipped.

Judge the packed texture with Blender `look` / `shading: material`. A clipped face in the viewport is still a JSON UV fix, not an unwrap.

## Winding

The game backface-culls. Keep dump normals. Vanilla Lumber Mill `+X` outer boards have `n.x = +1`. Do not flip a whole hull.
