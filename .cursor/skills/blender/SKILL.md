---
name: blender
description: >-
  Drive the live Blender session through the user-blender MCP. Use when the
  user invokes /blender, or asks to import, view, measure, or edit a
  Timberborn model in Blender. Never drive Blender with desktop clicks.
---

# Blender

Edit and inspect meshes in the user's open Blender. The `user-blender` MCP is the only control path.

## Connection

Call `get_addon_status` once before other Blender tools. If it cannot reach `localhost:9876`, stop and tell the user. They enable the addon in Blender (Edit, Preferences, Add-ons, MCP for Blender) and press Connect on the viewport sidebar (N, tab "MCP for Blender"). Do not click the desktop, move the Blender window, or send keys to start it.

## Tools

Read each tool schema with GetDynamicTools before calling it. Namespace is `user-blender`.

Use these:

- `execute_blender_code` for import, measure, and edits. Print the numbers you need. Work in small steps.
- `get_scene_info` for names, placement, and size.
- `look` to see the result. `shading: material` shows the packed textures. `solid` and `wireframe` are for shape. The Layout workspace is Solid, so a flat color there does not mean the texture is missing.

Do not call `generate_3d`, `generate_gaussian_world`, `search_assets`, or `import_asset`.

Pass `user_prompt` as the user's words, unchanged, on every call.

## Timberborn import

Export with the installed `tmesh2glb`, not `dotnet run`. The Debug build replaces the arguments.

```powershell
tmesh2glb glb -i <model.timbermesh> -r "D:\Personal\Mods\Timberborn\V1Data\ExportedProject\Assets\Resources" -o "D:\Temp\TimbermeshModel" -f
```

Import that glb in Blender:

```python
bpy.ops.import_scene.gltf(filepath=r"D:\Temp\TimbermeshModel\<name>.glb")
```

The exporter flips X (`-X, Y, Z`). Check a known building before trusting a later Timbermesh export. Textures are already in the glb when `-r` points at Resources.

Leave objects that were already in the scene. Folktails only, unless the user asks for Iron Teeth.

## Edits

Change the mesh with `execute_blender_code`, then `look`. Do not edit `.timbermesh.json` on a `/blender` task.

Wood and metal UVs stay on one copied vanilla rectangle per face. Do not unwrap.

- Wood boards: `u` 0.7504–0.8128, then 0.8129–0.8753, 0.8754–0.9378, 0.9379–0.998, `v` 0.5001–0.8753.
- Metal plate: `u` 0.595–0.656, `v` 0.008–0.242.

Write the game file with the Timbermesh Blender plugin's export operator. Do not invent a glTF round-trip back into `.timbermesh`.
