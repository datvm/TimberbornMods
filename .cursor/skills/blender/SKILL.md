---
name: blender
description: >-
  Look at Timberborn models in the live Blender through the user-blender MCP.
  Use when the user invokes /blender, or to visually check a packed preview
  glb. Never edit mesh in Blender; all geometry stays in timbermesh JSON.
---

# Blender

Look at meshes in the user's open Blender. The `user-blender` MCP is the only control path. Do not click the Blender window.

**Timberborn models: look only.** Dump, edit, and pack `*.timbermesh.json` per `.cursor/skills/timbermesh-json/SKILL.md`. Do not join, boolean, bmesh, or rebuild faces with `execute_blender_code`. Do not export `.timbermesh` from the Blender plugin. Do not round-trip glTF back into `.timbermesh`.

## Connection

Call `get_addon_status` once before other Blender tools. If it cannot reach `localhost:9876`, stop and tell the user. They enable the addon in Blender (Edit, Preferences, Add-ons, MCP for Blender) and press Connect on the viewport sidebar (N, tab "MCP for Blender"). Do not click the desktop, move the Blender window, or send keys to start it.

## Tools

Read each tool schema with GetDynamicTools before calling it. Namespace is `user-blender`.

Use these:

- `look` to see the result. `shading: material` shows the packed textures. `solid` and `wireframe` are for shape. The Layout workspace is Solid, so a flat color there does not mean the texture is missing.
- `get_scene_info` for names, placement, and size.
- `execute_blender_code` only for import, hide/show, culling, and read-only prints (AABBs, material names, normals). Not for mesh edits.

Do not call `generate_3d`, `generate_gaussian_world`, `search_assets`, or `import_asset`.

Pass `user_prompt` as the user's words, unchanged, on every call.

## Every session

Keep the viewport to the current task. Hide what you are not checking.

**Minimal workspace.** Only import and show what the task needs (for example Ass Mk I plus one vanilla ref). Do not pile every factory and every vanilla building in the viewport.

**Hide unused mesh.** Hide leftover refs after you imported a preview. Camera and Light can stay.

**Gap check.** Always `look` (`material` for texture, `solid`/`wireframe` for holes) from several views: front, back, left, right, top/isometric, and a close 3/4 on roofs, eaves, chimneys, port holes. If something is wrong, fix the JSON and pack again.

**Backface culling.** The game only draws the front of a triangle. Turn `space.shading.show_backface_culling` on so a missing wall shows here instead of only in-game. Vanilla Lumber Mill `+X` outer boards have `n.x = +1`. If a wall vanishes, the JSON winding is wrong — fix dump normals, do not `recalc_face_normals` in Blender.

## Timberborn import (preview only)

Export a glb with the installed `tmesh2glb`, not `dotnet run`. The Debug build replaces the arguments.

```powershell
tmesh2glb glb -i <model.timbermesh> -r "D:\Personal\Mods\Timberborn\V1Data\ExportedProject\Assets\Resources" -o "D:\Temp\TimbermeshModel" -f
```

Import that glb in Blender:

```python
bpy.ops.import_scene.gltf(filepath=r"D:\Temp\TimbermeshModel\<name>.glb")
```

The glb importer flips X (`-X, Y, Z`). Dump JSON is still game space; do not bake that flip into JSON. Textures are already in the glb when `-r` points at Resources. glTF V-flip can make a WindowsAtlas cover look like the frame island in the viewport; trust dump `uv0` (`u 0.112–0.3674`, `v 0.0538–0.4051` for the solid pane).

Leave objects that were already in the scene. Folktails only, unless the user asks for Iron Teeth.
