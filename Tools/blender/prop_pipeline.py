r"""
UnDFight Remake - Reusable 3D Prop Pipeline (Blender 5.2+ bpy)
Imports .glb, .gltf, or .fbx props, cleans hierarchy, joins meshes into Prop_<Name>,
decimates gently if > 6000 tris (preserving UVs), centers pivot at geometric bbox center (0,0,0),
normalizes max bounding box dimension to target_size (meters), extracts embedded textures to PNG,
and exports Unity-ready FBX.

NEVER moves, renames, or deletes files in the source folder. Always copies source files safely.

Usage (headless):
    "D:\Programas SSD\Blender\blender.exe" --background --python "Tools\blender\prop_pipeline.py" -- --all
"""

import argparse
import json
import os
import shutil
import sys
import bpy
from mathutils import Vector

PROJECT_ROOT = r"D:\Programas SSD\Unity\Unity Projects\UnDFight Remake"
SOURCE_COPY_ROOT = os.path.join(PROJECT_ROOT, "Assets", "UnDFight", "Art", "Source", "Props")
OUTPUT_PROPS_ROOT = os.path.join(PROJECT_ROOT, "Assets", "UnDFight", "Art", "Props", "Projectiles")

MAX_TRIANGLES = 6000

PHASE18_4_PROPS = [
    {
        "name": "Doritos",
        "source": r"D:\Tralhas\Models\Props\Meshy_AI_Doritos_Queijo_Nacho_Chips_20261125_texture_fbx\Meshy_AI_Doritos_Queijo_Nacho_Chips_20261125_texture.fbx",
        "extra_textures": [
            (
                r"D:\Tralhas\Models\Props\Meshy_AI_Doritos_Queijo_Nacho_Chips_20261125_texture_fbx\Meshy_AI_Doritos_Queijo_Nacho_Chips_20261125_texture.png",
                "Doritos_BaseColor.png",
            )
        ],
        "target_size": 0.42,
    },
    {
        "name": "StackOfMoney",
        "source": r"D:\Tralhas\Models\Props\low_poly_stack_of_money.glb",
        "extra_textures": [],
        "target_size": 0.48,
    },
    {
        "name": "Mango",
        "source": r"D:\Tralhas\Models\Props\mango.glb",
        "extra_textures": [],
        "target_size": 0.36,
    },
    {
        "name": "SushiRoll",
        "source": r"D:\Tralhas\Models\Props\sushi_roll.glb",
        "extra_textures": [],
        "target_size": 0.36,
    },
]


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def sanitize_filename(text):
    keep = []
    for ch in text:
        if ch.isalnum() or ch in ("_", "-"):
            keep.append(ch)
        else:
            keep.append("_")
    cleaned = "".join(keep).strip("_")
    return cleaned or "Tex"


def copy_source_safely(prop_name, source_path, extra_textures):
    """Copies original files into Assets/UnDFight/Art/Source/Props/<Name>/ without touching originals."""
    dest_dir = os.path.join(SOURCE_COPY_ROOT, prop_name)
    os.makedirs(dest_dir, exist_ok=True)

    src_name = os.path.basename(source_path)
    copied_source = os.path.join(dest_dir, src_name)
    if os.path.abspath(source_path) != os.path.abspath(copied_source):
        shutil.copy2(source_path, copied_source)

    for tex_src, _ in extra_textures:
        if tex_src and os.path.isfile(tex_src):
            tex_dest = os.path.join(dest_dir, os.path.basename(tex_src))
            if os.path.abspath(tex_src) != os.path.abspath(tex_dest):
                shutil.copy2(tex_src, tex_dest)

    return copied_source


def import_source_file(filepath):
    ext = os.path.splitext(filepath)[1].lower()
    if ext in (".glb", ".gltf"):
        bpy.ops.import_scene.gltf(filepath=filepath)
    elif ext == ".fbx":
        bpy.ops.import_scene.fbx(filepath=filepath)
    else:
        raise ValueError(f"Unsupported prop extension '{ext}' for {filepath}")


def count_triangles(mesh_obj):
    mesh_obj.data.calc_loop_triangles()
    return len(mesh_obj.data.loop_triangles)


def save_blender_image_as_png(image, out_path):
    """Saves a packed or external Blender image cleanly as PNG."""
    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    orig_filepath = image.filepath_raw
    orig_format = image.file_format
    try:
        image.filepath_raw = out_path
        image.file_format = "PNG"
        image.save()
    except Exception:
        # Fallback using save_render if direct save fails on generated/packed buffer
        scene = bpy.context.scene
        scene.render.image_settings.file_format = "PNG"
        image.save_render(out_path, scene=scene)
    finally:
        image.filepath_raw = orig_filepath
        image.file_format = orig_format


def find_linked_image_recursive(node_socket, visited=None):
    if visited is None:
        visited = set()
    if not node_socket or not node_socket.is_linked:
        return None
    for link in node_socket.links:
        from_node = link.from_node
        if from_node in visited:
            continue
        visited.add(from_node)
        if from_node.type == "TEX_IMAGE" and from_node.image is not None:
            return from_node.image
        for inp in from_node.inputs:
            img = find_linked_image_recursive(inp, visited)
            if img is not None:
                return img
    return None


def extract_textures_and_material_metadata(prop_name, mesh_obj, textures_dir, extra_textures):
    os.makedirs(textures_dir, exist_ok=True)
    saved_images = {}
    materials_meta = []

    # Copy explicit extra textures first (e.g., Doritos external PNG -> Doritos_BaseColor.png)
    explicit_basecolor = None
    for src_path, dest_name in extra_textures:
        if src_path and os.path.isfile(src_path):
            dest_path = os.path.join(textures_dir, dest_name)
            shutil.copy2(src_path, dest_path)
            if "basecolor" in dest_name.lower() and explicit_basecolor is None:
                explicit_basecolor = dest_name

    slot_count = len(mesh_obj.material_slots)
    for slot_idx, slot in enumerate(mesh_obj.material_slots):
        mat = slot.material
        slot_suffix = "" if slot_count == 1 else f"_Slot{slot_idx}"
        entry = {
            "slotIndex": slot_idx,
            "materialName": mat.name if mat else f"{prop_name}{slot_suffix}",
            "baseColor": [1.0, 1.0, 1.0, 1.0],
            "metallic": 0.0,
            "roughness": 0.72,
            "baseColorTexture": "",
            "normalTexture": "",
            "metallicRoughnessTexture": "",
        }

        if mat and mat.use_nodes and mat.node_tree:
            bsdf = None
            for node in mat.node_tree.nodes:
                if node.type == "BSDF_PRINCIPLED":
                    bsdf = node
                    break

            if bsdf is not None:
                bc_input = bsdf.inputs.get("Base Color")
                if bc_input is not None:
                    val = bc_input.default_value
                    entry["baseColor"] = [float(val[0]), float(val[1]), float(val[2]), float(val[3])]
                    bc_img = find_linked_image_recursive(bc_input)
                    if bc_img is not None:
                        fname = f"{prop_name}{slot_suffix}_BaseColor.png"
                        if bc_img.name not in saved_images:
                            save_blender_image_as_png(bc_img, os.path.join(textures_dir, fname))
                            saved_images[bc_img.name] = fname
                        entry["baseColorTexture"] = saved_images[bc_img.name]

                norm_input = bsdf.inputs.get("Normal")
                if norm_input is not None:
                    norm_img = find_linked_image_recursive(norm_input)
                    if norm_img is not None:
                        fname = f"{prop_name}{slot_suffix}_Normal.png"
                        if norm_img.name not in saved_images:
                            save_blender_image_as_png(norm_img, os.path.join(textures_dir, fname))
                            saved_images[norm_img.name] = fname
                        entry["normalTexture"] = saved_images[norm_img.name]

                met_input = bsdf.inputs.get("Metallic")
                if met_input is not None:
                    entry["metallic"] = float(met_input.default_value)
                    met_img = find_linked_image_recursive(met_input)
                    if met_img is not None:
                        fname = f"{prop_name}{slot_suffix}_MetallicRoughness.png"
                        if met_img.name not in saved_images:
                            save_blender_image_as_png(met_img, os.path.join(textures_dir, fname))
                            saved_images[met_img.name] = fname
                        entry["metallicRoughnessTexture"] = saved_images[met_img.name]

                rough_input = bsdf.inputs.get("Roughness")
                if rough_input is not None:
                    entry["roughness"] = float(rough_input.default_value)
                    if not entry["metallicRoughnessTexture"]:
                        rough_img = find_linked_image_recursive(rough_input)
                        if rough_img is not None:
                            fname = f"{prop_name}{slot_suffix}_Roughness.png"
                            if rough_img.name not in saved_images:
                                save_blender_image_as_png(rough_img, os.path.join(textures_dir, fname))
                                saved_images[rough_img.name] = fname
                            entry["metallicRoughnessTexture"] = saved_images[rough_img.name]

            # Fallback: if no BaseColor image was linked, check any TEX_IMAGE node inside material
            if not entry["baseColorTexture"]:
                for node in mat.node_tree.nodes:
                    if node.type == "TEX_IMAGE" and node.image is not None:
                        img = node.image
                        low = img.name.lower()
                        if "norm" in low or "bump" in low or "rough" in low or "metal" in low:
                            continue
                        fname = f"{prop_name}{slot_suffix}_BaseColor.png"
                        if img.name not in saved_images:
                            save_blender_image_as_png(img, os.path.join(textures_dir, fname))
                            saved_images[img.name] = fname
                        entry["baseColorTexture"] = saved_images[img.name]
                        break

        if not entry["baseColorTexture"] and explicit_basecolor:
            entry["baseColorTexture"] = explicit_basecolor

        materials_meta.append(entry)

    # Extract any remaining packed images in bpy.data.images that weren't captured yet
    for img in bpy.data.images:
        if img.name in saved_images or img.type != "IMAGE":
            continue
        if img.size[0] <= 0 or img.size[1] <= 0:
            continue
        fname = f"{prop_name}_{sanitize_filename(os.path.splitext(img.name)[0])}.png"
        out_path = os.path.join(textures_dir, fname)
        if not os.path.isfile(out_path):
            try:
                save_blender_image_as_png(img, out_path)
                saved_images[img.name] = fname
            except Exception as exc:
                print(f"[prop_pipeline] Warning: could not export image '{img.name}': {exc}")

    return materials_meta


def clean_join_and_normalize(prop_name, target_size):
    """Removes non-mesh objects, bakes transforms into meshes, joins into Prop_<Name>,
    decimates if > MAX_TRIANGLES, centers pivot at geometric bbox center (0,0,0),
    and normalizes largest axis to target_size (meters)."""
    mesh_objs = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    if not mesh_objs:
        raise RuntimeError(f"No mesh objects found after importing {prop_name}")

    # Evaluate modifiers & clear parenting while preserving world transforms
    bpy.ops.object.select_all(action="DESELECT")
    for obj in list(bpy.context.scene.objects):
        if obj.type != "MESH":
            continue
        # Preserve world matrix before clearing parent
        world_mat = obj.matrix_world.copy()
        obj.parent = None
        obj.matrix_world = world_mat
        # Remove Armature modifiers if present
        for mod in list(obj.modifiers):
            if mod.type == "ARMATURE":
                obj.modifiers.remove(mod)

    # Remove non-mesh objects (cameras, lights, armatures, empties)
    for obj in list(bpy.context.scene.objects):
        if obj.type != "MESH":
            bpy.data.objects.remove(obj, do_unlink=True)

    # Make single-user mesh data and apply all transforms on each mesh
    mesh_objs = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    for obj in mesh_objs:
        if obj.data.users > 1:
            obj.data = obj.data.copy()
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    # Join all meshes into one clean object Prop_<Name> (preserving material slots)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in mesh_objs:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = mesh_objs[0]
    if len(mesh_objs) > 1:
        bpy.ops.object.join()

    prop_obj = bpy.context.view_layer.objects.active
    prop_obj.name = f"Prop_{prop_name}"
    prop_obj.data.name = f"Prop_{prop_name}_Mesh"

    # Check triangle count and decimate gently if > MAX_TRIANGLES
    tris_before = count_triangles(prop_obj)
    if tris_before > MAX_TRIANGLES:
        ratio = max(0.05, min(0.98, (MAX_TRIANGLES - 150) / float(tris_before)))
        mod = prop_obj.modifiers.new(name="PropDecimate", type="DECIMATE")
        mod.decimate_type = "COLLAPSE"
        mod.ratio = ratio
        mod.use_collapse_triangulate = False
        bpy.ops.object.select_all(action="DESELECT")
        prop_obj.select_set(True)
        bpy.context.view_layer.objects.active = prop_obj
        bpy.ops.object.modifier_apply(modifier=mod.name)

    tris_after = count_triangles(prop_obj)

    # Compute exact world-space bounding box of vertices
    verts = prop_obj.data.vertices
    if not verts:
        raise RuntimeError(f"Joined mesh for {prop_name} has zero vertices")

    xs = [v.co.x for v in verts]
    ys = [v.co.y for v in verts]
    zs = [v.co.z for v in verts]
    min_v = Vector((min(xs), min(ys), min(zs)))
    max_v = Vector((max(xs), max(ys), max(zs)))
    center = (min_v + max_v) * 0.5
    dims = max_v - min_v
    max_axis = max(dims.x, dims.y, dims.z)
    if max_axis <= 1e-6:
        raise RuntimeError(f"Degenerate bounding box for {prop_name}: {dims}")

    scale_factor = float(target_size) / max_axis

    # Recenter vertices around (0,0,0) and scale uniformly to target_size
    for v in verts:
        v.co = (v.co - center) * scale_factor

    prop_obj.data.update()
    prop_obj.location = (0.0, 0.0, 0.0)
    prop_obj.rotation_euler = (0.0, 0.0, 0.0)
    prop_obj.scale = (1.0, 1.0, 1.0)

    # Verify final bounds
    xs2 = [v.co.x for v in prop_obj.data.vertices]
    ys2 = [v.co.y for v in prop_obj.data.vertices]
    zs2 = [v.co.z for v in prop_obj.data.vertices]
    final_min = Vector((min(xs2), min(ys2), min(zs2)))
    final_max = Vector((max(xs2), max(ys2), max(zs2)))
    final_dims = final_max - final_min
    final_center = (final_min + final_max) * 0.5

    return prop_obj, {
        "trisBefore": tris_before,
        "trisAfter": tris_after,
        "finalDims": [round(final_dims.x, 4), round(final_dims.y, 4), round(final_dims.z, 4)],
        "finalCenter": [round(final_center.x, 5), round(final_center.y, 5), round(final_center.z, 5)],
        "materialSlots": len(prop_obj.material_slots),
        "hasUVs": len(prop_obj.data.uv_layers) > 0,
    }


def export_prop_fbx(prop_obj, out_fbx_path):
    os.makedirs(os.path.dirname(out_fbx_path), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    prop_obj.select_set(True)
    bpy.context.view_layer.objects.active = prop_obj

    bpy.ops.export_scene.fbx(
        filepath=out_fbx_path,
        use_selection=True,
        object_types={"MESH"},
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        bake_space_transform=True,
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        add_leaf_bones=False,
        bake_anim=False,
        path_mode="AUTO",
        embed_textures=False,
    )


def process_prop(prop_name, source_path, target_size, extra_textures=None, copy_source=True):
    extra_textures = extra_textures or []
    if not os.path.isfile(source_path):
        raise FileNotFoundError(f"Prop source file not found: {source_path}")

    clear_scene()

    import_path = copy_source_safely(prop_name, source_path, extra_textures) if copy_source else source_path
    import_source_file(import_path)

    prop_obj, stats = clean_join_and_normalize(prop_name, target_size)

    out_dir = os.path.join(OUTPUT_PROPS_ROOT, prop_name)
    textures_dir = os.path.join(out_dir, "Textures")
    out_fbx = os.path.join(out_dir, f"Prop_{prop_name}.fbx")

    materials_meta = extract_textures_and_material_metadata(prop_name, prop_obj, textures_dir, extra_textures)
    export_prop_fbx(prop_obj, out_fbx)

    manifest = {
        "name": prop_name,
        "fbx": f"Prop_{prop_name}.fbx",
        "targetSizeMeters": target_size,
        "stats": stats,
        "materials": materials_meta,
    }
    manifest_path = os.path.join(out_dir, "prop_manifest.json")
    with open(manifest_path, "w", encoding="utf-8") as f:
        json.dump(manifest, f, indent=2)

    print(
        f"[prop_pipeline] OK {prop_name}: tris {stats['trisBefore']}->{stats['trisAfter']}, "
        f"dims={stats['finalDims']}, center={stats['finalCenter']}, "
        f"slots={stats['materialSlots']}, hasUVs={stats['hasUVs']}, "
        f"materials={len(materials_meta)} -> {out_fbx}"
    )
    return manifest


def run_phase18_4_props():
    results = []
    for spec in PHASE18_4_PROPS:
        res = process_prop(
            prop_name=spec["name"],
            source_path=spec["source"],
            target_size=spec["target_size"],
            extra_textures=spec["extra_textures"],
            copy_source=True,
        )
        results.append(res)
    return results


def parse_cli_args():
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    else:
        argv = []
    parser = argparse.ArgumentParser(description="UnDFight 3D Prop Pipeline")
    parser.add_argument("--all", action="store_true", help="Process all Phase 18.4 projectile props")
    parser.add_argument("--name", type=str, help="Single prop name")
    parser.add_argument("--source", type=str, help="Path to source .glb/.gltf/.fbx")
    parser.add_argument("--size", type=float, default=0.40, help="Target max bbox dimension in meters")
    return parser.parse_args(argv)


if __name__ == "__main__":
    args = parse_cli_args()
    if args.name and args.source:
        process_prop(args.name, args.source, args.size)
    else:
        run_phase18_4_props()
