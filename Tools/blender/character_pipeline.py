r"""
UnDFight Remake - Reusable Character Pipeline (Blender 5.2+ bpy)
Supports cleaning, selective decimation, Unity Humanoid rig creation,
weight refinement, 60 FPS fighting-game animation generation, and FBX export.

Usage inside Blender:
    import sys
    sys.path.append(r"D:\Programas SSD\Unity\Unity Projects\UnDFight Remake\Tools\blender")
    import character_pipeline
    character_pipeline.run_animations_and_export("Lucas")
"""

import os
import math
import bpy
import bmesh
from mathutils import Vector, Euler

PROJECT_ROOT = r"D:\Programas SSD\Unity\Unity Projects\UnDFight Remake"

WEIGHT_CLASS_FRAMEDATA = {
    "light": {
        "LightPunch":         (5, 3, 9),    # 17 frames
        "HeavyPunch":         (8, 4, 15),   # 27 frames
        "LightKick":          (6, 3, 11),   # 20 frames
        "HeavyKick":          (10, 4, 19),  # 33 frames
        "CrouchKick":         (9, 4, 17),   # 30 frames
        "JumpAttack":         (5, 9, 7),    # 21 frames
        "Throw":              (6, 3, 16),   # 25 frames
        "Special":            (9, 4, 16),   # 29 frames (Jompes / Gabubu default light)
        "ComboPunchFinisher": (8, 4, 16),   # 28 frames
        "ComboKickFinisher":  (9, 4, 18),   # 31 frames
    },
    "medium": {
        "LightPunch":         (6, 3, 11),   # 20 frames
        "HeavyPunch":         (10, 4, 19),  # 33 frames
        "LightKick":          (7, 4, 13),   # 24 frames
        "HeavyKick":          (12, 5, 22),  # 39 frames
        "CrouchKick":         (10, 4, 19),  # 33 frames
        "JumpAttack":         (5, 9, 7),    # 21 frames
        "Throw":              (6, 3, 16),   # 25 frames
        "Special":            (10, 5, 18),  # 33 frames (Tiago / Enomoto)
        "ComboPunchFinisher": (9, 4, 18),   # 31 frames
        "ComboKickFinisher":  (11, 4, 20),  # 35 frames
    },
    "heavy": {
        "LightPunch":         (7, 4, 13),   # 24 frames
        "HeavyPunch":         (12, 5, 22),  # 39 frames
        "LightKick":          (8, 4, 15),   # 27 frames
        "HeavyKick":          (14, 5, 26),  # 45 frames
        "CrouchKick":         (11, 5, 21),  # 37 frames
        "JumpAttack":         (5, 9, 7),    # 21 frames
        "Throw":              (6, 3, 16),   # 25 frames
        "Special":            (12, 5, 20),  # 37 frames (Lucas)
        "ComboPunchFinisher": (11, 5, 21),  # 37 frames
        "ComboKickFinisher":  (13, 5, 22),  # 40 frames
    },
}

STYLE_FRAMEDATA_OVERRIDES = {
    "agile_striker": {
        "Special": (8, 4, 15),      # 27 frames (Rochard / Isaac)
    },
}


def get_weight_class(weight_kg):
    if weight_kg <= 75.0:
        return "light"
    if weight_kg <= 90.0:
        return "medium"
    return "heavy"


def get_fighter_framedata(config=None):
    config = config or {}
    style = config.get("fighting_style", "heavy_brawler")
    weight_class = config.get("weight_class") or get_weight_class(config.get("weight_kg", 92.0))
    fd = dict(WEIGHT_CLASS_FRAMEDATA[weight_class])
    if style in STYLE_FRAMEDATA_OVERRIDES:
        fd.update(STYLE_FRAMEDATA_OVERRIDES[style])
    if config.get("framedata_overrides"):
        fd.update(config["framedata_overrides"])
    return weight_class, style, fd


def _build_isaac_special(idle0, framedata):
    """Punho Esmeralda (Isaac): crouched coil -> rising anti-air skyward uppercut punch -> cushioned landing."""
    s, a, r = framedata["Special"]
    ant_f, hit_start, hit_follow, hit_end, rechamber_f, end_f = _attack_subframes(s, a, r)
    sp_ant = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.075),
        "Hips":          (4.0, 0.0, -26.0),
        "Spine":         (5.0, 0.0, -18.0),
        "Chest":         (5.0, 0.0, -20.0),
        "Neck":          (-5.0, 0.0, 24.0),
        "Head":          (-4.0, 0.0, 22.0),
        "RightShoulder": (0.0, -14.0, -14.0),
        "RightUpperArm": (12.0, -44.0, 18.0),
        "RightLowerArm": (12.0, 28.0, 112.0),
        "LeftUpperArm":  (-10.0, 48.0, -56.0),
        "LeftLowerArm":  (12.0, -32.0, -102.0),
        "LeftUpperLeg":  (-38.0, -5.0, 6.0),
        "LeftLowerLeg":  (42.0, 0.0, 0.0),
        "RightUpperLeg": (16.0, 6.0, -5.0),
        "RightLowerLeg": (28.0, 0.0, 0.0),
    })
    sp_hit = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, 0.042),
        "Hips":          (-6.0, 4.0, 26.0),
        "Spine":         (-6.0, 2.0, 18.0),
        "Chest":         (-5.0, 2.0, 20.0),
        "UpperChest":    (-4.0, 2.0, 14.0),
        "Neck":          (-6.0, 0.0, -26.0),
        "Head":          (-4.0, 0.0, -24.0),
        "RightShoulder": (0.0, 16.0, 18.0),
        "RightUpperArm": (-22.0, 40.0, 20.0),
        "RightLowerArm": (6.0, 34.0, 24.0),
        "RightHand":     (-10.0, 24.0, 0.0),
        "LeftUpperArm":  (-14.0, 46.0, -58.0),
        "LeftLowerArm":  (12.0, -32.0, -104.0),
        "LeftUpperLeg":  (-84.0, -6.0, 8.0),
        "LeftLowerLeg":  (98.0, 0.0, 0.0),
        "LeftFoot":      (18.0, 0.0, 0.0),
        "RightUpperLeg": (8.0, -4.0, 5.0),
        "RightLowerLeg": (14.0, 0.0, 0.0),
    })
    sp_follow = merge_pose(sp_hit, {
        "HipsOffset":    (0.0, 0.0, 0.024),
        "Hips":          (-7.0, 5.0, 30.0),
        "RightUpperArm": (-24.0, 46.0, 18.0),
        "RightLowerArm": (4.0, 36.0, 18.0),
    })
    sp_rechamber = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.075),
        "Hips":          (2.0, 2.0, 16.0),
        "Spine":         (5.0, 0.0, 4.0),
        "RightUpperArm": (-10.0, -38.0, 48.0),
        "RightLowerArm": (12.0, 34.0, 98.0),
        "LeftUpperLeg":  (-40.0, -5.0, 6.0),
        "LeftLowerLeg":  (42.0, 0.0, 0.0),
        "RightUpperLeg": (14.0, 5.0, -4.0),
        "RightLowerLeg": (28.0, 0.0, 0.0),
    })
    kf = {1: idle0, ant_f: sp_ant, hit_start: sp_hit, hit_end: sp_follow, end_f: idle0}
    if hit_follow is not None:
        kf[hit_follow] = sp_hit
    if rechamber_f is not None:
        kf[rechamber_f] = sp_rechamber
    return kf


def _build_enomoto_special(idle0, framedata):
    """Estocada do Cavalheiro (Enomoto): poised gentleman fencing chamber -> crisp spear-palm projectile thrust."""
    s, a, r = framedata["Special"]
    ant_f, hit_start, hit_follow, hit_end, rechamber_f, end_f = _attack_subframes(s, a, r)
    spear_hand = relaxed_grip(0.18)
    sp_ant = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.056),
        "Hips":          (2.0, 0.0, -26.0),
        "Spine":         (3.0, 0.0, -18.0),
        "Chest":         (3.0, 0.0, -20.0),
        "Neck":          (-4.0, 0.0, 24.0),
        "Head":          (-3.5, 0.0, 22.0),
        "RightShoulder": (0.0, -14.0, -16.0),
        "RightUpperArm": (10.0, -46.0, 14.0),
        "RightLowerArm": (12.0, 32.0, 118.0),
        "LeftShoulder":  (0.0, 12.0, -10.0),
        "LeftUpperArm":  (-8.0, 48.0, -58.0),
        "LeftLowerArm":  (14.0, -38.0, -116.0),
        "LeftUpperLeg":  (-32.0, -5.0, 5.0),
        "LeftLowerLeg":  (26.0, 0.0, 0.0),
        "RightUpperLeg": (20.0, 6.0, -5.0),
        "RightLowerLeg": (14.0, 0.0, 0.0),
    })
    sp_hit = merge_pose(idle0, merge_pose(spear_hand, {
        "HipsOffset":    (0.0, 0.0, -0.052),
        "Hips":          (2.5, 0.0, 28.0),
        "Spine":         (4.0, 0.0, 18.0),
        "Chest":         (4.0, 0.0, 20.0),
        "UpperChest":    (3.0, 0.0, 12.0),
        "Neck":          (-5.0, 0.0, -30.0),
        "Head":          (-4.0, 0.0, -28.0),
        "RightShoulder": (0.0, -6.0, 20.0),
        "RightUpperArm": (-10.0, 0.0, 30.0),
        "RightLowerArm": (0.0, 46.0, 4.0),
        "RightHand":     (-18.0, 20.0, -28.0),
        "LeftShoulder":  (0.0, 14.0, -12.0),
        "LeftUpperArm":  (-8.0, 50.0, -54.0),
        "LeftLowerArm":  (14.0, -38.0, -116.0),
        "LeftUpperLeg":  (-32.0, -5.0, 5.0),
        "LeftLowerLeg":  (26.0, 0.0, 0.0),
        "RightUpperLeg": (18.0, 6.0, -5.0),
        "RightLowerLeg": (12.0, 0.0, 0.0),
    }))
    sp_follow = merge_pose(sp_hit, {
        "HipsOffset":    (0.0, 0.0, -0.056),
        "Hips":          (3.0, 0.0, 31.0),
        "RightShoulder": (0.0, -4.0, 22.0),
        "RightLowerArm": (0.0, 50.0, 2.0),
    })
    sp_rechamber = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.042),
        "Hips":          (1.5, 0.0, 24.0),
        "RightUpperArm": (-6.0, -38.0, 58.0),
        "RightLowerArm": (14.0, 40.0, 114.0),
    })
    kf = {1: idle0, ant_f: sp_ant, hit_start: sp_hit, hit_end: sp_follow, end_f: idle0}
    if hit_follow is not None:
        kf[hit_follow] = sp_hit
    if rechamber_f is not None:
        kf[rechamber_f] = sp_rechamber
    return kf


def _build_gabubu_special(idle0, framedata):
    """Riff Destruidor (Gabubu): stage-rocker dual flurry — ripping left rising hook (10..13) into heavy descending right guitar-pick slash (15..17), 29f: 9/4/16."""
    s, a, r = framedata["Special"]
    ant_f, hit_start, _, hit_end, _, end_f = _attack_subframes(s, a, r)
    # Align Hit 1 on hit_start (10), whip swap at 13, Hit 2 peak at 16 (matching secondActiveStartTick 15..17), follow at 18, rechamber at 23
    f_trans = min(hit_end - 1, hit_start + 3)
    f_hit2 = min(end_f - 6, hit_start + 6)
    f_follow = min(end_f - 4, f_hit2 + 2)
    f_rechamber = min(end_f - 2, f_follow + 5)

    sp_ant = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.058),
        "Hips":          (3.0, -4.0, -24.0),
        "Spine":         (5.0, -5.0, -18.0),
        "Chest":         (5.0, -5.0, -18.0),
        "Neck":          (-4.0, 0.0, 22.0),
        "Head":          (-3.0, 0.0, 18.0),
        "LeftShoulder":  (0.0, 6.0, -14.0),
        "LeftUpperArm":  (14.0, 48.0, -24.0),
        "LeftLowerArm":  (12.0, -26.0, -98.0),
        "RightUpperArm": (6.0, -48.0, 38.0),
        "RightLowerArm": (10.0, 26.0, 92.0),
        "LeftUpperLeg":  (-32.0, -6.0, 6.0),
        "LeftLowerLeg":  (24.0, 0.0, 0.0),
        "RightUpperLeg": (16.0, 6.0, -5.0),
        "RightLowerLeg": (12.0, 0.0, 0.0),
    })
    sp_hit1 = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.042),
        "Hips":          (-2.5, 4.0, 16.0),
        "Spine":         (-3.5, 5.0, 16.0),
        "Chest":         (-3.0, 5.0, 18.0),
        "UpperChest":    (-2.0, 3.0, 10.0),
        "Neck":          (-4.0, -2.0, -20.0),
        "Head":          (-3.5, -2.0, -18.0),
        "LeftShoulder":  (0.0, 16.0, -22.0),
        "LeftUpperArm":  (-22.0, -12.0, -46.0),
        "LeftLowerArm":  (10.0, -32.0, -34.0),
        "LeftHand":      (-14.0, -24.0, 0.0),
        "RightShoulder": (0.0, -14.0, 12.0),
        "RightUpperArm": (-18.0, 22.0, 22.0),
        "RightLowerArm": (8.0, 20.0, 76.0),
        "LeftUpperLeg":  (-29.0, -6.0, 6.0),
        "LeftLowerLeg":  (18.0, 0.0, 0.0),
        "RightUpperLeg": (16.0, 6.0, -5.0),
        "RightLowerLeg": (10.0, 0.0, 0.0),
    })
    sp_trans = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.048),
        "Hips":          (-2.0, -4.0, -18.0),
        "Spine":         (-4.0, -6.0, -16.0),
        "Chest":         (-4.0, -6.0, -18.0),
        "Neck":          (-3.0, 0.0, 18.0),
        "RightShoulder": (0.0, 18.0, -16.0),
        "RightUpperArm": (-28.0, 26.0, 14.0),
        "RightLowerArm": (8.0, 24.0, 74.0),
        "LeftUpperArm":  (-6.0, 56.0, -36.0),
        "LeftLowerArm":  (10.0, -24.0, -86.0),
    })
    sp_hit2 = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.060),
        "Hips":          (5.0, 5.0, 24.0),
        "Spine":         (7.0, 5.0, 20.0),
        "Chest":         (7.0, 5.0, 22.0),
        "UpperChest":    (4.5, 3.0, 14.0),
        "Neck":          (-7.0, -4.0, -28.0),
        "Head":          (-6.0, -3.0, -26.0),
        "RightShoulder": (0.0, 14.0, 22.0),
        "RightUpperArm": (-18.0, -10.0, 30.0),
        "RightLowerArm": (6.0, 40.0, 14.0),
        "RightHand":     (-20.0, 34.0, 0.0),
        "LeftShoulder":  (0.0, 8.0, -10.0),
        "LeftUpperArm":  (4.0, 62.0, -20.0),
        "LeftLowerArm":  (10.0, -22.0, -82.0),
        "LeftUpperLeg":  (-34.0, -5.0, 6.0),
        "LeftLowerLeg":  (28.0, 0.0, 0.0),
        "RightUpperLeg": (18.0, 6.0, -5.0),
        "RightLowerLeg": (12.0, 0.0, 0.0),
    })
    sp_follow = merge_pose(sp_hit2, {
        "HipsOffset":    (0.0, 0.0, -0.066),
        "Hips":          (6.0, 6.0, 28.0),
        "Spine":         (8.0, 6.0, 23.0),
        "RightUpperArm": (-22.0, -8.0, 34.0),
        "RightLowerArm": (8.0, 44.0, 10.0),
        "LeftUpperLeg":  (-36.0, -5.0, 6.0),
        "LeftLowerLeg":  (32.0, 0.0, 0.0),
    })
    sp_rechamber = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.050),
        "Hips":          (1.5, 1.5, 22.0),
        "Spine":         (3.0, 1.5, 8.0),
        "RightUpperArm": (-8.0, -46.0, 44.0),
        "RightLowerArm": (10.0, 28.0, 92.0),
        "LeftUpperLeg":  (-30.0, -5.0, 6.0),
        "LeftLowerLeg":  (18.0, 0.0, 0.0),
    })

    kf = {
        1: idle0,
        ant_f: sp_ant,
        hit_start: sp_hit1,
        f_trans: sp_trans,
        f_hit2: sp_hit2,
        f_follow: sp_follow,
        f_rechamber: sp_rechamber,
        end_f: idle0,
    }
    return kf


CHARACTER_CONFIGS = {
    "Lucas": {
        "name": "Lucas",
        "archetype_label": "Heavy Brawler",
        "weight_kg": 95.0,
        "weight_class": "heavy",
        "fighting_style": "heavy_brawler",
        "mesh_name": "Lucas_Body",
        "armature_name": "Lucas_Armature",
        "material_name": "Lucas_Mat",
        "source_fbx": os.path.join(
            PROJECT_ROOT,
            r"Assets\UnDFight\Art\Source\Lucas\Meshy_AI_Man_in_Black_biped_Animation_Running_withSkin_RigCorrigido.fbx",
        ),
        "textures_dir": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Source\Lucas"),
        "orig_blend": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Source\Blend\Lucas_original.blend"),
        "work_blend": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Source\Blend\Lucas.blend"),
        "export_fbx": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Models\Lucas\Lucas.fbx"),
        "target_height": 1.81,
        "display_height_m": 1.81,
        "target_tris": 30000,
        "body_tris_target": 11200,
        "hair_z_threshold": 1.48,
        "center_x": 0.0035,
        "fps": 60,
        "anim_overrides": {},
        "joints": {
            "Hips":          ((0.0035, -0.005, 0.922), (0.0035, -0.005, 1.065)),
            "Spine":         ((0.0035, -0.005, 1.065), (0.0035, -0.010, 1.209)),
            "Chest":         ((0.0035, -0.010, 1.209), (0.0035, -0.003, 1.352)),
            "UpperChest":    ((0.0035, -0.003, 1.352), (0.0035,  0.010, 1.465)),
            "Neck":          ((0.0035,  0.010, 1.465), (0.0035,  0.018, 1.537)),
            "Head":          ((0.0035,  0.018, 1.537), (0.0035,  0.018, 1.780)),
            "LeftShoulder":  ((0.0395,  0.010, 1.416), (0.1835,  0.023, 1.416)),
            "LeftUpperArm":  ((0.1835,  0.023, 1.416), (0.4139,  0.033, 1.368)),
            "LeftLowerArm":  ((0.4139,  0.033, 1.368), (0.6443,  0.012, 1.366)),
            "LeftHand":      ((0.6443,  0.012, 1.366), (0.7350,  0.000, 1.360)),
            "RightShoulder": ((-0.0355, 0.010, 1.416), (-0.1913, 0.022, 1.416)),
            "RightUpperArm": ((-0.1913, 0.022, 1.416), (-0.3983, 0.032, 1.366)),
            "RightLowerArm": ((-0.3983, 0.032, 1.366), (-0.6326, 0.015, 1.368)),
            "RightHand":     ((-0.6326, 0.015, 1.368), (-0.7250, 0.000, 1.360)),
            "LeftUpperLeg":  ((0.1031, -0.005, 0.845), (0.1445, -0.028, 0.538)),
            "LeftLowerLeg":  ((0.1445, -0.028, 0.538), (0.1952,  0.029, 0.147)),
            "LeftFoot":      ((0.1952,  0.029, 0.147), (0.2236, -0.087, 0.040)),
            "LeftToes":      ((0.2236, -0.087, 0.040), (0.2450, -0.210, 0.040)),
            "RightUpperLeg": ((-0.0955, -0.005, 0.845), (-0.1367, -0.029, 0.542)),
            "RightLowerLeg": ((-0.1367, -0.029, 0.542), (-0.1835,  0.031, 0.155)),
            "RightFoot":     ((-0.1835,  0.031, 0.155), (-0.2177, -0.086, 0.040)),
            "RightToes":     ((-0.2177, -0.086, 0.040), (-0.2400, -0.210, 0.040)),
        },
    },
    # Template stub for Phase 4 (Tiago, 1.79 m)
    "Tiago": {
        "name": "Tiago",
        "archetype_label": "Street Scrappy",
        "weight_kg": 88.0,
        "weight_class": "medium",
        "fighting_style": "street_scrappy",
        "mesh_name": "Tiago_Body",
        "armature_name": "Tiago_Armature",
        "material_name": "Tiago_Mat",
        "source_fbx": os.path.join(
            PROJECT_ROOT,
            r"Assets\UnDFight\Art\Source\Tiago\Meshy_AI_Casual_Smiling_Man_wi_biped_Animation_Running_withSkin.fbx",
        ),
        "textures_dir": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Source\Tiago"),
        "orig_blend": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Source\Blend\Tiago_original.blend"),
        "work_blend": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Source\Blend\Tiago.blend"),
        "export_fbx": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Models\Tiago\Tiago.fbx"),
        "target_height": 1.79,
        "display_height_m": 1.78,
        "target_tris": 30000,
        "body_tris_target": 12000,
        "hair_z_threshold": 1.48,
        "center_x": 0.0025,
        "fps": 60,
        "extra_attack_doc_rows": [
            "| **RangedSpecial** | 9 | 4 | 12 | 25 | 0,417 s | 10–13 | **Arremesso de Doritos** (`Baixo + Especial`, 1 barra / `50` energia): dispara prop 3D giratório em 60 Hz (`8,8 m/s`, `105` dano / `16` chip, `HitHeight.Mid`, máx. 1 projétil ativo, *Projectile Clash*) |",
        ],
        "anim_overrides": {},
        "joints": {
            "Hips":          ((0.0038, -0.0110, 0.9668), (0.0032, -0.0022, 1.0948)),
            "Spine":         ((0.0032, -0.0022, 1.0948), (0.0026,  0.0065, 1.2227)),
            "Chest":         ((0.0026,  0.0065, 1.2227), (0.0019,  0.0153, 1.3507)),
            "UpperChest":    ((0.0019,  0.0153, 1.3507), (0.0008,  0.0217, 1.4436)),
            "Neck":          ((0.0008,  0.0217, 1.4436), (0.0000,  0.0266, 1.5152)),
            "Head":          ((0.0000,  0.0266, 1.5152), (0.0000,  0.0100, 1.7750)),
            "LeftShoulder":  ((0.0402,  0.0287, 1.4009), (0.1931,  0.0420, 1.4009)),
            "LeftUpperArm":  ((0.1931,  0.0420, 1.4009), (0.4093,  0.0779, 1.3159)),
            "LeftLowerArm":  ((0.4093,  0.0779, 1.3159), (0.6488,  0.0731, 1.2773)),
            "LeftHand":      ((0.6488,  0.0731, 1.2773), (0.7450,  0.0680, 1.2680)),
            "RightShoulder": ((-0.0371, 0.0285, 1.3970), (-0.1931, 0.0416, 1.3970)),
            "RightUpperArm": ((-0.1931, 0.0416, 1.3970), (-0.3900, 0.0766, 1.3159)),
            "RightLowerArm": ((-0.3900, 0.0766, 1.3159), (-0.6294, 0.0796, 1.2850)),
            "RightHand":     ((-0.6294, 0.0796, 1.2850), (-0.7250, 0.0730, 1.2750)),
            "LeftUpperLeg":  ((0.0882, -0.0093, 0.8737), (0.1236, -0.0025, 0.5011)),
            "LeftLowerLeg":  ((0.1236, -0.0025, 0.5011), (0.1429,  0.0698, 0.1458)),
            "LeftFoot":      ((0.1429,  0.0698, 0.1458), (0.1660, -0.0516, 0.0457)),
            "LeftToes":      ((0.1660, -0.0516, 0.0457), (0.1957, -0.2079, 0.0457)),
            "RightUpperLeg": ((-0.0778, -0.0098, 0.8729), (-0.1120, -0.0049, 0.4973)),
            "RightLowerLeg": ((-0.1120, -0.0049, 0.4973), (-0.1313,  0.0654, 0.1458)),
            "RightFoot":     ((-0.1313,  0.0654, 0.1458), (-0.1661, -0.0522, 0.0455)),
            "RightToes":     ((-0.1661, -0.0522, 0.0455), (-0.2111, -0.2040, 0.0455)),
        },
    },
    "Jompes": {
        "name": "Jompes",
        "archetype_label": "Technical Striker",
        "weight_kg": 70.0,
        "weight_class": "light",
        "fighting_style": "technical_striker",
        "mesh_name": "Jompes_Body",
        "armature_name": "Jompes_Armature",
        "material_name": "Jompes_Mat",
        "source_fbx": os.path.join(
            PROJECT_ROOT,
            r"Assets\UnDFight\Art\Source\Jompes\Meshy_AI_Shadow_Sentinel_biped_Animation_Running_withSkin.fbx",
        ),
        "textures_dir": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Source\Jompes"),
        "orig_blend": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Source\Blend\Jompes_original.blend"),
        "work_blend": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Source\Blend\Jompes.blend"),
        "export_fbx": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Models\Jompes\Jompes.fbx"),
        "target_height": 1.65,
        "target_tris": 30000,
        "body_tris_target": 12000,
        "hair_z_threshold": 1.36,
        "center_x": 0.0035,
        "fps": 60,
        "anim_overrides": {},
        "joints": {
            "Hips":          ((0.0035, -0.0106, 0.9375), (0.0041, -0.0026, 1.0476)),
            "Spine":         ((0.0041, -0.0026, 1.0476), (0.0046,  0.0054, 1.1577)),
            "Chest":         ((0.0046,  0.0054, 1.1577), (0.0051,  0.0133, 1.2678)),
            "UpperChest":    ((0.0051,  0.0133, 1.2678), (0.0060,  0.0188, 1.3434)),
            "Neck":          ((0.0060,  0.0188, 1.3434), (0.0067,  0.0236, 1.4094)),
            "Head":          ((0.0067,  0.0236, 1.4094), (0.0067,  0.0100, 1.6350)),
            "LeftShoulder":  ((0.0383,  0.0231, 1.3020), (0.1709,  0.0328, 1.3020)),
            "LeftUpperArm":  ((0.1709,  0.0328, 1.3020), (0.3880,  0.0544, 1.2593)),
            "LeftLowerArm":  ((0.3880,  0.0544, 1.2593), (0.5980,  0.0492, 1.2557)),
            "LeftHand":      ((0.5980,  0.0492, 1.2557), (0.6880,  0.0400, 1.2500)),
            "RightShoulder": ((-0.0308, 0.0226, 1.2984), (-0.1744, 0.0320, 1.2984)),
            "RightUpperArm": ((-0.1744, 0.0320, 1.2984), (-0.3702, 0.0515, 1.2557)),
            "RightLowerArm": ((-0.3702, 0.0515, 1.2557), (-0.5802, 0.0529, 1.2593)),
            "RightHand":     ((-0.5802, 0.0529, 1.2593), (-0.6700, 0.0420, 1.2520)),
            "LeftUpperLeg":  ((0.0845, -0.0074, 0.8495), (0.1175,  0.0052, 0.4975)),
            "LeftLowerLeg":  ((0.1175,  0.0052, 0.4975), (0.1424,  0.0628, 0.1202)),
            "LeftFoot":      ((0.1424,  0.0628, 0.1202), (0.1569, -0.0436, 0.0370)),
            "LeftToes":      ((0.1569, -0.0436, 0.0370), (0.1753, -0.1783, 0.0370)),
            "RightUpperLeg": ((-0.0772,-0.0078, 0.8488), (-0.1103, 0.0034, 0.4939)),
            "RightLowerLeg": ((-0.1103, 0.0034, 0.4939), (-0.1317, 0.0649, 0.1202)),
            "RightFoot":     ((-0.1317, 0.0649, 0.1202), (-0.1529,-0.0422, 0.0386)),
            "RightToes":     ((-0.1529,-0.0422, 0.0386), (-0.1793,-0.1758, 0.0386)),
        },
    },
    "Rochard": {
        "name": "Rochard",
        "archetype_label": "Agile Striker",
        "weight_kg": 60.0,
        "weight_class": "light",
        "fighting_style": "agile_striker",
        "mesh_name": "Rochard_Body",
        "armature_name": "Rochard_Armature",
        "material_name": "Rochard_Mat",
        "source_fbx": os.path.join(
            PROJECT_ROOT,
            r"Assets\UnDFight\Art\Source\Rochard\Meshy_AI_Vasco_Jacket_Avatar_biped_Animation_Running_withSkin.fbx",
        ),
        "textures_dir": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Source\Rochard"),
        "orig_blend": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Source\Blend\Rochard_original.blend"),
        "work_blend": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Source\Blend\Rochard.blend"),
        "export_fbx": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Models\Rochard\Rochard.fbx"),
        "target_height": 1.75,
        "display_height_m": 1.77,
        "target_tris": 30000,
        "body_tris_target": 12000,
        "hair_z_threshold": 1.44,
        "center_x": 0.0038,
        "fps": 60,
        "anim_overrides": {},
        "joints": {
            "Hips":          ((0.0038, -0.0004, 0.9490), (0.0038,  0.0062, 1.0767)),
            "Spine":         ((0.0038,  0.0062, 1.0767), (0.0038,  0.0127, 1.2044)),
            "Chest":         ((0.0038,  0.0127, 1.2044), (0.0038,  0.0193, 1.3322)),
            "UpperChest":    ((0.0038,  0.0193, 1.3322), (0.0038,  0.0241, 1.4264)),
            "Neck":          ((0.0038,  0.0241, 1.4264), (0.0038,  0.0277, 1.4964)),
            "Head":          ((0.0038,  0.0277, 1.4964), (0.0038,  0.0100, 1.7350)),
            "LeftShoulder":  ((0.0393,  0.0314, 1.3884), (0.1812,  0.0435, 1.3884)),
            "LeftUpperArm":  ((0.1812,  0.0435, 1.3884), (0.4078,  0.0803, 1.3243)),
            "LeftLowerArm":  ((0.4078,  0.0803, 1.3243), (0.6645,  0.0602, 1.3092)),
            "LeftHand":      ((0.6645,  0.0602, 1.3092), (0.7600,  0.0500, 1.3130)),
            "RightShoulder": ((-0.0340, 0.0313, 1.3847), (-0.1850, 0.0434, 1.3847)),
            "RightUpperArm": ((-0.1850, 0.0434, 1.3847), (-0.3964, 0.0798, 1.3205)),
            "RightLowerArm": ((-0.3964, 0.0798, 1.3205), (-0.6494, 0.0650, 1.3130)),
            "RightHand":     ((-0.6494, 0.0650, 1.3130), (-0.7450, 0.0520, 1.3140)),
            "LeftUpperLeg":  ((0.0836,  0.0001, 0.8587), (0.1170,  0.0022, 0.4974)),
            "LeftLowerLeg":  ((0.1170,  0.0022, 0.4974), (0.1284,  0.0759, 0.1425)),
            "LeftFoot":      ((0.1284,  0.0759, 0.1425), (0.1526, -0.0481, 0.0412)),
            "LeftToes":      ((0.1526, -0.0481, 0.0412), (0.1836, -0.2071, 0.0412)),
            "RightUpperLeg": ((-0.0789, 0.0003, 0.8572), (-0.1133, 0.0031, 0.4899)),
            "RightLowerLeg": ((-0.1133, 0.0031, 0.4899), (-0.1208, 0.0719, 0.1388)),
            "RightFoot":     ((-0.1208, 0.0719, 0.1388), (-0.1489,-0.0497, 0.0434)),
            "RightToes":     ((-0.1489,-0.0497, 0.0434), (-0.1844,-0.2028, 0.0434)),
        },
    },
    "Isaac": {
        "name": "Isaac",
        "archetype_label": "Agile Striker",
        "weight_kg": 72.0,
        "weight_class": "light",
        "fighting_style": "agile_striker",
        "mesh_name": "Isaac_Body",
        "armature_name": "Isaac_Armature",
        "material_name": "Isaac_Mat",
        "source_fbx": os.path.join(
            PROJECT_ROOT,
            r"Assets\UnDFight\Art\Source\Isaac\Meshy_AI_Emerald_Strength_biped_Animation_Running_withSkin.fbx",
        ),
        "textures_dir": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Source\Isaac"),
        "orig_blend": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Source\Blend\Isaac_original.blend"),
        "work_blend": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Source\Blend\Isaac.blend"),
        "export_fbx": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Models\Isaac\Isaac.fbx"),
        "target_height": 1.73,
        "display_height_m": 1.70,
        "target_tris": 30000,
        "body_tris_target": 12000,
        "hair_z_threshold": 1.40,
        "center_x": 0.0000,
        "fps": 60,
        "special_doc_note": "Especial **Punho Esmeralda**: agachamento elástico seguido de gancho ascendente anti-aéreo explosivo (`RightHand`)",
        "idle_doc_note": "Base atlética esmeralda plantada nos ombros com pulsação de força nos antebraços e punhos cerrados",
        "victory_doc_note": "Pose firme de exibição de força esmeralda com punho direito em destaque alto e guarda esquerda tensionada até o último frame",
        "anim_overrides": {"Special": _build_isaac_special},
        "joints": {
            "Hips":          ((0.0000, -0.0390, 0.9270), (0.0000, -0.0261, 1.0489)),
            "Spine":         ((0.0000, -0.0261, 1.0489), (0.0000, -0.0131, 1.1708)),
            "Chest":         ((0.0000, -0.0131, 1.1708), (0.0000, -0.0002, 1.2927)),
            "UpperChest":    ((0.0000, -0.0002, 1.2927), (0.0000,  0.0091, 1.3803)),
            "Neck":          ((0.0000,  0.0091, 1.3803), (0.0000,  0.0165, 1.4495)),
            "Head":          ((0.0000,  0.0165, 1.4495), (0.0000,  0.0050, 1.7150)),
            "LeftShoulder":  ((0.0373,  0.0143, 1.3464), (0.1866,  0.0288, 1.3464)),
            "LeftUpperArm":  ((0.1866,  0.0288, 1.3464), (0.3956,  0.0576, 1.2830)),
            "LeftLowerArm":  ((0.3956,  0.0576, 1.2830), (0.6083,  0.0431, 1.2830)),
            "LeftHand":      ((0.6083,  0.0431, 1.2830), (0.7033,  0.0340, 1.2760)),
            "RightShoulder": ((-0.0373, 0.0137, 1.3427), (-0.1866, 0.0276, 1.3427)),
            "RightUpperArm": ((-0.1866, 0.0276, 1.3427), (-0.3807, 0.0536, 1.2830)),
            "RightLowerArm": ((-0.3807, 0.0536, 1.2830), (-0.5971, 0.0457, 1.2867)),
            "RightHand":     ((-0.5971, 0.0457, 1.2867), (-0.6921, 0.0355, 1.2805)),
            "LeftUpperLeg":  ((0.0898, -0.0316, 0.8384), (0.1269, -0.0021, 0.4843)),
            "LeftLowerLeg":  ((0.1269, -0.0021, 0.4843), (0.1567,  0.0562, 0.1298)),
            "LeftFoot":      ((0.1567,  0.0562, 0.1298), (0.1781, -0.0488, 0.0400)),
            "LeftToes":      ((0.1781, -0.0488, 0.0400), (0.2061, -0.1859, 0.0400)),
            "RightUpperLeg": ((-0.0873,-0.0318, 0.8392), (-0.1232,-0.0031, 0.4880)),
            "RightLowerLeg": ((-0.1232,-0.0031, 0.4880), (-0.1493, 0.0540, 0.1335)),
            "RightFoot":     ((-0.1493, 0.0540, 0.1335), (-0.1742,-0.0493, 0.0384)),
            "RightToes":     ((-0.1742,-0.0493, 0.0384), (-0.2076,-0.1879, 0.0384)),
        },
    },
    "Enomoto": {
        "name": "Enomoto",
        "archetype_label": "Technical Striker",
        "weight_kg": 81.0,
        "weight_class": "medium",
        "fighting_style": "technical_striker",
        "mesh_name": "Enomoto_Body",
        "armature_name": "Enomoto_Armature",
        "material_name": "Enomoto_Mat",
        "source_fbx": os.path.join(
            PROJECT_ROOT,
            r"Assets\UnDFight\Art\Source\Enomoto\Meshy_AI_Modern_Gentleman_pois_biped_Animation_01a05a9b-b701-7510-8e23-90b8faa3c118_withSkin.fbx",
        ),
        "textures_dir": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Source\Enomoto"),
        "orig_blend": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Source\Blend\Enomoto_original.blend"),
        "work_blend": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Source\Blend\Enomoto.blend"),
        "export_fbx": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Models\Enomoto\Enomoto.fbx"),
        "target_height": 1.77,
        "display_height_m": 1.78,
        "target_tris": 30000,
        "body_tris_target": 12000,
        "hair_z_threshold": 1.50,
        "center_x": 0.0038,
        "fps": 60,
        "special_doc_note": "Especial **Estocada do Cavalheiro**: postura elegante seguida de estocada perfurante de mão aberta disparando projétil (`RightHand`)",
        "idle_doc_note": "Postura elegante e lateralizada de duelo/esgrimista, tronco ereto, mão traseira junto ao peito/cintura e guarda dianteira clássica alta",
        "victory_doc_note": "Reverência sutil de cavalheiro seguida de ajuste elegante de postura/lapela erguendo o queixo com calma até o último frame",
        "anim_overrides": {"Special": _build_enomoto_special},
        "joints": {
            "Hips":          ((0.0038, -0.0235, 0.9911), (0.0039, -0.0138, 1.1240)),
            "Spine":         ((0.0039, -0.0138, 1.1240), (0.0040, -0.0041, 1.2569)),
            "Chest":         ((0.0040, -0.0041, 1.2569), (0.0041,  0.0056, 1.3898)),
            "UpperChest":    ((0.0041,  0.0056, 1.3898), (0.0042,  0.0128, 1.4890)),
            "Neck":          ((0.0042,  0.0128, 1.4890), (0.0043,  0.0180, 1.5606)),
            "Head":          ((0.0043,  0.0180, 1.5606), (0.0043,  0.0080, 1.7550)),
            "LeftShoulder":  ((0.0418,  0.0201, 1.4231), (0.1929,  0.0346, 1.4231)),
            "LeftUpperArm":  ((0.1929,  0.0346, 1.4231), (0.4206,  0.0731, 1.3768)),
            "LeftLowerArm":  ((0.4206,  0.0731, 1.3768), (0.6522,  0.0524, 1.3729)),
            "LeftHand":      ((0.6522,  0.0524, 1.3729), (0.7442,  0.0420, 1.3755)),
            "RightShoulder": ((-0.0346, 0.0199, 1.4231), (-0.1891, 0.0343, 1.4231)),
            "RightUpperArm": ((-0.1891, 0.0343, 1.4231), (-0.3975, 0.0721, 1.3729)),
            "RightLowerArm": ((-0.3975, 0.0721, 1.3729), (-0.6368, 0.0551, 1.3729)),
            "RightHand":     ((-0.6368, 0.0551, 1.3729), (-0.7308, 0.0400, 1.3745)),
            "LeftUpperLeg":  ((0.1013, -0.0222, 0.8900), (0.1428, -0.0168, 0.4854)),
            "LeftLowerLeg":  ((0.1428, -0.0168, 0.4854), (0.1775,  0.0581, 0.1264)),
            "LeftFoot":      ((0.1775,  0.0581, 0.1264), (0.1967, -0.0514, 0.0378)),
            "LeftToes":      ((0.1967, -0.0514, 0.0378), (0.2212, -0.1914, 0.0378)),
            "RightUpperLeg": ((-0.0910,-0.0226, 0.8900), (-0.1312,-0.0190, 0.4854)),
            "RightLowerLeg": ((-0.1312,-0.0190, 0.4854), (-0.1659, 0.0552, 0.1226)),
            "RightFoot":     ((-0.1659, 0.0552, 0.1226), (-0.1938,-0.0539, 0.0374)),
            "RightToes":     ((-0.1938,-0.0539, 0.0374), (-0.2289,-0.1907, 0.0374)),
        },
    },
    "Gabubu": {
        "name": "Gabubu",
        "archetype_label": "Street Scrappy",
        "weight_kg": 67.0,
        "weight_class": "light",
        "fighting_style": "street_scrappy",
        "mesh_name": "Gabubu_Body",
        "armature_name": "Gabubu_Armature",
        "material_name": "Gabubu_Mat",
        "source_fbx": os.path.join(
            PROJECT_ROOT,
            r"Assets\UnDFight\Art\Source\Gabubu\Meshy_AI_Studio_Rocker_Pose_biped_Animation_Running_withSkin.fbx",
        ),
        "textures_dir": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Source\Gabubu"),
        "orig_blend": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Source\Blend\Gabubu_original.blend"),
        "work_blend": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Source\Blend\Gabubu.blend"),
        "export_fbx": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Models\Gabubu\Gabubu.fbx"),
        "target_height": 1.62,
        "target_tris": 30000,
        "body_tris_target": 12000,
        "hair_z_threshold": 1.37,
        "center_x": 0.0008,
        "fps": 60,
        "special_doc_note": "Especial **Riff Destruidor**: investida dupla de palco — cruzado ascendente rasgado de esquerda emendando em corte cruzado descendente potente de direita/palheta (`LeftHand`+`RightHand`)",
        "idle_doc_note": "Ginga rítmica de rocker de palco no tempo, cabeça e ombros marcando a batida e punhos em guarda média energética",
        "victory_doc_note": "Pose icônica de palco/rockstar: tronco levemente inclinado para trás, braço direito erguido alto em celebração e mão esquerda firme na cintura",
        "anim_overrides": {"Special": _build_gabubu_special},
        "joints": {
            "Hips":          ((0.0008, -0.0177, 0.8294), (0.0023, -0.0082, 0.9730)),
            "Spine":         ((0.0023, -0.0082, 0.9730), (0.0038,  0.0013, 1.1166)),
            "Chest":         ((0.0038,  0.0013, 1.1166), (0.0052,  0.0108, 1.2602)),
            "UpperChest":    ((0.0052,  0.0108, 1.2602), (0.0076,  0.0172, 1.3560)),
            "Neck":          ((0.0076,  0.0172, 1.3560), (0.0097,  0.0231, 1.4448)),
            "Head":          ((0.0097,  0.0231, 1.4448), (0.0097,  0.0100, 1.6050)),
            "LeftShoulder":  ((0.0403,  0.0247, 1.2993), (0.1806,  0.0386, 1.2993)),
            "LeftUpperArm":  ((0.1806,  0.0386, 1.2993), (0.3962,  0.0748, 1.2527)),
            "LeftLowerArm":  ((0.3962,  0.0748, 1.2527), (0.5961,  0.0667, 1.2519)),
            "LeftHand":      ((0.5961,  0.0667, 1.2519), (0.6816,  0.0588, 1.2415)),
            "RightShoulder": ((-0.0319, 0.0247, 1.2993), (-0.1806, 0.0386, 1.2993)),
            "RightUpperArm": ((-0.1806, 0.0386, 1.2993), (-0.3962, 0.0748, 1.2527)),
            "RightLowerArm": ((-0.3962, 0.0748, 1.2527), (-0.5961, 0.0667, 1.2519)),
            "RightHand":     ((-0.5961, 0.0667, 1.2519), (-0.6816, 0.0604, 1.2405)),
            "LeftUpperLeg":  ((0.0845, -0.0129, 0.7580), (0.1181,  0.0064, 0.4725)),
            "LeftLowerLeg":  ((0.1181,  0.0064, 0.4725), (0.1394,  0.0490, 0.1164)),
            "LeftFoot":      ((0.1394,  0.0490, 0.1164), (0.1569, -0.0542, 0.0386)),
            "LeftToes":      ((0.1569, -0.0542, 0.0386), (0.1787, -0.1828, 0.0386)),
            "RightUpperLeg": ((-0.0841,-0.0129, 0.7580), (-0.1181, 0.0064, 0.4725)),
            "RightLowerLeg": ((-0.1181, 0.0064, 0.4725), (-0.1394, 0.0488, 0.1164)),
            "RightFoot":     ((-0.1394, 0.0488, 0.1164), (-0.1568,-0.0545, 0.0387)),
            "RightToes":     ((-0.1568,-0.0545, 0.0387), (-0.1785,-0.1831, 0.0387)),
        },
    },
    "Ibaneis": {
        "name": "Ibaneis",
        "archetype_label": "Boss Executive",
        "weight_kg": 120.0,
        "weight_class": "heavy",
        "fighting_style": "boss_executive",
        "mesh_name": "Ibaneis_Body",
        "armature_name": "Ibaneis_Armature",
        "material_name": "Ibaneis_Mat",
        "source_fbx": os.path.join(
            PROJECT_ROOT,
            r"Assets\UnDFight\Art\Source\Ibaneis\Meshy_AI_The_Watchful_Executiv_biped_Animation_Running_withSkin.fbx",
        ),
        "textures_dir": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Source\Ibaneis"),
        "orig_blend": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Source\Blend\Ibaneis_original.blend"),
        "work_blend": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Source\Blend\Ibaneis.blend"),
        "export_fbx": os.path.join(PROJECT_ROOT, r"Assets\UnDFight\Art\Models\Ibaneis\Ibaneis.fbx"),
        "target_height": 1.70,
        "target_tris": 30000,
        "body_tris_target": 12000,
        "hair_z_threshold": 1.42,
        "center_x": 0.0040,
        "fps": 60,
        "special_doc_note": "Especial **Decreto de Ferro**: postura imponente com Super Armor seguida de martelada dupla esmagadora e disparo de onda de choque (`RightHand`/`LeftHand` + projétil)",
        "anim_overrides": {},
        "joints": {
            "Hips":          ((0.0076, -0.0417, 0.8050), (0.0070, -0.0176, 0.9642)),
            "Spine":         ((0.0070, -0.0176, 0.9642), (0.0063,  0.0064, 1.1235)),
            "Chest":         ((0.0063,  0.0064, 1.1235), (0.0057,  0.0304, 1.2828)),
            "UpperChest":    ((0.0057,  0.0304, 1.2828), (0.0044,  0.0506, 1.4172)),
            "Neck":          ((0.0044,  0.0506, 1.4172), (0.0038,  0.0612, 1.4875)),
            "Head":          ((0.0038,  0.0612, 1.4875), (0.0038,  0.0250, 1.6850)),
            "LeftShoulder":  ((0.0478,  0.0539, 1.3498), (0.2163,  0.0774, 1.3498)),
            "LeftUpperArm":  ((0.2163,  0.0774, 1.3498), (0.4287,  0.1151, 1.2701)),
            "LeftLowerArm":  ((0.4287,  0.1151, 1.2701), (0.6678,  0.1028, 1.2588)),
            "LeftHand":      ((0.6678,  0.1028, 1.2588), (0.7650,  0.0975, 1.2598)),
            "RightShoulder": ((-0.0379, 0.0537, 1.3422), (-0.2125, 0.0769, 1.3422)),
            "RightUpperArm": ((-0.2125, 0.0769, 1.3422), (-0.4173, 0.1135, 1.2663)),
            "RightLowerArm": ((-0.4173, 0.1135, 1.2663), (-0.6602, 0.1043, 1.2625)),
            "RightHand":     ((-0.6602, 0.1043, 1.2625), (-0.7575, 0.0980, 1.2588)),
            "LeftUpperLeg":  ((0.1005, -0.0349, 0.7371), (0.1404, -0.0081, 0.4658)),
            "LeftLowerLeg":  ((0.1404, -0.0081, 0.4658), (0.1631,  0.0707, 0.1319)),
            "LeftFoot":      ((0.1631,  0.0707, 0.1319), (0.1882, -0.0296, 0.0366)),
            "LeftToes":      ((0.1882, -0.0296, 0.0366), (0.2223, -0.1660, 0.0366)),
            "RightUpperLeg": ((-0.0933, -0.0350, 0.7371), (-0.1366, -0.0082, 0.4658)),
            "RightLowerLeg": ((-0.1366, -0.0082, 0.4658), (-0.1556,  0.0703, 0.1319)),
            "RightFoot":     ((-0.1556,  0.0703, 0.1319), (-0.1841, -0.0292, 0.0416)),
            "RightToes":     ((-0.1841, -0.0292, 0.0416), (-0.2219, -0.1612, 0.0416)),
        },
    },
}


# ---------------------------------------------------------------------------
# Pose & Animation Helpers
# ---------------------------------------------------------------------------

def set_scene_fps(fps=60):
    scene = bpy.context.scene
    scene.render.fps = fps
    scene.render.fps_base = 1.0


def reset_pose(arm_obj):
    for pb in arm_obj.pose.bones:
        pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
        pb.location = (0.0, 0.0, 0.0)
        pb.scale = (1.0, 1.0, 1.0)


def set_bone_world_rot(arm_obj, bone_name, rx=0.0, ry=0.0, rz=0.0, order='XYZ'):
    """Apply world-space Euler rotation (degrees) relative to bone rest pose."""
    pb = arm_obj.pose.bones[bone_name]
    r_world = Euler((math.radians(rx), math.radians(ry), math.radians(rz)), order).to_matrix()
    m_rest = pb.bone.matrix_local.to_3x3()
    r_local = m_rest.inverted() @ r_world @ m_rest
    pb.rotation_mode = 'QUATERNION'
    pb.rotation_quaternion = r_local.to_quaternion()


def set_hips_world_offset(arm_obj, dx=0.0, dy=0.0, dz=0.0):
    """Translate Hips in world space (meters). Use dx=0, dy=0 for zero horizontal root motion."""
    pb = arm_obj.pose.bones["Hips"]
    m_rest = pb.bone.matrix_local.to_3x3()
    pb.location = m_rest.inverted() @ Vector((dx, dy, dz))


def apply_pose_dict(arm_obj, pose_dict):
    reset_pose(arm_obj)
    if "HipsOffset" in pose_dict:
        ox, oy, oz = pose_dict["HipsOffset"]
        set_hips_world_offset(arm_obj, ox, oy, oz)
    for bone_name, rot in pose_dict.items():
        if bone_name == "HipsOffset":
            continue
        order = rot[3] if len(rot) > 3 else 'XYZ'
        set_bone_world_rot(arm_obj, bone_name, rot[0], rot[1], rot[2], order=order)


def key_all_deform_bones(arm_obj, frame):
    for pb in arm_obj.pose.bones:
        if not pb.bone.use_deform:
            continue
        pb.rotation_mode = 'QUATERNION'
        pb.keyframe_insert(data_path="rotation_quaternion", frame=frame)
        if pb.name == "Hips":
            pb.keyframe_insert(data_path="location", frame=frame)


def _finger_curl_pose(finger_angles, thumb_angles, intensity=1.0):
    """Build 30 finger bone rotations for both hands using ZYX order (adduct Z first, then curl Y)."""
    pose = {}
    scale = max(0.0, float(intensity))
    for side, sign in (("Left", 1.0), ("Right", -1.0)):
        for fname, (p_curl, i_curl, d_curl, adduct_z) in finger_angles.items():
            # Positive ry on Left (+X arm) and negative ry on Right (-X arm) curls palmward (-Z)
            pose[f"{side}{fname}Proximal"] = (0.0, sign * p_curl * scale, sign * adduct_z * scale, 'ZYX')
            pose[f"{side}{fname}Intermediate"] = (0.0, sign * i_curl * scale, 0.0, 'ZYX')
            pose[f"{side}{fname}Distal"] = (0.0, sign * d_curl * scale, 0.0, 'ZYX')
        for seg, (tx, ty, tz) in zip(("Proximal", "Intermediate", "Distal"), thumb_angles):
            pose[f"{side}Thumb{seg}"] = (tx * scale, sign * ty * scale, sign * tz * scale, 'ZYX')
    return pose


def closed_fist(intensity=1.0):
    """Anatomical closed combat fist pose for all 30 finger bones."""
    # Adduct fingers side-by-side around Z first, then curl tightly into the palm
    fingers = {
        "Index":  (95.0, 112.0, 80.0,  9.5),
        "Middle": (96.0, 114.0, 82.0,  2.5),
        "Ring":   (96.0, 114.0, 82.0, -4.5),
        "Little": (95.0, 112.0, 80.0, -9.5),
    }
    # Thumb reaches forward/inward at CMC then wraps its IP joints across Index/Middle phalanges
    thumb = [
        (12.0, 28.0, 38.0),
        (6.0,  30.0, 50.0),
        (2.0,  24.0, 38.0),
    ]
    return _finger_curl_pose(fingers, thumb, intensity=intensity)


def relaxed_grip(intensity=0.45):
    """Semi-open natural hand pose for HitReact, KnockDown, GetUp and Defeat."""
    fingers = {
        "Index":  (34.0, 44.0, 30.0,  3.0),
        "Middle": (38.0, 48.0, 34.0,  0.5),
        "Ring":   (42.0, 52.0, 38.0, -2.0),
        "Little": (46.0, 56.0, 42.0, -4.0),
    }
    thumb = [
        (8.0,  10.0, 14.0),
        (4.0,  12.0, 22.0),
        (2.0,  10.0, 16.0),
    ]
    return _finger_curl_pose(fingers, thumb, intensity=intensity / 0.45)


def _right_hand_relaxed_grip(intensity=0.35):
    """Closed left fist with relaxed right-hand grip for 1-arm athletic projectile throwing (RangedThrow)."""
    pose = closed_fist(1.0)
    rg = relaxed_grip(intensity)
    for k, v in rg.items():
        if k.startswith("Right"):
            pose[k] = v
    return pose


def _collect_foot_vertex_groups(mesh_obj):
    """Identify Left/Right foot heel & toe vertex indices from rest mesh + vertex groups."""
    if mesh_obj is None:
        return None
    vgs = mesh_obj.vertex_groups
    vg_ids = {}
    for bname in ("LeftFoot", "LeftToes", "RightFoot", "RightToes"):
        vg = vgs.get(bname)
        vg_ids[bname] = vg.index if vg is not None else -1

    data = {
        "Left": {"all": [], "heel": [], "toe": []},
        "Right": {"all": [], "heel": [], "toe": []},
    }
    for v in mesh_obj.data.vertices:
        weights = {g.group: g.weight for g in v.groups}
        for side in ("Left", "Right"):
            wf = weights.get(vg_ids[f"{side}Foot"], 0.0)
            wt = weights.get(vg_ids[f"{side}Toes"], 0.0)
            if wf + wt >= 0.35:
                data[side]["all"].append(v.index)
                if wt >= 0.30:
                    data[side]["toe"].append(v.index)
                elif wf >= 0.35:
                    data[side]["heel"].append(v.index)

    # Fallback if Toes group is tiny: split by rest-pose Y near mid-foot
    for side in ("Left", "Right"):
        all_idx = data[side]["all"]
        if not all_idx:
            continue
        if len(data[side]["heel"]) < 4 or len(data[side]["toe"]) < 4:
            ys = [mesh_obj.data.vertices[i].co.y for i in all_idx]
            mid_y = 0.5 * (min(ys) + max(ys))
            data[side]["toe"] = [i for i in all_idx if mesh_obj.data.vertices[i].co.y < mid_y]
            data[side]["heel"] = [i for i in all_idx if mesh_obj.data.vertices[i].co.y >= mid_y]
    return data


def _eval_mesh_min_z(mesh_obj, vertex_indices=None):
    """Evaluate deformed world-space min Z over specified vertices (or whole mesh)."""
    depsgraph = bpy.context.evaluated_depsgraph_get()
    eval_obj = mesh_obj.evaluated_get(depsgraph)
    eval_mesh = eval_obj.to_mesh()
    mw = eval_obj.matrix_world
    try:
        verts = eval_mesh.vertices
        if vertex_indices:
            min_z = min((mw @ verts[i].co).z for i in vertex_indices)
        else:
            min_z = min((mw @ v.co).z for v in verts)
    finally:
        eval_obj.to_mesh_clear()
    return min_z


def _get_bone_world_rx_deg(arm_obj, bone_name):
    """Extract current pitch around world X (in degrees) of a pose bone's delta rotation."""
    pb = arm_obj.pose.bones[bone_name]
    r_local = pb.rotation_quaternion.to_matrix()
    m_rest = pb.bone.matrix_local.to_3x3()
    r_world = m_rest @ r_local @ m_rest.inverted()
    return math.degrees(r_world.to_euler('XYZ').x)


def _add_bone_world_rx_deg(arm_obj, bone_name, delta_deg):
    """Adjust a pose bone's local/pose pitch by delta_deg around armature/world X."""
    pb = arm_obj.pose.bones[bone_name]
    r_delta = Euler((math.radians(delta_deg), 0.0, 0.0), 'XYZ').to_matrix()
    m_rest = pb.bone.matrix_local.to_3x3()
    r_delta_local = m_rest.inverted() @ r_delta @ m_rest
    pb.rotation_mode = 'QUATERNION'
    pb.rotation_quaternion = (r_delta_local @ pb.rotation_quaternion.to_matrix()).to_quaternion()


def level_foot_world_horizontal(arm_obj, side, mesh_obj=None, foot_vdata=None, max_pitch_trim=6.0):
    """
    Set LeftFoot or RightFoot so its sole sits horizontal in world XY (keeping only heading yaw around Z),
    then optionally trim world pitch by <= max_pitch_trim deg so heel and forefoot vertices share the same Z.
    """
    pb = arm_obj.pose.bones[f"{side}Foot"]
    if pb.parent is None:
        return
    bpy.context.view_layer.update()

    m_parent_pose = pb.parent.matrix.to_3x3()
    m_foot_rest = pb.bone.matrix_local.to_3x3()
    m_parent_rest = pb.parent.bone.matrix_local.to_3x3()
    m_rel_rest = m_parent_rest.inverted() @ m_foot_rest

    # Measure current horizontal heading yaw (rest vector -> current vector projected on XY)
    rest_fwd = pb.bone.tail_local - pb.bone.head_local
    rest_xy = Vector((rest_fwd.x, rest_fwd.y))
    cur_fwd = pb.tail - pb.head
    cur_xy = Vector((cur_fwd.x, cur_fwd.y))
    if rest_xy.length > 1e-4 and cur_xy.length > 1e-4:
        # 2D signed angle from rest_xy to cur_xy around +Z
        a1 = math.atan2(rest_xy.y, rest_xy.x)
        a2 = math.atan2(cur_xy.y, cur_xy.x)
        yaw_rad = a2 - a1
    else:
        yaw_rad = 0.0

    r_yaw = Euler((0.0, 0.0, yaw_rad), 'XYZ').to_matrix()
    target_foot_world = r_yaw @ m_foot_rest
    q_foot = ((m_parent_pose @ m_rel_rest).inverted() @ target_foot_world).to_quaternion()
    pb.rotation_mode = 'QUATERNION'
    pb.rotation_quaternion = q_foot
    bpy.context.view_layer.update()

    # Vertex-level sole flatness polish (compensates slight heel/arch slope in source mesh)
    if mesh_obj is not None and foot_vdata and foot_vdata[side]["heel"] and foot_vdata[side]["toe"]:
        heel_vs = foot_vdata[side]["heel"]
        toe_vs = foot_vdata[side]["toe"]
        total_trim = 0.0
        for _ in range(4):
            hz = _eval_mesh_min_z(mesh_obj, heel_vs)
            tz = _eval_mesh_min_z(mesh_obj, toe_vs)
            diff = hz - tz  # positive => heel is higher than toes => pitch toes UP (negative rot around +X relative to -Y forward)
            if abs(diff) < 0.0005:
                break
            # Foot length ~0.18 m => asin(diff / 0.16)
            trim_deg = max(-max_pitch_trim, min(max_pitch_trim, -math.degrees(math.atan2(diff, 0.16))))
            trim_deg = max(-max_pitch_trim - total_trim, min(max_pitch_trim - total_trim, trim_deg))
            if abs(trim_deg) < 0.05:
                break
            total_trim += trim_deg
            r_pitch = Euler((math.radians(trim_deg), 0.0, 0.0), 'XYZ').to_matrix()
            # Apply pitch around the foot's horizontal heading axis (r_yaw @ X)
            r_trim_world = r_yaw @ r_pitch @ r_yaw.inverted()
            q_foot = ((m_parent_pose @ m_rel_rest).inverted() @ (r_trim_world @ target_foot_world)).to_quaternion()
            pb.rotation_quaternion = q_foot
            target_foot_world = r_trim_world @ target_foot_world
            bpy.context.view_layer.update()


def _get_segment_world_pitch_deg(arm_obj, bone_name):
    """World pitch (degrees) of bone segment (tail - head) from straight-down (-Z) toward back (+Y) vs front (-Y)."""
    pb = arm_obj.pose.bones[bone_name]
    v = pb.tail - pb.head
    return math.degrees(math.atan2(v.y, -v.z))


def _get_knee_flex_deg(arm_obj, side):
    """
    Anatomical sagittal knee flexion in degrees (shin_pitch - thigh_pitch):
    >= 0 means knee bends naturally backward; < 0 indicates inverted hyperextension.
    """
    thigh_pitch = _get_segment_world_pitch_deg(arm_obj, f"{side}UpperLeg")
    shin_pitch = _get_segment_world_pitch_deg(arm_obj, f"{side}LowerLeg")
    return shin_pitch - thigh_pitch


def _equalize_stance_feet(arm_obj, mesh_obj, foot_vdata):
    """
    Level both soles horizontally and balance L/R shoe Z while preserving natural anatomical knee flexion
    (knee_flex >= MIN_KNEE_FLEX) on both legs and keeping both feet grounded at the same floor level.
    """
    if mesh_obj is None or not foot_vdata:
        return
    left_vs = foot_vdata["Left"]["all"]
    right_vs = foot_vdata["Right"]["all"]
    if not left_vs or not right_vs:
        return

    MIN_KNEE_FLEX = 4.0

    # Clamp any starting negative/near-zero knee flexion before equalizing soles
    for side in ("Left", "Right"):
        kf = _get_knee_flex_deg(arm_obj, side)
        if kf < MIN_KNEE_FLEX:
            _add_bone_world_rx_deg(arm_obj, f"{side}LowerLeg", MIN_KNEE_FLEX - kf)

    level_foot_world_horizontal(arm_obj, "Left", mesh_obj, foot_vdata)
    level_foot_world_horizontal(arm_obj, "Right", mesh_obj, foot_vdata)

    for _ in range(24):
        lz = _eval_mesh_min_z(mesh_obj, left_vs)
        rz = _eval_mesh_min_z(mesh_obj, right_vs)
        diff = lz - rz
        if abs(diff) <= 0.0005:
            break

        step_deg = min(8.0, max(0.35, abs(diff) * 280.0))
        left_flex = _get_knee_flex_deg(arm_obj, "Left")
        right_flex = _get_knee_flex_deg(arm_obj, "Right")
        left_shin_pitch = _get_segment_world_pitch_deg(arm_obj, "LeftLowerLeg")
        left_thigh_pitch = _get_segment_world_pitch_deg(arm_obj, "LeftUpperLeg")
        right_thigh_pitch = _get_segment_world_pitch_deg(arm_obj, "RightUpperLeg")

        if diff > 0:
            # Left foot is higher than Right foot: extend Left knee safely above MIN_KNEE_FLEX
            # or flex Right knee gently to bring Right sole up to Left sole.
            if left_flex > MIN_KNEE_FLEX + 1.5 and left_shin_pitch > 3.5:
                ext = min(step_deg * 0.85, max(0.0, left_flex - MIN_KNEE_FLEX))
                if ext > 0.05:
                    _add_bone_world_rx_deg(arm_obj, "LeftLowerLeg", -ext)
            else:
                _add_bone_world_rx_deg(arm_obj, "RightLowerLeg", step_deg * 0.85)
                if right_flex > 22.0:
                    _add_bone_world_rx_deg(arm_obj, "RightUpperLeg", -step_deg * 0.30)
                if left_flex > 26.0 and left_thigh_pitch < -14.0:
                    _add_bone_world_rx_deg(arm_obj, "LeftUpperLeg", min(step_deg * 0.20, (-12.0) - left_thigh_pitch))
        else:
            # Right foot is higher than Left foot: extend Right knee gently without crossing MIN_KNEE_FLEX,
            # then bring RightUpperLeg closer to vertical, and flex Left leg cleanly to drop Hips.
            if right_flex > MIN_KNEE_FLEX + 1.5:
                ext = min(step_deg * 0.85, max(0.0, right_flex - MIN_KNEE_FLEX))
                if ext > 0.05:
                    _add_bone_world_rx_deg(arm_obj, "RightLowerLeg", -ext)
                if right_thigh_pitch > 8.0:
                    _add_bone_world_rx_deg(arm_obj, "RightUpperLeg", -min(step_deg * 0.20, right_thigh_pitch - 6.0))
            else:
                if right_thigh_pitch > 5.0:
                    _add_bone_world_rx_deg(arm_obj, "RightUpperLeg", -min(step_deg * 0.70, right_thigh_pitch - 4.0))
                # Flex Left hip & knee equally so shin stays near vertical while Hips lowers cleanly
                flex_step = step_deg * 0.50
                _add_bone_world_rx_deg(arm_obj, "LeftUpperLeg", -flex_step)
                _add_bone_world_rx_deg(arm_obj, "LeftLowerLeg", flex_step)

        # Enforce hard anatomical knee flexion floor on both legs after each step
        for side in ("Left", "Right"):
            kf = _get_knee_flex_deg(arm_obj, side)
            if kf < MIN_KNEE_FLEX:
                _add_bone_world_rx_deg(arm_obj, f"{side}LowerLeg", MIN_KNEE_FLEX - kf)

        level_foot_world_horizontal(arm_obj, "Left", mesh_obj, foot_vdata)
        level_foot_world_horizontal(arm_obj, "Right", mesh_obj, foot_vdata)


def ground_pose_to_floor(arm_obj, mesh_obj, foot_vdata=None, mode="both", target_z=0.0):
    """
    Ground current pose so supporting foot (or lowest mesh point) rests on target_z (default Z=0.0).
    mode:
      - 'both': level both feet horizontally, equalize L/R shoe sole Z, shift Hips Z so soles sit at target_z.
      - 'right': level RightFoot horizontally, shift Hips Z so RightFoot sole sits at target_z (Left leg kicking).
      - 'left': level LeftFoot horizontally, shift Hips Z so LeftFoot sole sits at target_z (Right leg kicking).
      - 'min': keep current leg angles (e.g. KnockDown / Walk) and shift Hips Z so min(all mesh verts) == target_z.
    """
    if mesh_obj is None:
        return 0.0
    bpy.context.view_layer.update()

    if mode == "both":
        _equalize_stance_feet(arm_obj, mesh_obj, foot_vdata)
        vs = (foot_vdata["Left"]["all"] + foot_vdata["Right"]["all"]) if foot_vdata else None
        cur_min_z = _eval_mesh_min_z(mesh_obj, vs)
    elif mode == "right":
        level_foot_world_horizontal(arm_obj, "Right", mesh_obj, foot_vdata)
        vs = foot_vdata["Right"]["all"] if (foot_vdata and foot_vdata["Right"]["all"]) else None
        cur_min_z = _eval_mesh_min_z(mesh_obj, vs)
    elif mode == "left":
        level_foot_world_horizontal(arm_obj, "Left", mesh_obj, foot_vdata)
        vs = foot_vdata["Left"]["all"] if (foot_vdata and foot_vdata["Left"]["all"]) else None
        cur_min_z = _eval_mesh_min_z(mesh_obj, vs)
    else:
        cur_min_z = _eval_mesh_min_z(mesh_obj, None)

    dz = target_z - cur_min_z
    pb_hips = arm_obj.pose.bones["Hips"]
    m_rest = pb_hips.bone.matrix_local.to_3x3()
    pb_hips.location = pb_hips.location + (m_rest.inverted() @ Vector((0.0, 0.0, dz)))
    bpy.context.view_layer.update()
    return _eval_mesh_min_z(mesh_obj, None)


def _apply_fcurve_tangent_profiles(act, frames_sorted, frame_tangent_modes):
    """Apply per-frame Bezier tangent profiles to fight animation fcurves for crisp snap & organic settle."""
    if not (act.layers and act.slots):
        return
    cb = act.layers[0].strips[0].channelbag(act.slots[0])
    tmodes = frame_tangent_modes or {}

    for fc in cb.fcurves:
        kps = fc.keyframe_points
        n_kp = len(kps)
        if n_kp == 0:
            continue

        # Pass 1: apply built-in Blender handle modes so fc.update() computes solid default handles
        def _norm_handle(m):
            if m in ("FREE", "ALIGNED", "VECTOR", "AUTO", "AUTO_CLAMPED"):
                return m
            if m in ("EASE_OUT", "EASE_IN"):
                return "AUTO"
            return "AUTO_CLAMPED"

        for idx, kp in enumerate(kps):
            f = int(round(kp.co.x))
            mode = tmodes.get(f, "AUTO_CLAMPED")
            if isinstance(mode, tuple):
                l_mode, r_mode = _norm_handle(mode[0]), _norm_handle(mode[1])
            elif mode == "SNAP_OUT":
                l_mode, r_mode = "AUTO_CLAMPED", "VECTOR"
            elif mode == "SNAP_IN":
                l_mode, r_mode = "VECTOR", "AUTO_CLAMPED"
            elif mode == "EASE_OUT":
                l_mode, r_mode = "AUTO_CLAMPED", "AUTO"
            elif mode in ("LOOP", "SETTLE_IN", "FLAT"):
                l_mode, r_mode = "AUTO_CLAMPED", "AUTO_CLAMPED"
            elif mode in ("VECTOR", "AUTO", "AUTO_CLAMPED"):
                l_mode, r_mode = mode, mode
            else:
                l_mode, r_mode = "AUTO_CLAMPED", "AUTO_CLAMPED"

            kp.interpolation = 'BEZIER'
            kp.handle_left_type = l_mode
            kp.handle_right_type = r_mode
        fc.update()

        # Pass 2: customize FREE handles for flat landings and seamless cyclic loops
        if n_kp >= 2:
            for idx, kp in enumerate(kps):
                f = int(round(kp.co.x))
                mode = tmodes.get(f)
                if mode == "FLAT":
                    hl_dx = max(0.35, kp.co.x - kp.handle_left.x)
                    hr_dx = max(0.35, kp.handle_right.x - kp.co.x)
                    kp.handle_left_type = 'FREE'
                    kp.handle_right_type = 'FREE'
                    kp.handle_left = (kp.co.x - hl_dx, kp.co.y)
                    kp.handle_right = (kp.co.x + hr_dx, kp.co.y)
                elif mode == "SETTLE_IN" and idx > 0:
                    hl_dx = max(0.45, kp.co.x - kp.handle_left.x)
                    kp.handle_left_type = 'FREE'
                    kp.handle_left = (kp.co.x - hl_dx, kp.co.y)

            first_f = int(round(kps[0].co.x))
            last_f = int(round(kps[-1].co.x))
            if tmodes.get(first_f) == "LOOP" and tmodes.get(last_f) == "LOOP" and n_kp >= 3:
                kp0 = kps[0]
                kp1 = kps[1]
                kpn = kps[-1]
                kpn_prev = kps[-2]
                dt_next = max(1.0, kp1.co.x - kp0.co.x)
                dt_prev = max(1.0, kpn.co.x - kpn_prev.co.x)
                # Periodic Catmull-like tangent slope matching across loop boundary
                slope = (kp1.co.y - kpn_prev.co.y) / (dt_next + dt_prev)
                h_r_len = dt_next / 3.0
                h_l_len = dt_prev / 3.0
                kp0.handle_right_type = 'FREE'
                kp0.handle_left_type = 'FREE'
                kp0.handle_right = (kp0.co.x + h_r_len, kp0.co.y + slope * h_r_len)
                kp0.handle_left = (kp0.co.x - h_l_len, kp0.co.y - slope * h_l_len)

                kpn.handle_left_type = 'FREE'
                kpn.handle_right_type = 'FREE'
                kpn.handle_left = (kpn.co.x - h_l_len, kpn.co.y - slope * h_l_len)
                kpn.handle_right = (kpn.co.x + h_r_len, kpn.co.y + slope * h_r_len)
            fc.update()


def _enforce_continuous_grounding_and_knees(arm_obj, act, clip_name, mesh_obj, foot_vdata, ground_modes):
    """
    Sample every frame of the baked curve, fixing any interpolated knee hyperextension
    (knee_flex < MIN_KNEE_FLEX) and floor sinking (min_z < -0.0025 m) or floating in full-stance clips.
    Only inserts corrective bone keys when a frame actually drifts out of bounds, keeping curves clean.
    """
    if mesh_obj is None or not foot_vdata or not ground_modes:
        return
    if not keyframes_has_range(act):
        return

    MIN_KNEE_FLEX = 4.0
    start_f = int(round(act.frame_range[0]))
    end_f = int(round(act.frame_range[1]))
    if end_f <= start_f:
        return

    scene = bpy.context.scene
    arm_obj.data.pose_position = 'POSE'
    arm_obj.animation_data.action = act

    # Determine whether every frame is a grounded two-foot/one-foot contact clip
    all_both = clip_name in (
        "Idle", "BlockStand", "Crouch", "Victory", "HitReact", "HitReactHeavy",
        "LightPunch", "HeavyPunch", "ComboPunchFinisher", "Throw", "RangedThrow",
    )
    keep_support_floor = clip_name in (
        "WalkForward", "WalkBackward", "CrouchWalkForward", "CrouchWalkBackward",
        "DashForward", "DashBackward", "Turn180", "BlockCrouch",
    )

    pb_hips = arm_obj.pose.bones["Hips"]
    m_hips_rest = pb_hips.bone.matrix_local.to_3x3()
    m_hips_rest_inv = m_hips_rest.inverted()

    for pass_idx in range(3):
        any_inserted = False
        knee_inserted_bones = set()
        for f in range(start_f, end_f + 1):
            scene.frame_set(f)
            bpy.context.view_layer.update()

            knee_changed = False
            for side in ("Left", "Right"):
                kf = _get_knee_flex_deg(arm_obj, side)
                if kf < MIN_KNEE_FLEX:
                    _add_bone_world_rx_deg(arm_obj, f"{side}LowerLeg", (MIN_KNEE_FLEX + 0.55) - kf)
                    pb_leg = arm_obj.pose.bones[f"{side}LowerLeg"]
                    pb_leg.keyframe_insert(data_path="rotation_quaternion", frame=f)
                    knee_inserted_bones.add(f'pose.bones["{side}LowerLeg"].rotation_quaternion')
                    knee_changed = True
                    any_inserted = True

            if knee_changed:
                bpy.context.view_layer.update()

            mz = _eval_mesh_min_z(mesh_obj, None)
            if clip_name == "Idle":
                lz = _eval_mesh_min_z(mesh_obj, foot_vdata["Left"]["all"])
                rz = _eval_mesh_min_z(mesh_obj, foot_vdata["Right"]["all"])
                cur_sole_z = min(lz, rz)
                if abs(cur_sole_z) > 0.0012:
                    dz = -cur_sole_z
                    pb_hips.location = pb_hips.location + (m_hips_rest_inv @ Vector((0.0, 0.0, dz)))
                    pb_hips.keyframe_insert(data_path="location", frame=f)
                    any_inserted = True
            elif mz < -0.0020:
                dz = -mz + 0.0005
                pb_hips.location = pb_hips.location + (m_hips_rest_inv @ Vector((0.0, 0.0, dz)))
                pb_hips.keyframe_insert(data_path="location", frame=f)
                any_inserted = True
            elif (all_both or keep_support_floor) and mz > 0.0045:
                dz = -mz
                pb_hips.location = pb_hips.location + (m_hips_rest_inv @ Vector((0.0, 0.0, dz)))
                pb_hips.keyframe_insert(data_path="location", frame=f)
                any_inserted = True

        # Ensure inserted Hips.location / corrective LowerLeg keys use AUTO_CLAMPED cleanly
        if any_inserted and act.layers and act.slots:
            cb = act.layers[0].strips[0].channelbag(act.slots[0])
            for fc in cb.fcurves:
                if fc.data_path == 'pose.bones["Hips"].location' or fc.data_path in knee_inserted_bones:
                    for kp in fc.keyframe_points:
                        kp.interpolation = 'BEZIER'
                        kp.handle_left_type = 'AUTO_CLAMPED'
                        kp.handle_right_type = 'AUTO_CLAMPED'
                    fc.update()
        else:
            break


def keyframes_has_range(act):
    return act is not None and (act.frame_range[1] - act.frame_range[0]) >= 1.0


def build_action_from_keyframes(
    arm_obj,
    action_name,
    keyframes,
    mesh_obj=None,
    foot_vdata=None,
    frame_ground_modes=None,
    frame_tangent_modes=None,
):
    """Create or replace an Action on arm_obj from {frame: pose_dict}, with grounding and Bezier tangent profiles."""
    if action_name in bpy.data.actions:
        bpy.data.actions.remove(bpy.data.actions[action_name])
    act = bpy.data.actions.new(name=action_name)
    act.use_fake_user = True
    if not arm_obj.animation_data:
        arm_obj.animation_data_create()
    arm_obj.animation_data.action = act

    modes = frame_ground_modes or {}
    frames_sorted = sorted(keyframes.keys())
    for frame in frames_sorted:
        apply_pose_dict(arm_obj, keyframes[frame])
        gmode = modes.get(frame)
        if gmode:
            ground_pose_to_floor(arm_obj, mesh_obj, foot_vdata=foot_vdata, mode=gmode, target_z=0.0)
        key_all_deform_bones(arm_obj, frame)

    _apply_fcurve_tangent_profiles(act, frames_sorted, frame_tangent_modes)
    _enforce_continuous_grounding_and_knees(arm_obj, act, action_name, mesh_obj, foot_vdata, modes)
    return act


# ---------------------------------------------------------------------------
# Fighting Stance Base Pose & Modular Style/Weight Animation Generators (60 FPS)
# ---------------------------------------------------------------------------

def merge_pose(base, overrides):
    p = dict(base)
    p.update(overrides)
    return p


def _lerp_bone_tuple(a, b, t):
    if len(a) >= 3 and len(b) >= 3:
        x = a[0] + (b[0] - a[0]) * t
        y = a[1] + (b[1] - a[1]) * t
        z = a[2] + (b[2] - a[2]) * t
        if len(a) > 3:
            return (x, y, z, a[3])
        if len(b) > 3:
            return (x, y, z, b[3])
        return (x, y, z)
    return b


def _build_kinetic_lead_pose(ant_pose, hit_pose, is_kick=False):
    """Create overlapping-action anticipation->impact lead pose: hips lead (~65%), torso follows (~35%), limbs/head lag (~15%)."""
    lead = dict(ant_pose)
    hips_bones = ("HipsOffset", "Hips", "LeftUpperLeg", "LeftLowerLeg", "RightUpperLeg", "RightLowerLeg")
    torso_bones = ("Spine", "Chest", "UpperChest")
    limb_bones = (
        "Neck", "Head",
        "LeftShoulder", "LeftUpperArm", "LeftLowerArm", "LeftHand",
        "RightShoulder", "RightUpperArm", "RightLowerArm", "RightHand",
    )
    for b in hips_bones:
        if b in ant_pose and b in hit_pose:
            t = 0.45 if (is_kick and b.startswith("Left")) else 0.65
            lead[b] = _lerp_bone_tuple(ant_pose[b], hit_pose[b], t)
    for b in torso_bones:
        if b in ant_pose and b in hit_pose:
            lead[b] = _lerp_bone_tuple(ant_pose[b], hit_pose[b], 0.35)
    for b in limb_bones:
        if b in ant_pose and b in hit_pose:
            lead[b] = _lerp_bone_tuple(ant_pose[b], hit_pose[b], 0.14)
    return lead


def _build_weight_shift_overlap_pose(hit_pose, follow_pose):
    """Mid-active follow pose: hips/knees absorb weight shift slightly ahead of upper-body follow-through (zero XZ root motion)."""
    ov = dict(hit_pose)
    for b, t in (
        ("HipsOffset", 0.70),
        ("Hips", 0.80),
        ("LeftUpperLeg", 0.75),
        ("LeftLowerLeg", 0.75),
        ("RightUpperLeg", 0.75),
        ("RightLowerLeg", 0.75),
        ("Spine", 0.55),
        ("Chest", 0.50),
        ("UpperChest", 0.45),
        ("Neck", 0.35),
        ("Head", 0.30),
    ):
        if b in hit_pose and b in follow_pose:
            val = _lerp_bone_tuple(hit_pose[b], follow_pose[b], t)
            if b == "HipsOffset":
                val = (0.0, 0.0, val[2])
            ov[b] = val
    return ov


def get_idle_stance(breath=0.0, style="heavy_brawler", phase=0.0, fighter_name=None):
    """
    Balanced fighting stance facing -Y (side-on to 2.5D camera) customized per fighter_name and fighting_style.
    Hips keep rx = 0.0 so the pelvis/torso stay upright, Spine+Chest+UpperChest sum stays in 2-6 deg,
    front LeftFoot stays clearly ahead of Hips (shin near vertical), and RightFoot sits behind Hips.
    Optional `phase` modulates subtle asymmetric bounce, shoulder sway, head tracking & wrist tension.
    """
    if fighter_name == "Gabubu":
        # Gabubu (Stage Rocker): rhythmic on-beat rock groove, head/shoulders nodding cleanly on beat, energetic mid-high fists
        beat = math.sin(phase * 1.45)
        return {
            "HipsOffset":    (0.0, 0.0, -0.040 - 0.008 * abs(beat) - 0.005 * breath),
            "Hips":          (0.0, 1.8 * beat, 21.0 + 2.2 * beat + 1.2 * breath),
            "Spine":         (1.6 + 1.2 * breath, -1.6 * beat, 3.0 - 1.5 * beat),
            "Chest":         (1.6 + 1.1 * breath, 1.4 * beat, 3.5 + 1.2 * beat),
            "UpperChest":    (1.2 + 0.8 * beat, 0.0, 2.0 - 0.8 * beat),
            "Neck":          (-2.0 + 2.6 * beat - 0.8 * breath, 0.8 * beat, -12.0 - 1.4 * beat),
            "Head":          (-1.5 + 3.2 * beat, 1.2 * beat, -12.0 - 1.0 * beat),
            # Lead left fist held at energetic mid-high concert guard marking rhythm
            "LeftShoulder":  (0.0, 12.0 + 2.8 * beat, -12.0 - 1.5 * breath),
            "LeftUpperArm":  (-10.0 + 2.2 * beat, 48.0 - 3.5 * breath, -54.0 + 3.5 * beat),
            "LeftLowerArm":  (12.0, -30.0 + 2.0 * beat, -94.0 + 4.5 * breath),
            "LeftHand":      (-10.0 + 2.5 * beat, 0.0, 10.0),
            # Rear right fist coiled tightly near sternum/ribcage ready to shred/strike
            "RightShoulder": (0.0, -12.0 - 2.8 * beat, 12.0 + 1.5 * breath),
            "RightUpperArm": (-6.0 - 2.2 * beat, -52.0 + 3.5 * breath, 48.0 - 3.0 * beat),
            "RightLowerArm": (12.0, 32.0 - 2.0 * beat, 98.0 - 4.5 * breath),
            "RightHand":     (-10.0 - 2.5 * beat, 0.0, -10.0),
            # Planted rhythmic rocker base (auto-leveled to Z=0)
            "LeftUpperLeg":  (-28.0 - 1.8 * abs(beat), -5.0, 6.0),
            "LeftLowerLeg":  (10.0 + 3.2 * abs(beat), 0.0, 0.0),
            "LeftFoot":      (18.0 - 1.2 * abs(beat), 0.0, 0.0),
            "RightUpperLeg": (15.0 - 1.2 * abs(beat), 6.0, -5.0),
            "RightLowerLeg": (8.0 + 2.4 * abs(beat), 0.0, 0.0),
            "RightFoot":     (-23.0 - 1.0 * abs(beat), 0.0, 0.0),
        }

    if fighter_name == "Enomoto":
        # Enomoto (Modern Gentleman / Duelist): upright bladed fencing posture, calm aristocratic poise
        return {
            "HipsOffset":    (0.0, 0.0, -0.032 - 0.003 * breath),
            "Hips":          (0.0, 0.0, 32.0 + 0.7 * phase),
            "Spine":         (0.8 + 0.7 * breath, 0.0, 3.0 - 0.5 * phase),
            "Chest":         (1.0 + 0.8 * breath, 0.0, 3.0),
            "UpperChest":    (0.8 + 0.4 * breath, 0.0, 2.0),
            "Neck":          (-2.0 - 0.5 * breath, 0.0, -22.0 - 0.6 * phase),
            "Head":          (-1.5 - 0.4 * phase, 0.0, -18.0),
            # Lead left arm extended in classic poised high duelist guard
            "LeftShoulder":  (0.0, 10.0 + 1.0 * breath, -14.0),
            "LeftUpperArm":  (-14.0 + 0.8 * phase, 34.0 - 1.8 * breath, -46.0 + 1.5 * breath),
            "LeftLowerArm":  (10.0, -28.0, -78.0 + 2.0 * phase),
            "LeftHand":      (-8.0 + 1.2 * breath, 0.0, 10.0),
            # Rear right hand poised refinedly close to chest/waist ready for Estocada
            "RightShoulder": (0.0, -12.0 - 1.0 * breath, 12.0),
            "RightUpperArm": (-2.0 - 0.8 * phase, -52.0 + 1.8 * breath, 48.0 - 1.2 * breath),
            "RightLowerArm": (12.0, 34.0, 104.0 - 1.8 * phase),
            "RightHand":     (-10.0 - 1.0 * breath, 0.0, -10.0),
            # Refined bladed fencing footwork base (auto-leveled to Z=0)
            "LeftUpperLeg":  (-27.0 - 0.6 * breath, -4.0, 5.0),
            "LeftLowerLeg":  (8.0 + 1.1 * breath, 0.0, 0.0),
            "LeftFoot":      (19.0, 0.0, 0.0),
            "RightUpperLeg": (16.0 - 0.5 * breath, 5.0, -5.0),
            "RightLowerLeg": (7.0 + 1.0 * breath, 0.0, 0.0),
            "RightFoot":     (-23.0, 0.0, 0.0),
        }

    if fighter_name == "Isaac":
        # Isaac (Emerald Strength): planted elastic athletic stance with strong shoulder presence & forearm power pulse
        pulse = 0.6 * breath + 0.4 * phase
        return {
            "HipsOffset":    (0.0, 0.0, -0.042 - 0.006 * abs(breath)),
            "Hips":          (0.0, 0.6 * phase, 20.0 + 1.4 * phase),
            "Spine":         (1.6 + 1.2 * breath, 0.0, 3.0 - 0.8 * phase),
            "Chest":         (1.8 + 1.4 * breath, 0.0, 3.5 + 0.6 * phase),
            "UpperChest":    (1.2 + 0.8 * breath, 0.0, 2.0),
            "Neck":          (-2.5 - 0.8 * breath, 0.0, -13.0 - 0.8 * phase),
            "Head":          (-2.0 - 0.5 * phase, 0.0, -13.0),
            # Strong emerald-power guard: compact broad shoulders & rhythmic clenched forearm tension
            "LeftShoulder":  (0.0, 14.0 + 2.2 * pulse, -14.0),
            "LeftUpperArm":  (-10.0 + 1.4 * pulse, 46.0 - 3.0 * pulse, -62.0 + 2.5 * pulse),
            "LeftLowerArm":  (14.0, -36.0 + 1.5 * pulse, -106.0 + 4.0 * pulse),
            "LeftHand":      (-12.0 + 1.8 * pulse, 0.0, 12.0),
            "RightShoulder": (0.0, -14.0 - 2.2 * pulse, 14.0),
            "RightUpperArm": (-10.0 - 1.4 * pulse, -46.0 + 3.0 * pulse, 62.0 - 2.5 * pulse),
            "RightLowerArm": (14.0, 36.0 - 1.5 * pulse, 108.0 - 4.0 * pulse),
            "RightHand":     (-12.0 - 1.8 * pulse, 0.0, -12.0),
            # Grounded spring-loaded emerald base (auto-leveled to Z=0)
            "LeftUpperLeg":  (-29.0 - 1.2 * abs(breath), -5.0, 6.0),
            "LeftLowerLeg":  (10.0 + 2.2 * abs(breath), 0.0, 0.0),
            "LeftFoot":      (19.0 - 0.8 * abs(breath), 0.0, 0.0),
            "RightUpperLeg": (16.0 - 0.9 * abs(breath), 6.0, -5.0),
            "RightLowerLeg": (9.0 + 1.8 * abs(breath), 0.0, 0.0),
            "RightFoot":     (-25.0 - 0.8 * abs(breath), 0.0, 0.0),
        }

    if style == "street_scrappy":
        # Tiago: open asymmetrical street stance, looser/lower hands, rhythmic street ginga
        return {
            "HipsOffset":    (0.0, 0.010 * phase, -0.036 + 0.008 * abs(phase) - 0.006 * breath),
            "Hips":          (0.0, 1.4 * breath + 1.2 * phase, 18.0 + 2.5 * breath + 1.8 * phase),
            "Spine":         (2.0 + 1.4 * breath, 2.0 * breath - 1.2 * phase, 3.0 - 2.5 * breath),
            "Chest":         (1.5 + 1.1 * breath, 1.5 * breath, 3.0 + 1.2 * phase),
            "UpperChest":    (1.0 + 0.6 * breath, 0.0, 2.0 - 1.0 * phase),
            "Neck":          (-2.5 - 0.9 * breath, 0.0, -8.0 - 1.5 * phase),
            "Head":          (-2.0 - 0.8 * phase, 0.6 * phase, -10.0 - 1.0 * phase),
            # Lead left arm relaxed/lower in front (loose ginga sway)
            "LeftShoulder":  (0.0, 8.0 + 2.0 * breath, -8.0 - 1.5 * phase),
            "LeftUpperArm":  (-4.0 + 2.0 * phase, 62.0 - 4.0 * breath, -42.0 + 4.0 * breath - 3.0 * phase),
            "LeftLowerArm":  (6.0, -18.0 + 2.0 * phase, -64.0 + 4.0 * breath),
            "LeftHand":      (-6.0 + 2.5 * phase, 0.0, 6.0 + 2.0 * breath),
            # Rear right arm loose near chest/ribcage
            "RightShoulder": (0.0, -8.0 - 2.0 * breath, 8.0 + 1.5 * phase),
            "RightUpperArm": (-3.0 - 2.0 * phase, -60.0 + 4.0 * breath, 34.0 - 3.0 * breath + 2.5 * phase),
            "RightLowerArm": (8.0, 22.0 - 2.0 * phase, 74.0 - 4.0 * breath),
            "RightHand":     (-8.0 - 2.5 * phase, 0.0, -8.0 - 2.0 * breath),
            # Balanced stride: front shin near vertical, rear foot moderately back (auto-leveled to Z=0)
            "LeftUpperLeg":  (-27.0 - 1.5 * breath, -6.0, 6.0),
            "LeftLowerLeg":  (8.0 + 2.5 * breath, 0.0, 0.0),
            "LeftFoot":      (19.0 - 1.0 * breath, 0.0, 0.0),
            "RightUpperLeg": (15.0 - 1.0 * breath, 6.0, -5.0),
            "RightLowerLeg": (7.0 + 2.0 * breath, 0.0, 0.0),
            "RightFoot":     (-22.0 - 1.0 * breath, 0.0, 0.0),
        }

    if style == "technical_striker":
        # Jompes (Shadow Sentinel): disciplined martial-arts stance, crisp subtle pulse & locked guard
        return {
            "HipsOffset":    (0.0, 0.0, -0.036 - 0.004 * breath),
            "Hips":          (0.0, 0.0, 26.0 + 1.0 * phase),
            "Spine":         (1.5 + 0.9 * breath, 0.0, 4.0 - 0.8 * phase),
            "Chest":         (1.5 + 1.0 * breath, 0.0, 3.0),
            "UpperChest":    (1.0 + 0.5 * breath, 0.0, 2.0),
            "Neck":          (-2.5 - 0.7 * breath, 0.0, -18.0 - 0.8 * phase),
            "Head":          (-2.0 - 0.5 * phase, 0.0, -16.0),
            # Lead left hand high, subtle technical micro-adjustment
            "LeftShoulder":  (0.0, 14.0 + 1.2 * breath, -14.0),
            "LeftUpperArm":  (-12.0 + 1.0 * phase, 42.0 - 2.2 * breath, -52.0 + 1.8 * breath),
            "LeftLowerArm":  (12.0, -32.0, -96.0 + 2.5 * phase),
            "LeftHand":      (-10.0 + 1.5 * breath, 0.0, 12.0),
            # Rear right hand tightly tucked near chin/chest
            "RightShoulder": (0.0, -14.0 - 1.2 * breath, 14.0),
            "RightUpperArm": (-6.0 - 1.0 * phase, -42.0 + 2.2 * breath, 66.0 - 1.5 * breath),
            "RightLowerArm": (14.0, 42.0, 118.0 - 2.0 * phase),
            "RightHand":     (-12.0 - 1.5 * breath, 0.0, -12.0),
            # Compact grounded martial stance (front shin near vertical, auto-leveled to Z=0)
            "LeftUpperLeg":  (-28.0 - 0.8 * breath, -5.0, 5.0),
            "LeftLowerLeg":  (8.0 + 1.4 * breath, 0.0, 0.0),
            "LeftFoot":      (20.0, 0.0, 0.0),
            "RightUpperLeg": (15.0 - 0.6 * breath, 5.0, -5.0),
            "RightLowerLeg": (8.0 + 1.2 * breath, 0.0, 0.0),
            "RightFoot":     (-23.0, 0.0, 0.0),
        }

    if style == "agile_striker":
        # Rochard (Vasco Jacket): athletic springy boxer/capoeira bounce centered between both feet
        return {
            "HipsOffset":    (0.0, -0.012 * phase, -0.032 - 0.012 * abs(breath) + 0.008 * phase),
            "Hips":          (0.0, 1.4 * breath - 1.0 * phase, 22.0 + 3.0 * breath + 2.0 * phase),
            "Spine":         (2.0 + 1.5 * breath, -1.5 * breath + 1.2 * phase, 4.0 - 1.5 * phase),
            "Chest":         (2.0 + 1.5 * breath, -1.2 * breath, 4.0 + 1.0 * phase),
            "UpperChest":    (1.0 + 0.8 * breath, 0.0, 2.0),
            "Neck":          (-2.5 - 1.0 * breath, 0.0, -14.0 - 1.5 * phase),
            "Head":          (-2.0 + 0.8 * phase, -0.8 * phase, -14.0),
            "LeftShoulder":  (0.0, 12.0 + 2.5 * breath, -12.0),
            "LeftUpperArm":  (-8.0 + 2.5 * phase, 52.0 - 4.5 * breath, -56.0 + 4.5 * breath),
            "LeftLowerArm":  (12.0, -32.0 + 2.5 * phase, -96.0 + 5.0 * breath),
            "LeftHand":      (-10.0 + 2.0 * phase, 0.0, 10.0),
            "RightShoulder": (0.0, -12.0 - 2.5 * breath, 12.0),
            "RightUpperArm": (-8.0 - 2.5 * phase, -52.0 + 4.5 * breath, 56.0 - 4.5 * breath),
            "RightLowerArm": (10.0, 34.0 - 2.5 * phase, 104.0 - 5.0 * breath),
            "RightHand":     (-10.0 - 2.0 * phase, 0.0, -10.0),
            "LeftUpperLeg":  (-27.0 - 2.2 * abs(breath), -4.0, 4.0),
            "LeftLowerLeg":  (8.0 + 4.0 * abs(breath), 0.0, 0.0),
            "LeftFoot":      (19.0 - 1.5 * abs(breath), 0.0, 0.0),
            "RightUpperLeg": (15.0 - 1.5 * abs(breath), 5.0, -4.0),
            "RightLowerLeg": (8.0 + 3.5 * abs(breath), 0.0, 0.0),
            "RightFoot":     (-23.0 - 1.5 * abs(breath), 0.0, 0.0),
        }

    if style == "boss_executive":
        # Ibaneis (Boss Executive, 1.70m / 120kg): vigilant, heavy authoritative command stance
        # Upright torso, commanding lead left fist guard, rear right hand poised firmly near waist/chest, deep planted base
        return {
            "HipsOffset":    (0.0, 0.0, -0.048 - 0.005 * breath),
            "Hips":          (0.0, 0.4 * phase, 20.0 + 0.8 * phase),
            "Spine":         (0.8 + 1.2 * breath, 0.0, 3.0 - 0.6 * phase),
            "Chest":         (1.5 + 1.5 * breath, 0.0, 4.0 + 0.6 * phase),
            "UpperChest":    (1.2 + 0.8 * breath, 0.0, 2.0),
            "Neck":          (-2.5 - 1.0 * breath, 0.0, -14.0 - 0.8 * phase),
            "Head":          (-2.0 - 0.5 * phase, 0.0, -13.0),
            # Commanding lead left arm held high in authority guard
            "LeftShoulder":  (0.0, 12.0 + 2.0 * breath, -12.0),
            "LeftUpperArm":  (-8.0 + 1.0 * phase, 38.0 - 2.5 * breath, -60.0 + 1.8 * breath),
            "LeftLowerArm":  (12.0, -34.0, -104.0 + 2.5 * breath),
            "LeftHand":      (-10.0 + 1.2 * breath, 0.0, 12.0),
            # Rear right arm poised firmly near chest/solar plexus ready for heavy decree strike
            "RightShoulder": (0.0, -14.0 - 2.0 * breath, 12.0),
            "RightUpperArm": (-4.0 - 1.0 * phase, -48.0 + 2.5 * breath, 58.0 - 1.8 * breath),
            "RightLowerArm": (10.0, 38.0, 108.0 - 2.5 * breath),
            "RightHand":     (-10.0 - 1.2 * breath, 0.0, -12.0),
            # Heavy planted boss legs centered under pelvis (auto-leveled to Z=0)
            "LeftUpperLeg":  (-26.0 - 0.8 * breath, -6.0, 6.0),
            "LeftLowerLeg":  (10.0 + 1.5 * breath, 0.0, 0.0),
            "LeftFoot":      (16.0, 0.0, 0.0),
            "RightUpperLeg": (16.0 - 0.6 * breath, 6.0, -6.0),
            "RightLowerLeg": (9.0 + 1.2 * breath, 0.0, 0.0),
            "RightFoot":     (-25.0, 0.0, 0.0),
        }

    # Default: heavy_brawler (Lucas): firm planted heavy stance, deep chest breathing & tight temple/chin guard
    return {
        "HipsOffset":    (0.0, 0.0, -0.045 - 0.006 * breath),
        "Hips":          (0.0, 0.5 * phase, 22.0 + 1.2 * phase),
        "Spine":         (1.0 + 1.5 * breath, 0.0, 4.0 - 1.0 * phase),
        "Chest":         (2.0 + 1.8 * breath, 0.0, 4.0 + 0.8 * phase),
        "UpperChest":    (1.5 + 1.0 * breath, 0.0, 2.5),
        "Neck":          (-3.0 - 1.2 * breath, 0.0, -15.0 - 1.0 * phase),
        "Head":          (-2.5 - 0.6 * phase, 0.0, -15.0),
        # High closed lead guard protecting temple/cheek
        "LeftShoulder":  (0.0, 14.0 + 2.5 * breath, -14.0),
        "LeftUpperArm":  (-10.0 + 1.2 * phase, 44.0 - 3.0 * breath, -66.0 + 2.0 * breath),
        "LeftLowerArm":  (14.0, -38.0, -110.0 + 3.0 * breath),
        "LeftHand":      (-12.0 + 1.5 * breath, 0.0, 14.0),
        # Tight rear chin guard
        "RightShoulder": (0.0, -14.0 - 2.5 * breath, 14.0),
        "RightUpperArm": (-8.0 - 1.2 * phase, -46.0 + 3.0 * breath, 64.0 - 2.0 * breath),
        "RightLowerArm": (12.0, 40.0, 114.0 - 3.0 * breath),
        "RightHand":     (-12.0 - 1.5 * breath, 0.0, -14.0),
        # Planted heavy stance legs centered under pelvis (auto-leveled to Z=0)
        "LeftUpperLeg":  (-28.0 - 1.0 * breath, -5.0, 6.0),
        "LeftLowerLeg":  (9.0 + 1.8 * breath, 0.0, 0.0),
        "LeftFoot":      (19.0, 0.0, 0.0),
        "RightUpperLeg": (16.0 - 0.8 * breath, 6.0, -6.0),
        "RightLowerLeg": (8.0 + 1.5 * breath, 0.0, 0.0),
        "RightFoot":     (-24.0, 0.0, 0.0),
    }


def _attack_key_frames(startup, active, recovery):
    """Map (startup, active, recovery) ticks cleanly into 1-based Blender frames of length Total+1."""
    ant_f = max(2, 1 + round(startup * 0.58))
    hit_start = 1 + startup
    if ant_f >= hit_start:
        ant_f = max(2, hit_start - 1)
    hit_end = hit_start + active
    end_f = hit_end + recovery  # TotalTicks + 1
    return ant_f, hit_start, hit_end, end_f


def _attack_subframes(startup, active, recovery):
    """Compute ant_f, hit_start, optional hit_follow, hit_end, rechamber_f, end_f preserving exact durations."""
    ant_f, hit_start, hit_end, end_f = _attack_key_frames(startup, active, recovery)
    hit_follow = (hit_start + max(1, active // 2)) if active >= 3 else None
    if hit_follow is not None and hit_follow >= hit_end:
        hit_follow = None
    rechamber_f = hit_end + max(2, round(recovery * 0.42))
    if rechamber_f >= end_f:
        rechamber_f = end_f - 1 if (end_f - hit_end) >= 2 else None
    return ant_f, hit_start, hit_follow, hit_end, rechamber_f, end_f


def build_style_locomotion(style, idle0):
    """
    8-phase fighting footwork cycles (48 frames: 1..49) with explicit heel-strike (contact),
    mid-stance (passing), toe-off (push), opposing hip/chest twist and LeftToes/RightToes articulation.
    """
    anims = {}

    if style == "street_scrappy":
        hz_low, hz_pass = -0.048, -0.024
        base_twist = 14.0
        arm_l_fwd = {"LeftUpperArm": (-2.0, 68.0, -24.0), "LeftLowerArm": (6.0, -10.0, -40.0), "RightUpperArm": (-7.0, -66.0, 48.0), "RightLowerArm": (8.0, 14.0, 56.0)}
        arm_l_pass = {"LeftUpperArm": (-5.0, 64.0, -38.0), "LeftLowerArm": (6.0, -16.0, -58.0), "RightUpperArm": (-4.0, -62.0, 32.0), "RightLowerArm": (8.0, 20.0, 72.0)}
        arm_r_fwd = {"LeftUpperArm": (-7.0, 68.0, -52.0), "LeftLowerArm": (8.0, -14.0, -68.0), "RightUpperArm": (-2.0, -68.0, 18.0), "RightLowerArm": (6.0, 10.0, 46.0)}
        arm_r_pass = {"LeftUpperArm": (-4.0, 62.0, -36.0), "LeftLowerArm": (6.0, -18.0, -60.0), "RightUpperArm": (-5.0, -60.0, 36.0), "RightLowerArm": (8.0, 22.0, 74.0)}
        wb_arms_a = {"LeftUpperArm": (-2.0, 64.0, -28.0), "RightUpperArm": (-3.0, -64.0, 24.0)}
        wb_arms_b = {"LeftUpperArm": (-5.0, 66.0, -44.0), "RightUpperArm": (-2.0, -64.0, 32.0)}
        stride_f, knee_pass = 30.0, 48.0
        bounce = 0.024
    elif style == "technical_striker":
        hz_low, hz_pass = -0.042, -0.030
        base_twist = 22.0
        arm_l_fwd = {"Spine": (2.0, 0.0, 6.0), "Chest": (1.8, 0.0, 5.0)}
        arm_l_pass = {"Spine": (1.8, 0.0, 3.0), "Chest": (1.5, 0.0, 3.0)}
        arm_r_fwd = {"Spine": (2.0, 0.0, 1.0), "Chest": (1.8, 0.0, 1.0)}
        arm_r_pass = {"Spine": (1.8, 0.0, 4.0), "Chest": (1.5, 0.0, 4.0)}
        wb_arms_a, wb_arms_b = {}, {}
        stride_f, knee_pass = 28.0, 44.0
        bounce = 0.012
    elif style == "agile_striker":
        hz_low, hz_pass = -0.036, -0.012
        base_twist = 18.0
        arm_l_fwd = {"LeftUpperArm": (-8.0, 48.0, -52.0), "RightUpperArm": (-9.0, -50.0, 52.0)}
        arm_l_pass = {"LeftUpperArm": (-8.0, 52.0, -56.0), "RightUpperArm": (-8.0, -52.0, 56.0)}
        arm_r_fwd = {"LeftUpperArm": (-10.0, 54.0, -62.0), "RightUpperArm": (-8.0, -48.0, 60.0)}
        arm_r_pass = {"LeftUpperArm": (-8.0, 52.0, -56.0), "RightUpperArm": (-8.0, -52.0, 56.0)}
        wb_arms_a, wb_arms_b = {}, {}
        stride_f, knee_pass = 32.0, 54.0
        bounce = 0.024
    elif style == "boss_executive":
        # Ibaneis (Boss Executive): heavy authoritative stride, upright posture & firm executive guard
        hz_low, hz_pass = -0.058, -0.044
        base_twist = 16.0
        arm_l_fwd = {"LeftUpperArm": (-8.0, 36.0, -62.0), "RightUpperArm": (-6.0, -46.0, 60.0)}
        arm_l_pass = {"LeftUpperArm": (-8.0, 38.0, -60.0), "RightUpperArm": (-4.0, -48.0, 58.0)}
        arm_r_fwd = {"LeftUpperArm": (-10.0, 40.0, -64.0), "RightUpperArm": (-4.0, -44.0, 62.0)}
        arm_r_pass = {"LeftUpperArm": (-8.0, 38.0, -60.0), "RightUpperArm": (-4.0, -48.0, 58.0)}
        wb_arms_a, wb_arms_b = {}, {}
        stride_f, knee_pass = 28.0, 46.0
        bounce = 0.010
    else:
        # heavy_brawler (Lucas): solid planted stride keeping high guard locked & weighty hip drive
        hz_low, hz_pass = -0.056, -0.042
        base_twist = 18.0
        arm_l_fwd = {"LeftUpperArm": (-10.0, 42.0, -68.0), "RightUpperArm": (-10.0, -44.0, 66.0)}
        arm_l_pass = {"LeftUpperArm": (-10.0, 44.0, -66.0), "RightUpperArm": (-8.0, -46.0, 64.0)}
        arm_r_fwd = {"LeftUpperArm": (-12.0, 46.0, -70.0), "RightUpperArm": (-8.0, -44.0, 68.0)}
        arm_r_pass = {"LeftUpperArm": (-10.0, 44.0, -66.0), "RightUpperArm": (-8.0, -46.0, 64.0)}
        wb_arms_a, wb_arms_b = {}, {}
        stride_f, knee_pass = 32.0, 48.0
        bounce = 0.014

    # Forward walk: 1 heel-strike L -> 7 flat load L -> 13 passing R -> 19 toe-off R
    #               -> 25 heel-strike R -> 31 flat load R -> 37 passing L -> 43 toe-off L -> 49 loop
    wf_1 = merge_pose(idle0, merge_pose({
        "HipsOffset":    (0.0, 0.0, hz_low),
        "Hips":          (0.0, 1.5, base_twist - 4.0),
        "Spine":         (3.0, 1.5, 8.0),
        "Chest":         (2.0, 1.0, 6.0),
        "LeftUpperLeg":  (-stride_f, -5.0, 6.0),
        "LeftLowerLeg":  (14.0, 0.0, 0.0),
        "LeftFoot":      (18.0, 0.0, 0.0),
        "LeftToes":      (-8.0, 0.0, 0.0),
        "RightUpperLeg": (20.0, 5.0, -6.0),
        "RightLowerLeg": (14.0, 0.0, 0.0),
        "RightFoot":     (-18.0, 0.0, 0.0),
        "RightToes":     (-18.0, 0.0, 0.0),
    }, arm_l_fwd))
    wf_7 = merge_pose(idle0, merge_pose({
        "HipsOffset":    (0.0, 0.0, hz_low - 0.008),
        "Hips":          (0.5, 0.5, base_twist - 1.0),
        "Spine":         (3.2, 0.0, 5.0),
        "LeftUpperLeg":  (-22.0, -5.0, 5.0),
        "LeftLowerLeg":  (24.0, 0.0, 0.0),
        "LeftFoot":      (-2.0, 0.0, 0.0),
        "LeftToes":      (0.0, 0.0, 0.0),
        "RightUpperLeg": (24.0, 5.0, -5.0),
        "RightLowerLeg": (24.0, 0.0, 0.0),
        "RightFoot":     (-28.0, 0.0, 0.0),
        "RightToes":     (-24.0, 0.0, 0.0),
    }, arm_l_fwd))
    wf_13 = merge_pose(idle0, merge_pose({
        "HipsOffset":    (0.0, 0.0, hz_pass + bounce * 0.25),
        "Hips":          (0.0, -1.5, base_twist + 2.0),
        "Spine":         (2.5, -1.0, 2.0),
        "LeftUpperLeg":  (-10.0, -4.0, 4.0),
        "LeftLowerLeg":  (12.0, 0.0, 0.0),
        "LeftFoot":      (-4.0, 0.0, 0.0),
        "LeftToes":      (0.0, 0.0, 0.0),
        "RightUpperLeg": (-24.0, 4.0, -4.0),
        "RightLowerLeg": (knee_pass, 0.0, 0.0),
        "RightFoot":     (-14.0, 0.0, 0.0),
        "RightToes":     (8.0, 0.0, 0.0),
    }, arm_l_pass))
    wf_19 = merge_pose(idle0, merge_pose({
        "HipsOffset":    (0.0, 0.0, hz_pass),
        "Hips":          (0.0, -1.5, base_twist + 5.0),
        "Spine":         (2.8, -1.5, -1.0),
        "LeftUpperLeg":  (6.0, -4.0, 4.0),
        "LeftLowerLeg":  (14.0, 0.0, 0.0),
        "LeftFoot":      (-14.0, 0.0, 0.0),
        "LeftToes":      (-10.0, 0.0, 0.0),
        "RightUpperLeg": (-34.0, 4.0, -4.0),
        "RightLowerLeg": (34.0, 0.0, 0.0),
        "RightFoot":     (8.0, 0.0, 0.0),
        "RightToes":     (-4.0, 0.0, 0.0),
    }, arm_r_fwd))
    wf_25 = merge_pose(idle0, merge_pose({
        "HipsOffset":    (0.0, 0.0, hz_low),
        "Hips":          (0.0, -1.5, base_twist + 6.0),
        "Spine":         (3.0, -1.5, -3.0),
        "Chest":         (2.0, -1.0, -2.0),
        "LeftUpperLeg":  (20.0, -5.0, 6.0),
        "LeftLowerLeg":  (14.0, 0.0, 0.0),
        "LeftFoot":      (-18.0, 0.0, 0.0),
        "LeftToes":      (-18.0, 0.0, 0.0),
        "RightUpperLeg": (-stride_f, 5.0, -6.0),
        "RightLowerLeg": (14.0, 0.0, 0.0),
        "RightFoot":     (18.0, 0.0, 0.0),
        "RightToes":     (-8.0, 0.0, 0.0),
    }, arm_r_fwd))
    wf_31 = merge_pose(idle0, merge_pose({
        "HipsOffset":    (0.0, 0.0, hz_low - 0.008),
        "Hips":          (0.5, -0.5, base_twist + 3.0),
        "Spine":         (3.2, 0.0, 0.0),
        "LeftUpperLeg":  (24.0, -5.0, 5.0),
        "LeftLowerLeg":  (24.0, 0.0, 0.0),
        "LeftFoot":      (-28.0, 0.0, 0.0),
        "LeftToes":      (-24.0, 0.0, 0.0),
        "RightUpperLeg": (-22.0, 5.0, -5.0),
        "RightLowerLeg": (24.0, 0.0, 0.0),
        "RightFoot":     (-2.0, 0.0, 0.0),
        "RightToes":     (0.0, 0.0, 0.0),
    }, arm_r_fwd))
    wf_37 = merge_pose(idle0, merge_pose({
        "HipsOffset":    (0.0, 0.0, hz_pass + bounce * 0.25),
        "Hips":          (0.0, 1.5, base_twist),
        "Spine":         (2.5, 1.0, 4.0),
        "LeftUpperLeg":  (-24.0, -4.0, 4.0),
        "LeftLowerLeg":  (knee_pass, 0.0, 0.0),
        "LeftFoot":      (-14.0, 0.0, 0.0),
        "LeftToes":      (8.0, 0.0, 0.0),
        "RightUpperLeg": (-10.0, 4.0, -4.0),
        "RightLowerLeg": (12.0, 0.0, 0.0),
        "RightFoot":     (-4.0, 0.0, 0.0),
        "RightToes":     (0.0, 0.0, 0.0),
    }, arm_r_pass))
    wf_43 = merge_pose(idle0, merge_pose({
        "HipsOffset":    (0.0, 0.0, hz_pass),
        "Hips":          (0.0, 1.5, base_twist - 3.0),
        "Spine":         (2.8, 1.5, 6.0),
        "LeftUpperLeg":  (-34.0, -4.0, 4.0),
        "LeftLowerLeg":  (34.0, 0.0, 0.0),
        "LeftFoot":      (8.0, 0.0, 0.0),
        "LeftToes":      (-4.0, 0.0, 0.0),
        "RightUpperLeg": (6.0, 4.0, -4.0),
        "RightLowerLeg": (14.0, 0.0, 0.0),
        "RightFoot":     (-14.0, 0.0, 0.0),
        "RightToes":     (-10.0, 0.0, 0.0),
    }, arm_l_fwd))
    anims["WalkForward"] = {
        1: wf_1, 7: wf_7, 13: wf_13, 19: wf_19,
        25: wf_25, 31: wf_31, 37: wf_37, 43: wf_43, 49: wf_1,
    }

    # Backward walk: crisp push-back with rear toe contact and front heel push
    wb_hz = hz_low
    wb_1 = merge_pose(idle0, merge_pose({
        "HipsOffset":    (0.0, 0.0, wb_hz),
        "Hips":          (0.0, 1.0, base_twist - 2.0),
        "Spine":         (1.5, 0.0, 5.0),
        "LeftUpperLeg":  (16.0, -4.0, 4.0),
        "LeftLowerLeg":  (14.0, 0.0, 0.0),
        "LeftFoot":      (-20.0, 0.0, 0.0),
        "LeftToes":      (10.0, 0.0, 0.0),
        "RightUpperLeg": (-26.0, 4.0, -4.0),
        "RightLowerLeg": (18.0, 0.0, 0.0),
        "RightFoot":     (6.0, 0.0, 0.0),
        "RightToes":     (-14.0, 0.0, 0.0),
    }, wb_arms_a))
    wb_7 = merge_pose(idle0, merge_pose({
        "HipsOffset":    (0.0, 0.0, wb_hz - 0.006),
        "Hips":          (0.0, 0.5, base_twist),
        "LeftUpperLeg":  (8.0, -4.0, 4.0),
        "LeftLowerLeg":  (22.0, 0.0, 0.0),
        "LeftFoot":      (-14.0, 0.0, 0.0),
        "RightUpperLeg": (-22.0, 4.0, -4.0),
        "RightLowerLeg": (20.0, 0.0, 0.0),
        "RightFoot":     (0.0, 0.0, 0.0),
    }, wb_arms_a))
    wb_13 = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, hz_pass),
        "Hips":          (0.0, -1.0, base_twist + 2.0),
        "LeftUpperLeg":  (-20.0, -3.0, 3.0),
        "LeftLowerLeg":  (42.0, 0.0, 0.0),
        "LeftFoot":      (-12.0, 0.0, 0.0),
        "RightUpperLeg": (-10.0, 3.0, -3.0),
        "RightLowerLeg": (12.0, 0.0, 0.0),
        "RightFoot":     (-2.0, 0.0, 0.0),
    })
    wb_19 = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, hz_pass - 0.006),
        "Hips":          (0.0, -1.0, base_twist + 4.0),
        "LeftUpperLeg":  (-28.0, -4.0, 4.0),
        "LeftLowerLeg":  (28.0, 0.0, 0.0),
        "RightUpperLeg": (4.0, 4.0, -4.0),
        "RightLowerLeg": (14.0, 0.0, 0.0),
    })
    wb_25 = merge_pose(idle0, merge_pose({
        "HipsOffset":    (0.0, 0.0, wb_hz),
        "Hips":          (0.0, -1.0, base_twist + 6.0),
        "Spine":         (1.5, 0.0, 2.0),
        "LeftUpperLeg":  (-26.0, -4.0, 4.0),
        "LeftLowerLeg":  (18.0, 0.0, 0.0),
        "LeftFoot":      (6.0, 0.0, 0.0),
        "LeftToes":      (-14.0, 0.0, 0.0),
        "RightUpperLeg": (16.0, 4.0, -4.0),
        "RightLowerLeg": (14.0, 0.0, 0.0),
        "RightFoot":     (-20.0, 0.0, 0.0),
        "RightToes":     (10.0, 0.0, 0.0),
    }, wb_arms_b))
    wb_31 = merge_pose(idle0, merge_pose({
        "HipsOffset":    (0.0, 0.0, wb_hz - 0.006),
        "Hips":          (0.0, -0.5, base_twist + 4.0),
        "LeftUpperLeg":  (-22.0, -4.0, 4.0),
        "LeftLowerLeg":  (20.0, 0.0, 0.0),
        "LeftFoot":      (0.0, 0.0, 0.0),
        "RightUpperLeg": (8.0, 4.0, -4.0),
        "RightLowerLeg": (22.0, 0.0, 0.0),
        "RightFoot":     (-14.0, 0.0, 0.0),
    }, wb_arms_b))
    wb_37 = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, hz_pass - 0.004),
        "Hips":          (0.0, 1.0, base_twist + 1.0),
        "LeftUpperLeg":  (-10.0, -3.0, 3.0),
        "LeftLowerLeg":  (14.0, 0.0, 0.0),
        "LeftFoot":      (-2.0, 0.0, 0.0),
        "RightUpperLeg": (-20.0, 3.0, -3.0),
        "RightLowerLeg": (46.0, 0.0, 0.0),
        "RightFoot":     (-12.0, 0.0, 0.0),
    })
    wb_43 = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, hz_pass - 0.008),
        "Hips":          (0.0, 1.0, base_twist - 1.0),
        "LeftUpperLeg":  (4.0, -4.0, 4.0),
        "LeftLowerLeg":  (14.0, 0.0, 0.0),
        "RightUpperLeg": (-28.0, 4.0, -4.0),
        "RightLowerLeg": (28.0, 0.0, 0.0),
    })
    anims["WalkBackward"] = {
        1: wb_1, 7: wb_7, 13: wb_13, 19: wb_19,
        25: wb_25, 31: wb_31, 37: wb_37, 43: wb_43, 49: wb_1,
    }

    # CrouchWalkForward & CrouchWalkBackward (48 frames: 1..49, low tactical stealth walk matching crouch_pose height & guard)
    crouch_arm_style = {
        "street_scrappy": {
            "LeftUpperArm":  (-8.0, 56.0, -40.0),
            "LeftLowerArm":  (10.0, -22.0, -76.0),
            "RightUpperArm": (-6.0, -56.0, 38.0),
            "RightLowerArm": (10.0, 26.0, 82.0),
        },
        "technical_striker": {
            "LeftUpperArm":  (-14.0, 42.0, -56.0),
            "LeftLowerArm":  (14.0, -34.0, -104.0),
            "RightUpperArm": (-10.0, -42.0, 68.0),
            "RightLowerArm": (16.0, 42.0, 120.0),
        },
        "agile_striker": {
            "LeftUpperArm":  (-10.0, 50.0, -54.0),
            "LeftLowerArm":  (14.0, -32.0, -98.0),
            "RightUpperArm": (-10.0, -50.0, 54.0),
            "RightLowerArm": (14.0, 34.0, 102.0),
        },
    }.get(style, {
        "LeftUpperArm":  (-12.0, 44.0, -64.0),
        "LeftLowerArm":  (16.0, -38.0, -112.0),
        "RightUpperArm": (-12.0, -44.0, 64.0),
        "RightLowerArm": (16.0, 40.0, 114.0),
    })
    crouch_walk_base = merge_pose(idle0, merge_pose(crouch_arm_style, {
        "HipsOffset": (0.0, 0.0, -0.36),
        "Hips":       (14.0, 0.0, 20.0),
        "Spine":      (10.0, 0.0, 4.0),
        "Chest":      (8.0, 0.0, 2.0),
        "Neck":       (-14.0, 0.0, -14.0),
        "Head":       (-12.0, 0.0, -12.0),
    }))

    cwf_1 = merge_pose(crouch_walk_base, {
        "HipsOffset":    (0.0, 0.0, -0.37),
        "Hips":          (14.0, 1.5, 16.0),
        "Spine":         (11.0, 1.0, 6.0),
        "LeftUpperLeg":  (-102.0, -8.0, 10.0),
        "LeftLowerLeg":  (88.0, 0.0, 0.0),
        "LeftFoot":      (10.0, 0.0, 0.0),
        "LeftToes":      (-8.0, 0.0, 0.0),
        "RightUpperLeg": (-74.0, 8.0, -10.0),
        "RightLowerLeg": (98.0, 0.0, 0.0),
        "RightFoot":     (-24.0, 0.0, 0.0),
        "RightToes":     (-18.0, 0.0, 0.0),
    })
    cwf_7 = merge_pose(cwf_1, {
        "HipsOffset":    (0.0, 0.0, -0.38),
        "Hips":          (14.0, 0.5, 18.0),
        "LeftUpperLeg":  (-96.0, -8.0, 10.0),
        "LeftLowerLeg":  (98.0, 0.0, 0.0),
        "LeftFoot":      (-4.0, 0.0, 0.0),
        "LeftToes":      (0.0, 0.0, 0.0),
        "RightUpperLeg": (-70.0, 8.0, -10.0),
        "RightLowerLeg": (102.0, 0.0, 0.0),
        "RightFoot":     (-30.0, 0.0, 0.0),
    })
    cwf_13 = merge_pose(crouch_walk_base, {
        "HipsOffset":    (0.0, 0.0, -0.35),
        "Hips":          (13.0, -1.5, 20.0),
        "Spine":         (10.0, -1.0, 3.0),
        "LeftUpperLeg":  (-88.0, -6.0, 8.0),
        "LeftLowerLeg":  (94.0, 0.0, 0.0),
        "LeftFoot":      (-6.0, 0.0, 0.0),
        "RightUpperLeg": (-98.0, 6.0, -8.0),
        "RightLowerLeg": (118.0, 0.0, 0.0),
        "RightFoot":     (-14.0, 0.0, 0.0),
        "RightToes":     (8.0, 0.0, 0.0),
    })
    cwf_19 = merge_pose(cwf_13, {
        "HipsOffset":    (0.0, 0.0, -0.36),
        "Hips":          (14.0, -1.5, 22.0),
        "LeftUpperLeg":  (-78.0, -7.0, 8.0),
        "LeftLowerLeg":  (96.0, 0.0, 0.0),
        "LeftFoot":      (-18.0, 0.0, 0.0),
        "LeftToes":      (-12.0, 0.0, 0.0),
        "RightUpperLeg": (-104.0, 7.0, -8.0),
        "RightLowerLeg": (106.0, 0.0, 0.0),
        "RightFoot":     (6.0, 0.0, 0.0),
        "RightToes":     (-4.0, 0.0, 0.0),
    })
    cwf_25 = merge_pose(crouch_walk_base, {
        "HipsOffset":    (0.0, 0.0, -0.37),
        "Hips":          (14.0, -1.5, 24.0),
        "Spine":         (11.0, -1.0, 1.0),
        "LeftUpperLeg":  (-74.0, -8.0, 10.0),
        "LeftLowerLeg":  (98.0, 0.0, 0.0),
        "LeftFoot":      (-24.0, 0.0, 0.0),
        "LeftToes":      (-18.0, 0.0, 0.0),
        "RightUpperLeg": (-102.0, 8.0, -10.0),
        "RightLowerLeg": (88.0, 0.0, 0.0),
        "RightFoot":     (10.0, 0.0, 0.0),
        "RightToes":     (-8.0, 0.0, 0.0),
    })
    cwf_31 = merge_pose(cwf_25, {
        "HipsOffset":    (0.0, 0.0, -0.38),
        "Hips":          (14.0, -0.5, 22.0),
        "LeftUpperLeg":  (-70.0, -8.0, 10.0),
        "LeftLowerLeg":  (102.0, 0.0, 0.0),
        "LeftFoot":      (-30.0, 0.0, 0.0),
        "RightUpperLeg": (-96.0, 8.0, -10.0),
        "RightLowerLeg": (98.0, 0.0, 0.0),
        "RightFoot":     (-4.0, 0.0, 0.0),
        "RightToes":     (0.0, 0.0, 0.0),
    })
    cwf_37 = merge_pose(crouch_walk_base, {
        "HipsOffset":    (0.0, 0.0, -0.35),
        "Hips":          (13.0, 1.5, 20.0),
        "Spine":         (10.0, 1.0, 4.0),
        "LeftUpperLeg":  (-98.0, -6.0, 8.0),
        "LeftLowerLeg":  (118.0, 0.0, 0.0),
        "LeftFoot":      (-14.0, 0.0, 0.0),
        "LeftToes":      (8.0, 0.0, 0.0),
        "RightUpperLeg": (-88.0, 6.0, -8.0),
        "RightLowerLeg": (94.0, 0.0, 0.0),
        "RightFoot":     (-6.0, 0.0, 0.0),
    })
    cwf_43 = merge_pose(cwf_37, {
        "HipsOffset":    (0.0, 0.0, -0.36),
        "Hips":          (14.0, 1.5, 18.0),
        "LeftUpperLeg":  (-104.0, -7.0, 8.0),
        "LeftLowerLeg":  (106.0, 0.0, 0.0),
        "LeftFoot":      (6.0, 0.0, 0.0),
        "LeftToes":      (-4.0, 0.0, 0.0),
        "RightUpperLeg": (-78.0, 7.0, -8.0),
        "RightLowerLeg": (96.0, 0.0, 0.0),
        "RightFoot":     (-18.0, 0.0, 0.0),
        "RightToes":     (-12.0, 0.0, 0.0),
    })
    anims["CrouchWalkForward"] = {
        1: cwf_1, 7: cwf_7, 13: cwf_13, 19: cwf_19,
        25: cwf_25, 31: cwf_31, 37: cwf_37, 43: cwf_43, 49: cwf_1,
    }

    # CrouchWalkBackward: cautious low retreat keeping guard tight & center of gravity low
    cwb_1 = merge_pose(crouch_walk_base, {
        "HipsOffset":    (0.0, 0.0, -0.37),
        "Hips":          (14.0, 1.0, 18.0),
        "LeftUpperLeg":  (-78.0, -7.0, 8.0),
        "LeftLowerLeg":  (94.0, 0.0, 0.0),
        "LeftFoot":      (-18.0, 0.0, 0.0),
        "LeftToes":      (8.0, 0.0, 0.0),
        "RightUpperLeg": (-100.0, 7.0, -8.0),
        "RightLowerLeg": (92.0, 0.0, 0.0),
        "RightFoot":     (6.0, 0.0, 0.0),
        "RightToes":     (-14.0, 0.0, 0.0),
    })
    cwb_7 = merge_pose(cwb_1, {
        "HipsOffset":    (0.0, 0.0, -0.38),
        "Hips":          (14.0, 0.5, 20.0),
        "LeftUpperLeg":  (-84.0, -7.0, 8.0),
        "LeftLowerLeg":  (98.0, 0.0, 0.0),
        "LeftFoot":      (-12.0, 0.0, 0.0),
        "RightUpperLeg": (-94.0, 7.0, -8.0),
        "RightLowerLeg": (96.0, 0.0, 0.0),
        "RightFoot":     (-2.0, 0.0, 0.0),
    })
    cwb_13 = merge_pose(crouch_walk_base, {
        "HipsOffset":    (0.0, 0.0, -0.35),
        "Hips":          (13.0, -1.0, 22.0),
        "LeftUpperLeg":  (-96.0, -6.0, 8.0),
        "LeftLowerLeg":  (116.0, 0.0, 0.0),
        "LeftFoot":      (-12.0, 0.0, 0.0),
        "RightUpperLeg": (-88.0, 6.0, -8.0),
        "RightLowerLeg": (94.0, 0.0, 0.0),
        "RightFoot":     (-6.0, 0.0, 0.0),
    })
    cwb_19 = merge_pose(cwb_13, {
        "HipsOffset":    (0.0, 0.0, -0.36),
        "LeftUpperLeg":  (-100.0, -7.0, 8.0),
        "LeftLowerLeg":  (102.0, 0.0, 0.0),
        "RightUpperLeg": (-80.0, 7.0, -8.0),
        "RightLowerLeg": (94.0, 0.0, 0.0),
    })
    cwb_25 = merge_pose(crouch_walk_base, {
        "HipsOffset":    (0.0, 0.0, -0.37),
        "Hips":          (14.0, -1.0, 24.0),
        "LeftUpperLeg":  (-100.0, -7.0, 8.0),
        "LeftLowerLeg":  (92.0, 0.0, 0.0),
        "LeftFoot":      (6.0, 0.0, 0.0),
        "LeftToes":      (-14.0, 0.0, 0.0),
        "RightUpperLeg": (-78.0, 7.0, -8.0),
        "RightLowerLeg": (94.0, 0.0, 0.0),
        "RightFoot":     (-18.0, 0.0, 0.0),
        "RightToes":     (8.0, 0.0, 0.0),
    })
    cwb_31 = merge_pose(cwb_25, {
        "HipsOffset":    (0.0, 0.0, -0.38),
        "Hips":          (14.0, -0.5, 22.0),
        "LeftUpperLeg":  (-94.0, -7.0, 8.0),
        "LeftLowerLeg":  (96.0, 0.0, 0.0),
        "LeftFoot":      (-2.0, 0.0, 0.0),
        "RightUpperLeg": (-84.0, 7.0, -8.0),
        "RightLowerLeg": (98.0, 0.0, 0.0),
        "RightFoot":     (-12.0, 0.0, 0.0),
    })
    cwb_37 = merge_pose(crouch_walk_base, {
        "HipsOffset":    (0.0, 0.0, -0.35),
        "Hips":          (13.0, 1.0, 20.0),
        "LeftUpperLeg":  (-88.0, -6.0, 8.0),
        "LeftLowerLeg":  (94.0, 0.0, 0.0),
        "LeftFoot":      (-6.0, 0.0, 0.0),
        "RightUpperLeg": (-96.0, 6.0, -8.0),
        "RightLowerLeg": (116.0, 0.0, 0.0),
        "RightFoot":     (-12.0, 0.0, 0.0),
    })
    cwb_43 = merge_pose(cwb_37, {
        "HipsOffset":    (0.0, 0.0, -0.36),
        "LeftUpperLeg":  (-80.0, -7.0, 8.0),
        "LeftLowerLeg":  (94.0, 0.0, 0.0),
        "RightUpperLeg": (-100.0, 7.0, -8.0),
        "RightLowerLeg": (102.0, 0.0, 0.0),
    })
    anims["CrouchWalkBackward"] = {
        1: cwb_1, 7: cwb_7, 13: cwb_13, 19: cwb_19,
        25: cwb_25, 31: cwb_31, 37: cwb_37, 43: cwb_43, 49: cwb_1,
    }
    return anims


def build_style_block_and_victory(style, idle0, fighter_name=None):
    anims = {}

    if style == "street_scrappy":
        block_snap = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.050),
            "Spine":         (5.0, 0.0, 4.0),
            "Chest":         (4.5, 0.0, 2.0),
            "Neck":          (9.0, 0.0, -8.0),
            "Head":          (7.0, 0.0, -6.0),
            "LeftShoulder":  (0.0, -10.0, -20.0),
            "LeftUpperArm":  (-16.0, 26.0, -78.0),
            "LeftLowerArm":  (22.0, -52.0, -124.0),
            "LeftHand":      (-14.0, 12.0, 18.0),
            "RightShoulder": (0.0, 10.0, 20.0),
            "RightUpperArm": (-18.0, -28.0, 76.0),
            "RightLowerArm": (22.0, 52.0, 124.0),
            "RightHand":     (-14.0, -12.0, -18.0),
        })
        block_absorb = merge_pose(block_snap, {
            "HipsOffset":    (0.0, 0.0, -0.064),
            "Hips":          (-2.5, -2.0, 14.0),
            "Spine":         (1.0, -3.0, -2.0),
            "Chest":         (0.5, -3.0, -3.0),
            "Neck":          (11.0, 2.0, -4.0),
            "Head":          (9.0, 2.0, -4.0),
            "LeftShoulder":  (0.0, -14.0, -24.0),
            "LeftUpperArm":  (-20.0, 22.0, -82.0),
            "RightShoulder": (0.0, 14.0, 24.0),
            "RightUpperArm": (-22.0, -24.0, 80.0),
        })
        vic_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.045),
            "Spine":         (4.0, -1.0, 4.0),
            "LeftUpperArm":  (-2.0, 58.0, -34.0),
            "LeftLowerArm":  (8.0, -18.0, -82.0),
        })
        vic_peak = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.008),
            "Hips":          (0.0, -2.0, 14.0),
            "Spine":         (-3.5, -3.5, 2.0),
            "Chest":         (-2.5, 0.0, 3.0),
            "Neck":          (-3.5, 0.0, -8.0),
            "Head":          (-2.5, 0.0, -6.0),
            "LeftShoulder":  (0.0, -16.0, -12.0),
            "LeftUpperArm":  (-16.0, -48.0, -30.0),
            "LeftLowerArm":  (0.0, -10.0, -30.0),
            "LeftHand":      (0.0, 0.0, 0.0),
            "RightShoulder": (0.0, -8.0, 10.0),
            "RightUpperArm": (0.0, -70.0, 18.0),
            "RightLowerArm": (0.0, 12.0, 44.0),
            "RightHand":     (0.0, 0.0, 0.0),
            "LeftUpperLeg":  (-16.0, -5.0, 6.0),
            "LeftLowerLeg":  (10.0, 0.0, 0.0),
            "LeftFoot":      (6.0, 0.0, 0.0),
            "RightUpperLeg": (12.0, 5.0, -6.0),
            "RightLowerLeg": (4.0, 0.0, 0.0),
            "RightFoot":     (-16.0, 0.0, 0.0),
        })
        vic_settle = merge_pose(vic_peak, {
            "HipsOffset":    (0.0, 0.0, -0.012),
            "Hips":          (0.0, -2.0, 16.0),
            "Spine":         (-3.0, -3.0, 2.0),
            "LeftUpperArm":  (-12.0, -40.0, -34.0),
            "LeftLowerArm":  (0.0, -10.0, -42.0),
        })
        vic_breathe = merge_pose(vic_settle, {
            "Chest":         (-1.0, 0.0, 4.0),
            "LeftUpperArm":  (-14.0, -43.0, -32.0),
        })
    elif style == "technical_striker":
        block_snap = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.048),
            "Spine":         (3.5, 0.0, 2.0),
            "Chest":         (3.5, 0.0, 2.0),
            "Neck":          (-4.0, 0.0, -14.0),
            "LeftShoulder":  (0.0, 18.0, -18.0),
            "LeftUpperArm":  (-16.0, 36.0, -72.0),
            "LeftLowerArm":  (20.0, -48.0, -120.0),
            "LeftHand":      (-14.0, 8.0, 14.0),
            "RightShoulder": (0.0, -18.0, 18.0),
            "RightUpperArm": (-16.0, -36.0, 72.0),
            "RightLowerArm": (20.0, 48.0, 120.0),
            "RightHand":     (-14.0, -8.0, -14.0),
        })
        block_absorb = merge_pose(block_snap, {
            "HipsOffset":    (0.0, 0.0, -0.060),
            "Hips":          (-2.0, -1.5, 22.0),
            "Spine":         (0.5, -2.5, -2.0),
            "Chest":         (0.5, -2.5, -3.0),
            "Neck":          (-1.0, 2.0, -10.0),
            "Head":          (2.0, 2.0, -8.0),
            "LeftShoulder":  (0.0, 20.0, -22.0),
            "LeftUpperArm":  (-20.0, 32.0, -76.0),
            "RightShoulder": (0.0, -20.0, 22.0),
            "RightUpperArm": (-20.0, -32.0, 76.0),
        })
        vic_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.042),
            "Hips":          (0.0, 0.0, 22.0),
            "RightUpperArm": (6.0, -50.0, 44.0),
            "RightLowerArm": (12.0, 34.0, 108.0),
        })
        vic_peak = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.012),
            "Hips":          (0.0, 0.0, 16.0),
            "Spine":         (-2.5, 0.0, 2.0),
            "Chest":         (-2.5, 0.0, 2.0),
            "Neck":          (-3.5, 0.0, -16.0),
            "Head":          (-2.5, 0.0, -10.0),
            "LeftShoulder":  (0.0, 14.0, -10.0),
            "LeftUpperArm":  (-14.0, 44.0, -46.0),
            "LeftLowerArm":  (14.0, -36.0, -110.0),
            "LeftHand":      (-8.0, 0.0, 10.0),
            "RightShoulder": (0.0, -10.0, 8.0),
            "RightUpperArm": (16.0, -58.0, 24.0),
            "RightLowerArm": (10.0, 28.0, 98.0),
            "RightHand":     (0.0, 0.0, 0.0),
            "LeftUpperLeg":  (-14.0, -4.0, 4.0),
            "LeftLowerLeg":  (10.0, 0.0, 0.0),
            "LeftFoot":      (4.0, 0.0, 0.0),
            "RightUpperLeg": (10.0, 4.0, -4.0),
            "RightLowerLeg": (4.0, 0.0, 0.0),
            "RightFoot":     (-14.0, 0.0, 0.0),
        })
        vic_settle = merge_pose(vic_peak, {
            "HipsOffset":    (0.0, 0.0, -0.015),
            "Hips":          (0.0, 0.0, 18.0),
            "LeftUpperArm":  (-12.0, 46.0, -48.0),
            "RightUpperArm": (14.0, -56.0, 28.0),
        })
        vic_breathe = merge_pose(vic_settle, {
            "Chest":         (-0.8, 0.0, 2.0),
            "LeftUpperArm":  (-13.0, 47.0, -49.0),
        })
    elif style == "agile_striker":
        block_snap = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.044),
            "Spine":         (3.5, 0.0, 2.0),
            "Chest":         (3.5, 0.0, 2.0),
            "Neck":          (-5.0, 0.0, -12.0),
            "LeftShoulder":  (0.0, 16.0, -16.0),
            "LeftUpperArm":  (-14.0, 40.0, -70.0),
            "LeftLowerArm":  (18.0, -46.0, -114.0),
            "RightShoulder": (0.0, -16.0, 16.0),
            "RightUpperArm": (-14.0, -40.0, 70.0),
            "RightLowerArm": (18.0, 46.0, 114.0),
        })
        block_absorb = merge_pose(block_snap, {
            "HipsOffset":    (0.0, 0.0, -0.058),
            "Hips":          (-2.5, -1.8, 18.0),
            "Spine":         (0.5, -2.5, -2.0),
            "Chest":         (0.5, -2.5, -2.5),
            "Neck":          (-2.0, 2.0, -8.0),
            "Head":          (2.0, 2.0, -8.0),
            "LeftShoulder":  (0.0, 18.0, -20.0),
            "LeftUpperArm":  (-18.0, 36.0, -74.0),
            "RightShoulder": (0.0, -18.0, 20.0),
            "RightUpperArm": (-18.0, -36.0, 74.0),
        })
        vic_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.058),
            "Spine":         (5.0, 0.0, 4.0),
            "RightUpperArm": (-4.0, -48.0, 48.0),
            "LeftUpperLeg":  (-32.0, -4.0, 4.0),
            "LeftLowerLeg":  (20.0, 0.0, 0.0),
        })
        vic_peak = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, 0.008),
            "Hips":          (0.0, -2.0, 12.0),
            "Spine":         (-3.5, 0.0, 2.0),
            "Chest":         (-4.5, 0.0, 2.0),
            "Neck":          (-3.5, 0.0, -10.0),
            "Head":          (-3.5, 0.0, -6.0),
            "RightShoulder": (0.0, 20.0, 14.0),
            "RightUpperArm": (-28.0, 58.0, 22.0),
            "RightLowerArm": (0.0, 10.0, 36.0),
            "RightHand":     (0.0, 0.0, 0.0),
            "LeftShoulder":  (0.0, -12.0, -12.0),
            "LeftUpperArm":  (-16.0, 60.0, -26.0),
            "LeftLowerArm":  (10.0, -24.0, -72.0),
            "LeftUpperLeg":  (-16.0, -4.0, 4.0),
            "LeftLowerLeg":  (10.0, 0.0, 0.0),
            "LeftFoot":      (6.0, 0.0, 0.0),
            "RightUpperLeg": (12.0, 4.0, -4.0),
            "RightLowerLeg": (4.0, 0.0, 0.0),
            "RightFoot":     (-16.0, 0.0, 0.0),
        })
        vic_settle = merge_pose(vic_peak, {
            "HipsOffset":    (0.0, 0.0, 0.002),
            "Hips":          (0.0, -2.0, 14.0),
            "RightUpperArm": (-24.0, 52.0, 26.0),
            "RightLowerArm": (0.0, 12.0, 48.0),
        })
        vic_breathe = merge_pose(vic_settle, {
            "Chest":         (-2.5, 0.0, 2.0),
            "RightUpperArm": (-26.0, 54.0, 24.0),
        })
    elif style == "boss_executive":
        # Ibaneis (Boss Executive): heavy crossed-forearm armored block & authoritative chin-up command pose
        block_snap = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.060),
            "Spine":         (2.5, 0.0, 2.0),
            "Chest":         (3.5, 0.0, 2.0),
            "Neck":          (-4.5, 0.0, -10.0),
            "LeftShoulder":  (0.0, 20.0, -20.0),
            "LeftUpperArm":  (-16.0, 34.0, -76.0),
            "LeftLowerArm":  (22.0, -52.0, -122.0),
            "LeftHand":      (-18.0, 12.0, 16.0),
            "RightShoulder": (0.0, -20.0, 20.0),
            "RightUpperArm": (-16.0, -34.0, 76.0),
            "RightLowerArm": (22.0, 52.0, 122.0),
            "RightHand":     (-18.0, -12.0, -16.0),
        })
        block_absorb = merge_pose(block_snap, {
            "HipsOffset":    (0.0, 0.0, -0.074),
            "Hips":          (-2.0, -1.5, 16.0),
            "Spine":         (0.0, -2.0, -2.0),
            "Chest":         (0.8, -2.0, -2.0),
            "Neck":          (-1.5, 1.5, -7.0),
            "Head":          (1.5, 1.5, -6.0),
            "LeftShoulder":  (0.0, 22.0, -24.0),
            "LeftUpperArm":  (-20.0, 30.0, -80.0),
            "RightShoulder": (0.0, -22.0, 24.0),
            "RightUpperArm": (-20.0, -30.0, 80.0),
        })
        vic_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.056),
            "Spine":         (3.0, 0.0, 6.0),
            "RightUpperArm": (-4.0, -40.0, 50.0),
            "RightLowerArm": (14.0, 36.0, 106.0),
        })
        vic_peak = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.010),
            "Hips":          (0.0, 0.0, 12.0),
            "Spine":         (-3.0, 0.0, 3.0),
            "Chest":         (-4.0, 0.0, 4.0),
            "UpperChest":    (-2.0, 0.0, 2.0),
            "Neck":          (-5.5, 0.0, -10.0),
            "Head":          (-4.5, 0.0, -4.0),
            "RightShoulder": (0.0, 16.0, 10.0),
            "RightUpperArm": (-20.0, 42.0, 16.0),
            "RightLowerArm": (0.0, 12.0, 34.0),
            "RightHand":     (0.0, 0.0, 0.0),
            "LeftShoulder":  (0.0, -10.0, -10.0),
            "LeftUpperArm":  (-6.0, 52.0, -32.0),
            "LeftLowerArm":  (12.0, -28.0, -86.0),
            "LeftUpperLeg":  (-16.0, -5.0, 5.0),
            "LeftLowerLeg":  (12.0, 0.0, 0.0),
            "LeftFoot":      (4.0, 0.0, 0.0),
            "RightUpperLeg": (12.0, 5.0, -5.0),
            "RightLowerLeg": (4.0, 0.0, 0.0),
            "RightFoot":     (-16.0, 0.0, 0.0),
        })
        vic_settle = merge_pose(vic_peak, {
            "HipsOffset":    (0.0, 0.0, -0.014),
            "Hips":          (0.0, 0.0, 14.0),
            "RightUpperArm": (-16.0, 38.0, 20.0),
            "RightLowerArm": (0.0, 12.0, 42.0),
        })
        vic_breathe = merge_pose(vic_settle, {
            "Chest":         (-2.2, 0.0, 4.0),
            "RightUpperArm": (-18.0, 40.0, 18.0),
        })
    else:
        block_snap = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.058),
            "Spine":         (3.0, 0.0, 2.0),
            "Chest":         (4.0, 0.0, 2.0),
            "Neck":          (-5.0, 0.0, -12.0),
            "LeftShoulder":  (0.0, 18.0, -18.0),
            "LeftUpperArm":  (-14.0, 38.0, -72.0),
            "LeftLowerArm":  (20.0, -48.0, -118.0),
            "LeftHand":      (-18.0, 10.0, 15.0),
            "RightShoulder": (0.0, -18.0, 18.0),
            "RightUpperArm": (-14.0, -38.0, 72.0),
            "RightLowerArm": (20.0, 48.0, 118.0),
            "RightHand":     (-18.0, -10.0, -15.0),
        })
        block_absorb = merge_pose(block_snap, {
            "HipsOffset":    (0.0, 0.0, -0.072),
            "Hips":          (-2.0, -1.5, 18.0),
            "Spine":         (0.0, -2.5, -2.0),
            "Chest":         (1.0, -2.5, -2.0),
            "Neck":          (-2.0, 2.0, -8.0),
            "Head":          (2.0, 2.0, -6.0),
            "LeftShoulder":  (0.0, 20.0, -22.0),
            "LeftUpperArm":  (-18.0, 34.0, -76.0),
            "RightShoulder": (0.0, -20.0, 22.0),
            "RightUpperArm": (-18.0, -34.0, 76.0),
        })
        vic_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.056),
            "Spine":         (4.0, 0.0, 6.0),
            "RightUpperArm": (-2.0, -42.0, 52.0),
            "RightLowerArm": (14.0, 38.0, 108.0),
        })
        vic_peak = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.012),
            "Hips":          (0.0, 0.0, 14.0),
            "Spine":         (-3.5, 0.0, 4.0),
            "Chest":         (-3.5, 0.0, 4.0),
            "Neck":          (-4.5, 0.0, -12.0),
            "Head":          (-3.5, 0.0, -4.0),
            "RightShoulder": (0.0, 18.0, 8.0),
            "RightUpperArm": (-16.0, 48.0, 12.0),
            "RightLowerArm": (0.0, 10.0, 24.0),
            "RightHand":     (0.0, 0.0, 0.0),
            "LeftUpperArm":  (-8.0, 56.0, -38.0),
            "LeftLowerArm":  (12.0, -30.0, -90.0),
            "LeftUpperLeg":  (-16.0, -5.0, 5.0),
            "LeftLowerLeg":  (12.0, 0.0, 0.0),
            "LeftFoot":      (4.0, 0.0, 0.0),
            "RightUpperLeg": (12.0, 5.0, -5.0),
            "RightLowerLeg": (4.0, 0.0, 0.0),
            "RightFoot":     (-16.0, 0.0, 0.0),
        })
        vic_settle = merge_pose(vic_peak, {
            "HipsOffset":    (0.0, 0.0, -0.015),
            "Hips":          (0.0, 0.0, 16.0),
            "RightUpperArm": (-12.0, 42.0, 16.0),
            "RightLowerArm": (0.0, 10.0, 32.0),
        })
        vic_breathe = merge_pose(vic_settle, {
            "Chest":         (-1.5, 0.0, 4.0),
            "RightUpperArm": (-14.0, 44.0, 14.0),
        })

    # Exclusive personalized Victory animations for Gabubu, Enomoto, and Isaac
    if fighter_name == "Gabubu":
        # Rockstar stage celebration: proud slight back-lean, right arm raised high to the sky, left hand firm on waist
        vic_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.056),
            "Hips":          (2.0, -2.0, 18.0),
            "Spine":         (5.0, -2.0, 4.0),
            "RightUpperArm": (4.0, -44.0, 34.0),
            "RightLowerArm": (10.0, 26.0, 92.0),
            "LeftUpperArm":  (6.0, 56.0, -28.0),
            "LeftLowerArm":  (10.0, -24.0, -84.0),
        })
        vic_peak = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.008),
            "Hips":          (-2.0, 3.0, 10.0),
            "Spine":         (-4.5, 3.0, 2.0),
            "Chest":         (-4.5, 2.0, 3.0),
            "UpperChest":    (-2.5, 1.0, 2.0),
            "Neck":          (-5.0, -2.0, -10.0),
            "Head":          (-4.0, -2.0, -6.0),
            "RightShoulder": (0.0, 22.0, 12.0),
            "RightUpperArm": (-22.0, 58.0, 16.0),
            "RightLowerArm": (0.0, 8.0, 22.0),
            "RightHand":     (0.0, 0.0, 0.0),
            "LeftShoulder":  (0.0, -8.0, -8.0),
            "LeftUpperArm":  (10.0, 62.0, -18.0),
            "LeftLowerArm":  (12.0, -26.0, -88.0),
            "LeftHand":      (-6.0, 0.0, 8.0),
            "LeftUpperLeg":  (-18.0, -5.0, 6.0),
            "LeftLowerLeg":  (12.0, 0.0, 0.0),
            "LeftFoot":      (6.0, 0.0, 0.0),
            "RightUpperLeg": (14.0, 5.0, -6.0),
            "RightLowerLeg": (5.0, 0.0, 0.0),
            "RightFoot":     (-19.0, 0.0, 0.0),
        })
        vic_settle = merge_pose(vic_peak, {
            "HipsOffset":    (0.0, 0.0, -0.012),
            "Spine":         (-3.8, 2.5, 2.0),
            "RightUpperArm": (-18.0, 52.0, 18.0),
            "RightLowerArm": (0.0, 10.0, 30.0),
        })
        vic_breathe = merge_pose(vic_settle, {
            "Chest":         (-2.8, 2.0, 3.0),
            "RightUpperArm": (-20.0, 55.0, 17.0),
            "Head":          (-2.5, -1.0, -6.0),
        })
    elif fighter_name == "Enomoto":
        # Refined gentleman victory: graceful subtle bow -> poised coat-lapel adjustment -> calm raised chin
        vic_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.036),
            "Hips":          (3.0, 0.0, 22.0),
            "Spine":         (11.0, 0.0, 2.0),
            "Chest":         (10.0, 0.0, 2.0),
            "UpperChest":    (5.0, 0.0, 1.0),
            "Neck":          (6.0, 0.0, -14.0),
            "Head":          (6.0, 0.0, -12.0),
            "RightShoulder": (0.0, -12.0, 14.0),
            "RightUpperArm": (-10.0, -38.0, 58.0),
            "RightLowerArm": (16.0, 40.0, 124.0),
            "LeftShoulder":  (0.0, 8.0, -6.0),
            "LeftUpperArm":  (12.0, 62.0, -14.0),
            "LeftLowerArm":  (8.0, -20.0, -64.0),
        })
        vic_peak = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.012),
            "Hips":          (0.0, 0.0, 18.0),
            "Spine":         (-2.5, 0.0, 2.0),
            "Chest":         (-2.0, 0.0, 2.0),
            "UpperChest":    (-1.5, 0.0, 1.0),
            "Neck":          (-4.5, 0.0, -14.0),
            "Head":          (-4.5, 0.0, -10.0),
            "RightShoulder": (0.0, -10.0, 16.0),
            "RightUpperArm": (-12.0, -32.0, 62.0),
            "RightLowerArm": (18.0, 44.0, 130.0),
            "RightHand":     (-8.0, 10.0, -14.0),
            "LeftShoulder":  (0.0, 6.0, -8.0),
            "LeftUpperArm":  (8.0, 66.0, -16.0),
            "LeftLowerArm":  (6.0, -16.0, -48.0),
            "LeftUpperLeg":  (-14.0, -4.0, 4.0),
            "LeftLowerLeg":  (10.0, 0.0, 0.0),
            "LeftFoot":      (4.0, 0.0, 0.0),
            "RightUpperLeg": (10.0, 4.0, -4.0),
            "RightLowerLeg": (5.0, 0.0, 0.0),
            "RightFoot":     (-15.0, 0.0, 0.0),
        })
        vic_settle = merge_pose(vic_peak, {
            "HipsOffset":    (0.0, 0.0, -0.014),
            "RightUpperArm": (-4.0, -52.0, 44.0),
            "RightLowerArm": (12.0, 32.0, 98.0),
            "RightHand":     (-4.0, 0.0, -6.0),
            "Head":          (-5.0, 0.0, -8.0),
        })
        vic_breathe = merge_pose(vic_settle, {
            "Chest":         (-0.6, 0.0, 2.0),
            "Head":          (-4.0, 0.0, -8.0),
        })
    elif fighter_name == "Isaac":
        # Emerald Strength victory: solid planted stance with prominent right power-fist showcase & tensioned left guard
        vic_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.062),
            "Hips":          (3.0, 0.0, 18.0),
            "Spine":         (5.0, 0.0, 4.0),
            "Chest":         (4.0, 0.0, 3.0),
            "RightUpperArm": (6.0, -44.0, 46.0),
            "RightLowerArm": (14.0, 38.0, 114.0),
            "LeftUpperArm":  (6.0, 44.0, -46.0),
            "LeftLowerArm":  (14.0, -38.0, -114.0),
            "LeftUpperLeg":  (-34.0, -5.0, 6.0),
            "LeftLowerLeg":  (26.0, 0.0, 0.0),
        })
        vic_peak = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.018),
            "Hips":          (0.0, 0.0, 10.0),
            "Spine":         (-3.0, 0.0, 2.0),
            "Chest":         (-4.0, 0.0, 2.0),
            "UpperChest":    (-2.5, 0.0, 1.0),
            "Neck":          (-4.0, 0.0, -8.0),
            "Head":          (-3.0, 0.0, -6.0),
            "RightShoulder": (0.0, 16.0, 18.0),
            "RightUpperArm": (-18.0, 22.0, 38.0),
            "RightLowerArm": (14.0, 38.0, 96.0),
            "RightHand":     (-12.0, 16.0, -10.0),
            "LeftShoulder":  (0.0, -14.0, -16.0),
            "LeftUpperArm":  (-12.0, 24.0, -52.0),
            "LeftLowerArm":  (16.0, -40.0, -110.0),
            "LeftHand":      (-12.0, -16.0, 10.0),
            "LeftUpperLeg":  (-20.0, -6.0, 6.0),
            "LeftLowerLeg":  (14.0, 0.0, 0.0),
            "LeftFoot":      (6.0, 0.0, 0.0),
            "RightUpperLeg": (14.0, 6.0, -6.0),
            "RightLowerLeg": (8.0, 0.0, 0.0),
            "RightFoot":     (-22.0, 0.0, 0.0),
        })
        vic_settle = merge_pose(vic_peak, {
            "HipsOffset":    (0.0, 0.0, -0.022),
            "RightUpperArm": (-16.0, 26.0, 36.0),
            "RightLowerArm": (14.0, 40.0, 90.0),
            "LeftUpperArm":  (-10.0, 28.0, -50.0),
        })
        vic_breathe = merge_pose(vic_settle, {
            "Chest":         (-2.2, 0.0, 2.0),
            "RightUpperArm": (-18.0, 28.0, 35.0),
        })

    # BlockCrouch (24 frames: 1..25, non-loop, min_z grounded) — low crouch guard compatible with Crouch/crouch_base
    bc_crouch_base = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.34),
        "Hips":          (14.0, 0.0, 20.0),
        "Spine":         (11.0, 0.0, 4.0),
        "Chest":         (9.0, 0.0, 2.0),
        "Neck":          (-10.0, 0.0, -12.0),
        "Head":          (-8.0, 0.0, -10.0),
        "LeftUpperLeg":  (-92.0, -8.0, 10.0),
        "LeftLowerLeg":  (98.0, 0.0, 0.0),
        "LeftFoot":      (-6.0, 0.0, 0.0),
        "RightUpperLeg": (-88.0, 8.0, -10.0),
        "RightLowerLeg": (96.0, 0.0, 0.0),
        "RightFoot":     (-8.0, 0.0, 0.0),
    })
    bc_guard_arms = {
        k: block_snap[k]
        for k in (
            "LeftShoulder", "LeftUpperArm", "LeftLowerArm", "LeftHand",
            "RightShoulder", "RightUpperArm", "RightLowerArm", "RightHand",
        )
        if k in block_snap
    }
    bc_snap = merge_pose(bc_crouch_base, merge_pose(bc_guard_arms, {
        "HipsOffset":    (0.0, 0.0, -0.36),
        "Spine":         (13.0, 0.0, 3.0),
        "Chest":         (11.0, 0.0, 2.0),
        "Neck":          (-6.0, 0.0, -10.0),
        "Head":          (-3.0, 0.0, -8.0),
    }))
    bc_absorb = merge_pose(bc_snap, {
        "HipsOffset":    (0.0, 0.0, -0.39),
        "Hips":          (12.0, -2.0, 16.0),
        "Spine":         (10.0, -2.5, -1.0),
        "Chest":         (8.0, -2.5, -2.0),
        "Neck":          (-3.0, 2.0, -7.0),
        "Head":          (0.0, 2.0, -6.0),
        "LeftUpperLeg":  (-96.0, -8.0, 10.0),
        "LeftLowerLeg":  (104.0, 0.0, 0.0),
        "RightUpperLeg": (-92.0, 8.0, -10.0),
        "RightLowerLeg": (102.0, 0.0, 0.0),
    })

    anims["BlockStand"] = {1: idle0, 4: block_snap, 8: block_absorb, 13: block_snap, 25: block_snap}
    anims["BlockCrouch"] = {1: bc_crouch_base, 4: bc_snap, 8: bc_absorb, 13: bc_snap, 25: bc_snap}
    anims["Victory"] = {1: idle0, 7: vic_ant, 18: vic_peak, 32: vic_settle, 46: vic_breathe, 61: vic_settle}
    return anims


def build_style_attacks(style, idle0, framedata):
    anims = {}

    if style == "street_scrappy":
        # LightPunch: hurried street jab with clear hip coil, pronated forearm & chin guard tuck
        lp_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.040),
            "Hips":          (0.0, 0.0, 28.0),
            "Spine":         (2.5, -2.0, 10.0),
            "Chest":         (2.0, -2.0, 8.0),
            "LeftShoulder":  (0.0, 4.0, -4.0),
            "LeftUpperArm":  (-2.0, 62.0, -28.0),
            "LeftLowerArm":  (8.0, -22.0, -104.0),
            "RightUpperArm": (-8.0, -54.0, 44.0),
            "RightLowerArm": (10.0, 28.0, 96.0),
        })
        lp_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.044),
            "Hips":          (1.5, 1.0, 2.0),
            "Spine":         (4.5, 4.0, -12.0),
            "Chest":         (4.0, 3.0, -16.0),
            "UpperChest":    (2.5, 2.0, -10.0),
            "Neck":          (-4.0, 0.0, 14.0),
            "Head":          (-3.0, 0.0, 14.0),
            "LeftShoulder":  (0.0, 6.0, -16.0),
            "LeftUpperArm":  (-14.0, 14.0, -58.0),
            "LeftLowerArm":  (6.0, -24.0, -10.0),
            "LeftHand":      (-14.0, -26.0, 0.0),
            "RightShoulder": (0.0, -10.0, 14.0),
            "RightUpperArm": (-6.0, -60.0, 46.0),
            "RightLowerArm": (12.0, 30.0, 98.0),
        })
        lp_follow = merge_pose(lp_hit, {
            "Spine":         (5.0, 4.5, -14.0),
            "Chest":         (4.5, 3.5, -18.0),
            "LeftShoulder":  (0.0, 8.0, -18.0),
            "LeftUpperArm":  (-15.0, 12.0, -60.0),
            "LeftLowerArm":  (4.0, -28.0, -6.0),
        })
        lp_rechamber = merge_pose(idle0, {
            "Hips":          (0.5, 0.0, 12.0),
            "Spine":         (3.0, 1.0, -2.0),
            "LeftUpperArm":  (-8.0, 48.0, -48.0),
            "LeftLowerArm":  (10.0, -24.0, -84.0),
        })

        # HeavyPunch: wide open "mata-cobra" overhand swing with deep windup, follow-through & recovery step
        hp_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.052),
            "Hips":          (2.0, -6.0, -28.0),
            "Spine":         (3.0, -8.0, -20.0),
            "Chest":         (3.0, -8.0, -22.0),
            "UpperChest":    (2.0, -4.0, -12.0),
            "Neck":          (-3.0, 0.0, 24.0),
            "RightShoulder": (0.0, -12.0, -24.0),
            "RightUpperArm": (16.0, -10.0, -38.0),
            "RightLowerArm": (0.0, 10.0, 46.0),
            "RightHand":     (-12.0, 10.0, 0.0),
            "LeftUpperArm":  (-8.0, 52.0, -56.0),
            "LeftLowerArm":  (12.0, -28.0, -96.0),
        })
        hp_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.056),
            "Hips":          (3.0, 3.0, 16.0),
            "Spine":         (5.0, 3.0, 14.0),
            "Chest":         (5.0, 3.0, 16.0),
            "UpperChest":    (3.0, 2.0, 10.0),
            "Neck":          (-5.0, -4.0, -22.0),
            "Head":          (-4.0, -3.0, -20.0),
            "RightShoulder": (0.0, 10.0, 14.0),
            "RightUpperArm": (-18.0, -6.0, 22.0),
            "RightLowerArm": (4.0, 34.0, 14.0),
            "RightHand":     (-18.0, 32.0, 0.0),
            "LeftShoulder":  (0.0, 10.0, -8.0),
            "LeftUpperArm":  (-8.0, 64.0, -28.0),
            "LeftLowerArm":  (8.0, -16.0, -64.0),
            "LeftUpperLeg":  (-30.0, -5.0, 6.0),
            "LeftLowerLeg":  (20.0, 0.0, 0.0),
            "RightUpperLeg": (14.0, 6.0, -5.0),
            "RightLowerLeg": (10.0, 0.0, 0.0),
        })
        hp_follow = merge_pose(hp_hit, {
            "HipsOffset":    (0.0, 0.0, -0.062),
            "Hips":          (4.0, 4.0, 20.0),
            "Spine":         (5.5, 3.5, 16.0),
            "Chest":         (5.5, 3.5, 18.0),
            "UpperChest":    (3.5, 2.0, 12.0),
            "RightUpperArm": (-22.0, -4.0, 26.0),
            "RightLowerArm": (6.0, 38.0, 10.0),
            "LeftUpperLeg":  (-32.0, -5.0, 6.0),
            "LeftLowerLeg":  (24.0, 0.0, 0.0),
        })
        hp_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.050),
            "Hips":          (1.5, 1.0, 22.0),
            "Spine":         (3.0, 1.5, 8.0),
            "RightShoulder": (0.0, -4.0, 10.0),
            "RightUpperArm": (-6.0, -48.0, 34.0),
            "RightLowerArm": (10.0, 24.0, 88.0),
            "LeftUpperLeg":  (-29.0, -6.0, 6.0),
            "LeftLowerLeg":  (14.0, 0.0, 0.0),
        })

        # LightKick: scrappy street shin kick with explicit knee chamber & re-chamber
        lk_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.025),
            "Hips":          (-4.0, 2.0, 10.0),
            "LeftUpperLeg":  (-66.0, -4.0, 6.0),
            "LeftLowerLeg":  (88.0, 0.0, 0.0),
            "RightUpperLeg": (6.0, 4.0, -4.0),
            "RightLowerLeg": (12.0, 0.0, 0.0),
        })
        lk_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.020),
            "Hips":          (-8.0, 3.0, 8.0),
            "Spine":         (-5.0, -4.0, 4.0),
            "LeftUpperArm":  (-8.0, 46.0, -48.0),
            "RightUpperArm": (-6.0, -48.0, 36.0),
            "LeftUpperLeg":  (-54.0, 4.0, 6.0),
            "LeftLowerLeg":  (10.0, 0.0, 0.0),
            "LeftFoot":      (30.0, 0.0, 0.0),
            "RightUpperLeg": (8.0, 4.0, -4.0),
            "RightLowerLeg": (14.0, 0.0, 0.0),
            "RightFoot":     (-12.0, 0.0, 0.0),
        })
        lk_follow = merge_pose(lk_hit, {
            "Hips":          (-9.5, 4.0, 6.0),
            "LeftUpperLeg":  (-58.0, 4.0, 6.0),
            "LeftLowerLeg":  (7.0, 0.0, 0.0),
            "LeftFoot":      (32.0, 0.0, 0.0),
        })
        lk_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.024),
            "Hips":          (-4.0, 2.0, 14.0),
            "LeftUpperLeg":  (-60.0, -4.0, 6.0),
            "LeftLowerLeg":  (86.0, 0.0, 0.0),
            "LeftFoot":      (10.0, 0.0, 0.0),
            "RightUpperLeg": (8.0, 4.0, -4.0),
            "RightLowerLeg": (14.0, 0.0, 0.0),
        })

        # HeavyKick: dynamic high street kick with athletic arm swing & knee re-chamber
        hk_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.032),
            "Hips":          (-10.0, -4.0, -10.0),
            "Spine":         (-8.0, -6.0, 6.0),
            "RightUpperArm": (-8.0, 18.0, 34.0),
            "LeftUpperLeg":  (-88.0, -6.0, 8.0),
            "LeftLowerLeg":  (104.0, 0.0, 0.0),
            "RightUpperLeg": (8.0, -4.0, 6.0),
            "RightLowerLeg": (14.0, 0.0, 0.0),
        })
        hk_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.020),
            "Hips":          (-16.0, -8.0, -12.0),
            "Spine":         (-12.0, -10.0, 8.0),
            "Chest":         (4.0, -6.0, 8.0),
            "Neck":          (10.0, 0.0, 4.0),
            "RightShoulder": (0.0, 14.0, 12.0),
            "RightUpperArm": (-12.0, 38.0, 26.0),
            "RightLowerArm": (0.0, 16.0, 34.0),
            "LeftUpperArm":  (-10.0, 36.0, -54.0),
            "LeftUpperLeg":  (-100.0, -6.0, 10.0),
            "LeftLowerLeg":  (9.0, 0.0, 0.0),
            "LeftFoot":      (26.0, 0.0, 0.0),
            "RightUpperLeg": (10.0, -6.0, 8.0),
            "RightLowerLeg": (16.0, 0.0, 0.0),
            "RightFoot":     (-12.0, 0.0, 0.0),
        })
        hk_follow = merge_pose(hk_hit, {
            "Hips":          (-18.0, -9.0, -14.0),
            "LeftUpperLeg":  (-104.0, -6.0, 10.0),
            "LeftLowerLeg":  (6.0, 0.0, 0.0),
            "LeftFoot":      (28.0, 0.0, 0.0),
        })
        hk_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.032),
            "Hips":          (-8.0, -3.0, 0.0),
            "Spine":         (-4.0, -3.0, 4.0),
            "LeftUpperLeg":  (-74.0, -5.0, 8.0),
            "LeftLowerLeg":  (98.0, 0.0, 0.0),
            "LeftFoot":      (10.0, 0.0, 0.0),
            "RightUpperLeg": (10.0, 4.0, -4.0),
            "RightLowerLeg": (14.0, 0.0, 0.0),
        })

        # Special (Sequência de Rua — Tiago): fast left hook -> shoulder swap -> descending street haymaker -> brake step
        sp_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.046),
            "Hips":          (2.0, -3.0, -18.0),
            "Spine":         (4.0, -4.0, -14.0),
            "Chest":         (4.0, -4.0, -14.0),
            "LeftUpperArm":  (-6.0, 54.0, -28.0),
            "LeftLowerArm":  (10.0, -22.0, -88.0),
            "RightUpperArm": (10.0, -42.0, 26.0),
            "RightLowerArm": (8.0, 24.0, 82.0),
        })
        sp_hit1 = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.048),
            "Hips":          (2.5, 3.0, 10.0),
            "Spine":         (5.0, 3.0, 14.0),
            "Chest":         (4.0, 3.0, 16.0),
            "UpperChest":    (2.0, 1.0, 6.0),
            "Neck":          (-4.0, 0.0, -18.0),
            "LeftShoulder":  (0.0, 12.0, -18.0),
            "LeftUpperArm":  (-18.0, 12.0, -56.0),
            "LeftLowerArm":  (10.0, -22.0, -42.0),
            "LeftHand":      (-14.0, -24.0, 0.0),
            "RightUpperArm": (14.0, -22.0, -28.0),
            "RightLowerArm": (6.0, 14.0, 56.0),
            "LeftUpperLeg":  (-28.0, -6.0, 6.0),
            "LeftLowerLeg":  (20.0, 0.0, 0.0),
            "RightUpperLeg": (14.0, 6.0, -5.0),
            "RightLowerLeg": (10.0, 0.0, 0.0),
        })
        sp_trans = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.052),
            "Hips":          (3.0, -2.0, -12.0),
            "Spine":         (4.5, -4.0, -12.0),
            "Chest":         (4.5, -4.0, -14.0),
            "Neck":          (-4.0, 0.0, 14.0),
            "RightShoulder": (0.0, -10.0, -18.0),
            "RightUpperArm": (14.0, -14.0, -32.0),
            "RightLowerArm": (0.0, 12.0, 48.0),
            "LeftUpperArm":  (-8.0, 58.0, -38.0),
            "LeftLowerArm":  (10.0, -24.0, -82.0),
        })
        sp_hit2 = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.054),
            "Hips":          (3.5, 3.0, 18.0),
            "Spine":         (5.5, 4.0, 16.0),
            "Chest":         (5.0, 3.0, 18.0),
            "UpperChest":    (3.5, 2.0, 10.0),
            "Neck":          (-6.0, -4.0, -26.0),
            "Head":          (-5.0, -3.0, -24.0),
            "RightShoulder": (0.0, 12.0, 16.0),
            "RightUpperArm": (-22.0, -8.0, 20.0),
            "RightLowerArm": (6.0, 34.0, 12.0),
            "RightHand":     (-18.0, 34.0, 0.0),
            "LeftUpperArm":  (-6.0, 60.0, -24.0),
            "LeftLowerArm":  (10.0, -24.0, -86.0),
            "LeftUpperLeg":  (-30.0, -5.0, 6.0),
            "LeftLowerLeg":  (20.0, 0.0, 0.0),
            "RightUpperLeg": (14.0, 6.0, -5.0),
            "RightLowerLeg": (10.0, 0.0, 0.0),
        })
        sp_follow = merge_pose(sp_hit2, {
            "HipsOffset":    (0.0, 0.0, -0.060),
            "Hips":          (4.0, 4.0, 22.0),
            "RightUpperArm": (-25.0, -6.0, 24.0),
            "RightLowerArm": (8.0, 38.0, 8.0),
            "LeftUpperLeg":  (-32.0, -5.0, 6.0),
            "LeftLowerLeg":  (24.0, 0.0, 0.0),
        })
        sp_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.048),
            "Hips":          (1.5, 1.0, 20.0),
            "Spine":         (3.0, 1.0, 8.0),
            "RightUpperArm": (-8.0, -48.0, 38.0),
            "RightLowerArm": (10.0, 24.0, 88.0),
            "LeftUpperLeg":  (-30.0, -5.0, 6.0),
            "LeftLowerLeg":  (18.0, 0.0, 0.0),
        })
        special_builder = ("multi", sp_ant, sp_hit1, sp_trans, sp_hit2, sp_follow, sp_rechamber)

        # ComboPunchFinisher (street_scrappy): cotovelada/cruzado giratório agressivo de rua
        cpf_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.054),
            "Hips":          (2.5, -5.0, -32.0),
            "Spine":         (3.5, -6.0, -22.0),
            "Chest":         (3.5, -6.0, -24.0),
            "Neck":          (-3.0, 0.0, 26.0),
            "RightShoulder": (0.0, -14.0, -22.0),
            "RightUpperArm": (14.0, -18.0, -32.0),
            "RightLowerArm": (6.0, 22.0, 68.0),
            "LeftUpperArm":  (-8.0, 54.0, -52.0),
            "LeftLowerArm":  (12.0, -26.0, -92.0),
        })
        cpf_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.058),
            "Hips":          (3.5, 4.0, 24.0),
            "Spine":         (5.5, 4.0, 20.0),
            "Chest":         (5.5, 4.0, 22.0),
            "UpperChest":    (3.5, 2.0, 14.0),
            "Neck":          (-5.0, -4.0, -26.0),
            "Head":          (-4.0, -3.0, -24.0),
            "RightShoulder": (0.0, 12.0, 16.0),
            "RightUpperArm": (-16.0, -8.0, 26.0),
            "RightLowerArm": (10.0, 40.0, 44.0),
            "RightHand":     (-16.0, 28.0, 0.0),
            "LeftUpperArm":  (-8.0, 62.0, -26.0),
            "LeftLowerArm":  (8.0, -18.0, -68.0),
            "LeftUpperLeg":  (-32.0, -5.0, 6.0),
            "LeftLowerLeg":  (22.0, 0.0, 0.0),
            "RightUpperLeg": (16.0, 6.0, -5.0),
            "RightLowerLeg": (12.0, 0.0, 0.0),
        })
        cpf_follow = merge_pose(cpf_hit, {
            "HipsOffset":    (0.0, 0.0, -0.062),
            "Hips":          (4.0, 4.5, 28.0),
            "Spine":         (6.0, 4.5, 22.0),
            "RightUpperArm": (-20.0, -6.0, 30.0),
            "RightLowerArm": (12.0, 42.0, 36.0),
            "LeftUpperLeg":  (-34.0, -5.0, 6.0),
            "LeftLowerLeg":  (25.0, 0.0, 0.0),
        })
        cpf_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.050),
            "Hips":          (1.5, 1.0, 20.0),
            "Spine":         (3.0, 1.5, 8.0),
            "RightUpperArm": (-6.0, -48.0, 36.0),
            "RightLowerArm": (10.0, 24.0, 88.0),
            "LeftUpperLeg":  (-29.0, -6.0, 6.0),
            "LeftLowerLeg":  (16.0, 0.0, 0.0),
        })

        # ComboKickFinisher (street_scrappy): expressive spinning mid-level whip kick (clearly distinct from high leaning HeavyKick)
        ckf_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.044),
            "Hips":          (-6.0, -10.0, -34.0),
            "Spine":         (-4.0, -8.0, -14.0),
            "Chest":         (2.0, -6.0, -10.0),
            "RightUpperArm": (-12.0, 14.0, 44.0),
            "LeftUpperArm":  (-12.0, 56.0, -28.0),
            "LeftUpperLeg":  (-70.0, -12.0, 16.0),
            "LeftLowerLeg":  (98.0, 0.0, 0.0),
            "RightUpperLeg": (10.0, -4.0, 6.0),
            "RightLowerLeg": (18.0, 0.0, 0.0),
        })
        ckf_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.026),
            "Hips":          (-14.0, 14.0, -46.0),
            "Spine":         (-10.0, 6.0, 16.0),
            "Chest":         (4.0, 6.0, 14.0),
            "Neck":          (8.0, -4.0, 18.0),
            "Head":          (6.0, -4.0, 16.0),
            "RightShoulder": (0.0, 14.0, 16.0),
            "RightUpperArm": (-16.0, 22.0, 42.0),
            "RightLowerArm": (6.0, 20.0, 44.0),
            "LeftUpperArm":  (-14.0, 54.0, -24.0),
            "LeftLowerArm":  (10.0, -26.0, -76.0),
            "LeftUpperLeg":  (-86.0, -20.0, 24.0),
            "LeftLowerLeg":  (8.0, 0.0, 0.0),
            "LeftFoot":      (30.0, 0.0, 0.0),
            "RightUpperLeg": (12.0, -8.0, 10.0),
            "RightLowerLeg": (18.0, 0.0, 0.0),
            "RightFoot":     (-12.0, 0.0, 0.0),
        })
        ckf_follow = merge_pose(ckf_hit, {
            "Hips":          (-16.0, 16.0, -52.0),
            "LeftUpperLeg":  (-90.0, -22.0, 26.0),
            "LeftLowerLeg":  (18.0, 0.0, 0.0),
            "LeftFoot":      (32.0, 0.0, 0.0),
        })
        ckf_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.032),
            "Hips":          (-6.0, 4.0, -8.0),
            "Spine":         (-4.0, 0.0, 4.0),
            "LeftUpperLeg":  (-66.0, -8.0, 10.0),
            "LeftLowerLeg":  (94.0, 0.0, 0.0),
            "LeftFoot":      (10.0, 0.0, 0.0),
            "RightUpperLeg": (10.0, 4.0, -4.0),
            "RightLowerLeg": (16.0, 0.0, 0.0),
        })

    elif style == "technical_striker":
        # Jompes (Shadow Sentinel): crisp disciplined martial-arts strikes with clean hip rotation
        lp_ant = merge_pose(idle0, {
            "Hips":          (0.0, 0.0, 36.0),
            "Spine":         (2.0, 0.0, 8.0),
            "LeftShoulder":  (0.0, 10.0, -8.0),
            "LeftUpperArm":  (-8.0, 44.0, -44.0),
            "LeftLowerArm":  (12.0, -34.0, -108.0),
        })
        lp_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.034),
            "Hips":          (1.0, 0.0, 4.0),
            "Spine":         (2.5, 0.0, -12.0),
            "Chest":         (2.5, 0.0, -14.0),
            "UpperChest":    (1.5, 0.0, -8.0),
            "Neck":          (-3.0, 0.0, 14.0),
            "Head":          (-3.0, 0.0, 14.0),
            "LeftShoulder":  (0.0, 10.0, -22.0),
            "LeftUpperArm":  (-10.0, 2.0, -64.0),
            "LeftLowerArm":  (0.0, -28.0, -3.0),
            "LeftHand":      (-18.0, -32.0, 0.0),
            "RightUpperArm": (-6.0, -44.0, 68.0),
            "RightLowerArm": (14.0, 42.0, 118.0),
        })
        lp_follow = merge_pose(lp_hit, {
            "Chest":         (3.0, 0.0, -17.0),
            "LeftShoulder":  (0.0, 12.0, -24.0),
            "LeftUpperArm":  (-11.0, 0.0, -65.0),
            "LeftHand":      (-18.0, -36.0, 0.0),
        })
        lp_rechamber = merge_pose(idle0, {
            "Hips":          (0.5, 0.0, 16.0),
            "Spine":         (2.0, 0.0, -2.0),
            "LeftUpperArm":  (-10.0, 32.0, -56.0),
            "LeftLowerArm":  (12.0, -32.0, -96.0),
        })

        hp_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.042),
            "Hips":          (2.0, 0.0, -18.0),
            "Spine":         (2.5, 0.0, -16.0),
            "Chest":         (2.5, 0.0, -18.0),
            "Neck":          (-3.0, 0.0, 20.0),
            "RightShoulder": (0.0, -12.0, -14.0),
            "RightUpperArm": (8.0, -42.0, 18.0),
            "RightLowerArm": (10.0, 28.0, 114.0),
        })
        hp_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.044),
            "Hips":          (2.5, 0.0, 26.0),
            "Spine":         (3.5, 0.0, 16.0),
            "Chest":         (3.5, 0.0, 18.0),
            "UpperChest":    (2.5, 0.0, 12.0),
            "Neck":          (-4.0, 0.0, -28.0),
            "Head":          (-3.5, 0.0, -26.0),
            "RightShoulder": (0.0, -6.0, 18.0),
            "RightUpperArm": (-10.0, 0.0, 30.0),
            "RightLowerArm": (0.0, 46.0, 3.0),
            "RightHand":     (-22.0, 42.0, 0.0),
            "LeftShoulder":  (0.0, 14.0, -12.0),
            "LeftUpperArm":  (-8.0, 48.0, -56.0),
            "LeftLowerArm":  (14.0, -38.0, -114.0),
            "LeftUpperLeg":  (-28.0, -5.0, 5.0),
            "LeftLowerLeg":  (24.0, 0.0, 0.0),
            "RightUpperLeg": (18.0, 6.0, -5.0),
            "RightLowerLeg": (10.0, 0.0, 0.0),
        })
        hp_follow = merge_pose(hp_hit, {
            "Hips":          (3.0, 0.0, 30.0),
            "UpperChest":    (3.0, 0.0, 15.0),
            "RightShoulder": (0.0, -4.0, 20.0),
            "RightHand":     (-22.0, 46.0, 0.0),
        })
        hp_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.040),
            "Hips":          (1.0, 0.0, 24.0),
            "RightUpperArm": (-6.0, -34.0, 58.0),
            "RightLowerArm": (14.0, 40.0, 114.0),
        })

        lk_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.026),
            "Hips":          (-6.0, 0.0, 18.0),
            "LeftUpperLeg":  (-82.0, -2.0, 3.0),
            "LeftLowerLeg":  (98.0, 0.0, 0.0),
            "RightUpperLeg": (6.0, 4.0, -4.0),
            "RightLowerLeg": (12.0, 0.0, 0.0),
        })
        lk_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.028),
            "Hips":          (-10.0, 0.0, 16.0),
            "Spine":         (-3.0, 0.0, 4.0),
            "LeftUpperLeg":  (-60.0, -2.0, 3.0),
            "LeftLowerLeg":  (5.0, 0.0, 0.0),
            "LeftFoot":      (26.0, 0.0, 0.0),
            "RightUpperLeg": (8.0, 4.0, -4.0),
            "RightLowerLeg": (14.0, 0.0, 0.0),
        })
        lk_follow = merge_pose(lk_hit, {
            "Hips":          (-11.5, 0.0, 16.0),
            "LeftUpperLeg":  (-64.0, -2.0, 3.0),
            "LeftLowerLeg":  (4.5, 0.0, 0.0),
            "LeftFoot":      (28.0, 0.0, 0.0),
        })
        lk_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.026),
            "Hips":          (-5.0, 0.0, 20.0),
            "LeftUpperLeg":  (-74.0, -2.0, 3.0),
            "LeftLowerLeg":  (94.0, 0.0, 0.0),
            "LeftFoot":      (10.0, 0.0, 0.0),
            "RightUpperLeg": (10.0, 4.0, -4.0),
            "RightLowerLeg": (12.0, 0.0, 0.0),
        })

        hk_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.028),
            "Hips":          (-10.0, 12.0, -22.0),
            "Spine":         (-6.0, 0.0, 8.0),
            "LeftUpperLeg":  (-98.0, -10.0, 12.0),
            "LeftLowerLeg":  (112.0, 0.0, 0.0),
        })
        hk_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.028),
            "Hips":          (-12.0, 14.0, -28.0),
            "Spine":         (-8.0, 0.0, 10.0),
            "Chest":         (4.0, 0.0, 8.0),
            "Neck":          (6.0, 0.0, 4.0),
            "LeftUpperLeg":  (-110.0, -14.0, 16.0),
            "LeftLowerLeg":  (4.5, 0.0, 0.0),
            "LeftFoot":      (28.0, 0.0, 0.0),
            "RightUpperLeg": (10.0, -6.0, 6.0),
            "RightLowerLeg": (16.0, 0.0, 0.0),
        })
        hk_follow = merge_pose(hk_hit, {
            "Hips":          (-14.0, 16.0, -32.0),
            "LeftUpperLeg":  (-114.0, -15.0, 18.0),
            "LeftLowerLeg":  (4.2, 0.0, 0.0),
            "LeftFoot":      (30.0, 0.0, 0.0),
        })
        hk_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.030),
            "Hips":          (-6.0, 6.0, -4.0),
            "LeftUpperLeg":  (-82.0, -8.0, 10.0),
            "LeftLowerLeg":  (104.0, 0.0, 0.0),
            "LeftFoot":      (10.0, 0.0, 0.0),
            "RightUpperLeg": (10.0, 4.0, -4.0),
            "RightLowerLeg": (14.0, 0.0, 0.0),
        })

        # Special (Golpe Sombrio — Jompes): disciplined double chamber at ribs -> explosive open-palm twin thrust (spawns projectile!) -> return to fists
        open_palm = relaxed_grip(0.16)
        sp_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.072),
            "Hips":          (3.0, 0.0, -28.0),
            "Spine":         (4.0, 0.0, -18.0),
            "Chest":         (4.0, 0.0, -18.0),
            "Neck":          (-6.0, 0.0, 26.0),
            "Head":          (-5.0, 0.0, 24.0),
            "RightShoulder": (0.0, -16.0, -14.0),
            "RightUpperArm": (14.0, -48.0, 12.0),
            "RightLowerArm": (14.0, 34.0, 122.0),
            "LeftShoulder":  (0.0, 16.0, -16.0),
            "LeftUpperArm":  (12.0, 46.0, -14.0),
            "LeftLowerArm":  (14.0, -34.0, -120.0),
            "LeftUpperLeg":  (-34.0, -6.0, 6.0),
            "LeftLowerLeg":  (30.0, 0.0, 0.0),
            "RightUpperLeg": (22.0, 6.0, -6.0),
            "RightLowerLeg": (14.0, 0.0, 0.0),
        })
        sp_hit = merge_pose(idle0, merge_pose(open_palm, {
            "HipsOffset":    (0.0, 0.0, -0.058),
            "Hips":          (3.0, 0.0, 24.0),
            "Spine":         (5.0, 0.0, 14.0),
            "Chest":         (5.0, 0.0, 14.0),
            "UpperChest":    (3.0, 0.0, 8.0),
            "Neck":          (-7.0, 0.0, -26.0),
            "Head":          (-5.0, 0.0, -24.0),
            "RightShoulder": (0.0, -8.0, 18.0),
            "RightUpperArm": (-12.0, 0.0, 20.0),
            "RightLowerArm": (0.0, 44.0, 6.0),
            "RightHand":     (-18.0, 18.0, -32.0),
            "LeftShoulder":  (0.0, 8.0, -18.0),
            "LeftUpperArm":  (-12.0, 4.0, -22.0),
            "LeftLowerArm":  (0.0, -44.0, -8.0),
            "LeftHand":      (-18.0, -18.0, 32.0),
            "LeftUpperLeg":  (-32.0, -5.0, 6.0),
            "LeftLowerLeg":  (26.0, 0.0, 0.0),
            "RightUpperLeg": (16.0, 6.0, -5.0),
            "RightLowerLeg": (12.0, 0.0, 0.0),
        }))
        sp_follow = merge_pose(sp_hit, {
            "HipsOffset":    (0.0, 0.0, -0.062),
            "Hips":          (3.5, 0.0, 27.0),
            "RightShoulder": (0.0, -6.0, 20.0),
            "LeftShoulder":  (0.0, 6.0, -20.0),
            "RightLowerArm": (0.0, 48.0, 4.0),
            "LeftLowerArm":  (0.0, -48.0, -5.0),
        })
        sp_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.044),
            "Hips":          (1.5, 0.0, 24.0),
            "RightUpperArm": (-8.0, -42.0, 56.0),
            "RightLowerArm": (14.0, 40.0, 114.0),
            "LeftUpperArm":  (-10.0, 42.0, -54.0),
            "LeftLowerArm":  (12.0, -32.0, -98.0),
        })
        special_builder = ("standard_full", sp_ant, sp_hit, sp_follow, sp_rechamber)

        # ComboPunchFinisher (technical_striker): palma/estocada dupla marcial rápida com retorno preciso à guarda
        cpf_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.056),
            "Hips":          (2.5, 0.0, -24.0),
            "Spine":         (3.5, 0.0, -16.0),
            "Chest":         (3.5, 0.0, -18.0),
            "Neck":          (-5.0, 0.0, 24.0),
            "RightShoulder": (0.0, -14.0, -14.0),
            "RightUpperArm": (12.0, -46.0, 14.0),
            "RightLowerArm": (12.0, 32.0, 118.0),
            "LeftShoulder":  (0.0, 14.0, -14.0),
            "LeftUpperArm":  (10.0, 44.0, -16.0),
            "LeftLowerArm":  (12.0, -32.0, -116.0),
        })
        cpf_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.050),
            "Hips":          (3.0, 0.0, 26.0),
            "Spine":         (4.5, 0.0, 16.0),
            "Chest":         (4.5, 0.0, 18.0),
            "UpperChest":    (3.0, 0.0, 10.0),
            "Neck":          (-6.0, 0.0, -26.0),
            "Head":          (-4.5, 0.0, -24.0),
            "RightShoulder": (0.0, -6.0, 18.0),
            "RightUpperArm": (-12.0, 0.0, 26.0),
            "RightLowerArm": (0.0, 46.0, 5.0),
            "RightHand":     (-20.0, 38.0, 0.0),
            "LeftShoulder":  (0.0, 8.0, -16.0),
            "LeftUpperArm":  (-10.0, 8.0, -28.0),
            "LeftLowerArm":  (4.0, -40.0, -18.0),
            "LeftHand":      (-18.0, -28.0, 0.0),
            "LeftUpperLeg":  (-30.0, -5.0, 5.0),
            "LeftLowerLeg":  (24.0, 0.0, 0.0),
            "RightUpperLeg": (18.0, 6.0, -5.0),
            "RightLowerLeg": (12.0, 0.0, 0.0),
        })
        cpf_follow = merge_pose(cpf_hit, {
            "Hips":          (3.5, 0.0, 29.0),
            "RightShoulder": (0.0, -4.0, 20.0),
            "LeftShoulder":  (0.0, 6.0, -18.0),
            "RightLowerArm": (0.0, 48.0, 4.0),
            "LeftLowerArm":  (2.0, -42.0, -12.0),
        })
        cpf_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.042),
            "Hips":          (1.2, 0.0, 24.0),
            "RightUpperArm": (-8.0, -38.0, 58.0),
            "RightLowerArm": (14.0, 40.0, 114.0),
            "LeftUpperArm":  (-10.0, 38.0, -54.0),
            "LeftLowerArm":  (12.0, -32.0, -98.0),
        })

        # ComboKickFinisher (technical_striker): sharp angular side-thrust / spinning hook kick (clearly distinct from HeavyKick)
        ckf_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.034),
            "Hips":          (-6.0, 18.0, -44.0),
            "Spine":         (-4.0, 6.0, 14.0),
            "Chest":         (2.0, 4.0, 10.0),
            "Neck":          (4.0, -4.0, 16.0),
            "LeftUpperLeg":  (-92.0, -18.0, 22.0),
            "LeftLowerLeg":  (114.0, 0.0, 0.0),
            "RightUpperLeg": (10.0, -6.0, 8.0),
            "RightLowerLeg": (16.0, 0.0, 0.0),
        })
        ckf_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.028),
            "Hips":          (-10.0, 24.0, -56.0),
            "Spine":         (-8.0, 10.0, 20.0),
            "Chest":         (2.0, 6.0, 16.0),
            "Neck":          (4.0, -6.0, 22.0),
            "Head":          (4.0, -6.0, 18.0),
            "LeftUpperArm":  (-14.0, 36.0, -62.0),
            "LeftLowerArm":  (16.0, -40.0, -112.0),
            "RightUpperArm": (-14.0, -34.0, 64.0),
            "RightLowerArm": (16.0, 40.0, 114.0),
            "LeftUpperLeg":  (-102.0, -26.0, 28.0),
            "LeftLowerLeg":  (7.0, 0.0, 0.0),
            "LeftFoot":      (-22.0, -14.0, 0.0),
            "RightUpperLeg": (12.0, -8.0, 10.0),
            "RightLowerLeg": (18.0, 0.0, 0.0),
        })
        ckf_follow = merge_pose(ckf_hit, {
            "Hips":          (-12.0, 26.0, -62.0),
            "LeftUpperLeg":  (-108.0, -28.0, 30.0),
            "LeftLowerLeg":  (24.0, 0.0, 0.0),
            "LeftFoot":      (-18.0, -12.0, 0.0),
        })
        ckf_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.032),
            "Hips":          (-6.0, 10.0, -14.0),
            "LeftUpperLeg":  (-82.0, -12.0, 14.0),
            "LeftLowerLeg":  (104.0, 0.0, 0.0),
            "LeftFoot":      (10.0, 0.0, 0.0),
            "RightUpperLeg": (10.0, 4.0, -4.0),
            "RightLowerLeg": (16.0, 0.0, 0.0),
        })

    elif style == "agile_striker":
        # Rochard (Vasco Jacket): fast athletic flick jab, lunge cross, quick kicks & Tornado Relâmpago
        lp_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.036),
            "Hips":          (0.0, 0.0, 30.0),
            "Spine":         (2.5, 0.0, 8.0),
            "LeftUpperArm":  (-5.0, 54.0, -40.0),
            "LeftLowerArm":  (10.0, -34.0, -106.0),
        })
        lp_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.026),
            "Hips":          (1.0, 0.0, 6.0),
            "Spine":         (3.5, -4.0, -10.0),
            "Chest":         (3.5, -4.0, -14.0),
            "Neck":          (-4.0, 0.0, 14.0),
            "LeftShoulder":  (0.0, 10.0, -20.0),
            "LeftUpperArm":  (-10.0, 4.0, -60.0),
            "LeftLowerArm":  (0.0, -24.0, -3.0),
            "LeftHand":      (-18.0, -30.0, 0.0),
        })
        lp_follow = merge_pose(lp_hit, {
            "Chest":         (4.0, -4.0, -17.0),
            "LeftShoulder":  (0.0, 12.0, -22.0),
            "LeftHand":      (-18.0, -34.0, 0.0),
        })
        lp_rechamber = merge_pose(idle0, {
            "Hips":          (0.5, 0.0, 16.0),
            "LeftUpperArm":  (-8.0, 42.0, -52.0),
            "LeftLowerArm":  (12.0, -32.0, -94.0),
        })

        hp_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.042),
            "Hips":          (2.0, 0.0, -14.0),
            "Spine":         (2.5, 0.0, -12.0),
            "Chest":         (3.0, 0.0, -18.0),
            "RightUpperArm": (-4.0, -46.0, 20.0),
            "RightLowerArm": (8.0, 24.0, 108.0),
        })
        hp_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.044),
            "Hips":          (3.5, 0.0, 20.0),
            "Spine":         (4.5, 0.0, 14.0),
            "Chest":         (4.5, 0.0, 16.0),
            "Neck":          (-5.0, 0.0, -26.0),
            "RightShoulder": (0.0, -6.0, 18.0),
            "RightUpperArm": (-12.0, 0.0, 32.0),
            "RightLowerArm": (0.0, 44.0, 3.0),
            "RightHand":     (-22.0, 40.0, 0.0),
            "LeftUpperLeg":  (-30.0, -4.0, 4.0),
            "LeftLowerLeg":  (26.0, 0.0, 0.0),
            "RightUpperLeg": (20.0, 5.0, -4.0),
            "RightLowerLeg": (10.0, 0.0, 0.0),
        })
        hp_follow = merge_pose(hp_hit, {
            "Hips":          (4.0, 0.0, 24.0),
            "Chest":         (5.0, 0.0, 19.0),
            "RightShoulder": (0.0, -4.0, 20.0),
            "RightHand":     (-22.0, 44.0, 0.0),
        })
        hp_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.036),
            "Hips":          (1.0, 0.0, 18.0),
            "RightUpperArm": (-8.0, -44.0, 48.0),
            "RightLowerArm": (10.0, 32.0, 98.0),
        })

        lk_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.022),
            "Hips":          (-4.0, 0.0, 18.0),
            "LeftUpperLeg":  (-78.0, -4.0, 4.0),
            "LeftLowerLeg":  (96.0, 0.0, 0.0),
        })
        lk_hit = merge_pose(idle0, {
            "Hips":          (-8.0, 2.0, 16.0),
            "LeftUpperLeg":  (-66.0, -6.0, 6.0),
            "LeftLowerLeg":  (4.5, 0.0, 0.0),
            "LeftFoot":      (26.0, 0.0, 0.0),
        })
        lk_follow = merge_pose(lk_hit, {
            "Hips":          (-10.0, 3.0, 15.0),
            "LeftUpperLeg":  (-70.0, -6.0, 6.0),
            "LeftLowerLeg":  (4.2, 0.0, 0.0),
            "LeftFoot":      (28.0, 0.0, 0.0),
        })
        lk_rechamber = merge_pose(idle0, {
            "Hips":          (-4.0, 1.0, 18.0),
            "LeftUpperLeg":  (-70.0, -4.0, 4.0),
            "LeftLowerLeg":  (92.0, 0.0, 0.0),
            "LeftFoot":      (10.0, 0.0, 0.0),
        })

        hk_ant = merge_pose(idle0, {
            "Hips":          (-14.0, 6.0, -14.0),
            "RightUpperArm": (-14.0, -48.0, 44.0),
            "LeftUpperLeg":  (-98.0, -8.0, 8.0),
            "LeftLowerLeg":  (112.0, 0.0, 0.0),
        })
        hk_hit = merge_pose(idle0, {
            "Hips":          (-20.0, 10.0, -18.0),
            "Spine":         (-12.0, 0.0, 6.0),
            "Chest":         (4.0, 0.0, 6.0),
            "RightUpperArm": (-18.0, -52.0, 46.0),
            "RightLowerArm": (6.0, 22.0, 84.0),
            "LeftUpperLeg":  (-114.0, -8.0, 8.0),
            "LeftLowerLeg":  (4.5, 0.0, 0.0),
            "LeftFoot":      (28.0, 0.0, 0.0),
        })
        hk_follow = merge_pose(hk_hit, {
            "Hips":          (-22.0, 11.0, -20.0),
            "LeftUpperLeg":  (-118.0, -8.0, 8.0),
            "LeftLowerLeg":  (4.2, 0.0, 0.0),
            "LeftFoot":      (30.0, 0.0, 0.0),
        })
        hk_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.028),
            "Hips":          (-8.0, 4.0, 0.0),
            "LeftUpperLeg":  (-82.0, -6.0, 6.0),
            "LeftLowerLeg":  (102.0, 0.0, 0.0),
            "LeftFoot":      (10.0, 0.0, 0.0),
        })

        # Special (Tornado Relâmpago — Rochard): elastic crouch -> rising anti-air arc kick -> cushioned knee-bent landing
        sp_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.072),
            "Hips":          (-6.0, 10.0, -34.0),
            "Spine":         (-4.0, 0.0, -14.0),
            "Chest":         (4.0, 0.0, -10.0),
            "RightUpperArm": (-14.0, -44.0, 54.0),
            "LeftUpperArm":  (-14.0, 44.0, -54.0),
            "LeftUpperLeg":  (-96.0, -10.0, 12.0),
            "LeftLowerLeg":  (112.0, 0.0, 0.0),
            "RightUpperLeg": (-26.0, 5.0, -4.0),
            "RightLowerLeg": (38.0, 0.0, 0.0),
        })
        sp_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, 0.045),
            "Hips":          (-22.0, 14.0, -36.0),
            "Spine":         (-14.0, 4.0, 14.0),
            "Chest":         (6.0, 4.0, 14.0),
            "Neck":          (10.0, 0.0, 10.0),
            "Head":          (6.0, 0.0, 8.0),
            "RightUpperArm": (-18.0, -48.0, 52.0),
            "RightLowerArm": (8.0, 26.0, 92.0),
            "LeftUpperArm":  (-16.0, 46.0, -56.0),
            "LeftLowerArm":  (10.0, -28.0, -96.0),
            "LeftUpperLeg":  (-118.0, -12.0, 16.0),
            "LeftLowerLeg":  (4.5, 0.0, 0.0),
            "LeftFoot":      (32.0, 0.0, 0.0),
            "RightUpperLeg": (8.0, -6.0, 6.0),
            "RightLowerLeg": (14.0, 0.0, 0.0),
        })
        sp_follow = merge_pose(sp_hit, {
            "HipsOffset":    (0.0, 0.0, 0.025),
            "Hips":          (-24.0, 16.0, -40.0),
            "LeftUpperLeg":  (-122.0, -12.0, 18.0),
            "LeftLowerLeg":  (4.2, 0.0, 0.0),
        })
        sp_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.075),
            "Hips":          (2.0, 2.0, 14.0),
            "Spine":         (5.0, 0.0, 4.0),
            "LeftUpperLeg":  (-40.0, -5.0, 6.0),
            "LeftLowerLeg":  (42.0, 0.0, 0.0),
            "RightUpperLeg": (14.0, 5.0, -4.0),
            "RightLowerLeg": (28.0, 0.0, 0.0),
        })
        special_builder = ("standard_full", sp_ant, sp_hit, sp_follow, sp_rechamber)

        # ComboPunchFinisher (agile_striker): uppercut veloz com passo curto para frente
        cpf_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.056),
            "Hips":          (3.0, 0.0, -20.0),
            "Spine":         (4.0, 0.0, -16.0),
            "Chest":         (4.0, 0.0, -18.0),
            "RightUpperArm": (10.0, -44.0, 18.0),
            "RightLowerArm": (10.0, 26.0, 110.0),
        })
        cpf_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.038),
            "Hips":          (-3.0, 2.0, 24.0),
            "Spine":         (-4.0, 2.0, 16.0),
            "Chest":         (-4.0, 2.0, 18.0),
            "Neck":          (-5.0, 0.0, -24.0),
            "RightShoulder": (0.0, 12.0, 18.0),
            "RightUpperArm": (-20.0, 32.0, 22.0),
            "RightLowerArm": (6.0, 36.0, 28.0),
            "RightHand":     (-14.0, 26.0, 0.0),
            "LeftUpperLeg":  (-32.0, -4.0, 4.0),
            "LeftLowerLeg":  (26.0, 0.0, 0.0),
            "RightUpperLeg": (20.0, 5.0, -4.0),
            "RightLowerLeg": (12.0, 0.0, 0.0),
        })
        cpf_follow = merge_pose(cpf_hit, {
            "Hips":          (-4.0, 2.5, 28.0),
            "RightUpperArm": (-22.0, 38.0, 20.0),
            "RightLowerArm": (4.0, 38.0, 22.0),
        })
        cpf_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.038),
            "Hips":          (1.0, 0.0, 18.0),
            "RightUpperArm": (-8.0, -44.0, 48.0),
            "RightLowerArm": (10.0, 32.0, 98.0),
        })

        # ComboKickFinisher (agile_striker): dynamic high rising crescent / axe-chop kick (distinct from HeavyKick)
        ckf_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.055),
            "Hips":          (-8.0, 6.0, -12.0),
            "Spine":         (-4.0, 0.0, 6.0),
            "RightUpperArm": (-12.0, -46.0, 40.0),
            "LeftUpperLeg":  (-76.0, -14.0, 16.0),
            "LeftLowerLeg":  (72.0, 0.0, 0.0),
            "RightUpperLeg": (14.0, 4.0, -4.0),
            "RightLowerLeg": (28.0, 0.0, 0.0),
        })
        ckf_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.015),
            "Hips":          (-26.0, 14.0, -24.0),
            "Spine":         (-14.0, 4.0, 10.0),
            "Chest":         (5.0, 2.0, 8.0),
            "Neck":          (10.0, 0.0, 8.0),
            "LeftUpperArm":  (-16.0, 48.0, -34.0),
            "LeftLowerArm":  (10.0, -26.0, -74.0),
            "RightUpperArm": (-22.0, -32.0, 34.0),
            "RightLowerArm": (6.0, 20.0, 74.0),
            "LeftUpperLeg":  (-124.0, -14.0, 14.0),
            "LeftLowerLeg":  (7.0, 0.0, 0.0),
            "LeftFoot":      (34.0, 0.0, 0.0),
            "RightUpperLeg": (10.0, -4.0, 6.0),
            "RightLowerLeg": (16.0, 0.0, 0.0),
        })
        ckf_follow = merge_pose(ckf_hit, {
            "HipsOffset":    (0.0, 0.0, -0.032),
            "Hips":          (-18.0, 8.0, -16.0),
            "Spine":         (-6.0, 0.0, 6.0),
            "LeftUpperLeg":  (-94.0, -8.0, 10.0),
            "LeftLowerLeg":  (12.0, 0.0, 0.0),
            "LeftFoot":      (-18.0, 0.0, 0.0),
        })
        ckf_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.036),
            "Hips":          (-6.0, 4.0, 4.0),
            "LeftUpperLeg":  (-74.0, -6.0, 6.0),
            "LeftLowerLeg":  (96.0, 0.0, 0.0),
            "LeftFoot":      (10.0, 0.0, 0.0),
            "RightUpperLeg": (12.0, 4.0, -4.0),
            "RightLowerLeg": (18.0, 0.0, 0.0),
        })

    elif style == "boss_executive":
        # Ibaneis (Boss Executive — 1.70 m / 120 kg):
        # LightPunch: authoritative executive command jab/backhand strike keeping torso upright (LeftHand)
        lp_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.050),
            "Hips":          (1.0, 0.0, 34.0),
            "Spine":         (2.0, 0.0, 10.0),
            "Chest":         (2.0, 0.0, 10.0),
            "LeftShoulder":  (0.0, 10.0, -4.0),
            "LeftUpperArm":  (-4.0, 44.0, -36.0),
            "LeftLowerArm":  (10.0, -36.0, -112.0),
            "LeftHand":      (-10.0, -12.0, 10.0),
        })
        lp_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.050),
            "Hips":          (1.5, 0.0, 0.0),
            "Spine":         (3.0, 0.0, -14.0),
            "Chest":         (3.5, 0.0, -18.0),
            "UpperChest":    (2.5, 0.0, -14.0),
            "Neck":          (-4.0, 0.0, 18.0),
            "Head":          (-3.5, 0.0, 16.0),
            "LeftShoulder":  (0.0, 10.0, -22.0),
            "LeftUpperArm":  (-6.0, -2.0, -68.0),
            "LeftLowerArm":  (0.0, -26.0, -4.0),
            "LeftHand":      (-18.0, -34.0, 0.0),
            "RightUpperArm": (-6.0, -50.0, 64.0),
            "RightLowerArm": (12.0, 40.0, 114.0),
        })
        lp_follow = merge_pose(lp_hit, {
            "Chest":         (4.0, 0.0, -21.0),
            "UpperChest":    (3.0, 0.0, -16.0),
            "LeftShoulder":  (0.0, 12.0, -24.0),
            "LeftHand":      (-18.0, -38.0, 0.0),
        })
        lp_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.048),
            "Hips":          (0.5, 0.0, 14.0),
            "LeftUpperArm":  (-8.0, 30.0, -58.0),
            "LeftLowerArm":  (12.0, -34.0, -100.0),
        })

        # HeavyPunch (Martelada do Gabinete): crushing executive right hammerfist/cross with full 120kg mass (RightHand)
        hp_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.068),
            "Hips":          (2.5, 0.0, -24.0),
            "Spine":         (3.0, 0.0, -22.0),
            "Chest":         (3.0, 0.0, -24.0),
            "Neck":          (-4.0, 0.0, 28.0),
            "Head":          (-4.0, 0.0, 24.0),
            "RightShoulder": (0.0, -16.0, -18.0),
            "RightUpperArm": (-12.0, -34.0, 16.0),
            "RightLowerArm": (12.0, 30.0, 118.0),
            "RightHand":     (-18.0, 24.0, -14.0),
        })
        hp_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.070),
            "Hips":          (4.5, 0.0, 24.0),
            "Spine":         (5.5, 0.0, 18.0),
            "Chest":         (5.5, 0.0, 22.0),
            "UpperChest":    (4.0, 0.0, 16.0),
            "Neck":          (-6.5, 0.0, -32.0),
            "Head":          (-6.0, 0.0, -30.0),
            "RightShoulder": (0.0, -6.0, 20.0),
            "RightUpperArm": (-14.0, -2.0, 30.0),
            "RightLowerArm": (0.0, 46.0, 6.0),
            "RightHand":     (-24.0, 44.0, 0.0),
            "LeftShoulder":  (0.0, 16.0, -12.0),
            "LeftUpperArm":  (-10.0, 48.0, -54.0),
            "LeftLowerArm":  (14.0, -36.0, -110.0),
            "LeftUpperLeg":  (-34.0, -6.0, 6.0),
            "LeftLowerLeg":  (30.0, 0.0, 0.0),
            "RightUpperLeg": (24.0, 7.0, -6.0),
            "RightLowerLeg": (12.0, 0.0, 0.0),
        })
        hp_follow = merge_pose(hp_hit, {
            "HipsOffset":    (0.0, 0.0, -0.076),
            "Hips":          (5.0, 0.0, 28.0),
            "UpperChest":    (4.5, 0.0, 18.0),
            "RightShoulder": (0.0, -4.0, 22.0),
            "RightHand":     (-26.0, 48.0, 0.0),
            "LeftUpperLeg":  (-36.0, -6.0, 6.0),
            "LeftLowerLeg":  (34.0, 0.0, 0.0),
        })
        hp_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.058),
            "Hips":          (1.5, 0.0, 22.0),
            "RightUpperArm": (-6.0, -36.0, 56.0),
            "RightLowerArm": (12.0, 38.0, 108.0),
            "LeftUpperLeg":  (-28.0, -6.0, 6.0),
            "LeftLowerLeg":  (16.0, 0.0, 0.0),
        })

        # LightKick: quick heavy authoritative shin check / front snap (LeftFoot)
        lk_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.046),
            "Hips":          (-6.0, 0.0, 16.0),
            "LeftUpperLeg":  (-68.0, -5.0, 5.0),
            "LeftLowerLeg":  (82.0, 0.0, 0.0),
            "RightUpperLeg": (10.0, 5.0, -5.0),
            "RightLowerLeg": (18.0, 0.0, 0.0),
        })
        lk_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.052),
            "Hips":          (-8.0, 0.0, 14.0),
            "Spine":         (-3.5, 0.0, 6.0),
            "LeftUpperLeg":  (-48.0, -4.0, 5.0),
            "LeftLowerLeg":  (9.0, 0.0, 0.0),
            "LeftFoot":      (-12.0, 0.0, 0.0),
            "RightUpperLeg": (10.0, 5.0, -5.0),
            "RightLowerLeg": (18.0, 0.0, 0.0),
        })
        lk_follow = merge_pose(lk_hit, {
            "Hips":          (-9.0, 0.0, 14.0),
            "LeftUpperLeg":  (-50.0, -4.0, 5.0),
            "LeftLowerLeg":  (6.5, 0.0, 0.0),
        })
        lk_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.046),
            "Hips":          (-4.0, 0.0, 18.0),
            "LeftUpperLeg":  (-62.0, -5.0, 5.0),
            "LeftLowerLeg":  (78.0, 0.0, 0.0),
            "LeftFoot":      (6.0, 0.0, 0.0),
            "RightUpperLeg": (10.0, 5.0, -5.0),
            "RightLowerLeg": (18.0, 0.0, 0.0),
        })

        # HeavyKick (Veto Absoluto): crushing executive heel thrust kick pushing opponent back (LeftFoot)
        hk_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.052),
            "Hips":          (-14.0, 8.0, -16.0),
            "Spine":         (-8.0, 0.0, 8.0),
            "Chest":         (4.0, 0.0, 8.0),
            "Neck":          (10.0, 0.0, 4.0),
            "LeftUpperLeg":  (-92.0, -10.0, 10.0),
            "LeftLowerLeg":  (110.0, 0.0, 0.0),
            "RightUpperLeg": (10.0, -6.0, 6.0),
            "RightLowerLeg": (18.0, 0.0, 0.0),
        })
        hk_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.048),
            "Hips":          (-18.0, 10.0, -22.0),
            "Spine":         (-12.0, 0.0, 8.0),
            "Chest":         (6.0, 0.0, 12.0),
            "Neck":          (12.0, 0.0, 6.0),
            "Head":          (6.0, 0.0, 2.0),
            "LeftUpperLeg":  (-94.0, -10.0, 12.0),
            "LeftLowerLeg":  (4.5, 0.0, 0.0),
            "LeftFoot":      (-20.0, 0.0, 0.0),
            "RightUpperLeg": (10.0, -6.0, 8.0),
            "RightLowerLeg": (18.0, 0.0, 0.0),
            "RightFoot":     (-12.0, 0.0, 0.0),
        })
        hk_follow = merge_pose(hk_hit, {
            "Hips":          (-20.0, 11.0, -24.0),
            "LeftUpperLeg":  (-96.0, -10.0, 12.0),
            "LeftLowerLeg":  (4.2, 0.0, 0.0),
        })
        hk_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.048),
            "Hips":          (-10.0, 4.0, -6.0),
            "LeftUpperLeg":  (-74.0, -8.0, 10.0),
            "LeftLowerLeg":  (98.0, 0.0, 0.0),
            "LeftFoot":      (8.0, 0.0, 0.0),
            "RightUpperLeg": (12.0, 4.0, -4.0),
            "RightLowerLeg": (16.0, 0.0, 0.0),
        })

        # Special (Decreto de Ferro — Ibaneis): imposing double-arm raise -> crushing downward/forward decree slam + shockwave!
        sp_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.095),
            "Hips":          (-4.0, 0.0, 10.0),
            "Spine":         (-10.0, 0.0, 4.0),
            "Chest":         (-12.0, 0.0, 4.0),
            "UpperChest":    (-8.0, 0.0, 2.0),
            "Neck":          (8.0, 0.0, -8.0),
            "Head":          (6.0, 0.0, -6.0),
            "LeftShoulder":  (0.0, 22.0, -22.0),
            "LeftUpperArm":  (-32.0, 26.0, -76.0),
            "LeftLowerArm":  (18.0, -38.0, -98.0),
            "LeftHand":      (-12.0, 16.0, 14.0),
            "RightShoulder": (0.0, -22.0, 22.0),
            "RightUpperArm": (-32.0, -26.0, 76.0),
            "RightLowerArm": (18.0, 38.0, 98.0),
            "RightHand":     (-12.0, -16.0, -14.0),
            "LeftUpperLeg":  (-34.0, -6.0, 6.0),
            "LeftLowerLeg":  (46.0, 0.0, 0.0),
            "RightUpperLeg": (14.0, 6.0, -6.0),
            "RightLowerLeg": (28.0, 0.0, 0.0),
        })
        sp_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.076),
            "Hips":          (5.5, 0.0, 12.0),
            "Spine":         (7.5, 0.0, 6.0),
            "Chest":         (7.5, 0.0, 6.0),
            "UpperChest":    (5.0, 0.0, 4.0),
            "Neck":          (-10.0, 0.0, -12.0),
            "Head":          (-8.0, 0.0, -10.0),
            "LeftShoulder":  (0.0, 10.0, -24.0),
            "LeftUpperArm":  (-24.0, 4.0, -42.0),
            "LeftLowerArm":  (8.0, -38.0, -40.0),
            "LeftHand":      (-20.0, -28.0, 0.0),
            "RightShoulder": (0.0, -10.0, 24.0),
            "RightUpperArm": (-24.0, -4.0, 42.0),
            "RightLowerArm": (8.0, 38.0, 40.0),
            "RightHand":     (-20.0, 28.0, 0.0),
            "LeftUpperLeg":  (-36.0, -6.0, 7.0),
            "LeftLowerLeg":  (34.0, 0.0, 0.0),
            "RightUpperLeg": (24.0, 7.0, -6.0),
            "RightLowerLeg": (14.0, 0.0, 0.0),
        })
        sp_follow = merge_pose(sp_hit, {
            "HipsOffset":    (0.0, 0.0, -0.088),
            "Spine":         (9.5, 0.0, 6.0),
            "Chest":         (9.5, 0.0, 6.0),
            "LeftUpperArm":  (-26.0, 2.0, -38.0),
            "RightUpperArm": (-26.0, -2.0, 38.0),
            "LeftLowerArm":  (6.0, -40.0, -32.0),
            "RightLowerArm": (6.0, 40.0, 32.0),
            "LeftUpperLeg":  (-38.0, -6.0, 7.0),
            "LeftLowerLeg":  (38.0, 0.0, 0.0),
        })
        sp_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.060),
            "Hips":          (2.0, 0.0, 18.0),
            "Spine":         (3.0, 0.0, 4.0),
            "LeftUpperArm":  (-14.0, 26.0, -56.0),
            "LeftLowerArm":  (12.0, -36.0, -88.0),
            "RightUpperArm": (-14.0, -26.0, 56.0),
            "RightLowerArm": (12.0, 36.0, 88.0),
        })
        special_builder = ("standard_full", sp_ant, sp_hit, sp_follow, sp_rechamber)

        # ComboPunchFinisher (boss_executive): marretada descendente/ascendente executiva (Ordem Executiva Overhead)
        cpf_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.072),
            "Hips":          (3.5, 0.0, -26.0),
            "Spine":         (4.5, 0.0, -22.0),
            "Chest":         (4.5, 0.0, -24.0),
            "Neck":          (-5.0, 0.0, 28.0),
            "Head":          (-5.0, 0.0, 24.0),
            "RightShoulder": (0.0, -16.0, -18.0),
            "RightUpperArm": (10.0, -40.0, 14.0),
            "RightLowerArm": (12.0, 28.0, 116.0),
            "RightHand":     (-16.0, 22.0, -12.0),
        })
        cpf_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.062),
            "Hips":          (-3.0, 2.0, 26.0),
            "Spine":         (-3.5, 2.0, 18.0),
            "Chest":         (-3.5, 2.0, 22.0),
            "UpperChest":    (-3.0, 2.0, 16.0),
            "Neck":          (-6.0, 0.0, -28.0),
            "Head":          (-6.0, 0.0, -28.0),
            "RightShoulder": (0.0, 12.0, 20.0),
            "RightUpperArm": (-20.0, 28.0, 24.0),
            "RightLowerArm": (8.0, 40.0, 28.0),
            "RightHand":     (-18.0, 30.0, 0.0),
            "LeftShoulder":  (0.0, 16.0, -12.0),
            "LeftUpperArm":  (-12.0, 50.0, -56.0),
            "LeftLowerArm":  (14.0, -38.0, -112.0),
            "LeftUpperLeg":  (-34.0, -6.0, 6.0),
            "LeftLowerLeg":  (30.0, 0.0, 0.0),
            "RightUpperLeg": (24.0, 7.0, -6.0),
            "RightLowerLeg": (14.0, 0.0, 0.0),
        })
        cpf_follow = merge_pose(cpf_hit, {
            "HipsOffset":    (0.0, 0.0, -0.068),
            "Hips":          (-4.0, 2.5, 30.0),
            "UpperChest":    (-3.5, 2.5, 18.0),
            "RightUpperArm": (-22.0, 34.0, 22.0),
            "RightLowerArm": (6.0, 42.0, 22.0),
            "LeftUpperLeg":  (-36.0, -6.0, 6.0),
            "LeftLowerLeg":  (34.0, 0.0, 0.0),
        })
        cpf_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.058),
            "Hips":          (2.0, 0.0, 22.0),
            "RightUpperArm": (-8.0, -34.0, 56.0),
            "RightLowerArm": (12.0, 40.0, 108.0),
            "LeftUpperLeg":  (-28.0, -6.0, 6.0),
            "LeftLowerLeg":  (18.0, 0.0, 0.0),
        })

        # ComboKickFinisher (boss_executive): explosive high knee chamber into crushing straight-ahead imperial front push stomp (clearly distinct from side-angled HeavyKick)
        ckf_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.056),
            "Hips":          (2.0, -3.0, 12.0),
            "Spine":         (5.0, 0.0, 6.0),
            "Chest":         (4.0, 0.0, 6.0),
            "LeftUpperArm":  (-12.0, 40.0, -56.0),
            "RightUpperArm": (-12.0, -40.0, 56.0),
            "LeftUpperLeg":  (-104.0, -2.0, 3.0),
            "LeftLowerLeg":  (118.0, 0.0, 0.0),
            "RightUpperLeg": (12.0, 4.0, -4.0),
            "RightLowerLeg": (22.0, 0.0, 0.0),
        })
        ckf_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.044),
            "Hips":          (-15.0, 0.0, 14.0),
            "Spine":         (-11.0, 0.0, 4.0),
            "Chest":         (-4.0, 0.0, 4.0),
            "Neck":          (12.0, 0.0, -8.0),
            "Head":          (8.0, 0.0, -6.0),
            "LeftShoulder":  (0.0, 14.0, -14.0),
            "LeftUpperArm":  (10.0, 56.0, -34.0),
            "LeftLowerArm":  (10.0, -26.0, -84.0),
            "RightShoulder": (0.0, -14.0, 14.0),
            "RightUpperArm": (10.0, -56.0, 34.0),
            "RightLowerArm": (10.0, 26.0, 84.0),
            "LeftUpperLeg":  (-88.0, -2.0, 3.0),
            "LeftLowerLeg":  (8.0, 0.0, 0.0),
            "LeftFoot":      (-28.0, 0.0, 0.0),
            "RightUpperLeg": (12.0, 4.0, -4.0),
            "RightLowerLeg": (18.0, 0.0, 0.0),
            "RightFoot":     (-14.0, 0.0, 0.0),
        })
        ckf_follow = merge_pose(ckf_hit, {
            "Hips":          (-18.0, 0.0, 16.0),
            "LeftUpperLeg":  (-92.0, -2.0, 3.0),
            "LeftLowerLeg":  (6.0, 0.0, 0.0),
            "LeftFoot":      (-30.0, 0.0, 0.0),
        })
        ckf_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.052),
            "Hips":          (-4.0, 0.0, 16.0),
            "LeftUpperLeg":  (-82.0, -3.0, 4.0),
            "LeftLowerLeg":  (102.0, 0.0, 0.0),
            "LeftFoot":      (6.0, 0.0, 0.0),
            "RightUpperLeg": (12.0, 4.0, -4.0),
            "RightLowerLeg": (18.0, 0.0, 0.0),
        })

    else:
        # heavy_brawler (Lucas): strong hip/shoulder torque punches, heavy stomp, heel thrust & Martelo do Asfalto
        lp_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.048),
            "Hips":          (2.0, 0.0, 38.0),
            "Spine":         (4.0, 0.0, 12.0),
            "Chest":         (3.0, 0.0, 10.0),
            "LeftShoulder":  (0.0, 12.0, -6.0),
            "LeftUpperArm":  (-6.0, 48.0, -40.0),
            "LeftLowerArm":  (12.0, -38.0, -116.0),
            "LeftHand":      (-12.0, -15.0, 10.0),
        })
        lp_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.048),
            "Hips":          (2.0, 0.0, 2.0),
            "Spine":         (4.5, 0.0, -14.0),
            "Chest":         (4.5, 0.0, -18.0),
            "UpperChest":    (3.0, 0.0, -14.0),
            "Neck":          (-5.0, 0.0, 18.0),
            "Head":          (-5.0, 0.0, 18.0),
            "LeftShoulder":  (0.0, 10.0, -22.0),
            "LeftUpperArm":  (-6.0, 0.0, -68.0),
            "LeftLowerArm":  (0.0, -28.0, -4.0),
            "LeftHand":      (-20.0, -35.0, 0.0),
            "RightUpperArm": (-10.0, -48.0, 68.0),
            "RightLowerArm": (14.0, 42.0, 118.0),
        })
        lp_follow = merge_pose(lp_hit, {
            "Chest":         (5.0, 0.0, -21.0),
            "UpperChest":    (3.5, 0.0, -16.0),
            "LeftShoulder":  (0.0, 12.0, -24.0),
            "LeftHand":      (-20.0, -38.0, 0.0),
        })
        lp_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.046),
            "Hips":          (1.0, 0.0, 14.0),
            "LeftUpperArm":  (-8.0, 32.0, -60.0),
            "LeftLowerArm":  (14.0, -36.0, -104.0),
        })

        hp_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.064),
            "Hips":          (3.0, 0.0, -20.0),
            "Spine":         (4.0, 0.0, -20.0),
            "Chest":         (3.5, 0.0, -22.0),
            "Neck":          (-5.0, 0.0, 28.0),
            "Head":          (-5.0, 0.0, 24.0),
            "RightShoulder": (0.0, -12.0, -16.0),
            "RightUpperArm": (-6.0, -38.0, 12.0),
            "RightLowerArm": (10.0, 28.0, 114.0),
            "RightHand":     (-16.0, 22.0, -12.0),
        })
        hp_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.066),
            "Hips":          (4.0, 0.0, 22.0),
            "Spine":         (5.0, 0.0, 16.0),
            "Chest":         (5.0, 0.0, 20.0),
            "UpperChest":    (4.0, 0.0, 14.0),
            "Neck":          (-6.0, 0.0, -30.0),
            "Head":          (-6.0, 0.0, -30.0),
            "RightShoulder": (0.0, -8.0, 18.0),
            "RightUpperArm": (-12.0, 0.0, 28.0),
            "RightLowerArm": (0.0, 46.0, 5.0),
            "RightHand":     (-24.0, 44.0, 0.0),
            "LeftShoulder":  (0.0, 16.0, -12.0),
            "LeftUpperArm":  (-12.0, 50.0, -56.0),
            "LeftLowerArm":  (14.0, -38.0, -112.0),
            "LeftUpperLeg":  (-34.0, -5.0, 6.0),
            "LeftLowerLeg":  (30.0, 0.0, 0.0),
            "RightUpperLeg": (24.0, 7.0, -6.0),
            "RightLowerLeg": (12.0, 0.0, 0.0),
        })
        hp_follow = merge_pose(hp_hit, {
            "HipsOffset":    (0.0, 0.0, -0.072),
            "Hips":          (4.5, 0.0, 26.0),
            "UpperChest":    (4.5, 0.0, 17.0),
            "RightShoulder": (0.0, -6.0, 20.0),
            "RightHand":     (-24.0, 48.0, 0.0),
            "LeftUpperLeg":  (-36.0, -5.0, 6.0),
            "LeftLowerLeg":  (34.0, 0.0, 0.0),
        })
        hp_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.056),
            "Hips":          (2.0, 0.0, 24.0),
            "RightUpperArm": (-8.0, -34.0, 58.0),
            "RightLowerArm": (12.0, 40.0, 110.0),
            "LeftUpperLeg":  (-30.0, -5.0, 6.0),
            "LeftLowerLeg":  (16.0, 0.0, 0.0),
        })

        lk_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.045),
            "Hips":          (-6.0, 0.0, 16.0),
            "LeftUpperLeg":  (-66.0, -5.0, 5.0),
            "LeftLowerLeg":  (80.0, 0.0, 0.0),
            "RightUpperLeg": (10.0, 5.0, -5.0),
            "RightLowerLeg": (18.0, 0.0, 0.0),
        })
        lk_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.052),
            "Hips":          (-8.0, 0.0, 14.0),
            "Spine":         (-4.0, 0.0, 6.0),
            "LeftUpperLeg":  (-46.0, -4.0, 5.0),
            "LeftLowerLeg":  (10.0, 0.0, 0.0),
            "LeftFoot":      (-10.0, 0.0, 0.0),
            "RightUpperLeg": (10.0, 5.0, -5.0),
            "RightLowerLeg": (18.0, 0.0, 0.0),
        })
        lk_follow = merge_pose(lk_hit, {
            "Hips":          (-9.0, 0.0, 14.0),
            "LeftUpperLeg":  (-48.0, -4.0, 5.0),
            "LeftLowerLeg":  (7.0, 0.0, 0.0),
        })
        lk_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.045),
            "Hips":          (-4.0, 0.0, 18.0),
            "LeftUpperLeg":  (-60.0, -5.0, 5.0),
            "LeftLowerLeg":  (76.0, 0.0, 0.0),
            "LeftFoot":      (6.0, 0.0, 0.0),
            "RightUpperLeg": (10.0, 5.0, -5.0),
            "RightLowerLeg": (18.0, 0.0, 0.0),
        })

        hk_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.050),
            "Hips":          (-14.0, 8.0, -18.0),
            "Spine":         (-8.0, 0.0, 8.0),
            "Chest":         (4.0, 0.0, 8.0),
            "Neck":          (10.0, 0.0, 4.0),
            "LeftUpperLeg":  (-90.0, -10.0, 10.0),
            "LeftLowerLeg":  (108.0, 0.0, 0.0),
            "RightUpperLeg": (10.0, -6.0, 6.0),
            "RightLowerLeg": (18.0, 0.0, 0.0),
        })
        hk_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.048),
            "Hips":          (-18.0, 10.0, -24.0),
            "Spine":         (-12.0, 0.0, 8.0),
            "Chest":         (6.0, 0.0, 12.0),
            "Neck":          (12.0, 0.0, 6.0),
            "Head":          (6.0, 0.0, 2.0),
            "LeftUpperLeg":  (-92.0, -10.0, 12.0),
            "LeftLowerLeg":  (4.5, 0.0, 0.0),
            "LeftFoot":      (-18.0, 0.0, 0.0),
            "RightUpperLeg": (10.0, -6.0, 8.0),
            "RightLowerLeg": (18.0, 0.0, 0.0),
            "RightFoot":     (-12.0, 0.0, 0.0),
        })
        hk_follow = merge_pose(hk_hit, {
            "Hips":          (-20.0, 11.0, -26.0),
            "LeftUpperLeg":  (-95.0, -10.0, 12.0),
            "LeftLowerLeg":  (4.2, 0.0, 0.0),
        })
        hk_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.048),
            "Hips":          (-10.0, 4.0, -6.0),
            "LeftUpperLeg":  (-74.0, -8.0, 10.0),
            "LeftLowerLeg":  (98.0, 0.0, 0.0),
            "LeftFoot":      (8.0, 0.0, 0.0),
            "RightUpperLeg": (12.0, 4.0, -4.0),
            "RightLowerLeg": (16.0, 0.0, 0.0),
        })

        # Special (Martelo do Asfalto — Lucas): deep heavy coil -> overhead double hammer smash lunge -> arm rebound & guard rise
        sp_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.105),
            "Hips":          (-4.0, 0.0, 14.0),
            "Spine":         (-12.0, 0.0, 4.0),
            "Chest":         (-12.0, 0.0, 4.0),
            "UpperChest":    (-8.0, 0.0, 2.0),
            "Neck":          (10.0, 0.0, -10.0),
            "Head":          (8.0, 0.0, -8.0),
            "LeftShoulder":  (0.0, 20.0, -20.0),
            "LeftUpperArm":  (-28.0, 30.0, -78.0),
            "LeftLowerArm":  (18.0, -40.0, -104.0),
            "LeftHand":      (-12.0, 18.0, 14.0),
            "RightShoulder": (0.0, -20.0, 20.0),
            "RightUpperArm": (-28.0, -30.0, 78.0),
            "RightLowerArm": (18.0, 40.0, 104.0),
            "RightHand":     (-12.0, -18.0, -14.0),
            "LeftUpperLeg":  (-36.0, -5.0, 6.0),
            "LeftLowerLeg":  (50.0, 0.0, 0.0),
            "RightUpperLeg": (14.0, 6.0, -6.0),
            "RightLowerLeg": (30.0, 0.0, 0.0),
        })
        sp_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.072),
            "Hips":          (5.0, 0.0, 10.0),
            "Spine":         (7.0, 0.0, 6.0),
            "Chest":         (7.0, 0.0, 6.0),
            "UpperChest":    (5.0, 0.0, 4.0),
            "Neck":          (-9.0, 0.0, -12.0),
            "Head":          (-8.0, 0.0, -10.0),
            "LeftShoulder":  (0.0, 10.0, -22.0),
            "LeftUpperArm":  (-22.0, 6.0, -46.0),
            "LeftLowerArm":  (10.0, -36.0, -48.0),
            "LeftHand":      (-18.0, -26.0, 0.0),
            "RightShoulder": (0.0, -10.0, 22.0),
            "RightUpperArm": (-22.0, -6.0, 46.0),
            "RightLowerArm": (10.0, 36.0, 48.0),
            "RightHand":     (-18.0, 26.0, 0.0),
            "LeftUpperLeg":  (-36.0, -6.0, 7.0),
            "LeftLowerLeg":  (34.0, 0.0, 0.0),
            "RightUpperLeg": (24.0, 7.0, -6.0),
            "RightLowerLeg": (14.0, 0.0, 0.0),
        })
        sp_follow = merge_pose(sp_hit, {
            "HipsOffset":    (0.0, 0.0, -0.084),
            "Spine":         (9.0, 0.0, 6.0),
            "Chest":         (9.0, 0.0, 6.0),
            "LeftUpperArm":  (-25.0, 4.0, -42.0),
            "RightUpperArm": (-25.0, -4.0, 42.0),
            "LeftLowerArm":  (8.0, -38.0, -38.0),
            "RightLowerArm": (8.0, 38.0, 38.0),
            "LeftUpperLeg":  (-38.0, -6.0, 7.0),
            "LeftLowerLeg":  (38.0, 0.0, 0.0),
        })
        sp_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.060),
            "Hips":          (2.0, 0.0, 18.0),
            "Spine":         (3.0, 0.0, 4.0),
            "LeftUpperArm":  (-16.0, 26.0, -58.0),
            "LeftLowerArm":  (12.0, -36.0, -88.0),
            "RightUpperArm": (-16.0, -26.0, 58.0),
            "RightLowerArm": (12.0, 36.0, 88.0),
        })
        special_builder = ("standard_full", sp_ant, sp_hit, sp_follow, sp_rechamber)

        # ComboPunchFinisher (heavy_brawler): gancho/uppercut duplo ascendente pesado com grande rotação de tronco e recuo firme
        cpf_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.072),
            "Hips":          (4.0, 0.0, -24.0),
            "Spine":         (5.0, 0.0, -20.0),
            "Chest":         (4.5, 0.0, -22.0),
            "Neck":          (-5.0, 0.0, 28.0),
            "Head":          (-5.0, 0.0, 24.0),
            "RightShoulder": (0.0, -14.0, -16.0),
            "RightUpperArm": (8.0, -42.0, 14.0),
            "RightLowerArm": (12.0, 28.0, 114.0),
            "RightHand":     (-16.0, 22.0, -12.0),
        })
        cpf_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.060),
            "Hips":          (-3.0, 2.0, 26.0),
            "Spine":         (-3.5, 2.0, 18.0),
            "Chest":         (-3.5, 2.0, 22.0),
            "UpperChest":    (-3.0, 2.0, 16.0),
            "Neck":          (-6.0, 0.0, -28.0),
            "Head":          (-6.0, 0.0, -28.0),
            "RightShoulder": (0.0, 12.0, 20.0),
            "RightUpperArm": (-18.0, 28.0, 24.0),
            "RightLowerArm": (8.0, 40.0, 30.0),
            "RightHand":     (-18.0, 30.0, 0.0),
            "LeftShoulder":  (0.0, 16.0, -12.0),
            "LeftUpperArm":  (-12.0, 50.0, -56.0),
            "LeftLowerArm":  (14.0, -38.0, -112.0),
            "LeftUpperLeg":  (-34.0, -5.0, 6.0),
            "LeftLowerLeg":  (30.0, 0.0, 0.0),
            "RightUpperLeg": (24.0, 7.0, -6.0),
            "RightLowerLeg": (14.0, 0.0, 0.0),
        })
        cpf_follow = merge_pose(cpf_hit, {
            "HipsOffset":    (0.0, 0.0, -0.066),
            "Hips":          (-4.0, 2.5, 30.0),
            "UpperChest":    (-3.5, 2.5, 18.0),
            "RightUpperArm": (-20.0, 34.0, 22.0),
            "RightLowerArm": (6.0, 42.0, 24.0),
            "LeftUpperLeg":  (-36.0, -5.0, 6.0),
            "LeftLowerLeg":  (34.0, 0.0, 0.0),
        })
        cpf_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.056),
            "Hips":          (2.0, 0.0, 24.0),
            "RightUpperArm": (-8.0, -34.0, 58.0),
            "RightLowerArm": (12.0, 40.0, 110.0),
            "LeftUpperLeg":  (-30.0, -5.0, 6.0),
            "LeftLowerLeg":  (18.0, 0.0, 0.0),
        })

        # ComboKickFinisher (heavy_brawler): explosive high knee drive into heavy straight-ahead front stomp/push kick (distinct from HeavyKick)
        ckf_ant = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.054),
            "Hips":          (2.0, -3.0, 12.0),
            "Spine":         (5.0, 0.0, 6.0),
            "Chest":         (4.0, 0.0, 6.0),
            "LeftUpperArm":  (-12.0, 42.0, -58.0),
            "RightUpperArm": (-12.0, -42.0, 58.0),
            "LeftUpperLeg":  (-104.0, -2.0, 3.0),
            "LeftLowerLeg":  (118.0, 0.0, 0.0),
            "RightUpperLeg": (12.0, 4.0, -4.0),
            "RightLowerLeg": (22.0, 0.0, 0.0),
        })
        ckf_hit = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.044),
            "Hips":          (-15.0, 0.0, 14.0),
            "Spine":         (-11.0, 0.0, 4.0),
            "Chest":         (-4.0, 0.0, 4.0),
            "Neck":          (12.0, 0.0, -8.0),
            "Head":          (8.0, 0.0, -6.0),
            "LeftShoulder":  (0.0, 14.0, -14.0),
            "LeftUpperArm":  (10.0, 56.0, -34.0),
            "LeftLowerArm":  (10.0, -26.0, -84.0),
            "RightShoulder": (0.0, -14.0, 14.0),
            "RightUpperArm": (10.0, -56.0, 34.0),
            "RightLowerArm": (10.0, 26.0, 84.0),
            "LeftUpperLeg":  (-88.0, -2.0, 3.0),
            "LeftLowerLeg":  (8.0, 0.0, 0.0),
            "LeftFoot":      (-28.0, 0.0, 0.0),
            "RightUpperLeg": (12.0, 4.0, -4.0),
            "RightLowerLeg": (18.0, 0.0, 0.0),
            "RightFoot":     (-14.0, 0.0, 0.0),
        })
        ckf_follow = merge_pose(ckf_hit, {
            "Hips":          (-18.0, 0.0, 16.0),
            "LeftUpperLeg":  (-92.0, -2.0, 3.0),
            "LeftLowerLeg":  (6.0, 0.0, 0.0),
            "LeftFoot":      (-30.0, 0.0, 0.0),
        })
        ckf_rechamber = merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.052),
            "Hips":          (-4.0, 0.0, 16.0),
            "LeftUpperLeg":  (-82.0, -3.0, 4.0),
            "LeftLowerLeg":  (102.0, 0.0, 0.0),
            "LeftFoot":      (6.0, 0.0, 0.0),
            "RightUpperLeg": (12.0, 4.0, -4.0),
            "RightLowerLeg": (18.0, 0.0, 0.0),
        })

    move_poses = {
        "LightPunch":         (lp_ant, lp_hit, lp_follow, lp_rechamber),
        "HeavyPunch":         (hp_ant, hp_hit, hp_follow, hp_rechamber),
        "LightKick":          (lk_ant, lk_hit, lk_follow, lk_rechamber),
        "HeavyKick":          (hk_ant, hk_hit, hk_follow, hk_rechamber),
        "ComboPunchFinisher": (cpf_ant, cpf_hit, cpf_follow, cpf_rechamber),
        "ComboKickFinisher":  (ckf_ant, ckf_hit, ckf_follow, ckf_rechamber),
    }

    overlap_moves = {"HeavyPunch", "HeavyKick", "ComboPunchFinisher", "ComboKickFinisher"}
    for move_name, (ant_pose, hit_pose, follow_pose, rechamber_pose) in move_poses.items():
        startup, active, recovery = framedata[move_name]
        ant_f, hit_start, hit_follow, hit_end, rechamber_f, end_f = _attack_subframes(startup, active, recovery)
        kf = {
            1: idle0,
            ant_f: ant_pose,
            hit_start: hit_pose,
            hit_end: follow_pose,
            end_f: idle0,
        }
        # Overlapping kinetic chain (hips -> torso -> arm/leg) on heavy & finisher strikes (zero XZ root motion)
        if move_name in overlap_moves and (hit_start - ant_f) >= 3:
            lead_f = hit_start - 2
            if lead_f > ant_f:
                kf[lead_f] = _build_kinetic_lead_pose(
                    ant_pose, hit_pose, is_kick=("Kick" in move_name)
                )
        if hit_follow is not None:
            if move_name in overlap_moves:
                kf[hit_follow] = _build_weight_shift_overlap_pose(hit_pose, follow_pose)
            else:
                kf[hit_follow] = merge_pose(hit_pose, {"Hips": follow_pose.get("Hips", hit_pose.get("Hips", (0.0, 0.0, 0.0)))})
        if rechamber_f is not None:
            kf[rechamber_f] = rechamber_pose
        anims[move_name] = kf

    sp_startup, sp_active, sp_recovery = framedata["Special"]
    sp_ant_f, sp_hit_start, sp_hit_follow, sp_hit_end, sp_rechamber_f, sp_end_f = _attack_subframes(
        sp_startup, sp_active, sp_recovery
    )
    if special_builder[0] == "multi":
        _, sp_ant, sp_hit1, sp_trans, sp_hit2, sp_follow, sp_rechamber = special_builder
        # Align Tiago's 2-hit sequence accurately: hit1 at frame 9 (active 1), swap at 11, hit2 at 13, follow at 14
        f_trans = sp_hit_start + max(1, (sp_hit_end - sp_hit_start) // 2)
        f_hit2 = min(sp_hit_end - 1, f_trans + 2) if (sp_hit_end - sp_hit_start) >= 4 else sp_hit_end
        sp_kf = {
            1: idle0,
            sp_ant_f: sp_ant,
            sp_hit_start: sp_hit1,
            f_trans: sp_trans,
            f_hit2: sp_hit2,
            sp_hit_end: sp_follow,
            sp_end_f: idle0,
        }
        if (sp_hit_start - sp_ant_f) >= 3:
            sp_lead_f = sp_hit_start - 2
            if sp_lead_f > sp_ant_f:
                sp_kf[sp_lead_f] = _build_kinetic_lead_pose(sp_ant, sp_hit1, is_kick=False)
        if sp_rechamber_f is not None:
            sp_kf[sp_rechamber_f] = sp_rechamber
        anims["Special"] = sp_kf
    else:
        _, sp_ant, sp_hit, sp_follow, sp_rechamber = special_builder
        sp_kf = {
            1: idle0,
            sp_ant_f: sp_ant,
            sp_hit_start: sp_hit,
            sp_hit_end: sp_follow,
            sp_end_f: idle0,
        }
        if (sp_hit_start - sp_ant_f) >= 3:
            sp_lead_f = sp_hit_start - 2
            if sp_lead_f > sp_ant_f:
                sp_kf[sp_lead_f] = _build_kinetic_lead_pose(sp_ant, sp_hit, is_kick=(style == "agile_striker"))
        if sp_hit_follow is not None:
            sp_kf[sp_hit_follow] = _build_weight_shift_overlap_pose(sp_hit, sp_follow)
        if sp_rechamber_f is not None:
            sp_kf[sp_rechamber_f] = sp_rechamber
        anims["Special"] = sp_kf

    # CrouchKick (style-personalized low sweeping kick with low anticipation, follow-through & crouched re-chamber)
    crouch_base = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.35),
        "Hips":          (14.0, 0.0, 20.0),
        "Spine":         (10.0, 0.0, 4.0),
        "Chest":         (8.0, 0.0, 2.0),
        "Neck":          (-14.0, 0.0, -14.0),
        "Head":          (-12.0, 0.0, -12.0),
        "LeftUpperLeg":  (-92.0, -8.0, 10.0),
        "LeftLowerLeg":  (98.0, 0.0, 0.0),
        "LeftFoot":      (-6.0, 0.0, 0.0),
        "RightUpperLeg": (-88.0, 8.0, -10.0),
        "RightLowerLeg": (96.0, 0.0, 0.0),
        "RightFoot":     (-8.0, 0.0, 0.0),
    })
    ck_arm_style = {
        "street_scrappy": {
            "RightUpperArm": (-4.0, -32.0, 26.0),
            "RightLowerArm": (6.0, 14.0, 38.0),
            "LeftUpperArm":  (-12.0, 50.0, -48.0),
        },
        "technical_striker": {
            "RightUpperArm": (-12.0, -42.0, 68.0),
            "RightLowerArm": (14.0, 42.0, 118.0),
            "LeftUpperArm":  (-14.0, 42.0, -56.0),
        },
        "agile_striker": {
            "RightUpperArm": (6.0, -24.0, 18.0),
            "RightLowerArm": (4.0, 10.0, 28.0),
            "LeftUpperArm":  (-12.0, 48.0, -58.0),
        },
    }.get(style, {
        "RightUpperArm": (-14.0, -44.0, 62.0),
        "RightLowerArm": (14.0, 38.0, 110.0),
        "LeftUpperArm":  (-12.0, 44.0, -64.0),
    })
    ck_ant = merge_pose(crouch_base, merge_pose(ck_arm_style, {
        "HipsOffset":    (0.0, 0.0, -0.39),
        "Hips":          (8.0, 4.0, 14.0),
        "LeftUpperLeg":  (-96.0, -8.0, 10.0),
        "LeftLowerLeg":  (108.0, 0.0, 0.0),
    }))
    ck_sweep = merge_pose(idle0, merge_pose(ck_arm_style, {
        "HipsOffset":    (0.0, 0.0, -0.44),
        "Hips":          (-10.0, 8.0, -22.0),
        "Spine":         (-6.0, 0.0, 8.0),
        "Chest":         (4.0, 0.0, 8.0),
        "Neck":          (6.0, 0.0, 12.0),
        "Head":          (4.0, 0.0, 10.0),
        "LeftUpperLeg":  (-76.0, -12.0, 16.0),
        "LeftLowerLeg":  (6.0, 0.0, 0.0),
        "LeftFoot":      (22.0, 0.0, 0.0),
        "RightUpperLeg": (-92.0, 14.0, -16.0),
        "RightLowerLeg": (104.0, 0.0, 0.0),
        "RightFoot":     (-10.0, 0.0, 0.0),
    }))
    ck_follow = merge_pose(ck_sweep, {
        "Hips":          (-12.0, 9.0, -26.0),
        "LeftUpperLeg":  (-78.0, -12.0, 18.0),
        "LeftLowerLeg":  (4.5, 0.0, 0.0),
    })
    ck_rechamber = merge_pose(crouch_base, {
        "HipsOffset":    (0.0, 0.0, -0.32),
        "Hips":          (10.0, 2.0, 16.0),
        "LeftUpperLeg":  (-84.0, -8.0, 10.0),
        "LeftLowerLeg":  (98.0, 0.0, 0.0),
    })
    ck_ant_f, ck_hit_start, _, ck_hit_end, ck_rechamber_f, ck_end_f = _attack_subframes(*framedata["CrouchKick"])
    ck_kf = {
        1: crouch_base,
        ck_ant_f: ck_ant,
        ck_hit_start: ck_sweep,
        ck_hit_end: ck_follow,
        ck_end_f: idle0,
    }
    if ck_rechamber_f is not None:
        ck_kf[ck_rechamber_f] = ck_rechamber
    anims["CrouchKick"] = ck_kf

    # JumpAttack (aerial downward-forward flying kick with tuck, extension, follow & airborne rechamber)
    ja_tuck = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, 0.04),
        "Spine":         (8.0, 0.0, 4.0),
        "LeftUpperArm":  (-14.0, 42.0, -56.0),
        "RightUpperArm": (-14.0, -42.0, 56.0),
        "LeftUpperLeg":  (-78.0, -4.0, 6.0),
        "LeftLowerLeg":  (95.0, 0.0, 0.0),
        "LeftFoot":      (20.0, 0.0, 0.0),
        "RightUpperLeg": (-58.0, 4.0, -6.0),
        "RightLowerLeg": (88.0, 0.0, 0.0),
        "RightFoot":     (20.0, 0.0, 0.0),
    })
    ja_coil = merge_pose(ja_tuck, {
        "HipsOffset":    (0.0, 0.0, 0.07),
        "Hips":          (-6.0, 4.0, -6.0),
        "LeftUpperLeg":  (-90.0, -6.0, 8.0),
        "LeftLowerLeg":  (108.0, 0.0, 0.0),
    })
    ja_hit = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, 0.08),
        "Hips":          (-18.0, 6.0, -16.0 if style != "heavy_brawler" else -10.0),
        "Spine":         (-10.0, 0.0, 8.0),
        "Chest":         (4.0, 0.0, 6.0),
        "Neck":          (8.0, 0.0, 8.0),
        "Head":          (4.0, 0.0, 6.0),
        "LeftUpperArm":  (-14.0, 44.0, -62.0),
        "LeftLowerArm":  (14.0, -36.0, -106.0),
        "RightUpperArm": (-14.0, -44.0, 62.0),
        "RightLowerArm": (14.0, 36.0, 106.0),
        "LeftUpperLeg":  (-68.0 if style != "agile_striker" else -76.0, -6.0, 8.0),
        "LeftLowerLeg":  (6.0, 0.0, 0.0),
        "LeftFoot":      (24.0, 0.0, 0.0),
        "RightUpperLeg": (-76.0, 8.0, -10.0),
        "RightLowerLeg": (102.0, 0.0, 0.0),
        "RightFoot":     (18.0, 0.0, 0.0),
    })
    ja_follow = merge_pose(ja_hit, {
        "Hips":          (-20.0, 8.0, -18.0),
        "LeftUpperLeg":  (-64.0, -6.0, 8.0),
        "LeftLowerLeg":  (4.5, 0.0, 0.0),
    })
    ja_ant_f, ja_hit_start, _, ja_hit_end, ja_rechamber_f, ja_end_f = _attack_subframes(*framedata["JumpAttack"])
    ja_kf = {
        1: ja_tuck,
        ja_ant_f: ja_coil,
        ja_hit_start: ja_hit,
        ja_hit_end: ja_follow,
        ja_end_f: ja_tuck,
    }
    if ja_rechamber_f is not None:
        ja_kf[ja_rechamber_f] = merge_pose(ja_tuck, {"Hips": (-6.0, 2.0, 4.0), "LeftUpperLeg": (-74.0, -4.0, 6.0)})
    anims["JumpAttack"] = ja_kf

    # Throw (close-range reach with relaxed_grip -> two-handed shoulder/hip hurl -> fist re-close into Idle, 22f: 1..23)
    grip_hands = relaxed_grip(0.42)
    closed_hands = closed_fist(1.0)
    th_reach = merge_pose(idle0, merge_pose(grip_hands, {
        "HipsOffset":    (0.0, 0.0, -0.052),
        "Hips":          (3.0, 0.0, 18.0),
        "Spine":         (5.0, 0.0, 6.0),
        "Chest":         (5.0, 0.0, 4.0),
        "LeftShoulder":  (0.0, 10.0, -16.0),
        "LeftUpperArm":  (-12.0, 16.0, -56.0),
        "LeftLowerArm":  (10.0, -28.0, -34.0),
        "RightShoulder": (0.0, -10.0, 16.0),
        "RightUpperArm": (-12.0, -16.0, 56.0),
        "RightLowerArm": (10.0, 28.0, 34.0),
    }))
    th_grab = merge_pose(idle0, merge_pose(grip_hands, {
        "HipsOffset":    (0.0, 0.0, -0.058),
        "Hips":          (4.0, 0.0, 12.0),
        "Spine":         (6.0, 0.0, 4.0),
        "Chest":         (6.0, 0.0, 2.0),
        "Neck":          (-8.0, 0.0, -12.0),
        "Head":          (-6.0, 0.0, -10.0),
        "LeftShoulder":  (0.0, 12.0, -20.0),
        "LeftUpperArm":  (-14.0, 8.0, -56.0),
        "LeftLowerArm":  (10.0, -24.0, -22.0),
        "LeftHand":      (-14.0, -18.0, 8.0),
        "RightShoulder": (0.0, -12.0, 20.0),
        "RightUpperArm": (-14.0, -8.0, 56.0),
        "RightLowerArm": (10.0, 24.0, 22.0),
        "RightHand":     (-14.0, 18.0, -8.0),
        "LeftUpperLeg":  (-32.0, -5.0, 6.0),
        "LeftLowerLeg":  (22.0, 0.0, 0.0),
        "RightUpperLeg": (18.0, 6.0, -6.0),
        "RightLowerLeg": (12.0, 0.0, 0.0),
    }))
    th_throw = merge_pose(idle0, merge_pose(grip_hands, {
        "HipsOffset":    (0.0, 0.0, -0.068),
        "Hips":          (6.0, 0.0, -18.0),
        "Spine":         (8.0, -4.0, -18.0),
        "Chest":         (8.0, -4.0, -16.0),
        "UpperChest":    (4.0, -2.0, -10.0),
        "Neck":          (-8.0, 0.0, 24.0),
        "Head":          (-6.0, 0.0, 22.0),
        "LeftShoulder":  (0.0, 14.0, -14.0),
        "LeftUpperArm":  (-18.0, 26.0, -72.0),
        "LeftLowerArm":  (14.0, -34.0, -78.0),
        "RightShoulder": (0.0, -14.0, 18.0),
        "RightUpperArm": (-24.0, -12.0, 38.0),
        "RightLowerArm": (10.0, 28.0, 44.0),
        "LeftUpperLeg":  (-34.0, -5.0, 6.0),
        "LeftLowerLeg":  (26.0, 0.0, 0.0),
        "RightUpperLeg": (20.0, 6.0, -6.0),
        "RightLowerLeg": (14.0, 0.0, 0.0),
    }))
    th_follow = merge_pose(th_throw, {
        "Hips":          (7.0, 0.0, -24.0),
        "Spine":         (9.0, -5.0, -22.0),
        "RightUpperArm": (-28.0, -8.0, 32.0),
        "RightLowerArm": (8.0, 28.0, 28.0),
    })
    th_rechamber = merge_pose(idle0, merge_pose(closed_hands, {
        "HipsOffset":    (0.0, 0.0, -0.052),
        "Hips":          (2.0, 0.0, 8.0),
        "Spine":         (4.0, 0.0, -4.0),
    }))
    th_ant_f, th_hit_start, _, th_hit_end, th_rechamber_f, th_end_f = _attack_subframes(*framedata["Throw"])
    th_kf = {
        1: merge_pose(closed_hands, idle0),
        th_ant_f: th_reach,
        max(th_ant_f + 1, th_hit_start - 1): th_grab,
        th_hit_start: th_throw,
        th_hit_end: th_follow,
        th_end_f: merge_pose(closed_hands, idle0),
    }
    if th_rechamber_f is not None:
        th_kf[th_rechamber_f] = th_rechamber
    anims["Throw"] = th_kf

    # RangedThrow (25 frames: 1..26 — calibrated for 9 startup + 4 active + 12 recovery = 25 ticks)
    # Athletic 1-arm right-handed throw (RightHand uses relaxed_grip(0.35) on windup/release/follow, closed_fist(1.0) on recovery)
    rt_grip = _right_hand_relaxed_grip(0.35)
    rt_windup = merge_pose(idle0, merge_pose(rt_grip, {
        "HipsOffset":    (0.0, 0.0, -0.056),
        "Hips":          (2.0, -2.0, -24.0),
        "Spine":         (3.0, -3.5, -18.0),
        "Chest":         (3.0, -3.5, -20.0),
        "UpperChest":    (2.0, -2.0, -10.0),
        "Neck":          (-4.0, 0.0, 26.0),
        "Head":          (-3.0, 0.0, 26.0),
        "RightShoulder": (0.0, 16.0, -16.0),
        "RightUpperArm": (-10.0, 24.0, -18.0),
        "RightLowerArm": (12.0, 22.0, 96.0),
        "RightHand":     (-8.0, 10.0, -14.0),
        "LeftShoulder":  (0.0, 10.0, -14.0),
        "LeftUpperArm":  (-8.0, 26.0, -48.0),
        "LeftLowerArm":  (8.0, -20.0, -54.0),
        "LeftUpperLeg":  (-31.0, -5.0, 6.0),
        "LeftLowerLeg":  (22.0, 0.0, 0.0),
        "RightUpperLeg": (18.0, 6.0, -6.0),
        "RightLowerLeg": (16.0, 0.0, 0.0),
    }))
    rt_whip = merge_pose(idle0, merge_pose(rt_grip, {
        "HipsOffset":    (0.0, 0.0, -0.054),
        "Hips":          (3.0, 1.0, 10.0),
        "Spine":         (4.0, 1.0, 4.0),
        "Chest":         (3.0, 0.0, -4.0),
        "UpperChest":    (2.0, 0.0, -4.0),
        "Neck":          (-4.5, 0.0, -4.0),
        "Head":          (-3.5, 0.0, -6.0),
        "RightShoulder": (0.0, 12.0, 8.0),
        "RightUpperArm": (-12.0, 18.0, 10.0),
        "RightLowerArm": (10.0, 28.0, 72.0),
        "RightHand":     (-10.0, 14.0, -18.0),
        "LeftShoulder":  (0.0, 12.0, -10.0),
        "LeftUpperArm":  (-8.0, 46.0, -40.0),
        "LeftLowerArm":  (10.0, -26.0, -82.0),
        "LeftUpperLeg":  (-32.0, -5.0, 6.0),
        "LeftLowerLeg":  (24.0, 0.0, 0.0),
        "RightUpperLeg": (19.0, 6.0, -6.0),
        "RightLowerLeg": (14.0, 0.0, 0.0),
    }))
    rt_release = merge_pose(idle0, merge_pose(rt_grip, {
        "HipsOffset":    (0.0, 0.0, -0.058),
        "Hips":          (3.5, 2.0, 24.0),
        "Spine":         (5.0, 2.0, 16.0),
        "Chest":         (5.0, 2.0, 18.0),
        "UpperChest":    (3.0, 1.0, 12.0),
        "Neck":          (-6.0, 0.0, -28.0),
        "Head":          (-4.5, 0.0, -26.0),
        "RightShoulder": (0.0, 2.0, 18.0),
        "RightUpperArm": (-10.0, -6.0, 24.0),
        "RightLowerArm": (2.0, 34.0, 8.0),
        "RightHand":     (-14.0, 18.0, -22.0),
        "LeftShoulder":  (0.0, 12.0, -8.0),
        "LeftUpperArm":  (-6.0, 56.0, -34.0),
        "LeftLowerArm":  (12.0, -30.0, -96.0),
        "LeftUpperLeg":  (-33.0, -5.0, 6.0),
        "LeftLowerLeg":  (26.0, 0.0, 0.0),
        "RightUpperLeg": (20.0, 6.0, -6.0),
        "RightLowerLeg": (14.0, 0.0, 0.0),
    }))
    rt_follow = merge_pose(rt_release, {
        "HipsOffset":    (0.0, 0.0, -0.064),
        "Hips":          (4.5, 3.0, 30.0),
        "Spine":         (6.0, 3.0, 20.0),
        "Chest":         (6.0, 3.0, 22.0),
        "RightShoulder": (0.0, -6.0, 24.0),
        "RightUpperArm": (-16.0, -20.0, 36.0),
        "RightLowerArm": (6.0, 38.0, 22.0),
        "RightHand":     (-18.0, 22.0, -18.0),
        "LeftUpperLeg":  (-35.0, -5.0, 6.0),
        "LeftLowerLeg":  (30.0, 0.0, 0.0),
    })
    rt_rechamber = merge_pose(idle0, merge_pose(closed_hands, {
        "HipsOffset":    (0.0, 0.0, -0.048),
        "Hips":          (1.5, 1.0, 22.0),
        "Spine":         (3.0, 1.0, 8.0),
        "RightUpperArm": (-8.0, -44.0, 48.0),
        "RightLowerArm": (12.0, 34.0, 98.0),
        "LeftUpperLeg":  (-30.0, -5.0, 6.0),
        "LeftLowerLeg":  (18.0, 0.0, 0.0),
    }))
    anims["RangedThrow"] = {
        1: merge_pose(closed_hands, idle0),
        6: rt_windup,
        8: rt_whip,
        10: rt_release,
        14: rt_follow,
        19: rt_rechamber,
        26: merge_pose(closed_hands, idle0),
    }

    return anims


def build_common_actions(idle0):
    anims = {}

    # Jump (48 frames: 1..49 — pure aerial arc 0.00..1.00 driven by JumpProgress in Unity:
    # takeoff 1 (0.00) -> ascend 13 (0.25) -> apex 25 (0.50) -> descend 37 (0.75) -> contact 49 (1.00))
    jump_takeoff = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, 0.015),
        "Spine":         (3.0, 0.0, 4.0),
        "Chest":         (2.0, 0.0, 4.0),
        "LeftUpperArm":  (-14.0, 42.0, -48.0),
        "RightUpperArm": (-14.0, -42.0, 48.0),
        "LeftUpperLeg":  (-48.0, -4.0, 6.0),
        "LeftLowerLeg":  (52.0, 0.0, 0.0),
        "LeftFoot":      (14.0, 0.0, 0.0),
        "RightUpperLeg": (12.0, 4.0, -6.0),
        "RightLowerLeg": (18.0, 0.0, 0.0),
        "RightFoot":     (18.0, 0.0, 0.0),
    })
    jump_ascend = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, 0.032),
        "Spine":         (5.0, 0.0, 4.0),
        "Chest":         (3.0, 0.0, 4.0),
        "LeftUpperArm":  (-16.0, 38.0, -52.0),
        "RightUpperArm": (-16.0, -38.0, 52.0),
        "LeftUpperLeg":  (-64.0, -4.0, 6.0),
        "LeftLowerLeg":  (76.0, 0.0, 0.0),
        "LeftFoot":      (20.0, 0.0, 0.0),
        "RightUpperLeg": (-28.0, 4.0, -6.0),
        "RightLowerLeg": (52.0, 0.0, 0.0),
        "RightFoot":     (22.0, 0.0, 0.0),
    })
    jump_peak = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, 0.045),
        "Spine":         (6.0, 0.0, 4.0),
        "Chest":         (4.0, 0.0, 4.0),
        "LeftUpperArm":  (-15.0, 40.0, -54.0),
        "RightUpperArm": (-15.0, -40.0, 54.0),
        "LeftUpperLeg":  (-74.0, -4.0, 6.0),
        "LeftLowerLeg":  (90.0, 0.0, 0.0),
        "LeftFoot":      (22.0, 0.0, 0.0),
        "RightUpperLeg": (-52.0, 4.0, -6.0),
        "RightLowerLeg": (82.0, 0.0, 0.0),
        "RightFoot":     (22.0, 0.0, 0.0),
    })
    jump_descend = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, 0.025),
        "Spine":         (5.0, 0.0, 4.0),
        "Chest":         (3.0, 0.0, 4.0),
        "LeftUpperArm":  (-14.0, 44.0, -56.0),
        "RightUpperArm": (-14.0, -44.0, 56.0),
        "LeftUpperLeg":  (-46.0, -4.0, 6.0),
        "LeftLowerLeg":  (46.0, 0.0, 0.0),
        "LeftFoot":      (14.0, 0.0, 0.0),
        "RightUpperLeg": (-18.0, 4.0, -6.0),
        "RightLowerLeg": (34.0, 0.0, 0.0),
        "RightFoot":     (14.0, 0.0, 0.0),
    })
    jump_contact = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.045),
        "Spine":         (4.0, 0.0, 4.0),
        "LeftUpperArm":  (-10.0, 46.0, -52.0),
        "RightUpperArm": (-10.0, -46.0, 52.0),
        "LeftUpperLeg":  (-32.0, -5.0, 6.0),
        "LeftLowerLeg":  (20.0, 0.0, 0.0),
        "LeftFoot":      (12.0, 0.0, 0.0),
        "RightUpperLeg": (12.0, 5.0, -5.0),
        "RightLowerLeg": (18.0, 0.0, 0.0),
        "RightFoot":     (-18.0, 0.0, 0.0),
    })
    anims["Jump"] = {1: jump_takeoff, 13: jump_ascend, 25: jump_peak, 37: jump_descend, 49: jump_contact}

    # Crouch (30 frames: hold crouch pose through frame 31)
    crouch_pose = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.35),
        "Hips":          (14.0, 0.0, 20.0),
        "Spine":         (10.0, 0.0, 4.0),
        "Chest":         (8.0, 0.0, 2.0),
        "Neck":          (-14.0, 0.0, -14.0),
        "Head":          (-12.0, 0.0, -12.0),
        "LeftUpperLeg":  (-92.0, -8.0, 10.0),
        "LeftLowerLeg":  (98.0, 0.0, 0.0),
        "LeftFoot":      (-6.0, 0.0, 0.0),
        "RightUpperLeg": (-88.0, 8.0, -10.0),
        "RightLowerLeg": (96.0, 0.0, 0.0),
        "RightFoot":     (-8.0, 0.0, 0.0),
    })
    anims["Crouch"] = {1: idle0, 6: crouch_pose, 31: crouch_pose}

    # HitReact (20 frames: immediate neck/torso whip with subtle shoulder counter-twist -> peak 6 -> arm recoil 11 -> guard regather 16 -> Idle 21)
    hr_whip = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.050),
        "Hips":          (-6.0, -1.5, 16.0),
        "Spine":         (-10.0, -2.5, -1.0),
        "Chest":         (-14.0, -3.5, -4.0),
        "UpperChest":    (-8.0, -2.0, -4.0),
        "Neck":          (-22.0, -4.0, -16.0),
        "Head":          (-22.0, -4.0, -16.0),
        "LeftShoulder":  (0.0, 10.0, -16.0),
        "RightShoulder": (0.0, -16.0, 16.0),
    })
    hr_peak = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.070),
        "Hips":          (-12.0, -3.0, 13.0),
        "Spine":         (-16.0, -4.0, -4.0),
        "Chest":         (-18.0, -4.5, -5.0),
        "UpperChest":    (-10.0, -3.0, -4.0),
        "Neck":          (-18.0, -3.0, -14.0),
        "Head":          (-16.0, -3.0, -12.0),
        "LeftUpperArm":  (-14.0, 36.0, -28.0),
        "LeftLowerArm":  (10.0, -18.0, -56.0),
        "RightUpperArm": (-14.0, -36.0, 28.0),
        "RightLowerArm": (10.0, 18.0, 56.0),
        "LeftUpperLeg":  (-33.0, -5.0, 6.0),
        "LeftLowerLeg":  (22.0, 0.0, 0.0),
    })
    hr_recover_arms = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.052),
        "Hips":          (-3.0, -1.0, 19.0),
        "Spine":         (-5.0, -1.5, 1.0),
        "Chest":         (-3.5, -1.0, 1.5),
        "Neck":          (-5.0, 0.0, -12.0),
        "Head":          (-4.0, 0.0, -12.0),
        "LeftUpperArm":  (-12.0, 48.0, -44.0),
        "LeftLowerArm":  (12.0, -28.0, -82.0),
        "RightUpperArm": (-12.0, -48.0, 44.0),
        "RightLowerArm": (12.0, 28.0, 82.0),
    })
    hr_rechamber = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.044),
        "Hips":          (-1.0, 0.0, 21.0),
        "Spine":         (0.5, 0.0, 3.0),
    })
    anims["HitReact"] = {1: idle0, 3: hr_whip, 6: hr_peak, 11: hr_recover_arms, 16: hr_rechamber, 21: idle0}

    # HitReactHeavy (26 frames: 1..27, non-loop, both feet grounded — heavy hit/special/ultimate recoil without KnockDown)
    hrh_relaxed = relaxed_grip(0.45)
    hrh_closed = closed_fist(1.0)
    hrh_whip = merge_pose(idle0, merge_pose(hrh_relaxed, {
        "HipsOffset":    (0.0, 0.0, -0.058),
        "Hips":          (-9.0, -3.0, 14.0),
        "Spine":         (-14.0, -4.0, -4.0),
        "Chest":         (-18.0, -5.0, -8.0),
        "UpperChest":    (-12.0, -3.5, -8.0),
        "Neck":          (-28.0, -6.0, -20.0),
        "Head":          (-26.0, -6.0, -20.0),
        "LeftShoulder":  (0.0, 8.0, -10.0),
        "LeftUpperArm":  (-16.0, 32.0, -26.0),
        "LeftLowerArm":  (8.0, -14.0, -48.0),
        "RightShoulder": (0.0, -14.0, 12.0),
        "RightUpperArm": (-16.0, -32.0, 24.0),
        "RightLowerArm": (8.0, 14.0, 48.0),
    }))
    hrh_peak = merge_pose(idle0, merge_pose(hrh_relaxed, {
        "HipsOffset":    (0.0, 0.0, -0.095),
        "Hips":          (-16.0, -5.0, 8.0),
        "Spine":         (-20.0, -6.0, -8.0),
        "Chest":         (-22.0, -6.0, -10.0),
        "UpperChest":    (-14.0, -4.0, -8.0),
        "Neck":          (-22.0, -5.0, -16.0),
        "Head":          (-20.0, -5.0, -14.0),
        "LeftShoulder":  (0.0, 6.0, -4.0),
        "LeftUpperArm":  (-18.0, 22.0, -18.0),
        "LeftLowerArm":  (6.0, -10.0, -34.0),
        "RightShoulder": (0.0, -10.0, 4.0),
        "RightUpperArm": (-18.0, -22.0, 16.0),
        "RightLowerArm": (6.0, 10.0, 34.0),
        "LeftUpperLeg":  (-38.0, -6.0, 6.0),
        "LeftLowerLeg":  (38.0, 0.0, 0.0),
        "RightUpperLeg": (20.0, 6.0, -6.0),
        "RightLowerLeg": (22.0, 0.0, 0.0),
    }))
    hrh_stagger = merge_pose(idle0, merge_pose(hrh_relaxed, {
        "HipsOffset":    (0.0, 0.0, -0.078),
        "Hips":          (-10.0, -3.0, 12.0),
        "Spine":         (-11.0, -3.0, -3.0),
        "Chest":         (-10.0, -3.0, -4.0),
        "Neck":          (-8.0, -2.0, -10.0),
        "Head":          (-6.0, -2.0, -10.0),
        "LeftUpperArm":  (-14.0, 38.0, -32.0),
        "LeftLowerArm":  (10.0, -20.0, -62.0),
        "RightUpperArm": (-14.0, -38.0, 32.0),
        "RightLowerArm": (10.0, 20.0, 62.0),
        "LeftUpperLeg":  (-36.0, -6.0, 6.0),
        "LeftLowerLeg":  (30.0, 0.0, 0.0),
        "RightUpperLeg": (18.0, 6.0, -6.0),
        "RightLowerLeg": (18.0, 0.0, 0.0),
    }))
    hrh_brace = merge_pose(idle0, merge_pose(hrh_closed, {
        "HipsOffset":    (0.0, 0.0, -0.064),
        "Hips":          (3.0, 1.0, 19.0),
        "Spine":         (5.5, 1.0, 4.0),
        "Chest":         (4.5, 1.0, 3.0),
        "Neck":          (-6.0, 0.0, -14.0),
        "Head":          (-5.0, 0.0, -14.0),
        "LeftUpperArm":  (-12.0, 48.0, -48.0),
        "LeftLowerArm":  (12.0, -30.0, -88.0),
        "RightUpperArm": (-12.0, -48.0, 48.0),
        "RightLowerArm": (12.0, 30.0, 88.0),
        "LeftUpperLeg":  (-34.0, -5.0, 6.0),
        "LeftLowerLeg":  (26.0, 0.0, 0.0),
        "RightUpperLeg": (16.0, 6.0, -5.0),
        "RightLowerLeg": (14.0, 0.0, 0.0),
    }))
    hrh_rechamber = merge_pose(idle0, merge_pose(hrh_closed, {
        "HipsOffset":    (0.0, 0.0, -0.048),
        "Hips":          (1.0, 0.0, 21.0),
        "Spine":         (2.5, 0.0, 3.5),
    }))
    anims["HitReactHeavy"] = {
        1: merge_pose(hrh_closed, idle0),
        3: hrh_whip,
        8: hrh_peak,
        13: hrh_stagger,
        18: hrh_brace,
        22: hrh_rechamber,
        27: merge_pose(hrh_closed, idle0),
    }

    # KnockDown (45 frames: 1..46 — heavy chained fall: stagger 6 -> midfall 15 -> hip touch 26 -> back impact 32 -> limb/head slap 36 -> bounce 39 -> rest 43..46)
    kd_stagger = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.09),
        "Hips":          (-20.0, 0.0, 14.0),
        "Spine":         (-18.0, 0.0, 0.0),
        "Chest":         (-16.0, 0.0, 0.0),
        "Neck":          (-16.0, 0.0, -10.0),
        "LeftUpperArm":  (-16.0, 28.0, -24.0),
        "RightUpperArm": (-16.0, -28.0, 24.0),
    })
    kd_midfall = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.44),
        "Hips":          (-54.0, 0.0, 0.0),
        "Spine":         (-12.0, 0.0, 0.0),
        "Chest":         (-10.0, 0.0, 0.0),
        "Neck":          (18.0, 0.0, 0.0),
        "Head":          (14.0, 0.0, 0.0),
        "LeftUpperArm":  (-12.0, 22.0, -24.0),
        "LeftLowerArm":  (0.0, -10.0, -34.0),
        "RightUpperArm": (-12.0, -22.0, 24.0),
        "RightLowerArm": (0.0, 10.0, 34.0),
        "LeftUpperLeg":  (-28.0, -8.0, 8.0),
        "LeftLowerLeg":  (42.0, 0.0, 0.0),
        "RightUpperLeg": (-22.0, 8.0, -8.0),
        "RightLowerLeg": (34.0, 0.0, 0.0),
    })
    kd_hip_touch = {
        "HipsOffset":    (0.0, 0.0, -0.72),
        "Hips":          (-66.0, 0.0, 0.0),
        "Spine":         (12.0, 0.0, 0.0),
        "Chest":         (14.0, 0.0, 0.0),
        "UpperChest":    (10.0, 0.0, 0.0),
        "Neck":          (18.0, 0.0, 0.0),
        "Head":          (18.0, 0.0, 0.0),
        "LeftShoulder":  (0.0, 8.0, 0.0),
        "LeftUpperArm":  (-18.0, 16.0, -22.0),
        "LeftLowerArm":  (0.0, -10.0, -28.0),
        "RightShoulder": (0.0, -8.0, 0.0),
        "RightUpperArm": (-18.0, -16.0, 22.0),
        "RightLowerArm": (0.0, 10.0, 28.0),
        "LeftUpperLeg":  (-38.0, -7.0, 8.0),
        "LeftLowerLeg":  (54.0, 0.0, 0.0),
        "LeftFoot":      (14.0, 0.0, 0.0),
        "RightUpperLeg": (-32.0, 7.0, -8.0),
        "RightLowerLeg": (46.0, 0.0, 0.0),
        "RightFoot":     (14.0, 0.0, 0.0),
    }
    kd_back_impact = {
        "HipsOffset":    (0.0, 0.0, -0.76),
        "Hips":          (-86.0, 0.0, 0.0),
        "Spine":         (4.0, 0.0, 0.0),
        "Chest":         (6.0, 0.0, 0.0),
        "UpperChest":    (8.0, 0.0, 0.0),
        "Neck":          (22.0, 0.0, 0.0),
        "Head":          (22.0, 0.0, 0.0),
        "LeftShoulder":  (0.0, 10.0, 0.0),
        "LeftUpperArm":  (-18.0, 16.0, -26.0),
        "LeftLowerArm":  (0.0, 0.0, -28.0),
        "RightShoulder": (0.0, -10.0, 0.0),
        "RightUpperArm": (-18.0, -16.0, 26.0),
        "RightLowerArm": (0.0, 0.0, 28.0),
        "LeftUpperLeg":  (-26.0, -6.0, 8.0),
        "LeftLowerLeg":  (42.0, 0.0, 0.0),
        "LeftFoot":      (12.0, 0.0, 0.0),
        "RightUpperLeg": (-22.0, 6.0, -8.0),
        "RightLowerLeg": (34.0, 0.0, 0.0),
        "RightFoot":     (12.0, 0.0, 0.0),
    }
    kd_limbs_slap = {
        "HipsOffset":    (0.0, 0.0, -0.77),
        "Hips":          (-88.0, 0.0, 0.0),
        "Spine":         (1.0, 0.0, 0.0),
        "Chest":         (1.0, 0.0, 0.0),
        "UpperChest":    (1.0, 0.0, 0.0),
        "Neck":          (2.0, 0.0, 6.0),
        "Head":          (2.0, 0.0, 10.0),
        "LeftShoulder":  (0.0, 6.0, 0.0),
        "LeftUpperArm":  (4.0, 6.0, -34.0),
        "LeftLowerArm":  (0.0, 0.0, -14.0),
        "RightShoulder": (0.0, -6.0, 0.0),
        "RightUpperArm": (4.0, -6.0, 34.0),
        "RightLowerArm": (0.0, 0.0, 14.0),
        "LeftUpperLeg":  (-12.0, -6.0, 8.0),
        "LeftLowerLeg":  (22.0, 0.0, 0.0),
        "LeftFoot":      (10.0, 0.0, 0.0),
        "RightUpperLeg": (-10.0, 6.0, -8.0),
        "RightLowerLeg": (18.0, 0.0, 0.0),
        "RightFoot":     (10.0, 0.0, 0.0),
    }
    kd_ground = {
        "HipsOffset":    (0.0, 0.0, -0.76),
        "Hips":          (-88.0, 0.0, 0.0),
        "Spine":         (2.0, 0.0, 0.0),
        "Chest":         (2.0, 0.0, 0.0),
        "UpperChest":    (2.0, 0.0, 0.0),
        "Neck":          (4.0, 0.0, 8.0),
        "Head":          (4.0, 0.0, 12.0),
        "LeftShoulder":  (0.0, 8.0, 0.0),
        "LeftUpperArm":  (2.0, 8.0, -30.0),
        "LeftLowerArm":  (0.0, 0.0, -18.0),
        "RightShoulder": (0.0, -8.0, 0.0),
        "RightUpperArm": (2.0, -8.0, 30.0),
        "RightLowerArm": (0.0, 0.0, 18.0),
        "LeftUpperLeg":  (-10.0, -6.0, 8.0),
        "LeftLowerLeg":  (18.0, 0.0, 0.0),
        "LeftFoot":      (10.0, 0.0, 0.0),
        "RightUpperLeg": (-8.0, 6.0, -8.0),
        "RightLowerLeg": (14.0, 0.0, 0.0),
        "RightFoot":     (10.0, 0.0, 0.0),
    }
    kd_bounce = merge_pose(kd_ground, {
        "HipsOffset":    (0.0, 0.0, -0.72),
        "Spine":         (-2.0, 0.0, 0.0),
        "Neck":          (10.0, 0.0, 6.0),
        "Head":          (12.0, 0.0, 8.0),
        "LeftUpperArm":  (-6.0, 10.0, -32.0),
        "RightUpperArm": (-6.0, -10.0, 32.0),
        "LeftUpperLeg":  (-18.0, -6.0, 8.0),
        "LeftLowerLeg":  (28.0, 0.0, 0.0),
        "RightUpperLeg": (-15.0, 6.0, -8.0),
        "RightLowerLeg": (24.0, 0.0, 0.0),
    })
    anims["KnockDown"] = {
        1: idle0,
        6: kd_stagger,
        15: kd_midfall,
        26: kd_hip_touch,
        32: kd_back_impact,
        36: kd_limbs_slap,
        39: kd_bounce,
        43: kd_ground,
        46: kd_ground,
    }

    # GetUp (40 frames: supine 1 -> hand/forearm roll 11 -> knee & hand push 21 -> crouch guard 31 -> rise 36 -> Idle 41)
    gu_roll = merge_pose(kd_ground, {
        "HipsOffset":    (0.0, 0.0, -0.62),
        "Hips":          (-36.0, 14.0, 22.0),
        "Spine":         (16.0, 6.0, 8.0),
        "Chest":         (14.0, 4.0, 6.0),
        "Neck":          (-12.0, 0.0, -16.0),
        "RightUpperArm": (14.0, -40.0, 42.0),
        "RightLowerArm": (18.0, 24.0, 68.0),
        "LeftUpperLeg":  (-54.0, -6.0, 8.0),
        "LeftLowerLeg":  (78.0, 0.0, 0.0),
        "RightUpperLeg": (-22.0, 6.0, -8.0),
        "RightLowerLeg": (48.0, 0.0, 0.0),
    })
    gu_push = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.45),
        "Hips":          (22.0, 0.0, 15.0),
        "Spine":         (18.0, 0.0, 0.0),
        "Chest":         (12.0, 0.0, 0.0),
        "Neck":          (-15.0, 0.0, -10.0),
        "RightUpperArm": (-28.0, -18.0, 32.0),
        "RightLowerArm": (8.0, 14.0, 22.0),
        "LeftUpperArm":  (-14.0, 44.0, -56.0),
        "LeftLowerArm":  (14.0, -34.0, -96.0),
        "LeftUpperLeg":  (-85.0, -5.0, 8.0),
        "LeftLowerLeg":  (95.0, 0.0, 0.0),
        "RightUpperLeg": (-45.0, 5.0, -8.0),
        "RightLowerLeg": (90.0, 0.0, 0.0),
    })
    gu_rise = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.14),
        "Hips":          (6.0, 0.0, 20.0),
        "Spine":         (4.0, 0.0, 4.0),
        "LeftUpperLeg":  (-48.0, -5.0, 6.0),
        "LeftLowerLeg":  (46.0, 0.0, 0.0),
        "RightUpperLeg": (10.0, 5.0, -5.0),
        "RightLowerLeg": (34.0, 0.0, 0.0),
    })
    anims["GetUp"] = {1: kd_ground, 11: gu_roll, 21: gu_push, 31: crouch_pose, 36: gu_rise, 41: idle0}

    # Defeat (50 frames: 1..51 — single continuous forward/side collapse:
    # stagger 8 -> drop to knees 18 -> brace hand/forearm 28 -> face/side collapse (+84 deg prone) 37 -> cushioned settle 44 -> rest 51)
    def_stumble = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.10),
        "Hips":          (10.0, 2.0, 12.0),
        "Spine":         (12.0, 2.0, 2.0),
        "Chest":         (12.0, 2.0, 2.0),
        "Neck":          (10.0, 0.0, -6.0),
        "LeftUpperLeg":  (-44.0, -5.0, 6.0),
        "LeftLowerLeg":  (66.0, 0.0, 0.0),
    })
    def_knees = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.46),
        "Hips":          (22.0, 4.0, 4.0),
        "Spine":         (24.0, 4.0, 2.0),
        "Chest":         (22.0, 4.0, 2.0),
        "Neck":          (18.0, 0.0, -4.0),
        "Head":          (16.0, 0.0, -4.0),
        "LeftUpperArm":  (-8.0, 58.0, -24.0),
        "LeftLowerArm":  (0.0, 0.0, -36.0),
        "RightUpperArm": (-8.0, -58.0, 24.0),
        "RightLowerArm": (0.0, 0.0, 36.0),
        "LeftUpperLeg":  (-56.0, -5.0, 6.0),
        "LeftLowerLeg":  (110.0, 0.0, 0.0),
        "RightUpperLeg": (-56.0, 5.0, -6.0),
        "RightLowerLeg": (110.0, 0.0, 0.0),
    })
    def_hand_brace = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.56),
        "Hips":          (54.0, 8.0, 6.0),
        "Spine":         (22.0, 6.0, 4.0),
        "Chest":         (18.0, 6.0, 4.0),
        "Neck":          (-10.0, 12.0, -10.0),
        "Head":          (-10.0, 18.0, -10.0),
        "LeftShoulder":  (0.0, 10.0, -16.0),
        "LeftUpperArm":  (-22.0, 20.0, -48.0),
        "LeftLowerArm":  (8.0, -12.0, -24.0),
        "RightShoulder": (0.0, -10.0, 14.0),
        "RightUpperArm": (-10.0, -46.0, 36.0),
        "RightLowerArm": (6.0, 18.0, 52.0),
        "LeftUpperLeg":  (-40.0, -6.0, 8.0),
        "LeftLowerLeg":  (92.0, 0.0, 0.0),
        "RightUpperLeg": (-34.0, 6.0, -8.0),
        "RightLowerLeg": (84.0, 0.0, 0.0),
    })
    def_faceplant = {
        "HipsOffset":    (0.0, 0.0, -0.78),
        "Hips":          (86.0, 10.0, 0.0),
        "Spine":         (2.0, 4.0, 0.0),
        "Chest":         (2.0, 4.0, 0.0),
        "UpperChest":    (0.0, 2.0, 0.0),
        "Neck":          (-6.0, 24.0, -14.0),
        "Head":          (-6.0, 46.0, -14.0),
        "LeftShoulder":  (0.0, -4.0, 6.0),
        "LeftUpperArm":  (-4.0, -6.0, 38.0),
        "LeftLowerArm":  (0.0, -6.0, -28.0),
        "RightShoulder": (0.0, 4.0, -6.0),
        "RightUpperArm": (4.0, 6.0, 22.0),
        "RightLowerArm": (0.0, 8.0, 56.0),
        "LeftUpperLeg":  (-12.0, -6.0, 10.0),
        "LeftLowerLeg":  (34.0, 0.0, 0.0),
        "LeftFoot":      (-14.0, 0.0, 0.0),
        "RightUpperLeg": (-4.0, 6.0, -8.0),
        "RightLowerLeg": (12.0, 0.0, 0.0),
        "RightFoot":     (-10.0, 0.0, 0.0),
    }
    def_settle = merge_pose(def_faceplant, {
        "HipsOffset":    (0.0, 0.0, -0.80),
        "Hips":          (87.0, 12.0, 0.0),
        "Neck":          (-4.0, 28.0, -16.0),
        "Head":          (-4.0, 50.0, -16.0),
        "LeftUpperArm":  (0.0, -5.0, 44.0),
        "LeftLowerArm":  (0.0, -4.0, -22.0),
        "RightUpperArm": (2.0, 5.0, 26.0),
        "RightLowerArm": (0.0, 6.0, 48.0),
        "LeftUpperLeg":  (-10.0, -6.0, 10.0),
        "LeftLowerLeg":  (26.0, 0.0, 0.0),
        "RightLowerLeg": (10.0, 0.0, 0.0),
    })
    anims["Defeat"] = {
        1: idle0,
        8: def_stumble,
        18: def_knees,
        28: def_hand_brace,
        37: def_faceplant,
        44: def_settle,
        48: def_settle,
        51: def_settle,
    }

    # Turn180 (8 frames: quick planted foot-pivot turn for 180-deg cross-up side swap)
    base_hz = idle0.get("HipsOffset", (0.0, 0.0, 0.0))[2]
    hips_rz = idle0.get("Hips", (0.0, 0.0, 22.0))[2]
    turn_start = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, base_hz - 0.018),
        "Hips":          (1.5, 0.0, hips_rz - 14.0),
        "Spine":         (2.5, 0.0, 0.0),
        "Chest":         (2.0, 0.0, -4.0),
        "Neck":          (-2.5, 0.0, -14.0),
        "Head":          (-2.0, 0.0, -16.0),
        "LeftUpperLeg":  (-31.0, -5.0, 5.0),
        "LeftLowerLeg":  (16.0, 0.0, 0.0),
        "LeftFoot":      (15.0, 0.0, 0.0),
        "RightUpperLeg": (-2.0, 5.0, -5.0),
        "RightLowerLeg": (24.0, 0.0, 0.0),
        "RightFoot":     (-18.0, 0.0, 0.0),
    })
    turn_mid = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, base_hz - 0.025),
        "Hips":          (2.0, 0.0, hips_rz - 22.0),
        "Spine":         (3.5, 0.0, -6.0),
        "Chest":         (2.5, 0.0, -6.0),
        "Neck":          (-3.0, 0.0, -22.0),
        "Head":          (-2.5, 0.0, -22.0),
        "LeftUpperLeg":  (-32.0, -4.0, 4.0),
        "LeftLowerLeg":  (18.0, 0.0, 0.0),
        "LeftFoot":      (14.0, 0.0, 0.0),
        "RightUpperLeg": (-24.0, 4.0, -4.0),
        "RightLowerLeg": (44.0, 0.0, 0.0),
        "RightFoot":     (-12.0, 0.0, 0.0),
    })
    turn_end = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, base_hz - 0.012),
        "Hips":          (1.5, 0.0, hips_rz - 8.0),
        "Spine":         (2.5, 0.0, 0.0),
        "Chest":         (2.0, 0.0, 0.0),
        "Neck":          (-2.5, 0.0, -12.0),
        "Head":          (-2.0, 0.0, -12.0),
        "LeftUpperLeg":  (-30.0, -5.0, 5.0),
        "LeftLowerLeg":  (13.0, 0.0, 0.0),
        "LeftFoot":      (17.0, 0.0, 0.0),
        "RightUpperLeg": (0.0, 5.0, -5.0),
        "RightLowerLeg": (22.0, 0.0, 0.0),
        "RightFoot":     (-20.0, 0.0, 0.0),
    })
    anims["Turn180"] = {1: idle0, 3: turn_start, 5: turn_mid, 7: turn_end, 9: idle0}

    # DashForward (14 frames: 1..15 — crouch launch 3 -> skimming drive 6 -> glide 10 -> cushioned land 12 -> Idle 15)
    dash_fwd_push = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.095),
        "Hips":          (10.0, 0.0, 18.0),
        "Spine":         (12.0, 0.0, 4.0),
        "Chest":         (8.0, 0.0, 2.0),
        "LeftUpperLeg":  (-46.0, -5.0, 6.0),
        "LeftLowerLeg":  (48.0, 0.0, 0.0),
        "RightUpperLeg": (20.0, 6.0, -6.0),
        "RightLowerLeg": (24.0, 0.0, 0.0),
    })
    dash_fwd_drive = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.068),
        "Hips":          (8.0, 0.0, 18.0),
        "Spine":         (10.0, 0.0, 4.0),
        "Chest":         (8.0, 0.0, 2.0),
        "UpperChest":    (4.0, 0.0, 2.0),
        "Neck":          (-12.0, 0.0, -14.0),
        "Head":          (-8.0, 0.0, -14.0),
        "LeftUpperLeg":  (-42.0, -5.0, 6.0),
        "LeftLowerLeg":  (26.0, 0.0, 0.0),
        "LeftFoot":      (10.0, 0.0, 0.0),
        "RightUpperLeg": (30.0, 6.0, -6.0),
        "RightLowerLeg": (18.0, 0.0, 0.0),
        "RightFoot":     (-22.0, 0.0, 0.0),
    })
    dash_fwd_glide = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.055),
        "Hips":          (6.0, 0.0, 20.0),
        "Spine":         (7.0, 0.0, 4.0),
        "Chest":         (5.0, 0.0, 2.0),
        "Neck":          (-8.0, 0.0, -14.0),
        "Head":          (-6.0, 0.0, -14.0),
        "LeftUpperLeg":  (-34.0, -5.0, 6.0),
        "LeftLowerLeg":  (16.0, 0.0, 0.0),
        "LeftFoot":      (14.0, 0.0, 0.0),
        "RightUpperLeg": (18.0, 6.0, -6.0),
        "RightLowerLeg": (22.0, 0.0, 0.0),
        "RightFoot":     (-20.0, 0.0, 0.0),
    })
    dash_fwd_land = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.070),
        "Hips":          (3.0, 0.0, 21.0),
        "Spine":         (4.5, 0.0, 4.0),
        "LeftUpperLeg":  (-34.0, -5.0, 6.0),
        "LeftLowerLeg":  (26.0, 0.0, 0.0),
        "RightUpperLeg": (14.0, 6.0, -6.0),
        "RightLowerLeg": (16.0, 0.0, 0.0),
    })
    anims["DashForward"] = {1: idle0, 3: dash_fwd_push, 6: dash_fwd_drive, 10: dash_fwd_glide, 12: dash_fwd_land, 15: idle0}

    # DashBackward (16 frames: 1..17 — front push-off 3 -> elastic hop back 6 -> rear catch 11 -> cushioned absorb 14 -> Idle 17)
    dash_back_push = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.072),
        "Hips":          (-2.0, 0.0, 20.0),
        "Spine":         (-4.0, 0.0, 4.0),
        "LeftUpperLeg":  (-36.0, -5.0, 6.0),
        "LeftLowerLeg":  (34.0, 0.0, 0.0),
        "RightUpperLeg": (10.0, 5.0, -5.0),
        "RightLowerLeg": (26.0, 0.0, 0.0),
    })
    dash_back_evade = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.032),
        "Hips":          (-8.0, 0.0, 20.0),
        "Spine":         (-10.0, 0.0, 4.0),
        "Chest":         (-8.0, 0.0, 2.0),
        "Neck":          (8.0, 0.0, -14.0),
        "Head":          (6.0, 0.0, -14.0),
        "LeftUpperLeg":  (-22.0, -4.0, 5.0),
        "LeftLowerLeg":  (38.0, 0.0, 0.0),
        "LeftFoot":      (-8.0, 0.0, 0.0),
        "RightUpperLeg": (16.0, 5.0, -5.0),
        "RightLowerLeg": (22.0, 0.0, 0.0),
        "RightFoot":     (-18.0, 0.0, 0.0),
    })
    dash_back_land = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.072),
        "Hips":          (2.0, 0.0, 22.0),
        "Spine":         (5.0, 0.0, 4.0),
        "LeftUpperLeg":  (-34.0, -5.0, 6.0),
        "LeftLowerLeg":  (28.0, 0.0, 0.0),
        "LeftFoot":      (8.0, 0.0, 0.0),
        "RightUpperLeg": (20.0, 6.0, -6.0),
        "RightLowerLeg": (20.0, 0.0, 0.0),
        "RightFoot":     (-22.0, 0.0, 0.0),
    })
    dash_back_settle = merge_pose(idle0, {
        "HipsOffset":    (0.0, 0.0, -0.056),
        "LeftUpperLeg":  (-30.0, -5.0, 6.0),
        "LeftLowerLeg":  (16.0, 0.0, 0.0),
    })
    anims["DashBackward"] = {
        1: idle0, 3: dash_back_push, 6: dash_back_evade, 11: dash_back_land, 14: dash_back_settle, 17: idle0
    }

    return anims


def _get_clip_ground_modes(clip_name, style, keyframes):
    frames = sorted(keyframes.keys())
    first_f, last_f = frames[0], frames[-1]
    if clip_name in (
        "Idle", "BlockStand", "Crouch", "Victory", "HitReact", "HitReactHeavy",
        "LightPunch", "HeavyPunch", "ComboPunchFinisher", "Throw", "RangedThrow",
    ):
        return {f: "both" for f in frames}
    if clip_name == "BlockCrouch":
        return {f: "min" for f in frames}
    if clip_name == "Special":
        if style == "agile_striker":
            # Rochard's Tornado Relâmpago / Isaac's Punho Esmeralda launch upward during active window, land back on both feet
            out = {}
            for i, f in enumerate(frames):
                if i == 0 or i >= len(frames) - 2:
                    out[f] = "both"
                elif i == 1:
                    out[f] = "both"
                else:
                    out[f] = "right"
            return out
        return {f: "both" for f in frames}
    if clip_name in ("LightKick", "HeavyKick", "ComboKickFinisher"):
        return {f: ("both" if f in (first_f, frames[min(1, len(frames) - 1)], last_f) else "right") for f in frames}
    if clip_name == "CrouchKick":
        return {
            f: ("both" if i in (0, 1, len(frames) - 1) else "min")
            for i, f in enumerate(frames)
        }
    if clip_name == "JumpAttack":
        return {}
    if clip_name == "DashForward":
        return {1: "both", 3: "both", 6: "min", 10: "min", 12: "both", 15: "both"}
    if clip_name == "DashBackward":
        return {1: "both", 3: "both", 6: "min", 11: "min", 14: "both", 17: "both"}
    if clip_name in ("WalkForward", "WalkBackward", "CrouchWalkForward", "CrouchWalkBackward"):
        return {f: "min" for f in frames}
    if clip_name == "Jump":
        return {1: "min", 49: "both"}
    if clip_name == "KnockDown":
        return {f: ("both" if f in (1, 6) else "min") for f in frames}
    if clip_name == "GetUp":
        return {1: "min", 11: "min", 21: "min", 31: "both", 36: "both", 41: "both"}
    if clip_name == "Defeat":
        return {f: ("both" if f in (1, 8) else "min") for f in frames}
    if clip_name == "Turn180":
        return {1: "both", 3: "both", 5: "min", 7: "both", 9: "both"}
    return {}


def _get_clip_tangent_modes(clip_name, style, keyframes, framedata):
    """Return per-frame curve tangent profiles for fighting-game snap, overshoot and smooth recovery."""
    frames = sorted(keyframes.keys())
    first_f, last_f = frames[0], frames[-1]

    if clip_name in ("Idle", "WalkForward", "WalkBackward", "CrouchWalkForward", "CrouchWalkBackward"):
        modes = {f: "AUTO" for f in frames}
        modes[first_f] = "LOOP"
        modes[last_f] = "LOOP"
        return modes

    if clip_name in framedata:
        s, a, r = framedata[clip_name]
        ant_f, hit_start, hit_follow, hit_end, rechamber_f, end_f = _attack_subframes(s, a, r)
        modes = {f: "AUTO" for f in frames}
        modes[first_f] = ("AUTO_CLAMPED", "AUTO_CLAMPED")
        if ant_f in keyframes:
            modes[ant_f] = "SNAP_OUT"
        if hit_start in keyframes:
            modes[hit_start] = "SNAP_IN"
        if hit_follow is not None and hit_follow in keyframes:
            modes[hit_follow] = "AUTO"
        if hit_end in keyframes:
            modes[hit_end] = ("AUTO_CLAMPED", "EASE_OUT")
        if rechamber_f is not None and rechamber_f in keyframes:
            modes[rechamber_f] = "AUTO"
        modes[end_f] = "SETTLE_IN"
        return modes

    if clip_name == "RangedThrow":
        return {
            1: "AUTO_CLAMPED",
            6: "SNAP_OUT",
            8: "AUTO",
            10: "SNAP_IN",
            14: ("AUTO_CLAMPED", "EASE_OUT"),
            19: "AUTO",
            26: "SETTLE_IN",
        }
    if clip_name == "HitReact":
        return {1: "AUTO_CLAMPED", 3: "VECTOR", 6: "AUTO_CLAMPED", 11: "AUTO", 16: "EASE_OUT", 21: "SETTLE_IN"}
    if clip_name == "HitReactHeavy":
        return {1: "AUTO_CLAMPED", 3: "VECTOR", 8: "AUTO_CLAMPED", 13: "AUTO", 18: "EASE_OUT", 22: "AUTO", 27: "SETTLE_IN"}
    if clip_name == "BlockStand":
        return {1: "AUTO_CLAMPED", 4: "SNAP_IN", 8: "AUTO", 13: "FLAT", 25: "FLAT"}
    if clip_name == "BlockCrouch":
        return {1: "AUTO_CLAMPED", 4: "SNAP_IN", 8: "AUTO", 13: "FLAT", 25: "FLAT"}
    if clip_name == "DashForward":
        return {1: "AUTO_CLAMPED", 3: "SNAP_OUT", 6: "SNAP_IN", 10: "AUTO", 12: "EASE_OUT", 15: "SETTLE_IN"}
    if clip_name == "DashBackward":
        return {1: "AUTO_CLAMPED", 3: "SNAP_OUT", 6: "SNAP_IN", 11: "EASE_OUT", 14: "AUTO", 17: "SETTLE_IN"}
    if clip_name == "Jump":
        return {1: "SNAP_OUT", 13: "AUTO", 25: "AUTO_CLAMPED", 37: "AUTO", 49: "EASE_OUT"}
    if clip_name == "KnockDown":
        return {
            1: "AUTO_CLAMPED", 6: "SNAP_OUT", 15: "AUTO", 26: "VECTOR",
            32: "VECTOR", 36: "AUTO", 39: "AUTO", 43: "FLAT", 46: "FLAT",
        }
    if clip_name == "GetUp":
        return {1: "FLAT", 11: "AUTO", 21: "AUTO", 31: "AUTO", 36: "EASE_OUT", 41: "SETTLE_IN"}
    if clip_name == "Victory":
        return {1: "AUTO_CLAMPED", 7: "SNAP_OUT", 18: "AUTO", 32: "SETTLE_IN", 46: "AUTO", 61: "SETTLE_IN"}
    if clip_name == "Defeat":
        return {
            1: "AUTO_CLAMPED", 8: "AUTO", 18: "AUTO", 28: "AUTO",
            37: "VECTOR", 44: "AUTO", 48: "FLAT", 51: "FLAT",
        }
    if clip_name == "Turn180":
        return {1: "AUTO_CLAMPED", 3: "SNAP_OUT", 5: "AUTO", 7: "EASE_OUT", 9: "SETTLE_IN"}
    return {}


def verify_and_report_grounding(arm_obj, mesh_obj, foot_vdata, name, framedata):
    """
    Dense per-frame audit across ALL 29 clips verifying:
    - Idle sole Z == 0.000 m and L/R difference
    - All grounded clips stay above Z = -0.003 m on every interpolated frame
    - Knee flexion stays >= MIN_KNEE_FLEX (4.0 deg) on every interpolated frame
    """
    if mesh_obj is None:
        return {}
    scene = bpy.context.scene
    arm_obj.data.pose_position = 'POSE'
    report = {}
    MIN_KNEE_TOL = 3.9  # 4.0 deg anatomical floor with 0.1 deg numerical epsilon

    all_ground_audit = [
        "Idle", "WalkForward", "WalkBackward", "CrouchWalkForward", "CrouchWalkBackward",
        "DashForward", "DashBackward",
        "BlockStand", "BlockCrouch", "Crouch", "Victory", "HitReact", "HitReactHeavy",
        "LightPunch", "HeavyPunch", "LightKick", "HeavyKick",
        "ComboPunchFinisher", "ComboKickFinisher",
        "CrouchKick", "Throw", "RangedThrow", "Special", "Turn180",
        "Jump", "KnockDown", "GetUp", "Defeat",
    ]

    worst_min_z = 999.0
    total_bad_knees = 0
    for cname in all_ground_audit:
        act = bpy.data.actions.get(cname)
        if act is None:
            continue
        arm_obj.animation_data.action = act
        f0 = int(round(act.frame_range[0]))
        f1 = int(round(act.frame_range[1]))
        zs = []
        lr_diffs = []
        bad_knees = 0
        for f in range(f0, f1 + 1):
            scene.frame_set(f)
            bpy.context.view_layer.update()
            mz = _eval_mesh_min_z(mesh_obj, None)
            zs.append(mz)
            if cname == "Idle":
                lz = _eval_mesh_min_z(mesh_obj, foot_vdata["Left"]["all"])
                rz = _eval_mesh_min_z(mesh_obj, foot_vdata["Right"]["all"])
                lr_diffs.append(abs(lz - rz))
            if _get_knee_flex_deg(arm_obj, "Left") < MIN_KNEE_TOL:
                bad_knees += 1
            if _get_knee_flex_deg(arm_obj, "Right") < MIN_KNEE_TOL:
                bad_knees += 1

        min_z = min(zs)
        max_z = max(zs)
        worst_min_z = min(worst_min_z, min_z)
        total_bad_knees += bad_knees
        if cname == "Idle":
            report["Idle"] = (min_z, max_z, max(lr_diffs) if lr_diffs else 0.0, bad_knees)
        else:
            report[cname] = (min_z, max_z, bad_knees)

    arm_obj.animation_data.action = None
    reset_pose(arm_obj)
    bpy.context.view_layer.update()
    idle_info = report.get("Idle", (0.0, 0.0, 0.0, 0))
    detail_str = ", ".join(
        f"{k}:z=[{v[0]:+.4f},{v[1]:+.4f}] bk={v[2]}"
        for k, v in report.items()
        if k != "Idle"
    )
    print(
        f"[Dense Grounding Audit] {name}: Idle z=[{idle_info[0]:+.4f}, {idle_info[1]:+.4f}]m "
        f"(L/R<={idle_info[2]:.4f}m, bad_knees={idle_info[3]}), "
        f"worst_min_z={worst_min_z:+.4f}m, total_bad_knees={total_bad_knees} | {detail_str}"
    )
    if worst_min_z < -0.003:
        print(f"WARNING: {name} dipped below -0.003m ({worst_min_z:+.4f}m)!")
    if total_bad_knees > 0:
        print(f"WARNING: {name} had {total_bad_knees} bad knee frames (< 4.0 deg)!")
    return report


def generate_all_animations(arm_obj, config=None):
    config = config or {}
    set_scene_fps(config.get("fps", 60))
    arm_obj.data.pose_position = 'POSE'

    weight_class, style, framedata = get_fighter_framedata(config)
    fighter_name = config.get("name")
    mesh_name = config.get("mesh_name")
    mesh_obj = bpy.data.objects.get(mesh_name) if mesh_name else None
    foot_vdata = _collect_foot_vertex_groups(mesh_obj)

    idle0 = get_idle_stance(0.0, style=style, phase=0.0, fighter_name=fighter_name)

    # Rich 60-frame breathing & athletic sway Idle loop (frames 1, 11, 21, 31, 41, 51, 61)
    idle_kf = {1: idle0, 61: idle0}
    for f in (11, 21, 31, 41, 51):
        theta = 2.0 * math.pi * ((f - 1) / 60.0)
        breath = math.sin(theta)
        phase = math.sin(2.0 * theta) * 0.65 + math.cos(theta) * 0.35
        idle_kf[f] = get_idle_stance(breath=breath, style=style, phase=phase, fighter_name=fighter_name)

    animations = {}
    animations["Idle"] = idle_kf
    animations.update(build_style_locomotion(style, idle0))
    animations.update(build_common_actions(idle0))
    animations.update(build_style_block_and_victory(style, idle0, fighter_name=fighter_name))
    animations.update(build_style_attacks(style, idle0, framedata))

    # Individual per-character animation overrides hook
    anim_overrides = config.get("anim_overrides") or {}
    for clip_name, override_val in anim_overrides.items():
        if callable(override_val):
            animations[clip_name] = override_val(idle0, framedata)
        else:
            animations[clip_name] = override_val

    # Apply closed combat fists (or relaxed grip on hit/fall states) without overwriting explicit finger poses (e.g. Throw, RangedThrow, HitReactHeavy, Golpe Sombrio)
    loose_clips = {"HitReact", "KnockDown", "GetUp", "Defeat"}
    for clip_name, kf in animations.items():
        if clip_name in loose_clips:
            hand_pose = relaxed_grip(0.45)
        elif style == "street_scrappy" and clip_name == "Idle":
            hand_pose = closed_fist(0.97)
        else:
            hand_pose = closed_fist(1.0)
        for frame_idx, pose_dict in kf.items():
            kf[frame_idx] = merge_pose(hand_pose, pose_dict)

    ordered_names = [
        "Idle", "WalkForward", "WalkBackward", "CrouchWalkForward", "CrouchWalkBackward",
        "DashForward", "DashBackward",
        "Jump", "Crouch", "BlockStand", "BlockCrouch",
        "LightPunch", "HeavyPunch", "LightKick", "HeavyKick",
        "ComboPunchFinisher", "ComboKickFinisher",
        "CrouchKick", "JumpAttack", "Throw", "RangedThrow", "Special",
        "HitReact", "HitReactHeavy", "KnockDown", "GetUp", "Victory", "Defeat", "Turn180",
    ]
    for name in ordered_names:
        kf = animations[name]
        ground_modes = _get_clip_ground_modes(name, style, kf)
        tangent_modes = _get_clip_tangent_modes(name, style, kf, framedata)
        build_action_from_keyframes(
            arm_obj,
            name,
            kf,
            mesh_obj=mesh_obj,
            foot_vdata=foot_vdata,
            frame_ground_modes=ground_modes,
            frame_tangent_modes=tangent_modes,
        )
        print(f"Generated [{style}/{weight_class}] action '{name}' (frames {min(kf.keys())}..{max(kf.keys())}, len={max(kf.keys()) - min(kf.keys())})")

    verify_and_report_grounding(arm_obj, mesh_obj, foot_vdata, config.get("name", "Fighter"), framedata)

    arm_obj.animation_data.action = bpy.data.actions["Idle"]
    bpy.context.scene.frame_set(1)
    bpy.context.scene.frame_start = 1
    bpy.context.scene.frame_end = 61
    return ordered_names


# ---------------------------------------------------------------------------
# Export FBX for Unity (Y Up, +Z Forward in Unity, Scale 1.0, 60 FPS)
# ---------------------------------------------------------------------------

def export_character_fbx(config):
    arm_obj = bpy.data.objects[config["armature_name"]]
    mesh_obj = bpy.data.objects[config["mesh_name"]]
    out_fbx = config["export_fbx"]
    os.makedirs(os.path.dirname(out_fbx), exist_ok=True)

    bpy.ops.object.mode_set(mode='OBJECT')

    # CRITICAL: Reset to pure Rest T-Pose before exporting FBX while keeping
    # pose_position='POSE' so Unity Humanoid Avatar reads pure T-Pose as Rest Pose
    # and all 16 actions still bake via bake_anim_use_all_actions=True.
    arm_obj.data.pose_position = 'POSE'
    if arm_obj.animation_data:
        arm_obj.animation_data.action = None
    reset_pose(arm_obj)
    bpy.context.scene.frame_set(1)
    bpy.context.view_layer.update()

    bpy.ops.object.select_all(action='DESELECT')
    arm_obj.select_set(True)
    mesh_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj

    bpy.ops.export_scene.fbx(
        filepath=out_fbx,
        use_selection=True,
        object_types={'ARMATURE', 'MESH'},
        global_scale=1.0,
        apply_scale_options='FBX_SCALE_UNITS',
        axis_forward='-Z',
        axis_up='Y',
        apply_unit_scale=True,
        use_space_transform=True,
        bake_space_transform=False,
        mesh_smooth_type='FACE',
        use_mesh_modifiers=True,
        add_leaf_bones=False,
        primary_bone_axis='Y',
        secondary_bone_axis='X',
        armature_nodetype='NULL',
        bake_anim=True,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=True,
        bake_anim_force_startend_keying=True,
        bake_anim_step=1.0,
        bake_anim_simplify_factor=0.0,
        path_mode='COPY',
        embed_textures=True,
    )
    print(f"Exported FBX to: {out_fbx}")


# ---------------------------------------------------------------------------
# Mesh Cleaning, Selective Decimation, 52-Bone Rig & Weight Refinement
# ---------------------------------------------------------------------------

BONE_PARENTS = {
    "Hips": (None, False),
    "Spine": ("Hips", True),
    "Chest": ("Spine", True),
    "UpperChest": ("Chest", True),
    "Neck": ("UpperChest", True),
    "Head": ("Neck", True),
    "LeftShoulder": ("UpperChest", False),
    "LeftUpperArm": ("LeftShoulder", True),
    "LeftLowerArm": ("LeftUpperArm", True),
    "LeftHand": ("LeftLowerArm", True),
    "RightShoulder": ("UpperChest", False),
    "RightUpperArm": ("RightShoulder", True),
    "RightLowerArm": ("RightUpperArm", True),
    "RightHand": ("RightLowerArm", True),
    "LeftUpperLeg": ("Hips", False),
    "LeftLowerLeg": ("LeftUpperLeg", True),
    "LeftFoot": ("LeftLowerLeg", True),
    "LeftToes": ("LeftFoot", True),
    "RightUpperLeg": ("Hips", False),
    "RightLowerLeg": ("RightUpperLeg", True),
    "RightFoot": ("RightLowerLeg", True),
    "RightToes": ("RightFoot", True),
}

FINGER_NAMES = ["Thumb", "Index", "Middle", "Ring", "Little"]
FINGER_SEGMENTS = ["Proximal", "Intermediate", "Distal"]


def setup_character_material(mesh_obj, config):
    """Create or rebuild PBR material with basecolor, normal, and metallic/smoothness maps."""
    mat_name = config["material_name"]
    if mat_name in bpy.data.materials:
        bpy.data.materials.remove(bpy.data.materials[mat_name])

    mat = bpy.data.materials.new(name=mat_name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()

    out_node = nt.nodes.new("ShaderNodeOutputMaterial")
    out_node.location = (400, 0)
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.location = (100, 0)
    nt.links.new(bsdf.outputs["BSDF"], out_node.inputs["Surface"])

    tex_dir = config["textures_dir"]
    base_path = os.path.join(tex_dir, "meshy_basecolor.png")
    norm_path = os.path.join(tex_dir, "meshy_normal.png")
    met_path = os.path.join(tex_dir, "meshy_metallic_smoothness.png")

    if os.path.exists(base_path):
        img = bpy.data.images.load(base_path, check_existing=True)
        img.colorspace_settings.name = 'sRGB'
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = img
        tex.location = (-350, 260)
        nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])

    if os.path.exists(met_path):
        img = bpy.data.images.load(met_path, check_existing=True)
        img.colorspace_settings.name = 'Non-Color'
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = img
        tex.location = (-350, 0)
        nt.links.new(tex.outputs["Color"], bsdf.inputs["Metallic"])
        inv = nt.nodes.new("ShaderNodeInvert")
        inv.location = (-120, -120)
        nt.links.new(tex.outputs["Alpha"], inv.inputs["Color"])
        nt.links.new(inv.outputs["Color"], bsdf.inputs["Roughness"])

    if os.path.exists(norm_path):
        img = bpy.data.images.load(norm_path, check_existing=True)
        img.colorspace_settings.name = 'Non-Color'
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = img
        tex.location = (-350, -280)
        nmap = nt.nodes.new("ShaderNodeNormalMap")
        nmap.location = (-120, -280)
        nt.links.new(tex.outputs["Color"], nmap.inputs["Color"])
        nt.links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])

    mesh_obj.data.materials.clear()
    mesh_obj.data.materials.append(mat)
    return mat


def clean_character_mesh(config):
    """Import source FBX, strip old rig/actions, clean mesh, scale to target_height, save orig_blend."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=config["source_fbx"])

    # Reset any old armatures to REST before baking/removing so we keep pure T-Pose
    for obj in list(bpy.data.objects):
        if obj.type == 'ARMATURE':
            obj.data.pose_position = 'REST'
    bpy.context.view_layer.update()

    meshes = [o for o in bpy.data.objects if o.type == 'MESH']
    if not meshes:
        raise RuntimeError(f"No mesh found in {config['source_fbx']}")

    for m in meshes:
        world_mat = m.matrix_world.copy()
        m.parent = None
        m.matrix_world = world_mat
        for mod in list(m.modifiers):
            if mod.type == 'ARMATURE':
                m.modifiers.remove(mod)
        m.vertex_groups.clear()

    for obj in list(bpy.data.objects):
        if obj.type != 'MESH':
            bpy.data.objects.remove(obj, do_unlink=True)
    for act in list(bpy.data.actions):
        bpy.data.actions.remove(act)
    for arm in list(bpy.data.armatures):
        bpy.data.armatures.remove(arm)

    bpy.ops.object.select_all(action='DESELECT')
    for m in meshes:
        m.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    if len(meshes) > 1:
        bpy.ops.object.join()

    mesh_obj = bpy.context.view_layer.objects.active
    mesh_obj.name = config["mesh_name"]
    mesh_obj.data.name = config["mesh_name"] + "_Mesh"

    # Apply rotation & scale first
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

    # Weld split UV-seam vertices first, then remove loose vertices and floating dust islands
    bm = bmesh.new()
    bm.from_mesh(mesh_obj.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0001)
    bm.verts.ensure_lookup_table()

    # Remove completely loose verts
    for v in [v for v in bm.verts if not v.link_edges]:
        bm.verts.remove(v)
    bm.verts.ensure_lookup_table()

    # Keep only significant connected components (>1% of total verts)
    visited = set()
    components = []
    for v in bm.verts:
        if v.index in visited:
            continue
        stack = [v]
        comp = []
        visited.add(v.index)
        while stack:
            cur = stack.pop()
            comp.append(cur)
            for e in cur.link_edges:
                ov = e.other_vert(cur)
                if ov.index not in visited:
                    visited.add(ov.index)
                    stack.append(ov)
        components.append(comp)

    total_v = len(bm.verts)
    for comp in components:
        if len(comp) < max(8, int(total_v * 0.01)):
            for v in comp:
                if v.is_valid:
                    bm.verts.remove(v)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh_obj.data)
    bm.free()
    mesh_obj.data.update()

    # Ground feet at Z = 0.000 and scale cleanly to target_height
    coords = [mesh_obj.matrix_world @ v.co for v in mesh_obj.data.vertices]
    min_z = min(c.z for c in coords)
    max_z = max(c.z for c in coords)
    cur_h = max(1e-5, max_z - min_z)
    scale_fac = config["target_height"] / cur_h

    for v in mesh_obj.data.vertices:
        w = mesh_obj.matrix_world @ v.co
        w.z = (w.z - min_z) * scale_fac
        w.x = w.x * scale_fac
        w.y = w.y * scale_fac
        v.co = mesh_obj.matrix_world.inverted() @ w
    mesh_obj.location = (0.0, 0.0, 0.0)
    mesh_obj.rotation_euler = (0.0, 0.0, 0.0)
    mesh_obj.scale = (1.0, 1.0, 1.0)
    mesh_obj.data.update()

    setup_character_material(mesh_obj, config)
    os.makedirs(os.path.dirname(config["orig_blend"]), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=config["orig_blend"])

    tris = sum(max(0, len(p.vertices) - 2) for p in mesh_obj.data.polygons)
    print(f"Cleaned {config['mesh_name']}: height={config['target_height']:.3f}m, tris={tris}")
    return mesh_obj


def decimate_character_mesh(config):
    """Selectively decimate mesh toward target_tris, preserving head/face/hair above hair_z_threshold."""
    mesh_obj = bpy.data.objects[config["mesh_name"]]
    bpy.context.view_layer.objects.active = mesh_obj

    z_thresh = config.get("hair_z_threshold", 1.48)
    target_tris = config.get("target_tris", 30000)
    joints = config.get("joints") or {}
    lw_x = joints["LeftHand"][0][0] if "LeftHand" in joints else 999.0
    rw_x = joints["RightHand"][0][0] if "RightHand" in joints else -999.0

    def _is_preserved(co):
        return co.z >= z_thresh or co.x >= lw_x - 0.015 or co.x <= rw_x + 0.015

    head_verts = {v.index for v in mesh_obj.data.vertices if _is_preserved(v.co)}
    head_tris = 0
    body_tris = 0
    for poly in mesh_obj.data.polygons:
        ptris = max(0, len(poly.vertices) - 2)
        if any(vi in head_verts for vi in poly.vertices):
            head_tris += ptris
        else:
            body_tris += ptris

    # Note: Blender's Decimate modifier ratio targets total mesh reduction while
    # the vertex_group restricts which faces/edges are allowed to collapse.
    total_tris = head_tris + body_tris
    if total_tris <= target_tris:
        print(f"No decimation needed: tris={total_tris}")
        return mesh_obj

    vg = mesh_obj.vertex_groups.get("BodyDecimate") or mesh_obj.vertex_groups.new(name="BodyDecimate")
    body_indices = [v.index for v in mesh_obj.data.vertices if not _is_preserved(v.co)]
    vg.add(body_indices, 1.0, 'REPLACE')

    ratio = max(0.15, min(1.0, target_tris / max(1, total_tris)))

    mod = mesh_obj.modifiers.new(name="SelectiveDecimate", type='DECIMATE')
    mod.decimate_type = 'COLLAPSE'
    mod.vertex_group = "BodyDecimate"
    mod.ratio = ratio
    bpy.ops.object.modifier_apply(modifier=mod.name)

    if "BodyDecimate" in mesh_obj.vertex_groups:
        mesh_obj.vertex_groups.remove(mesh_obj.vertex_groups["BodyDecimate"])

    # Mild secondary pass on whole mesh if still > target_tris + 1500
    cur_tris = sum(max(0, len(p.vertices) - 2) for p in mesh_obj.data.polygons)
    if cur_tris > target_tris + 1500:
        mod2 = mesh_obj.modifiers.new(name="BalanceDecimate", type='DECIMATE')
        mod2.decimate_type = 'COLLAPSE'
        mod2.ratio = target_tris / cur_tris
        bpy.ops.object.modifier_apply(modifier=mod2.name)
        cur_tris = sum(max(0, len(p.vertices) - 2) for p in mesh_obj.data.polygons)

    # Ensure outward normals after decimation
    bm = bmesh.new()
    bm.from_mesh(mesh_obj.data)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh_obj.data)
    bm.free()
    mesh_obj.data.update()

    print(f"Decimated {config['mesh_name']}: head_tris~={head_tris}, final_tris={cur_tris}")
    return mesh_obj


def _seg_dist_and_t(p, a, b):
    """Return (closest_distance, clamped_t [0..1], unclamped_t) from point p to segment ab."""
    ab = b - a
    len_sq = ab.length_squared
    if len_sq < 1e-10:
        return (p - a).length, 0.0, 0.0
    raw_t = (p - a).dot(ab) / len_sq
    t = max(0.0, min(1.0, raw_t))
    closest = a + ab * t
    return (p - closest).length, t, raw_t


def _smoothstep01(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3.0 - 2.0 * t)


def detect_hand_fingers(mesh_obj, hand_head, hand_tail, sign):
    """Detect real finger chains (Thumb, Index, Middle, Ring, Little) from T-Pose mesh geometry."""
    mw = mesh_obj.matrix_world
    verts = mesh_obj.data.vertices
    co = {v.index: (mw @ v.co) for v in verts}

    h_head = Vector(hand_head)
    h_tail = Vector(hand_tail)
    wrist_along = h_head.x * sign

    hand_indices = {
        v.index for v in verts
        if co[v.index].x * sign >= wrist_along - 0.020
        and abs(co[v.index].y - h_head.y) < 0.22
        and abs(co[v.index].z - h_head.z) < 0.18
    }
    if not hand_indices:
        hand_indices = {
            v.index for v in verts
            if co[v.index].x * sign >= wrist_along - 0.01
        }

    adj = {vi: [] for vi in hand_indices}
    for e in mesh_obj.data.edges:
        a, b = e.vertices[0], e.vertices[1]
        if a in adj and b in adj:
            adj[a].append(b)
            adj[b].append(a)

    max_along = max((co[vi].x * sign for vi in hand_indices), default=wrist_along + 0.20)
    hand_len = max(0.08, max_along - wrist_along)

    # Scan longitudinal slices past webbing to isolate the 4 parallel fingers
    best_comps = []
    best_thresh = wrist_along + 0.68 * hand_len
    for t in (0.58, 0.62, 0.66, 0.70, 0.74, 0.78, 0.82):
        thresh = wrist_along + t * hand_len
        active = {vi for vi in hand_indices if co[vi].x * sign >= thresh}
        visited = set()
        comps = []
        for start in active:
            if start in visited:
                continue
            stack = [start]
            visited.add(start)
            comp = []
            while stack:
                cur = stack.pop()
                comp.append(cur)
                for nb in adj[cur]:
                    if nb in active and nb not in visited:
                        visited.add(nb)
                        stack.append(nb)
            if len(comp) >= 6:
                comps.append(comp)
        if len(comps) == 4:
            best_comps = comps
            best_thresh = thresh
            break
        if len(comps) <= 4 and len(comps) > len(best_comps):
            best_comps = comps
            best_thresh = thresh

    # Order components strictly from thumb side (-Y) to pinky side (+Y)
    best_comps.sort(key=lambda c: sum(co[vi].y for vi in c) / len(c))

    fingers = {}
    comp_map = {}
    finger_u = (0.0, 0.46, 0.76, 1.0)
    knuckle_ratios = {"Index": 0.34, "Middle": 0.36, "Ring": 0.34, "Little": 0.29}
    main_names = ["Index", "Middle", "Ring", "Little"]

    if len(best_comps) == 4:
        for fname, comp in zip(main_names, best_comps):
            for vi in comp:
                comp_map[vi] = fname
            tip_along = max(co[vi].x * sign for vi in comp)
            tip_vs = [vi for vi in comp if co[vi].x * sign >= tip_along - 0.012]
            tip_y = sum(co[vi].y for vi in tip_vs) / len(tip_vs)
            tip_z = sum(co[vi].z for vi in tip_vs) / len(tip_vs)
            tip_pt = Vector((sign * (tip_along - 0.004), tip_y, tip_z))

            web_vs = [vi for vi in comp if co[vi].x * sign <= best_thresh + 0.014] or comp
            web_y = sum(co[vi].y for vi in web_vs) / len(web_vs)
            web_z = sum(co[vi].z for vi in web_vs) / len(web_vs)

            k_along = min(best_thresh - 0.010, tip_along - knuckle_ratios[fname] * hand_len)
            k_along = max(wrist_along + 0.45 * hand_len, k_along)
            k_y = 0.90 * web_y + 0.10 * h_head.y
            k_z = 0.80 * web_z + 0.20 * h_tail.z
            k_pt = Vector((sign * k_along, k_y, k_z))

            pts = [k_pt.lerp(tip_pt, u) for u in finger_u]
            fingers[fname] = pts
        index_min_y = min(co[vi].y for vi in best_comps[0])
    else:
        # Proportional fallback for fused or low-detail future hand meshes
        distal_vs = [vi for vi in hand_indices if co[vi].x * sign >= wrist_along + 0.55 * hand_len] or list(hand_indices)
        min_y = min(co[vi].y for vi in distal_vs)
        max_y = max(co[vi].y for vi in distal_vs)
        mean_z = sum(co[vi].z for vi in distal_vs) / len(distal_vs)
        span_y = max(0.05, max_y - min_y)
        tip_fracs = (0.94, 1.00, 0.93, 0.82)
        for i, fname in enumerate(main_names):
            fy = min_y + span_y * (0.14 + 0.24 * i)
            k_pt = Vector((sign * (wrist_along + 0.50 * hand_len), fy, mean_z))
            t_pt = Vector((sign * (wrist_along + tip_fracs[i] * hand_len), fy, mean_z))
            fingers[fname] = [k_pt.lerp(t_pt, u) for u in finger_u]
        index_min_y = min_y + 0.05 * span_y

    # Detect ventral (-Y) Thumb cluster proximal to main fingers
    thumb_vs = [
        vi for vi in hand_indices
        if 0.12 * hand_len <= (co[vi].x * sign - wrist_along) <= 0.64 * hand_len
        and co[vi].y < index_min_y - 0.005
    ]
    thumb_u = (0.0, 0.40, 0.73, 1.0)
    if len(thumb_vs) >= 6:
        scored = sorted(
            thumb_vs,
            key=lambda vi: (co[vi].x * sign - wrist_along) * 0.55 + (index_min_y - co[vi].y),
            reverse=True,
        )
        top_n = max(4, min(10, len(scored) // 8))
        tip_cluster = scored[:top_n]
        raw_tip = Vector((
            sum(co[vi].x for vi in tip_cluster) / len(tip_cluster),
            sum(co[vi].y for vi in tip_cluster) / len(tip_cluster),
            sum(co[vi].z for vi in tip_cluster) / len(tip_cluster),
        ))
        base_vs = sorted(
            thumb_vs,
            key=lambda vi: co[vi].x * sign - wrist_along,
        )[:max(4, min(10, len(thumb_vs) // 5))]
        if base_vs:
            raw_base = Vector((
                sum(co[vi].x for vi in base_vs) / len(base_vs),
                sum(co[vi].y for vi in base_vs) / len(base_vs),
                sum(co[vi].z for vi in base_vs) / len(base_vs),
            ))
            # Pull base slightly inward into the thenar pad
            t_base = Vector((
                raw_base.x + sign * 0.004,
                0.60 * raw_base.y + 0.40 * (index_min_y - 0.002),
                0.70 * raw_base.z + 0.30 * (h_tail.z - 0.006),
            ))
        else:
            t_base = Vector((sign * (wrist_along + 0.20 * hand_len), index_min_y - 0.008, h_tail.z - 0.008))
        axis = raw_tip - t_base
        if axis.length > 0.01:
            t_tip = raw_tip - axis.normalized() * 0.004
        else:
            t_tip = raw_tip
        if (t_tip - t_base).length < 0.24 * hand_len:
            t_base = Vector((
                sign * (wrist_along + 0.20 * hand_len),
                0.5 * (t_tip.y + index_min_y),
                h_tail.z - 0.008,
            ))
        fingers["Thumb"] = [t_base.lerp(t_tip, u) for u in thumb_u]
    else:
        t_base = Vector((sign * (wrist_along + 0.18 * hand_len), h_head.y - 0.025, h_tail.z - 0.010))
        t_tip = Vector((sign * (wrist_along + 0.50 * hand_len), h_head.y - 0.075, h_tail.z - 0.025))
        fingers["Thumb"] = [t_base.lerp(t_tip, u) for u in thumb_u]

    return {
        "fingers": fingers,
        "comp_map": comp_map,
        "hand_indices": hand_indices,
        "wrist_along": wrist_along,
        "hand_len": hand_len,
        "split_along": best_thresh,
        "index_min_y": index_min_y,
    }


def _populate_finger_bones_edit_mode(arm_obj, mesh_obj):
    """Create or reposition the 30 deformable finger bones inside arm_obj (EDIT mode expected)."""
    eb = arm_obj.data.edit_bones
    for side, sign in (("Left", 1.0), ("Right", -1.0)):
        hand_bone = eb[f"{side}Hand"]
        if mesh_obj is not None:
            det = detect_hand_fingers(mesh_obj, hand_bone.head.copy(), hand_bone.tail.copy(), sign)
            finger_pts = det["fingers"]
        else:
            hx, hy, hz = hand_bone.tail.x, hand_bone.tail.y, hand_bone.tail.z
            finger_pts = {}
            for idx, fname in enumerate(FINGER_NAMES):
                y_off = (-0.026 + (idx - 1) * 0.022) if fname != "Thumb" else -0.055
                z_off = -0.012 if fname == "Thumb" else 0.0
                sx = hx - sign * (0.025 if fname == "Thumb" else 0.0)
                seg_len = 0.018 if fname == "Thumb" else 0.022
                finger_pts[fname] = [
                    Vector((sx + sign * i * seg_len, hy + y_off, hz + z_off)) for i in range(4)
                ]

        for fname in FINGER_NAMES:
            pts = finger_pts[fname]
            prev = hand_bone
            for s_idx, seg in enumerate(FINGER_SEGMENTS):
                bname = f"{side}{fname}{seg}"
                fb = eb.get(bname) or eb.new(bname)
                fb.head = pts[s_idx]
                fb.tail = pts[s_idx + 1]
                fb.parent = prev
                fb.use_connect = (s_idx > 0)
                fb.use_deform = True
                prev = fb


def assign_hand_finger_weights(mesh_obj, arm_obj, config=None):
    """Assign clean per-phalanx weights with zero cross-finger bleeding and palm/wrist preservation."""
    mw = mesh_obj.matrix_world
    verts = mesh_obj.data.vertices

    finger_vg = {}
    for side in ("Left", "Right"):
        for fname in FINGER_NAMES:
            for seg in FINGER_SEGMENTS:
                gname = f"{side}{fname}{seg}"
                vg = mesh_obj.vertex_groups.get(gname) or mesh_obj.vertex_groups.new(name=gname)
                finger_vg[gname] = vg

    for side, sign in (("Left", 1.0), ("Right", -1.0)):
        hand_bone = arm_obj.data.bones[f"{side}Hand"]
        hand_vg = mesh_obj.vertex_groups.get(f"{side}Hand") or mesh_obj.vertex_groups.new(name=f"{side}Hand")
        det = detect_hand_fingers(mesh_obj, hand_bone.head_local, hand_bone.tail_local, sign)
        fingers = det["fingers"]
        comp_map = det["comp_map"]
        hand_indices = det["hand_indices"]
        wrist_along = det["wrist_along"]
        index_min_y = det["index_min_y"]

        side_finger_vgs = [
            finger_vg[f"{side}{fname}{seg}"]
            for fname in FINGER_NAMES
            for seg in FINGER_SEGMENTS
        ]
        for vg in side_finger_vgs:
            vg.remove(list(hand_indices))

        # Keep smooth wrist blend below +0.015; assign everything distal cleanly
        distal_hand = [vi for vi in hand_indices if (mw @ verts[vi].co).x * sign >= wrist_along + 0.015]
        for vg in mesh_obj.vertex_groups:
            if vg.name != f"{side}Hand":
                vg.remove(distal_hand)

        thumb_pts = fingers["Thumb"]
        thumb_u = (0.0, 0.40, 0.73, 1.0)
        finger_u = (0.0, 0.46, 0.76, 1.0)

        def apply_chain_weights(vi, fname, t_val, joints_u):
            g_prox = finger_vg[f"{side}{fname}Proximal"]
            g_int = finger_vg[f"{side}{fname}Intermediate"]
            g_dist = finger_vg[f"{side}{fname}Distal"]
            u1, u2 = joints_u[1], joints_u[2]

            if t_val <= -0.09:
                hand_vg.add([vi], 1.0, 'REPLACE')
            elif t_val < 0.12:
                w = _smoothstep01((t_val + 0.09) / 0.21)
                hand_vg.add([vi], 1.0 - w, 'REPLACE')
                g_prox.add([vi], w, 'REPLACE')
            elif t_val <= u1 - 0.11:
                hand_vg.remove([vi])
                g_prox.add([vi], 1.0, 'REPLACE')
            elif t_val < u1 + 0.11:
                w = _smoothstep01((t_val - (u1 - 0.11)) / 0.22)
                hand_vg.remove([vi])
                g_prox.add([vi], 1.0 - w, 'REPLACE')
                g_int.add([vi], w, 'REPLACE')
            elif t_val <= u2 - 0.09:
                hand_vg.remove([vi])
                g_int.add([vi], 1.0, 'REPLACE')
            elif t_val < u2 + 0.09:
                w = _smoothstep01((t_val - (u2 - 0.09)) / 0.18)
                hand_vg.remove([vi])
                g_int.add([vi], 1.0 - w, 'REPLACE')
                g_dist.add([vi], w, 'REPLACE')
            else:
                hand_vg.remove([vi])
                g_dist.add([vi], 1.0, 'REPLACE')

        for vi in distal_hand:
            p = mw @ verts[vi].co
            d_thumb, _, raw_t_thumb = _seg_dist_and_t(p, thumb_pts[0], thumb_pts[3])

            best_main = None
            best_d_main = 1e9
            best_raw_main = 0.0
            for fname in ("Index", "Middle", "Ring", "Little"):
                pts = fingers[fname]
                d_f, _, raw_t = _seg_dist_and_t(p, pts[0], pts[3])
                if d_f < best_d_main:
                    best_d_main = d_f
                    best_main = fname
                    best_raw_main = raw_t

            is_thumb = (
                raw_t_thumb >= -0.05
                and d_thumb < 0.028
                and d_thumb < best_d_main * 1.12
                and vi not in comp_map
            )
            if is_thumb:
                apply_chain_weights(vi, "Thumb", raw_t_thumb, thumb_u)
                continue

            if vi in comp_map:
                chosen = comp_map[vi]
                pts = fingers[chosen]
                _, _, raw_t = _seg_dist_and_t(p, pts[0], pts[3])
                apply_chain_weights(vi, chosen, raw_t, finger_u)
            else:
                if best_raw_main <= -0.07:
                    hand_vg.add([vi], 1.0, 'REPLACE')
                else:
                    apply_chain_weights(vi, best_main, best_raw_main, finger_u)


def update_existing_rig_with_fingers(config):
    """Upgrade an existing character .blend in-place to a 52-bone deformable finger rig."""
    bpy.ops.wm.open_mainfile(filepath=config["work_blend"])
    arm_obj = bpy.data.objects[config["armature_name"]]
    mesh_obj = bpy.data.objects[config["mesh_name"]]

    bpy.ops.object.mode_set(mode='OBJECT')
    arm_obj.data.pose_position = 'POSE'
    if arm_obj.animation_data:
        arm_obj.animation_data.action = None
    reset_pose(arm_obj)
    bpy.context.view_layer.update()

    bpy.ops.object.select_all(action='DESELECT')
    arm_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode='EDIT')

    _populate_finger_bones_edit_mode(arm_obj, mesh_obj)

    bpy.ops.armature.select_all(action='SELECT')
    bpy.ops.armature.calculate_roll(type='GLOBAL_POS_Z')
    bpy.ops.object.mode_set(mode='OBJECT')

    assign_hand_finger_weights(mesh_obj, arm_obj, config)

    bpy.ops.object.select_all(action='DESELECT')
    mesh_obj.select_set(True)
    bpy.context.view_layer.objects.active = mesh_obj
    bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4)
    bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False)

    deform_count = sum(1 for b in arm_obj.data.bones if b.use_deform)
    print(f"Updated rig {config['armature_name']}: total={len(arm_obj.data.bones)}, deform={deform_count}")
    bpy.ops.wm.save_as_mainfile(filepath=config["work_blend"])
    return arm_obj, mesh_obj


def create_humanoid_rig(config):
    """Build 52-bone Unity Humanoid rig (all 52 bones deformable with detected phalanges)."""
    joints = config["joints"]
    if not joints:
        raise ValueError(f"Joints dictionary is empty for {config['name']}")

    arm_name = config["armature_name"]
    mesh_obj = bpy.data.objects.get(config["mesh_name"])
    if arm_name in bpy.data.objects:
        bpy.data.objects.remove(bpy.data.objects[arm_name], do_unlink=True)
    if arm_name in bpy.data.armatures:
        bpy.data.armatures.remove(bpy.data.armatures[arm_name])

    arm_data = bpy.data.armatures.new(arm_name)
    arm_data.display_type = 'STICK'
    arm_obj = bpy.data.objects.new(arm_name, arm_data)
    bpy.context.collection.objects.link(arm_obj)
    arm_obj.location = (0.0, 0.0, 0.0)
    arm_obj.rotation_euler = (0.0, 0.0, 0.0)
    arm_obj.scale = (1.0, 1.0, 1.0)
    arm_obj.show_in_front = True

    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode='EDIT')
    eb = arm_data.edit_bones

    created = {}
    for bname, (head, tail) in joints.items():
        bone = eb.new(bname)
        bone.head = Vector(head)
        bone.tail = Vector(tail)
        bone.use_deform = True
        created[bname] = bone

    for bname, (pname, connect) in BONE_PARENTS.items():
        if pname is not None and pname in created:
            created[bname].parent = created[pname]
            created[bname].use_connect = connect

    _populate_finger_bones_edit_mode(arm_obj, mesh_obj)

    # Align bone rolls cleanly (recalculate Z+ for spine/legs, X/Z consistent for arms/fingers)
    bpy.ops.armature.select_all(action='SELECT')
    bpy.ops.armature.calculate_roll(type='GLOBAL_POS_Z')

    bpy.ops.object.mode_set(mode='OBJECT')
    print(f"Created rig {arm_name}: total={len(arm_data.bones)}, deform={sum(1 for b in arm_data.bones if b.use_deform)}")
    return arm_obj


def bind_and_refine_weights(config):
    """Bind mesh with automatic weights, strip cross-body leaks, refine hands, limit to 4, normalize."""
    mesh_obj = bpy.data.objects[config["mesh_name"]]
    arm_obj = bpy.data.objects[config["armature_name"]]

    bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.object.select_all(action='DESELECT')
    mesh_obj.select_set(True)
    arm_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.parent_set(type='ARMATURE_AUTO')

    center_x = config.get("center_x", 0.0)
    neck_z = config["joints"]["Neck"][1][2]
    hip_z = config["joints"]["Hips"][0][2]

    # Clean non-deforming or stray vertex groups
    deform_names = {b.name for b in arm_obj.data.bones if b.use_deform}
    for vg in list(mesh_obj.vertex_groups):
        if vg.name not in deform_names:
            mesh_obj.vertex_groups.remove(vg)

    # Remove cross-leg leakage below hip height and shoulder/neck leakage into upper head
    left_leg_groups = {mesh_obj.vertex_groups[n] for n in ("LeftUpperLeg", "LeftLowerLeg", "LeftFoot", "LeftToes") if n in mesh_obj.vertex_groups}
    right_leg_groups = {mesh_obj.vertex_groups[n] for n in ("RightUpperLeg", "RightLowerLeg", "RightFoot", "RightToes") if n in mesh_obj.vertex_groups}
    upper_body_groups = {mesh_obj.vertex_groups[n] for n in ("LeftShoulder", "RightShoulder", "LeftUpperArm", "RightUpperArm", "UpperChest", "Chest") if n in mesh_obj.vertex_groups}
    head_group = mesh_obj.vertex_groups.get("Head")

    for v in mesh_obj.data.vertices:
        # Prevent cross-leg bleeding below pelvis (tight seam split below crotch)
        if v.co.z < hip_z - 0.04:
            seam_margin = 0.002 if v.co.z < hip_z - 0.14 else 0.015
            if v.co.x > center_x + seam_margin:
                for g in right_leg_groups:
                    g.remove([v.index])
            elif v.co.x < center_x - seam_margin:
                for g in left_leg_groups:
                    g.remove([v.index])
        # Prevent torso/shoulders from pulling face/crown vertices
        if v.co.z > neck_z + 0.05 and head_group is not None:
            for g in upper_body_groups:
                g.remove([v.index])
            if v.co.z > neck_z + 0.08:
                head_group.add([v.index], 1.0, 'REPLACE')

    assign_hand_finger_weights(mesh_obj, arm_obj, config)

    # Limit to max 4 bone influences per vertex and normalize
    bpy.ops.object.select_all(action='DESELECT')
    mesh_obj.select_set(True)
    bpy.context.view_layer.objects.active = mesh_obj
    bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4)
    bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False)

    print(f"Weights bound and refined for {config['mesh_name']} (max 4 influences, normalized).")


def render_pose_checks(arm_obj, mesh_obj, out_dir, prefix="test", style="heavy_brawler"):
    """Render 3 extreme weight-validation poses (high kick, deep squat, punch) to PNGs."""
    os.makedirs(out_dir, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'TEXTURE'
    scene.render.resolution_x = 960
    scene.render.resolution_y = 720
    scene.render.image_settings.file_format = 'PNG'

    cam_data = bpy.data.cameras.get("CheckCam") or bpy.data.cameras.new("CheckCam")
    cam_obj = bpy.data.objects.get("CheckCam") or bpy.data.objects.new("CheckCam", cam_data)
    if cam_obj.name not in scene.collection.objects:
        scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    # 3/4 side-front camera framing whole character
    cam_obj.location = Vector((-1.95, -2.55, 1.08))
    direction = Vector((0.0, 0.0, 0.90)) - cam_obj.location
    cam_obj.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()

    arm_obj.data.pose_position = 'POSE'
    if arm_obj.animation_data:
        arm_obj.animation_data.action = None

    idle0 = get_idle_stance(0.0, style=style)
    poses = {
        "high_kick": merge_pose(idle0, {
            "HipsOffset":   (0.0, 0.0, -0.02),
            "Hips":         (-16.0, 8.0, -12.0),
            "Spine":        (-10.0, 0.0, 5.0),
            "LeftUpperLeg": (-108.0, -8.0, 8.0),
            "LeftLowerLeg": (4.0, 0.0, 0.0),
            "LeftFoot":     (22.0, 0.0, 0.0),
        }),
        "deep_squat": merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.40),
            "Hips":          (16.0, 0.0, 18.0),
            "Spine":         (12.0, 0.0, 4.0),
            "LeftUpperLeg":  (-100.0, -8.0, 10.0),
            "LeftLowerLeg":  (108.0, 0.0, 0.0),
            "LeftFoot":      (-8.0, 0.0, 0.0),
            "RightUpperLeg": (-96.0, 8.0, -10.0),
            "RightLowerLeg": (106.0, 0.0, 0.0),
            "RightFoot":     (-10.0, 0.0, 0.0),
        }),
        "punch": merge_pose(idle0, {
            "HipsOffset":    (0.0, 0.0, -0.075),
            "Hips":          (8.0, 0.0, 14.0),
            "Spine":         (8.0, 0.0, 12.0),
            "Chest":         (8.0, 0.0, 14.0),
            "UpperChest":    (6.0, 0.0, 10.0),
            "Neck":          (-8.0, 0.0, -25.0),
            "Head":          (-8.0, 0.0, -25.0),
            "RightShoulder": (0.0, -6.0, 14.0),
            "RightUpperArm": (-10.0, 0.0, 32.0),
            "RightLowerArm": (0.0, 42.0, 4.0),
            "RightHand":     (-22.0, 40.0, 0.0),
        }),
    }

    paths = {}
    for pname, pose_dict in poses.items():
        apply_pose_dict(arm_obj, pose_dict)
        bpy.context.view_layer.update()
        out_path = os.path.join(out_dir, f"{prefix}_{pname}.png")
        scene.render.filepath = out_path
        bpy.ops.render.render(write_still=True)
        paths[pname] = out_path

    reset_pose(arm_obj)
    bpy.context.view_layer.update()
    return paths


def build_character_base(char_name="Tiago"):
    config = CHARACTER_CONFIGS[char_name]
    clean_character_mesh(config)
    decimate_character_mesh(config)
    create_humanoid_rig(config)
    bind_and_refine_weights(config)
    os.makedirs(os.path.dirname(config["work_blend"]), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=config["work_blend"])
    return config


def write_frame_data_doc(config):
    """Write Docs/FrameData_<Name>.md automatically from weight_class and fighting_style."""
    name = config["name"]
    weight_class, style, fd = get_fighter_framedata(config)
    weight_kg = config.get("weight_kg", 92.0)
    height_m = config.get("display_height_m", config["target_height"])
    archetype_label = config.get("archetype_label", style)

    weight_pt = {"light": "Leve (<= 75 kg)", "medium": "Médio (75–90 kg)", "heavy": "Pesado (> 90 kg)"}[weight_class]
    style_notes = {
        "heavy_brawler": {
            "LightPunch": "Jab/direto pesado com forte rotação de ombro e tronco (`LeftHand`)",
            "HeavyPunch": "Cruzado/gancho potente com grande preparação de quadril e extensão total (`RightHand`)",
            "LightKick": "Pisão/chute baixo pesado na altura da canela/joelho (`LeftFoot`)",
            "HeavyKick": "Chutão frontal/lateral empurrando com o calcanhar e recuo sólido (`LeftFoot`)",
            "ComboPunchFinisher": "Finalizador de mão de combo string: gancho/uppercut duplo ascendente pesado com grande rotação de tronco e recuo firme (`RightHand`)",
            "ComboKickFinisher": "Finalizador de chute de combo string: joelhada/pisão frontal pesado com empurrão potente (`LeftFoot`)",
            "Special": "Especial **Martelo do Asfalto**: preparação profunda com as duas mãos e martelada dupla esmagadora (`RightHand`/`LeftHand`)",
            "Idle": "Base plantada e baixa, ombros firmes, guarda alta e fechada protegendo queixo/têmpora, respiração pesada",
            "Walk": "Passada firme e pesada mantendo guarda dupla fechada",
            "BlockStand": "Guarda dupla fechada e imóvel mantida até o último frame",
            "Victory": "Postura dominante erguendo e fechando o punho com firmeza até o último frame",
        },
        "street_scrappy": {
            "LightPunch": "Soco reto apressado e meio torto sem alinhamento perfeito de ombro (`LeftHand`)",
            "HeavyPunch": "Mata-cobra aberto e largo inclinando o tronco junto com o golpe (`RightHand`)",
            "LightKick": "Bico/chute baixo improvisado de rua (`LeftFoot`)",
            "HeavyKick": "Chute alto desengonçado erguendo o braço oposto para equilíbrio (`LeftFoot`)",
            "ComboPunchFinisher": "Finalizador de mão de combo string: cotovelada/cruzado giratório agressivo de rua (`RightHand`)",
            "ComboKickFinisher": "Finalizador de chute de combo string: chute giratório baixo/médio estiloso de rua (`LeftFoot`)",
            "Special": "Especial **Sequência de Rua**: cruzado apressado de esquerda emendando em mata-cobra descendente brutal (`LeftHand`+`RightHand`)",
            "Idle": "Base aberta e assimétrica, guarda mais baixa e solta, leve ginga irregular de rua",
            "Walk": "Passada solta e menos cadenciada, braços balançando fora da guarda padrão",
            "BlockStand": "Encolhe os ombros e cruza os antebraços em frente ao rosto de forma instintiva até o último frame",
            "Victory": "Comemoração descontraída de rua erguendo o braço e mantendo a pose até o último frame",
        },
        "technical_striker": {
            "LightPunch": "Jab/direto marcial rápido com guarda traseira fechada (`LeftHand`)",
            "HeavyPunch": "Golpe penetrante/cruzado firme com giro limpo de quadril (`RightHand`)",
            "LightKick": "Chute frontal/snap rápido na altura baixa/média (`LeftFoot`)",
            "HeavyKick": "Chute alto circular técnico com rotação de quadril e guarda fechada (`LeftFoot`)",
            "ComboPunchFinisher": "Finalizador de mão de combo string: palma/estocada dupla marcial rápida com retorno preciso à guarda (`RightHand`)",
            "ComboKickFinisher": "Finalizador de chute de combo string: chute giratório alto técnico (*back kick* / *spinning hook*) com controle limpo de eixo (`LeftFoot`)",
            "Special": "Especial **Golpe Sombrio**: avanço baixo em postura fechada seguido de estocada/palma perfurante central (`RightHand`)",
            "Idle": "Guarda marcial disciplinada e fechada (mão da frente alta, mão de trás junto ao peito/queixo)",
            "Walk": "Deslocamento técnico compacto mantendo a guarda marcial travada",
            "BlockStand": "Bloqueio marcial peek-a-boo fechado até o último frame",
            "Victory": "Postura firme e disciplinada de sentinela/artes marciais até o último frame",
        },
        "agile_striker": {
            "LightPunch": "Jab veloz com leve esquiva de tronco (`LeftHand`)",
            "HeavyPunch": "Cruzado rápido com passo firme para frente (`RightHand`)",
            "LightKick": "Chute baixo/médio veloz e elástico (`LeftFoot`)",
            "HeavyKick": "Chute alto dinâmico/explosivo com contrapeso do braço (`LeftFoot`)",
            "ComboPunchFinisher": "Finalizador de mão de combo string: uppercut veloz com passo curto para frente (`RightHand`)",
            "ComboKickFinisher": "Finalizador de chute de combo string: chute duplo/ascendente acrobático rápido (`LeftFoot`)",
            "Special": "Especial **Tornado Relâmpago**: giro ágil com chute alto explosivo em arco (`LeftFoot`)",
            "Idle": "Postura atlética leve com ginga/bounce ágil e joelhos elásticos",
            "Walk": "Passada leve e saltitante mantendo guarda ágil",
            "BlockStand": "Guarda alta compacta mantida até o último frame",
            "Victory": "Comemoração vibrante e energética com punho erguido até o último frame",
        },
        "boss_executive": {
            "LightPunch": "Golpe direto autoritário de comando mantendo o tronco ereto (`LeftHand`)",
            "HeavyPunch": "**Martelada do Gabinete**: marretada/direto executivo devastador usando os 120 kg de massa (`RightHand`, Super Armor)",
            "LightKick": "Chute baixo/frontal rápido e pesado na canela (`LeftFoot`)",
            "HeavyKick": "**Veto Absoluto**: pisão/chutão frontal imperial empurrando o oponente com o calcanhar (`LeftFoot`, derruba)",
            "ComboPunchFinisher": "Finalizador de mão (**Ordem Executiva**): marretada executiva pesada (`RightHand`, `HitHeight.Overhead`)",
            "ComboKickFinisher": "Finalizador de chute (**Veto Absoluto** / **Demissão Sumária**): empurrão frontal imperial devastador (`LeftFoot`, `causesKnockdown = true`)",
            "Special": "Especial Chefe **Decreto de Ferro**: postura blindada com Super Armor + impacto corpo a corpo devastador + onda de choque dourada/carmesim (`BossDecree`)",
            "Idle": "Postura de comando executivo vigilante, tronco imponente, punho dianteiro em guarda de autoridade e base pesada plantada",
            "Walk": "Passada pesada e autoritária mantendo postura ereta e guarda executiva",
            "BlockStand": "Guarda executiva blindada com antebraços cruzados mantida até o último frame",
            "Victory": "Postura imperial de comando erguendo o queixo e o punho fechado com autoridade até o último frame",
        },
    }[style]

    common_attack_notes = {
        "CrouchKick": "Rasteira agachada baixa varrendo o chão com a perna estendida à frente (`LeftFoot`, `HitHeight.Low`, derruba)",
        "JumpAttack": "Voadora aérea descendente em diagonal (`LeftFoot`, `HitHeight.Overhead`, quebra guarda agachada)",
        "Throw": "Agarrão de curto alcance com ambas as mãos (`relaxed_grip`) seguido de arremesso firme de ombro/tronco (`Unblockable`)",
    }

    def fmt_row(mname):
        s, a, r = fd[mname]
        tot = s + a + r
        dur_str = f"{tot/60.0:.3f}".replace(".", ",")
        if mname == "Special" and config.get("special_doc_note"):
            note = config["special_doc_note"]
        else:
            note = style_notes.get(mname) or common_attack_notes[mname]
        return f"| **{mname}** | {s} | {a} | {r} | {tot} | {dur_str} s | {s+1}–{s+a} | {note} |"

    idle_note = config.get("idle_doc_note") or style_notes["Idle"]
    victory_note = config.get("victory_doc_note") or style_notes["Victory"]
    extra_attack_rows = list(config.get("extra_attack_doc_rows") or [])

    doc_path = os.path.join(PROJECT_ROOT, "Docs", f"FrameData_{name}.md")
    lines = [
        f"# Frame Data — {name} (`{style}`)",
        "",
        f"- **Altura:** `{height_m:.2f} m` | **Peso:** `{weight_kg:.0f} kg` | **Faixa de Peso:** `{weight_pt}` | **Arquétipo:** `{archetype_label}`".replace(".", ",", 1),
        "- **Taxa de Quadros:** **`60 fps`** (`1 frame = 1 tick de simulação = 16,667 ms`)",
        f"- **Rig:** Humanoid (`{config['armature_name']}`, `52` ossos, escala `1.0`, sem *root motion*)",
        f"- **FBX:** `Assets/UnDFight/Art/Models/{name}/{name}.fbx`",
        "",
        "---",
        "",
        "## Golpes (Ataques)",
        "",
        "| Golpe | Startup (frames) | Active (frames) | Recovery (frames) | Total (frames) | Duração (s) | Janela Ativa (frames 1-based) | Notas |",
        "|---|---:|---:|---:|---:|---:|---|---|",
        fmt_row("LightPunch"),
        fmt_row("HeavyPunch"),
        fmt_row("LightKick"),
        fmt_row("HeavyKick"),
        fmt_row("ComboPunchFinisher"),
        fmt_row("ComboKickFinisher"),
        fmt_row("CrouchKick"),
        fmt_row("JumpAttack"),
        fmt_row("Throw"),
        fmt_row("Special"),
        *extra_attack_rows,
        "",
        "---",
        "",
        "## Movimentação, Defesa e Estados",
        "",
        "| Clipe | Frames | Duração (60 fps) | Loop | Root Motion | Observações |",
        "|---|---:|---:|:---:|:---:|---|",
        f"| **Idle** | 60 (1–61) | 1,000 s | Sim | Não | {idle_note} |",
        f"| **WalkForward** | 48 (1–49) | 0,800 s | Sim | Não | {style_notes['Walk']} (avanço) |",
        f"| **WalkBackward** | 48 (1–49) | 0,800 s | Sim | Não | {style_notes['Walk']} (recuo) |",
        "| **CrouchWalkForward** | 48 (1–49) | 0,800 s | Sim | Não | Deslocamento tático agachado para frente mantendo guarda baixa e altura de hurtbox reduzida |",
        "| **CrouchWalkBackward** | 48 (1–49) | 0,800 s | Sim | Não | Recuo tático agachado mantendo guarda baixa fechada e altura de hurtbox reduzida |",
        "| **DashForward** | 14 (1–15) | 0,233 s | Não | Não | Impulso explosivo para frente com inclinação de tronco, guarda firme e retorno ao `Idle` (cancelável após tick 8) |",
        "| **DashBackward** | 16 (1–17) | 0,267 s | Não | Não | Recuo elástico rápido afastando tronco/cabeça para trás e amortecendo na base (evasão nos 5 primeiros ticks) |",
        "| **Jump** | 48 (1–49) | 0,800 s | Não | Não | Arco aéreo puro (`0.0` decolagem → `0.50` ápice → `1.0` contato no solo) sincronizado com `JumpProgress` |",
        "| **Crouch** | 30 (1–31) | 0,500 s | Não | Não | Agachamento em guarda baixa mantido até o frame 31 enquanto segurado |",
        f"| **BlockStand** | 24 (1–25) | 0,400 s | Não | Não | {style_notes['BlockStand']} |",
        "| **BlockCrouch** | 24 (1–25) | 0,400 s | Não | Não | Guarda baixa agachada protegendo rosto e costelas com absorção de impacto e sustentação firme até o último frame |",
        "| **RangedThrow** | 25 (1–26) | 0,417 s | Não | Não | Arremesso atlético de 1 braço (`RightHand`, `9/4/12`) com chicote de quadril/ombro, soltura no frame 10 (`relaxed_grip`) e retorno limpo ao `Idle` |",
        "| **HitReact** | 20 (1–21) | 0,333 s | Não | Não | Recuo rápido de tronco e cabeça com contra-rotação de ombros ao sofrer golpe leve/médio, recuperando para `Idle` |",
        "| **HitReactHeavy** | 26 (1–27) | 0,433 s | Não | Não | Reação pesada de impacto (whip forte de cabeça/peito, absorção no joelho dianteiro e contra-balanço firme de recuperação) |",
        "| **KnockDown** | 45 (1–46) | 0,750 s | Não | Não | Queda pesada em cadeia (quadril -> costas -> atraso de cabeça/braços -> quique e repouso relaxado no chão) |",
        "| **GetUp** | 40 (1–41) | 0,667 s | Não | Não | Levantamento a partir do chão até `Idle` |",
        f"| **Victory** | 60 (1–61) | 1,000 s | Não | Não | {victory_note} |",
        "| **Defeat** | 50 (1–51) | 0,833 s | Não | Não | Queda contínua para frente/lado: joelhos -> apoio breve de mão -> colapso de bruços/lado no chão sem inversão |",
        "| **Turn180** | 8 (1–9) | 0,133 s | Não | Não | Pivô de troca de lado em pé: flexão leve nos joelhos, giro de tronco/cabeça, passo curto e retorno ao `Idle` |",
    ]
    os.makedirs(os.path.dirname(doc_path), exist_ok=True)
    with open(doc_path, "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")
    print(f"Wrote {doc_path}")
    return doc_path


def render_style_poses(arm_obj, config, out_dir):
    """Render key action poses (Idle, HeavyPunch, HeavyKick, BlockStand, Victory) from baked actions."""
    os.makedirs(out_dir, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'TEXTURE'
    scene.render.resolution_x = 720
    scene.render.resolution_y = 720
    scene.render.image_settings.file_format = 'PNG'

    cam_data = bpy.data.cameras.get("CheckCam") or bpy.data.cameras.new("CheckCam")
    cam_obj = bpy.data.objects.get("CheckCam") or bpy.data.objects.new("CheckCam", cam_data)
    if cam_obj.name not in scene.collection.objects:
        scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    cam_obj.location = Vector((-2.05, -2.55, 1.05))
    direction = Vector((0.0, 0.0, 0.90)) - cam_obj.location
    cam_obj.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()

    _, _, fd = get_fighter_framedata(config)
    hp_hit_frame = 1 + fd["HeavyPunch"][0] + 1
    hk_hit_frame = 1 + fd["HeavyKick"][0] + 1
    sp_hit_frame = 1 + fd["Special"][0] + 1

    samples = {
        "Idle": 1,
        "HeavyPunch": hp_hit_frame,
        "HeavyKick": hk_hit_frame,
        "Special": sp_hit_frame,
        "BlockStand": 20,
        "Victory": 50,
        "CrouchWalkForward": 13,
        "KnockDown": 36,
        "Defeat": 44,
    }

    arm_obj.data.pose_position = 'POSE'
    paths = {}
    prefix = config["name"]
    for act_name, frame in samples.items():
        arm_obj.animation_data.action = bpy.data.actions[act_name]
        scene.frame_set(frame)
        bpy.context.view_layer.update()
        out_path = os.path.join(out_dir, f"phase9_{prefix}_{act_name}.png")
        scene.render.filepath = out_path
        bpy.ops.render.render(write_still=True)
        paths[act_name] = out_path

    arm_obj.animation_data.action = None
    reset_pose(arm_obj)
    bpy.context.view_layer.update()
    return paths


def render_hand_closeups(arm_obj, config, out_dir):
    """Render tight close-ups of Left & Right hands in Idle and HeavyPunch for visual inspection."""
    os.makedirs(out_dir, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'TEXTURE'
    scene.render.resolution_x = 640
    scene.render.resolution_y = 640
    scene.render.image_settings.file_format = 'PNG'

    cam_data = bpy.data.cameras.get("HandCam") or bpy.data.cameras.new("HandCam")
    cam_data.lens = 50.0
    cam_obj = bpy.data.objects.get("HandCam") or bpy.data.objects.new("HandCam", cam_data)
    if cam_obj.name not in scene.collection.objects:
        scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    weight_class = config.get("weight_class") or get_weight_class(config.get("weight_kg", 92.0))
    hp_hit_frame = 1 + WEIGHT_CLASS_FRAMEDATA[weight_class]["HeavyPunch"][0] + 1

    checks = [
        ("Idle", 1, "Left", Vector((-0.24, -0.26, 0.10))),
        ("Idle", 1, "Right", Vector((-0.24, -0.26, 0.10))),
        ("HeavyPunch", hp_hit_frame, "Right", Vector((0.20, -0.24, -0.10))),
        ("BlockStand", 20, "Left", Vector((-0.24, -0.26, 0.08))),
    ]

    arm_obj.data.pose_position = 'POSE'
    paths = {}
    prefix = config["name"]
    for act_name, frame, side, cam_offset in checks:
        arm_obj.animation_data.action = bpy.data.actions[act_name]
        scene.frame_set(frame)
        bpy.context.view_layer.update()

        pb_hand = arm_obj.pose.bones[f"{side}Hand"]
        pb_mid = arm_obj.pose.bones[f"{side}MiddleProximal"]
        target = (arm_obj.matrix_world @ pb_hand.head).lerp(arm_obj.matrix_world @ pb_mid.tail, 0.55)

        cam_obj.location = target + cam_offset
        direction = target - cam_obj.location
        cam_obj.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()

        key = f"{act_name}_{side}"
        out_path = os.path.join(out_dir, f"hand_{prefix}_{key}.png")
        scene.render.filepath = out_path
        bpy.ops.render.render(write_still=True)
        paths[key] = out_path

    arm_obj.animation_data.action = None
    reset_pose(arm_obj)
    bpy.context.view_layer.update()
    return paths


def run_animations_and_export(char_name="Lucas", render_dir=None, render_hands_dir=None):
    config = CHARACTER_CONFIGS[char_name]
    arm_obj = bpy.data.objects[config["armature_name"]]
    generate_all_animations(arm_obj, config)
    write_frame_data_doc(config)
    if render_dir:
        render_style_poses(arm_obj, config, render_dir)
    if render_hands_dir:
        render_hand_closeups(arm_obj, config, render_hands_dir)
    bpy.ops.wm.save_as_mainfile(filepath=config["work_blend"])
    export_character_fbx(config)
