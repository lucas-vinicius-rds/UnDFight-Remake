r"""
UnDFight Remake - Procedural Christmas 3D Assets Generator (Blender 5.2+ bpy)
Generates stylized, UV-unwrapped, multi-material Unity-ready FBXs in
Assets/UnDFight/Art/Props/Christmas/:
  - Prop_SantaHat.fbx       (<= 1500 tris, inner diameter ~0.22 m, pivot at head-fit base center)
  - Prop_ChristmasTree.fbx  (<= 4500 tris, height ~3.4 m, pivot at trunk base center y=0)
  - Prop_ChristmasGift.fbx  (<= 1200 tris, side ~0.44 m, pivot at base center y=0)

Usage (headless):
    "D:\Programas SSD\Blender\blender.exe" --background --python "Tools\blender\christmas_assets_generator.py"
"""

import json
import math
import os
from pathlib import Path

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector


def detect_repo_root():
    """Auto-detect repository root without hardcoded paths."""
    candidates = []
    if "__file__" in globals():
        script_path = Path(__file__).resolve()
        candidates.extend([script_path.parent, *script_path.parents])
    cwd = Path.cwd().resolve()
    candidates.extend([cwd, *cwd.parents])

    seen = set()
    for cand in candidates:
        cand_str = str(cand)
        if cand_str in seen:
            continue
        seen.add(cand_str)
        if (cand / "Assets" / "UnDFight").is_dir() and (cand / "Tools").is_dir():
            return cand_str

    raise RuntimeError("Could not detect UnDFight Remake repository root directory.")


REPO_ROOT = detect_repo_root()
OUTPUT_DIR = os.path.join(REPO_ROOT, "Assets", "UnDFight", "Art", "Props", "Christmas")


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def get_or_create_material(name, base_color=(0.8, 0.8, 0.8, 1.0), roughness=0.6, metallic=0.0, emission=None):
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = None
    for node in mat.node_tree.nodes:
        if node.type == "BSDF_PRINCIPLED":
            bsdf = node
            break
    if bsdf is not None:
        if "Base Color" in bsdf.inputs:
            bsdf.inputs["Base Color"].default_value = base_color
        if "Roughness" in bsdf.inputs:
            bsdf.inputs["Roughness"].default_value = roughness
        if "Metallic" in bsdf.inputs:
            bsdf.inputs["Metallic"].default_value = metallic
        if emission is not None and "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = emission
            if "Emission Strength" in bsdf.inputs:
                bsdf.inputs["Emission Strength"].default_value = 2.0
    return mat


def create_mesh_object(name, bm, material, smooth=True):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()

    for poly in mesh.polygons:
        poly.use_smooth = smooth

    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    obj.data.materials.append(material)
    return obj


def join_and_finalize_object(target_name, part_objects, material_order):
    """Joins mesh parts into a single object with ordered material slots, clean UVs, and outward normals."""
    bpy.ops.object.select_all(action="DESELECT")
    for obj in part_objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = part_objects[0]
    if len(part_objects) > 1:
        bpy.ops.object.join()

    final_obj = bpy.context.view_layer.objects.active
    final_obj.name = target_name
    final_obj.data.name = f"{target_name}_Mesh"

    # Reorder material slots to match deterministic material_order without losing polygon assignments
    existing_mats = list(final_obj.data.materials)
    remap = {}
    for old_idx, mat in enumerate(existing_mats):
        if mat and mat.name in material_order:
            remap[old_idx] = material_order.index(mat.name)

    if len(existing_mats) == len(material_order) and len(remap) == len(existing_mats):
        # Remap polygon material indices, then rewrite slots in exact order
        poly_targets = [remap[p.material_index] for p in final_obj.data.polygons]
        ordered_mats = [bpy.data.materials[m_name] for m_name in material_order]
        final_obj.data.materials.clear()
        for m in ordered_mats:
            final_obj.data.materials.append(m)
        for p, new_idx in zip(final_obj.data.polygons, poly_targets):
            p.material_index = new_idx

    # Ensure single UV layer & clean non-overlapping Smart UV Project unwrap
    while len(final_obj.data.uv_layers) > 1:
        final_obj.data.uv_layers.remove(final_obj.data.uv_layers[-1])
    if len(final_obj.data.uv_layers) == 0:
        final_obj.data.uv_layers.new(name="UVMap")

    bpy.ops.object.select_all(action="DESELECT")
    final_obj.select_set(True)
    bpy.context.view_layer.objects.active = final_obj
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    # Recalc normals cleanly via bmesh
    bm = bmesh.new()
    bm.from_mesh(final_obj.data)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(final_obj.data)
    bm.free()

    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66.0), island_margin=0.02, correct_aspect=True)
    bpy.ops.object.mode_set(mode="OBJECT")

    final_obj.location = (0.0, 0.0, 0.0)
    final_obj.rotation_euler = (0.0, 0.0, 0.0)
    final_obj.scale = (1.0, 1.0, 1.0)
    final_obj.data.update()
    return final_obj


def count_tris(obj):
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)


def get_bounds_summary(obj):
    xs = [v.co.x for v in obj.data.vertices]
    ys = [v.co.y for v in obj.data.vertices]
    zs = [v.co.z for v in obj.data.vertices]
    return {
        "min": [round(min(xs), 4), round(min(ys), 4), round(min(zs), 4)],
        "max": [round(max(xs), 4), round(max(ys), 4), round(max(zs), 4)],
        "size": [round(max(xs) - min(xs), 4), round(max(ys) - min(ys), 4), round(max(zs) - min(zs), 4)],
    }


def export_fbx(obj, filename, include_children=False):
    os.makedirs(OUTPUT_DIR, exist_ok=True)
    out_path = os.path.join(OUTPUT_DIR, filename)

    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    object_types = {"MESH"}
    if include_children:
        object_types = {"EMPTY", "MESH"}
        for child in obj.children_recursive:
            child.select_set(True)
    bpy.context.view_layer.objects.active = obj

    bpy.ops.export_scene.fbx(
        filepath=out_path,
        use_selection=True,
        object_types=object_types,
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
    return out_path


# ---------------------------------------------------------------------------
# 1. Prop_SantaHat.fbx (<= 1500 tris, classic upright cone, 2 separate child meshes)
# ---------------------------------------------------------------------------
def build_santa_hat():
    clear_scene()
    mat_red = get_or_create_material("Mat_SantaHat_Red", (0.84, 0.12, 0.14, 1.0), roughness=0.86)
    mat_white = get_or_create_material("Mat_SantaHat_White", (0.96, 0.96, 0.97, 1.0), roughness=0.86)

    # A) Classic red upright cone (SantaHat_Cone, Mat_SantaHat_Red only)
    # Virtually straight symmetrical cone rising from base z=0.018 to tip z=0.198
    # with only a subtle 2-3 deg organic curve near the very tip.
    bm_cone = bmesh.new()
    cone_radial = 20
    cone_spine = [
        (Vector((0.000, 0.000, 0.018)), 0.112),
        (Vector((0.000, 0.000, 0.064)), 0.090),
        (Vector((0.000, 0.000, 0.112)), 0.065),
        (Vector((0.001, 0.000, 0.158)), 0.039),
        (Vector((0.005, 0.000, 0.198)), 0.014),
    ]

    cone_rings = []
    for idx, (c_pos, rad) in enumerate(cone_spine):
        if idx == 0:
            tangent = Vector((0.0, 0.0, 1.0))
        elif idx == len(cone_spine) - 1:
            tangent = (cone_spine[idx][0] - cone_spine[idx - 1][0]).normalized()
        else:
            tangent = (cone_spine[idx + 1][0] - cone_spine[idx - 1][0]).normalized()

        ref = Vector((0.0, 1.0, 0.0))
        binorm = tangent.cross(ref).normalized()
        norm = binorm.cross(tangent).normalized()

        ring = []
        for ir in range(cone_radial):
            ang = 2.0 * math.pi * ir / cone_radial
            offset = (norm * math.cos(ang) + binorm * math.sin(ang)) * rad
            ring.append(bm_cone.verts.new(c_pos + offset))
        cone_rings.append(ring)

    for ir_idx in range(len(cone_rings) - 1):
        r0 = cone_rings[ir_idx]
        r1 = cone_rings[ir_idx + 1]
        for ir in range(cone_radial):
            ir_next = (ir + 1) % cone_radial
            bm_cone.faces.new((r0[ir], r0[ir_next], r1[ir_next], r1[ir]))

    # Recessed inner bottom cap and tip cap inside pompom
    bottom_center = bm_cone.verts.new((0.0, 0.0, 0.042))
    for ir in range(cone_radial):
        ir_next = (ir + 1) % cone_radial
        bm_cone.faces.new((cone_rings[0][ir_next], cone_rings[0][ir], bottom_center))

    tip_center = bm_cone.verts.new((0.006, 0.0, 0.205))
    last_ring = cone_rings[-1]
    for ir in range(cone_radial):
        ir_next = (ir + 1) % cone_radial
        bm_cone.faces.new((last_ring[ir], last_ring[ir_next], tip_center))

    cone_raw = create_mesh_object("SantaHat_Cone_Raw", bm_cone, mat_red, smooth=True)
    cone_obj = join_and_finalize_object("SantaHat_Cone", [cone_raw], ["Mat_SantaHat_Red"])

    # B) White fluffy brim + pompom (SantaHat_Trim, Mat_SantaHat_White only)
    # Brim: inner diameter ~0.21 m (r_inner=0.105 m), radial thickness ~0.022 m (r_outer=0.127 m), height ~0.045 m
    bm_brim = bmesh.new()
    seg_u = 22
    seg_v = 8
    major_r = 0.116
    minor_rx = 0.011
    minor_rz = 0.0225
    brim_rings = []
    for iu in range(seg_u):
        theta = 2.0 * math.pi * iu / seg_u
        fluff = 1.0 + 0.032 * math.sin(8.0 * theta) + 0.018 * math.cos(12.0 * theta)
        cos_t = math.cos(theta)
        sin_t = math.sin(theta)
        ring = []
        for iv in range(seg_v):
            phi = 2.0 * math.pi * iv / seg_v
            r_local = major_r + minor_rx * fluff * math.cos(phi)
            z_local = 0.018 + minor_rz * fluff * math.sin(phi)
            ring.append(bm_brim.verts.new((r_local * cos_t, r_local * sin_t, z_local)))
        brim_rings.append(ring)

    for iu in range(seg_u):
        iu_next = (iu + 1) % seg_u
        for iv in range(seg_v):
            iv_next = (iv + 1) % seg_v
            v00 = brim_rings[iu][iv]
            v10 = brim_rings[iu_next][iv]
            v11 = brim_rings[iu_next][iv_next]
            v01 = brim_rings[iu][iv_next]
            bm_brim.faces.new((v00, v10, v11, v01))

    brim_raw = create_mesh_object("SantaHat_Brim_Raw", bm_brim, mat_white, smooth=True)

    # Pompom: ~0.030 m radius centered on top of cone tip -> total hat height ~0.24 m
    bm_pom = bmesh.new()
    bmesh.ops.create_icosphere(bm_pom, subdivisions=2, radius=0.030)
    for v in bm_pom.verts:
        fluff_s = 1.0 + 0.07 * math.sin(v.co.x * 110.0) * math.cos(v.co.y * 110.0)
        v.co *= fluff_s
        v.co += Vector((0.006, 0.0, 0.206))
    pom_raw = create_mesh_object("SantaHat_Pompom_Raw", bm_pom, mat_white, smooth=True)

    trim_obj = join_and_finalize_object("SantaHat_Trim", [brim_raw, pom_raw], ["Mat_SantaHat_White"])

    # Parent both clean single-material meshes under Empty root Prop_SantaHat at (0, 0, 0)
    root_empty = bpy.data.objects.new("Prop_SantaHat", None)
    bpy.context.scene.collection.objects.link(root_empty)
    root_empty.location = (0.0, 0.0, 0.0)
    root_empty.rotation_euler = (0.0, 0.0, 0.0)
    root_empty.scale = (1.0, 1.0, 1.0)

    cone_obj.parent = root_empty
    trim_obj.parent = root_empty

    total_tris = count_tris(cone_obj) + count_tris(trim_obj)
    if total_tris > 1500:
        raise RuntimeError(f"Prop_SantaHat exceeded 1500 tris: {total_tris}")

    all_verts = [v.co for o in (cone_obj, trim_obj) for v in o.data.vertices]
    xs = [p.x for p in all_verts]
    ys = [p.y for p in all_verts]
    zs = [p.z for p in all_verts]
    bounds = {
        "min": [round(min(xs), 4), round(min(ys), 4), round(min(zs), 4)],
        "max": [round(max(xs), 4), round(max(ys), 4), round(max(zs), 4)],
        "size": [round(max(xs) - min(xs), 4), round(max(ys) - min(ys), 4), round(max(zs) - min(zs), 4)],
    }

    fbx_path = export_fbx(root_empty, "Prop_SantaHat.fbx", include_children=True)
    return {
        "name": "Prop_SantaHat",
        "fbx": fbx_path,
        "tris": total_tris,
        "children": ["SantaHat_Cone", "SantaHat_Trim"],
        "materials": ["Mat_SantaHat_Red", "Mat_SantaHat_White"],
        "bounds": bounds,
        "hasUVs": len(cone_obj.data.uv_layers) > 0 and len(trim_obj.data.uv_layers) > 0,
    }


# ---------------------------------------------------------------------------
# 2. Prop_ChristmasTree.fbx (<= 4500 tris, height ~3.4 m, pivot at base y=0)
# ---------------------------------------------------------------------------
def build_christmas_tree():
    clear_scene()
    mat_trunk = get_or_create_material("Mat_Tree_Trunk", (0.28, 0.16, 0.08, 1.0), roughness=0.88)
    mat_foliage = get_or_create_material("Mat_Tree_Foliage", (0.06, 0.30, 0.11, 1.0), roughness=0.82)
    mat_orn_red = get_or_create_material("Mat_Tree_OrnamentRed", (0.82, 0.07, 0.09, 1.0), roughness=0.22, metallic=0.65)
    mat_orn_gold = get_or_create_material("Mat_Tree_OrnamentGold", (0.92, 0.72, 0.18, 1.0), roughness=0.20, metallic=0.80)
    mat_orn_blue = get_or_create_material("Mat_Tree_OrnamentBlue", (0.12, 0.34, 0.60, 1.0), roughness=0.22, metallic=0.65)
    mat_star = get_or_create_material(
        "Mat_Tree_StarGlow",
        (1.0, 0.85, 0.25, 1.0),
        roughness=0.25,
        metallic=0.5,
        emission=(1.0, 0.80, 0.22, 1.0),
    )

    parts = []

    # A) Base stand + trunk (z = 0.00 to 1.60)
    bm_trunk = bmesh.new()
    # Octagonal wooden base stand / planter at z = 0 .. 0.32
    bmesh.ops.create_cone(
        bm_trunk,
        cap_ends=True,
        cap_tris=False,
        segments=10,
        radius1=0.34,
        radius2=0.40,
        depth=0.28,
        matrix=Matrix.Translation((0.0, 0.0, 0.14)),
    )
    # Stand rim
    bmesh.ops.create_cone(
        bm_trunk,
        cap_ends=True,
        cap_tris=False,
        segments=10,
        radius1=0.42,
        radius2=0.42,
        depth=0.05,
        matrix=Matrix.Translation((0.0, 0.0, 0.295)),
    )
    # Trunk shaft
    bmesh.ops.create_cone(
        bm_trunk,
        cap_ends=True,
        cap_tris=False,
        segments=10,
        radius1=0.14,
        radius2=0.08,
        depth=1.50,
        matrix=Matrix.Translation((0.0, 0.0, 0.82)),
    )
    parts.append(create_mesh_object("Tree_Trunk", bm_trunk, mat_trunk, smooth=False))

    # B) 5 irregular pine cone tiers (z = 0.56 .. 3.08)
    tiers = [
        (0.56, 1.44, 1.06, 0.42),
        (1.12, 1.94, 0.88, 0.34),
        (1.64, 2.38, 0.70, 0.25),
        (2.10, 2.76, 0.52, 0.16),
        (2.50, 3.08, 0.34, 0.03),
    ]

    def tree_outer_radius_at(z_val):
        best_r = 0.08
        for zb, zt, rb, rt in tiers:
            if zb <= z_val <= zt:
                t = (z_val - zb) / (zt - zb)
                r = rb * (1.0 - t) + rt * t
                if r > best_r:
                    best_r = r
        return best_r

    bm_foliage = bmesh.new()
    segs = 18
    for tier_idx, (zb, zt, rb, rt) in enumerate(tiers):
        z_mid = zb + (zt - zb) * 0.48
        r_mid = rb * 0.58 + rt * 0.42
        phase = tier_idx * 0.75

        ring_bot = []
        ring_mid = []
        ring_top = []
        for s in range(segs):
            ang = 2.0 * math.pi * s / segs
            # Irregular bough scallop
            radial_wave = 1.0 + 0.09 * math.sin(6.0 * ang + phase) + 0.04 * math.cos(3.0 * ang - phase)
            z_wave = 0.035 * (1.0 - tier_idx * 0.12) * math.sin(6.0 * ang + phase)

            rb_i = rb * radial_wave
            rm_i = r_mid * (1.0 + 0.045 * math.sin(6.0 * ang + phase))
            rt_i = rt

            ring_bot.append(bm_foliage.verts.new((rb_i * math.cos(ang), rb_i * math.sin(ang), zb + z_wave)))
            ring_mid.append(bm_foliage.verts.new((rm_i * math.cos(ang), rm_i * math.sin(ang), z_mid + z_wave * 0.4)))
            ring_top.append(bm_foliage.verts.new((rt_i * math.cos(ang), rt_i * math.sin(ang), zt)))

        for s in range(segs):
            sn = (s + 1) % segs
            bm_foliage.faces.new((ring_bot[s], ring_bot[sn], ring_mid[sn], ring_mid[s]))
            bm_foliage.faces.new((ring_mid[s], ring_mid[sn], ring_top[sn], ring_top[s]))

        # Close bottom and top caps cleanly
        c_bot = bm_foliage.verts.new((0.0, 0.0, zb + 0.04))
        c_top = bm_foliage.verts.new((0.0, 0.0, zt + 0.015))
        for s in range(segs):
            sn = (s + 1) % segs
            bm_foliage.faces.new((ring_bot[sn], ring_bot[s], c_bot))
            bm_foliage.faces.new((ring_top[s], ring_top[sn], c_top))

    parts.append(create_mesh_object("Tree_Foliage", bm_foliage, mat_foliage, smooth=False))

    # C) Subtle spiral garland/ribbon (Mat_Tree_OrnamentGold)
    bm_garland = bmesh.new()
    garland_steps = 44
    garland_sides = 6
    garland_r = 0.022
    garland_rings = []
    for i in range(garland_steps + 1):
        t = i / float(garland_steps)
        z = 0.72 + t * (2.82 - 0.72)
        ang = t * 2.85 * 2.0 * math.pi
        r_surf = tree_outer_radius_at(z) + 0.032
        # Gentle swag between anchor points
        z_swag = z - 0.028 * abs(math.sin(ang * 3.0))
        center = Vector((r_surf * math.cos(ang), r_surf * math.sin(ang), z_swag))

        # Approximate tangent
        t2 = min(1.0, t + 0.01)
        z2 = 0.72 + t2 * (2.82 - 0.72)
        ang2 = t2 * 2.85 * 2.0 * math.pi
        r2 = tree_outer_radius_at(z2) + 0.032
        p2 = Vector((r2 * math.cos(ang2), r2 * math.sin(ang2), z2))
        tang = (p2 - center)
        if tang.length < 1e-5:
            tang = Vector((-math.sin(ang), math.cos(ang), 0.25))
        tang.normalize()
        up = Vector((0.0, 0.0, 1.0))
        binorm = tang.cross(up).normalized()
        norm = binorm.cross(tang).normalized()

        ring = []
        for gs in range(garland_sides):
            ga = 2.0 * math.pi * gs / garland_sides
            pt = center + (norm * math.cos(ga) + binorm * math.sin(ga)) * garland_r
            ring.append(bm_garland.verts.new(pt))
        garland_rings.append(ring)

    for i in range(len(garland_rings) - 1):
        r0 = garland_rings[i]
        r1 = garland_rings[i + 1]
        for gs in range(garland_sides):
            gs_n = (gs + 1) % garland_sides
            bm_garland.faces.new((r0[gs], r0[gs_n], r1[gs_n], r1[gs]))

    parts.append(create_mesh_object("Tree_Garland", bm_garland, mat_orn_gold, smooth=True))

    # D) Spherical ornaments distributed around the 5 tiers
    bm_red = bmesh.new()
    bm_gold = bmesh.new()
    bm_blue = bmesh.new()
    orn_bms = [bm_red, bm_gold, bm_blue]

    ornament_heights = [
        (0.76, 8, 0.068),
        (1.28, 7, 0.062),
        (1.78, 5, 0.056),
        (2.24, 4, 0.050),
        (2.64, 3, 0.044),
    ]
    orn_idx = 0
    for tier_row, (z_base, count, orn_rad) in enumerate(ornament_heights):
        for k in range(count):
            ang = 2.0 * math.pi * (k + 0.35 * tier_row) / count
            z_o = z_base + 0.08 * math.sin(k * 1.7 + tier_row)
            r_o = tree_outer_radius_at(z_o) + orn_rad * 0.55
            pos = Vector((r_o * math.cos(ang), r_o * math.sin(ang), z_o))
            target_bm = orn_bms[orn_idx % 3]
            orn_idx += 1
            bmesh.ops.create_icosphere(
                target_bm,
                subdivisions=2,
                radius=orn_rad,
                matrix=Matrix.Translation(pos),
            )

    parts.append(create_mesh_object("Tree_OrnRed", bm_red, mat_orn_red, smooth=True))
    parts.append(create_mesh_object("Tree_OrnGold", bm_gold, mat_orn_gold, smooth=True))
    parts.append(create_mesh_object("Tree_OrnBlue", bm_blue, mat_orn_blue, smooth=True))

    # E) 3D 5-pointed star at top (center z = 3.21, top tip z = 3.42 -> ~3.4 m height)
    bm_star = bmesh.new()
    star_center = Vector((0.0, 0.0, 3.21))
    outer_r = 0.21
    inner_r = 0.088
    depth_y = 0.055

    ring_verts = []
    for i in range(10):
        ang = math.pi * 0.5 + i * (math.pi / 5.0)
        r = outer_r if (i % 2 == 0) else inner_r
        ring_verts.append(bm_star.verts.new(star_center + Vector((r * math.cos(ang), 0.0, r * math.sin(ang)))))

    v_front = bm_star.verts.new(star_center + Vector((0.0, -depth_y, 0.0)))
    v_back = bm_star.verts.new(star_center + Vector((0.0, depth_y, 0.0)))

    for i in range(10):
        i_next = (i + 1) % 10
        bm_star.faces.new((ring_verts[i], ring_verts[i_next], v_front))
        bm_star.faces.new((ring_verts[i_next], ring_verts[i], v_back))

    parts.append(create_mesh_object("Tree_Star", bm_star, mat_star, smooth=False))

    tree_obj = join_and_finalize_object(
        "Prop_ChristmasTree",
        parts,
        [
            "Mat_Tree_Trunk",
            "Mat_Tree_Foliage",
            "Mat_Tree_OrnamentRed",
            "Mat_Tree_OrnamentGold",
            "Mat_Tree_OrnamentBlue",
            "Mat_Tree_StarGlow",
        ],
    )
    tris = count_tris(tree_obj)
    if tris > 4500:
        raise RuntimeError(f"Prop_ChristmasTree exceeded 4500 tris: {tris}")

    fbx_path = export_fbx(tree_obj, "Prop_ChristmasTree.fbx")
    return {
        "name": "Prop_ChristmasTree",
        "fbx": fbx_path,
        "tris": tris,
        "materials": [m.name for m in tree_obj.data.materials],
        "bounds": get_bounds_summary(tree_obj),
        "hasUVs": len(tree_obj.data.uv_layers) > 0,
    }


# ---------------------------------------------------------------------------
# 3. Prop_ChristmasGift.fbx (<= 1200 tris, side ~0.44 m, pivot at base y=0)
# ---------------------------------------------------------------------------
def _add_beveled_box(bm, center, size_xyz, bevel_width=0.008):
    sx, sy, sz = size_xyz
    ret = bmesh.ops.create_cube(bm, size=1.0)
    verts = ret["verts"]
    for v in verts:
        v.co.x = v.co.x * sx + center[0]
        v.co.y = v.co.y * sy + center[1]
        v.co.z = v.co.z * sz + center[2]
    edges = list({e for v in verts for e in v.link_edges})
    if bevel_width > 0.0:
        bmesh.ops.bevel(bm, geom=edges, offset=bevel_width, segments=1, affect="EDGES")


def _add_bow_loop(bm, center, yaw_rad, loop_len=0.105, loop_height=0.055, ribbon_w=0.044, ribbon_t=0.009):
    """Creates a clean closed curved bow loop extending along +X in local space rotated by yaw_rad."""
    steps = 10
    rot_m = Matrix.Rotation(yaw_rad, 4, "Z")
    rings = []
    for i in range(steps):
        t = i / float(steps)
        ang = 2.0 * math.pi * t
        # Teardrop / ribbon loop profile in XZ plane
        lx = 0.012 + loop_len * (0.5 - 0.5 * math.cos(ang))
        lz = loop_height * (0.5 + 0.5 * math.sin(ang)) * (0.45 + 0.55 * (lx / max(loop_len, 1e-4)))

        # Compute loop tangent in XZ
        ang_next = 2.0 * math.pi * ((i + 0.1) / float(steps))
        lx2 = 0.012 + loop_len * (0.5 - 0.5 * math.cos(ang_next))
        lz2 = loop_height * (0.5 + 0.5 * math.sin(ang_next)) * (0.45 + 0.55 * (lx2 / max(loop_len, 1e-4)))
        tang = Vector((lx2 - lx, 0.0, lz2 - lz)).normalized()
        side_y = Vector((0.0, 1.0, 0.0))
        norm_xz = side_y.cross(tang).normalized()

        hw = ribbon_w * (0.55 + 0.45 * (lx / max(loop_len, 1e-4))) * 0.5
        ht = ribbon_t * 0.5
        corners = [
            Vector((lx, -hw, lz)) - norm_xz * ht,
            Vector((lx, hw, lz)) - norm_xz * ht,
            Vector((lx, hw, lz)) + norm_xz * ht,
            Vector((lx, -hw, lz)) + norm_xz * ht,
        ]
        ring = []
        for c in corners:
            world_pt = (rot_m @ c) + Vector(center)
            ring.append(bm.verts.new(world_pt))
        rings.append(ring)

    for i in range(steps):
        r0 = rings[i]
        r1 = rings[(i + 1) % steps]
        for k in range(4):
            kn = (k + 1) % 4
            bm.faces.new((r0[k], r0[kn], r1[kn], r1[k]))


def build_christmas_gift():
    clear_scene()
    mat_wrap = get_or_create_material("Mat_Gift_Wrap", (0.78, 0.08, 0.10, 1.0), roughness=0.55)
    mat_ribbon = get_or_create_material("Mat_Gift_Ribbon", (0.94, 0.76, 0.22, 1.0), roughness=0.28, metallic=0.65)

    parts = []

    # A) Box body (0.415 x 0.415 x 0.355, z=0..0.355) + overhanging lid (0.442 x 0.442 x 0.095, z=0.335..0.430)
    bm_wrap = bmesh.new()
    _add_beveled_box(bm_wrap, center=(0.0, 0.0, 0.1775), size_xyz=(0.415, 0.415, 0.355), bevel_width=0.008)
    _add_beveled_box(bm_wrap, center=(0.0, 0.0, 0.3825), size_xyz=(0.442, 0.442, 0.095), bevel_width=0.008)
    parts.append(create_mesh_object("Gift_Box", bm_wrap, mat_wrap, smooth=False))

    # B) Cross ribbons on all 4 faces + lid + top bow
    bm_ribbon = bmesh.new()
    # Ribbons wrapping body (slightly outside 0.415 -> 0.427, and lid 0.442 -> 0.454)
    _add_beveled_box(bm_ribbon, center=(0.0, 0.0, 0.178), size_xyz=(0.068, 0.427, 0.352), bevel_width=0.002)
    _add_beveled_box(bm_ribbon, center=(0.0, 0.0, 0.178), size_xyz=(0.427, 0.068, 0.352), bevel_width=0.002)

    _add_beveled_box(bm_ribbon, center=(0.0, 0.0, 0.384), size_xyz=(0.070, 0.454, 0.100), bevel_width=0.002)
    _add_beveled_box(bm_ribbon, center=(0.0, 0.0, 0.384), size_xyz=(0.454, 0.070, 0.100), bevel_width=0.002)

    # Center bow knot
    _add_beveled_box(bm_ribbon, center=(0.0, 0.0, 0.448), size_xyz=(0.048, 0.048, 0.036), bevel_width=0.008)

    # 4 stylized bow loops
    bow_center = (0.0, 0.0, 0.436)
    for yaw_deg in (35.0, 145.0, 215.0, 325.0):
        _add_bow_loop(bm_ribbon, bow_center, math.radians(yaw_deg), loop_len=0.105, loop_height=0.056)

    # 2 decorative ribbon tails resting neatly on lid top
    for yaw_deg in (-20.0, 160.0):
        tail_bm = bmesh.new()
        _add_beveled_box(tail_bm, center=(0.075, 0.0, 0.0), size_xyz=(0.11, 0.036, 0.007), bevel_width=0.001)
        rot_t = Matrix.Translation((0.0, 0.0, 0.436)) @ Matrix.Rotation(math.radians(yaw_deg), 4, "Z") @ Matrix.Rotation(math.radians(4.0), 4, "Y")
        bmesh.ops.transform(tail_bm, matrix=rot_t, verts=tail_bm.verts)
        # Merge into bm_ribbon
        vert_map = {}
        for v in tail_bm.verts:
            vert_map[v.index] = bm_ribbon.verts.new(v.co)
        for f in tail_bm.faces:
            bm_ribbon.faces.new([vert_map[v.index] for v in f.verts])
        tail_bm.free()

    parts.append(create_mesh_object("Gift_Ribbon", bm_ribbon, mat_ribbon, smooth=True))

    gift_obj = join_and_finalize_object("Prop_ChristmasGift", parts, ["Mat_Gift_Wrap", "Mat_Gift_Ribbon"])
    tris = count_tris(gift_obj)
    if tris > 1200:
        raise RuntimeError(f"Prop_ChristmasGift exceeded 1200 tris: {tris}")

    fbx_path = export_fbx(gift_obj, "Prop_ChristmasGift.fbx")
    return {
        "name": "Prop_ChristmasGift",
        "fbx": fbx_path,
        "tris": tris,
        "materials": [m.name for m in gift_obj.data.materials],
        "bounds": get_bounds_summary(gift_obj),
        "hasUVs": len(gift_obj.data.uv_layers) > 0,
    }


def main():
    os.makedirs(OUTPUT_DIR, exist_ok=True)
    results = [
        build_santa_hat(),
        build_christmas_tree(),
        build_christmas_gift(),
    ]

    manifest_path = os.path.join(OUTPUT_DIR, "christmas_props_manifest.json")
    with open(manifest_path, "w", encoding="utf-8") as f:
        json.dump({"repoRoot": REPO_ROOT, "assets": results}, f, indent=2)

    for res in results:
        print(
            f"[christmas_assets_generator] OK {res['name']}: tris={res['tris']}, "
            f"materials={res['materials']}, size={res['bounds']['size']}, "
            f"min={res['bounds']['min']}, max={res['bounds']['max']}, hasUVs={res['hasUVs']} -> {res['fbx']}"
        )


if __name__ == "__main__":
    main()
