using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnDFight.Editor
{
    /// <summary>
    /// Editor utility & weight-class preset generator for creating MoveData sets,
    /// configuring FBX 60fps clips, and building AnimatorOverrideControllers per fighter.
    /// </summary>
    public static class FighterArchetypeSetupEditor
    {
        public struct MoveSpec
        {
            public string MoveName;
            public AttackType Type;
            public int Startup;
            public int Active;
            public int Recovery;
            public int Damage;
            public int ChipDamage;
            public int Hitstun;
            public int Blockstun;
            public int Hitstop;
            public float Knockback;
            public HitHeight Height;
            public bool CausesKnockdown;
            public Vector2 HitboxOffset;
            public Vector2 HitboxSize;
            public float LungeSpeed;
            public bool IsThrow;
            public bool AirOnly;
            public SpecialMechanicType SpecialMechanic;
            public int SuperCost;
            public bool IsExMove;
            public int ArmorStartTick;
            public int ArmorEndTick;
            public bool AntiAirInvulnerable;
            public int AntiAirStartTick;
            public int AntiAirEndTick;
            public int SecondActiveStartTick;
            public int SecondActiveEndTick;
            public int SecondHitDamage;
            public bool SpawnsProjectile;
            public float ProjectileSpeed;
            public int ProjectileLifetimeTicks;
            public Vector2 ProjectileSpawnOffset;
            public Vector2 ProjectileHitboxSize;
            public int SuperFreezeTicks;

            public int TotalTicks => Startup + Active + Recovery;
        }

        private const string BaseControllerPath = "Assets/UnDFight/Art/Animations/AC_Fighter.controller";
        private const string FighterRosterPath = "Assets/UnDFight/Data/FighterRoster.asset";
        private const string JamalFbxPath = "Assets/UnDFight/Art/Models/Jamal/Jamal.fbx";
        private const string TiagoFbxPath = "Assets/UnDFight/Art/Models/Tiago/Tiago.fbx";
        private const string JompsFbxPath = "Assets/UnDFight/Art/Models/Jomps/Jomps.fbx";
        private const string RochardFbxPath = "Assets/UnDFight/Art/Models/Rochard/Rochard.fbx";
        private const string IsaacFbxPath = "Assets/UnDFight/Art/Models/Isaac/Isaac.fbx";
        private const string EnomotoFbxPath = "Assets/UnDFight/Art/Models/Enomoto/Enomoto.fbx";
        private const string GabubuFbxPath = "Assets/UnDFight/Art/Models/Gabubu/Gabubu.fbx";
        private const string InganeisFbxPath = "Assets/UnDFight/Art/Models/Inganeis/Inganeis.fbx";
        private const string JamalOverridePath = "Assets/UnDFight/Art/Animations/AOC_Jamal.overrideController";
        private const string TiagoOverridePath = "Assets/UnDFight/Art/Animations/AOC_Tiago.overrideController";
        private const string JompsOverridePath = "Assets/UnDFight/Art/Animations/AOC_Jomps.overrideController";
        private const string RochardOverridePath = "Assets/UnDFight/Art/Animations/AOC_Rochard.overrideController";
        private const string IsaacOverridePath = "Assets/UnDFight/Art/Animations/AOC_Isaac.overrideController";
        private const string EnomotoOverridePath = "Assets/UnDFight/Art/Animations/AOC_Enomoto.overrideController";
        private const string GabubuOverridePath = "Assets/UnDFight/Art/Animations/AOC_Gabubu.overrideController";
        private const string InganeisOverridePath = "Assets/UnDFight/Art/Animations/AOC_Inganeis.overrideController";
        private const string JompsMatPath = "Assets/UnDFight/Art/Materials/Jomps_Mat.mat";
        private const string RochardMatPath = "Assets/UnDFight/Art/Materials/Rochard_Mat.mat";
        private const string IsaacMatPath = "Assets/UnDFight/Art/Materials/Isaac_Mat.mat";
        private const string EnomotoMatPath = "Assets/UnDFight/Art/Materials/Enomoto_Mat.mat";
        private const string GabubuMatPath = "Assets/UnDFight/Art/Materials/Gabubu_Mat.mat";
        private const string InganeisMatPath = "Assets/UnDFight/Art/Materials/Inganeis_Mat.mat";
        private const string JompsTextureFolder = "Assets/UnDFight/Art/Source/Jompes";
        private const string RochardTextureFolder = "Assets/UnDFight/Art/Source/Rochard";
        private const string IsaacTextureFolder = "Assets/UnDFight/Art/Source/Isaac";
        private const string EnomotoTextureFolder = "Assets/UnDFight/Art/Source/Enomoto";
        private const string GabubuTextureFolder = "Assets/UnDFight/Art/Source/Gabubu";
        private const string InganeisTextureFolder = "Assets/UnDFight/Art/Source/Ibaneis";
        private const string JamalPrefabPath = "Assets/UnDFight/Prefabs/Fighter_Jamal.prefab";
        private const string TiagoPrefabPath = "Assets/UnDFight/Prefabs/Fighter_Tiago.prefab";
        private const string JompsPrefabPath = "Assets/UnDFight/Prefabs/Fighter_Jomps.prefab";
        private const string RochardPrefabPath = "Assets/UnDFight/Prefabs/Fighter_Rochard.prefab";
        private const string IsaacPrefabPath = "Assets/UnDFight/Prefabs/Fighter_Isaac.prefab";
        private const string EnomotoPrefabPath = "Assets/UnDFight/Prefabs/Fighter_Enomoto.prefab";
        private const string GabubuPrefabPath = "Assets/UnDFight/Prefabs/Fighter_Gabubu.prefab";
        private const string InganeisPrefabPath = "Assets/UnDFight/Prefabs/Fighter_Inganeis.prefab";
        private const string JamalDataPath = "Assets/UnDFight/Data/FighterData_Jamal.asset";
        private const string TiagoDataPath = "Assets/UnDFight/Data/FighterData_Tiago.asset";
        private const string JompsDataPath = "Assets/UnDFight/Data/FighterData_Jomps.asset";
        private const string RochardDataPath = "Assets/UnDFight/Data/FighterData_Rochard.asset";
        private const string IsaacDataPath = "Assets/UnDFight/Data/FighterData_Isaac.asset";
        private const string EnomotoDataPath = "Assets/UnDFight/Data/FighterData_Enomoto.asset";
        private const string GabubuDataPath = "Assets/UnDFight/Data/FighterData_Gabubu.asset";
        private const string InganeisDataPath = "Assets/UnDFight/Data/FighterData_Inganeis.asset";
        private const string JamalVictoryFbxPath = "Assets/UnDFight/Art/Animations/Victory/Victory_Jamal_Macarena.fbx";
        private const string TiagoVictoryFbxPath = "Assets/UnDFight/Art/Animations/Victory/Victory_Tiago_ChickenDance.fbx";
        private const string JompsVictoryFbxPath = "Assets/UnDFight/Art/Animations/Victory/Victory_Jomps_MaraschinoStep.fbx";
        private const string RochardVictoryFbxPath = "Assets/UnDFight/Art/Animations/Victory/Victory_Rochard_HeadSpinning.fbx";
        private const string IsaacVictoryFbxPath = "Assets/UnDFight/Art/Animations/Victory/Victory_Isaac_SnakeHipHop.fbx";
        private const string EnomotoVictoryFbxPath = "Assets/UnDFight/Art/Animations/Victory/Victory_Enomoto_GangnamStyle.fbx";
        private const string GabubuVictoryFbxPath = "Assets/UnDFight/Art/Animations/Victory/Victory_Gabubu_Dancing.fbx";
        private const string InganeisVictoryFbxPath = "Assets/UnDFight/Art/Animations/Victory/Victory_Inganeis_Flair.fbx";

        private static readonly Dictionary<string, string> VictoryFbxByOverridePath = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { JamalOverridePath, JamalVictoryFbxPath },
            { TiagoOverridePath, TiagoVictoryFbxPath },
            { JompsOverridePath, JompsVictoryFbxPath },
            { RochardOverridePath, RochardVictoryFbxPath },
            { IsaacOverridePath, IsaacVictoryFbxPath },
            { EnomotoOverridePath, EnomotoVictoryFbxPath },
            { GabubuOverridePath, GabubuVictoryFbxPath },
            { InganeisOverridePath, InganeisVictoryFbxPath },
        };

        private static readonly HashSet<string> LoopClipNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "Idle",
            "WalkForward",
            "WalkBackward",
            "CrouchWalkForward",
            "CrouchWalkBackward"
        };

        private static readonly string[] RequiredClips =
        {
            "Idle", "WalkForward", "WalkBackward", "CrouchWalkForward", "CrouchWalkBackward",
            "DashForward", "DashBackward",
            "Jump", "Crouch", "BlockStand", "BlockCrouch",
            "LightPunch", "HeavyPunch", "LightKick", "HeavyKick",
            "ComboPunchFinisher", "ComboKickFinisher",
            "CrouchKick", "JumpAttack", "Throw", "RangedThrow", "Special",
            "HitReact", "HitReactHeavy", "KnockDown", "GetUp", "Victory", "Defeat", "Turn180"
        };

        public static MoveSpec[] GetWeightClassPresetSpecs(WeightClass weightClass)
        {
            return weightClass switch
            {
                WeightClass.Light => new[]
                {
                    new MoveSpec { Type = AttackType.LightPunch,         Startup = 5,  Active = 3, Recovery = 9,  Damage = 42,  Hitstun = 14, Blockstun = 9,  Hitstop = 5,  Knockback = 1.1f, Height = HitHeight.Mid,         CausesKnockdown = false, HitboxOffset = new Vector2(0.66f, 1.15f), HitboxSize = new Vector2(0.76f, 0.40f) },
                    new MoveSpec { Type = AttackType.HeavyPunch,         Startup = 8,  Active = 4, Recovery = 15, Damage = 92,  Hitstun = 19, Blockstun = 13, Hitstop = 8,  Knockback = 2.2f, Height = HitHeight.Mid,         CausesKnockdown = false, HitboxOffset = new Vector2(0.74f, 1.15f), HitboxSize = new Vector2(0.88f, 0.44f) },
                    new MoveSpec { Type = AttackType.LightKick,          Startup = 6,  Active = 3, Recovery = 11, Damage = 52,  Hitstun = 15, Blockstun = 10, Hitstop = 5,  Knockback = 1.4f, Height = HitHeight.Low,         CausesKnockdown = false, HitboxOffset = new Vector2(0.72f, 0.50f), HitboxSize = new Vector2(0.88f, 0.42f) },
                    new MoveSpec { Type = AttackType.HeavyKick,          Startup = 10, Active = 4, Recovery = 19, Damage = 112, Hitstun = 23, Blockstun = 15, Hitstop = 9,  Knockback = 2.9f, Height = HitHeight.High,        CausesKnockdown = true,  HitboxOffset = new Vector2(0.84f, 1.20f), HitboxSize = new Vector2(1.04f, 0.54f) },
                    new MoveSpec { Type = AttackType.ComboPunchFinisher, Startup = 8,  Active = 4, Recovery = 16, Damage = 104, Hitstun = 21, Blockstun = 14, Hitstop = 9,  Knockback = 2.6f, Height = HitHeight.Mid,         CausesKnockdown = false, HitboxOffset = new Vector2(0.78f, 1.16f), HitboxSize = new Vector2(0.96f, 0.50f), ChipDamage = 14, LungeSpeed = 2.8f },
                    new MoveSpec { Type = AttackType.ComboKickFinisher,  Startup = 9,  Active = 4, Recovery = 18, Damage = 118, Hitstun = 24, Blockstun = 15, Hitstop = 10, Knockback = 3.1f, Height = HitHeight.High,        CausesKnockdown = true,  HitboxOffset = new Vector2(0.86f, 1.18f), HitboxSize = new Vector2(1.08f, 0.56f), ChipDamage = 16, LungeSpeed = 3.0f },
                    new MoveSpec { Type = AttackType.CrouchKick,         Startup = 9,  Active = 4, Recovery = 17, Damage = 85,  Hitstun = 21, Blockstun = 14, Hitstop = 8,  Knockback = 2.4f, Height = HitHeight.Low,         CausesKnockdown = true,  HitboxOffset = new Vector2(0.86f, 0.34f), HitboxSize = new Vector2(1.10f, 0.42f) },
                    new MoveSpec { Type = AttackType.JumpAttack,         Startup = 5,  Active = 9, Recovery = 7,  Damage = 75,  Hitstun = 21, Blockstun = 14, Hitstop = 8,  Knockback = 1.6f, Height = HitHeight.Overhead,    CausesKnockdown = false, AirOnly = true, HitboxOffset = new Vector2(0.66f, 0.56f), HitboxSize = new Vector2(0.96f, 0.74f) },
                    new MoveSpec { Type = AttackType.Throw,              Startup = 6,  Active = 3, Recovery = 16, Damage = 110, Hitstun = 23, Blockstun = 12, Hitstop = 10, Knockback = 3.2f, Height = HitHeight.Unblockable, CausesKnockdown = true,  IsThrow = true, HitboxOffset = new Vector2(0.58f, 1.02f), HitboxSize = new Vector2(0.64f, 0.56f) },
                },
                WeightClass.Medium => new[]
                {
                    new MoveSpec { Type = AttackType.LightPunch,         Startup = 6,  Active = 3, Recovery = 11, Damage = 48,  Hitstun = 15, Blockstun = 10, Hitstop = 5,  Knockback = 1.3f, Height = HitHeight.Mid,         CausesKnockdown = false, HitboxOffset = new Vector2(0.68f, 1.18f), HitboxSize = new Vector2(0.78f, 0.42f) },
                    new MoveSpec { Type = AttackType.HeavyPunch,         Startup = 10, Active = 4, Recovery = 19, Damage = 108, Hitstun = 21, Blockstun = 14, Hitstop = 9,  Knockback = 2.7f, Height = HitHeight.Mid,         CausesKnockdown = false, HitboxOffset = new Vector2(0.76f, 1.18f), HitboxSize = new Vector2(0.92f, 0.46f) },
                    new MoveSpec { Type = AttackType.LightKick,          Startup = 7,  Active = 4, Recovery = 13, Damage = 62,  Hitstun = 17, Blockstun = 11, Hitstop = 6,  Knockback = 1.7f, Height = HitHeight.Low,         CausesKnockdown = false, HitboxOffset = new Vector2(0.74f, 0.52f), HitboxSize = new Vector2(0.92f, 0.44f) },
                    new MoveSpec { Type = AttackType.HeavyKick,          Startup = 12, Active = 5, Recovery = 22, Damage = 130, Hitstun = 25, Blockstun = 16, Hitstop = 10, Knockback = 3.5f, Height = HitHeight.High,        CausesKnockdown = true,  HitboxOffset = new Vector2(0.86f, 1.24f), HitboxSize = new Vector2(1.10f, 0.56f) },
                    new MoveSpec { Type = AttackType.ComboPunchFinisher, Startup = 9,  Active = 4, Recovery = 18, Damage = 120, Hitstun = 23, Blockstun = 15, Hitstop = 10, Knockback = 3.0f, Height = HitHeight.Mid,         CausesKnockdown = false, HitboxOffset = new Vector2(0.80f, 1.18f), HitboxSize = new Vector2(1.00f, 0.52f), ChipDamage = 16, LungeSpeed = 2.6f },
                    new MoveSpec { Type = AttackType.ComboKickFinisher,  Startup = 11, Active = 4, Recovery = 20, Damage = 138, Hitstun = 26, Blockstun = 16, Hitstop = 10, Knockback = 3.6f, Height = HitHeight.High,        CausesKnockdown = true,  HitboxOffset = new Vector2(0.88f, 1.20f), HitboxSize = new Vector2(1.12f, 0.58f), ChipDamage = 18, LungeSpeed = 2.8f },
                    new MoveSpec { Type = AttackType.CrouchKick,         Startup = 10, Active = 4, Recovery = 19, Damage = 95,  Hitstun = 23, Blockstun = 15, Hitstop = 9,  Knockback = 2.8f, Height = HitHeight.Low,         CausesKnockdown = true,  HitboxOffset = new Vector2(0.88f, 0.36f), HitboxSize = new Vector2(1.14f, 0.44f) },
                    new MoveSpec { Type = AttackType.JumpAttack,         Startup = 5,  Active = 9, Recovery = 7,  Damage = 85,  Hitstun = 21, Blockstun = 14, Hitstop = 8,  Knockback = 1.9f, Height = HitHeight.Overhead,    CausesKnockdown = false, AirOnly = true, HitboxOffset = new Vector2(0.68f, 0.58f), HitboxSize = new Vector2(0.98f, 0.76f) },
                    new MoveSpec { Type = AttackType.Throw,              Startup = 6,  Active = 3, Recovery = 16, Damage = 115, Hitstun = 23, Blockstun = 12, Hitstop = 10, Knockback = 3.5f, Height = HitHeight.Unblockable, CausesKnockdown = true,  IsThrow = true, HitboxOffset = new Vector2(0.58f, 1.02f), HitboxSize = new Vector2(0.64f, 0.56f) },
                },
                _ => new[]
                {
                    new MoveSpec { Type = AttackType.LightPunch,         Startup = 7,  Active = 4, Recovery = 13, Damage = 62,  Hitstun = 17, Blockstun = 12, Hitstop = 6,  Knockback = 1.9f, Height = HitHeight.Mid,         CausesKnockdown = false, HitboxOffset = new Vector2(0.68f, 1.18f), HitboxSize = new Vector2(0.78f, 0.42f) },
                    new MoveSpec { Type = AttackType.HeavyPunch,         Startup = 12, Active = 5, Recovery = 22, Damage = 140, Hitstun = 25, Blockstun = 17, Hitstop = 11, Knockback = 3.7f, Height = HitHeight.Mid,         CausesKnockdown = false, HitboxOffset = new Vector2(0.78f, 1.18f), HitboxSize = new Vector2(0.94f, 0.48f) },
                    new MoveSpec { Type = AttackType.LightKick,          Startup = 8,  Active = 4, Recovery = 15, Damage = 78,  Hitstun = 19, Blockstun = 13, Hitstop = 7,  Knockback = 2.3f, Height = HitHeight.Low,         CausesKnockdown = false, HitboxOffset = new Vector2(0.74f, 0.52f), HitboxSize = new Vector2(0.92f, 0.44f) },
                    new MoveSpec { Type = AttackType.HeavyKick,          Startup = 14, Active = 5, Recovery = 26, Damage = 165, Hitstun = 29, Blockstun = 19, Hitstop = 12, Knockback = 4.6f, Height = HitHeight.High,        CausesKnockdown = true,  HitboxOffset = new Vector2(0.88f, 1.24f), HitboxSize = new Vector2(1.12f, 0.56f) },
                    new MoveSpec { Type = AttackType.ComboPunchFinisher, Startup = 11, Active = 5, Recovery = 21, Damage = 152, Hitstun = 26, Blockstun = 17, Hitstop = 11, Knockback = 3.9f, Height = HitHeight.Mid,         CausesKnockdown = false, HitboxOffset = new Vector2(0.82f, 1.20f), HitboxSize = new Vector2(1.04f, 0.54f), ChipDamage = 20, LungeSpeed = 2.5f },
                    new MoveSpec { Type = AttackType.ComboKickFinisher,  Startup = 13, Active = 5, Recovery = 22, Damage = 172, Hitstun = 29, Blockstun = 19, Hitstop = 12, Knockback = 4.6f, Height = HitHeight.Mid,         CausesKnockdown = true,  HitboxOffset = new Vector2(0.90f, 1.18f), HitboxSize = new Vector2(1.14f, 0.58f), ChipDamage = 22, LungeSpeed = 2.6f },
                    new MoveSpec { Type = AttackType.CrouchKick,         Startup = 11, Active = 5, Recovery = 21, Damage = 110, Hitstun = 25, Blockstun = 16, Hitstop = 10, Knockback = 3.4f, Height = HitHeight.Low,         CausesKnockdown = true,  HitboxOffset = new Vector2(0.90f, 0.36f), HitboxSize = new Vector2(1.18f, 0.44f) },
                    new MoveSpec { Type = AttackType.JumpAttack,         Startup = 5,  Active = 9, Recovery = 7,  Damage = 98,  Hitstun = 21, Blockstun = 14, Hitstop = 9,  Knockback = 2.2f, Height = HitHeight.Overhead,    CausesKnockdown = false, AirOnly = true, HitboxOffset = new Vector2(0.70f, 0.60f), HitboxSize = new Vector2(1.02f, 0.78f) },
                    new MoveSpec { Type = AttackType.Throw,              Startup = 6,  Active = 3, Recovery = 16, Damage = 125, Hitstun = 23, Blockstun = 12, Hitstop = 10, Knockback = 4.0f, Height = HitHeight.Unblockable, CausesKnockdown = true,  IsThrow = true, HitboxOffset = new Vector2(0.58f, 1.02f), HitboxSize = new Vector2(0.64f, 0.56f) },
                }
            };
        }

        [MenuItem("UnDFight/Setup Fase 9 - Movesets & Overrides")]
        public static void ApplyPhase9SetupMenu()
        {
            string summary = ApplyPhase9Setup();
            Debug.Log("[FighterArchetypeSetupEditor] " + summary);
        }

        public static string ApplyPhase9Setup()
        {
            // 1. Reimport FBXs and configure exact 15 clips at 60fps without root motion
            ReimportAndConfigureFbxClips(JamalFbxPath, "Lucas_Armature|");
            ReimportAndConfigureFbxClips(TiagoFbxPath, "Tiago_Armature|");

            // 2. Ensure AC_Fighter attack exit transitions handle 13..40 tick attacks cleanly
            EnsureAttackExitTransitions(BaseControllerPath);

            // 3. Generate/update AnimatorOverrideControllers from FBX clips
            AnimatorOverrideController aocJamal = CreateOrUpdateOverrideController(JamalOverridePath, BaseControllerPath, JamalFbxPath);
            AnimatorOverrideController aocTiago = CreateOrUpdateOverrideController(TiagoOverridePath, BaseControllerPath, TiagoFbxPath);

            // 4. Bind override controllers to fighter prefabs
            AssignAnimatorControllerToPrefab(JamalPrefabPath, aocJamal);
            AssignAnimatorControllerToPrefab(TiagoPrefabPath, aocTiago);

            // 5. Generate fighter-specific MoveData assets using archetype + Special moveset
            CreateOrUpdateFighterData(
                JamalDataPath,
                "Jamal",
                FightingArchetype.HeavyBrawler,
                1.81f,
                95.0f,
                walkForwardSpeed: 3.7f,
                walkBackwardSpeed: 2.8f,
                jumpForce: 10.6f,
                fbxBakedHeightMeters: 1.81f);
            CreateOrUpdateFighterData(
                TiagoDataPath,
                "Tiago",
                FightingArchetype.StreetScrappy,
                1.78f,
                88.0f,
                walkForwardSpeed: 3.7f,
                walkBackwardSpeed: 2.8f,
                jumpForce: 10.6f,
                fbxBakedHeightMeters: 1.79f);

            MoveSpec[] jamalSpecs = BuildArchetypeMoveSpecs(WeightClass.Heavy, FightingArchetype.HeavyBrawler, "Jamal");
            MoveSpec[] tiagoSpecs = BuildArchetypeMoveSpecs(WeightClass.Medium, FightingArchetype.StreetScrappy, "Tiago");

            CreateOrUpdateFighterMoveset("Jamal", FightingArchetype.HeavyBrawler, JamalDataPath, jamalSpecs);
            CreateOrUpdateFighterMoveset("Tiago", FightingArchetype.StreetScrappy, TiagoDataPath, tiagoSpecs);
            SetPrebakedHeightFlag(JamalDataPath, true);
            SetPrebakedHeightFlag(TiagoDataPath, true);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            int jamalBones = CountMappedHumanBones(JamalFbxPath);
            int tiagoBones = CountMappedHumanBones(TiagoFbxPath);
            return $"Phase 9.1 Unity setup complete: Jamal ({jamalBones}/52 human bones, Heavy/HeavyBrawler) & Tiago ({tiagoBones}/52 human bones, Medium/StreetScrappy) updated cleanly.";
        }

        [MenuItem("UnDFight/Setup Fase 13.5 - Transição Crouch sem Levantar")]
        public static void ApplyPhase13_5SetupMenu()
        {
            string summary = ApplyPhase13_5Setup();
            Debug.Log("[FighterArchetypeSetupEditor] " + summary);
        }

        public static string ApplyPhase13_5Setup()
        {
            EnsureAttackExitTransitions(BaseControllerPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "Phase 13.5 complete: AC_Fighter.controller updated with AlreadyCrouched parameter and dual AnyState->Crouch transitions (offset=0f vs offset=0.25f).";
        }

        [MenuItem("UnDFight/Setup Fase 14.1 - Isaac, Enomoto & Gabubu (Elenco 7)")]
        public static void ApplyPhase14_1SetupMenu()
        {
            string summary = ApplyPhase14_1Setup();
            Debug.Log("[FighterArchetypeSetupEditor] " + summary);
        }

        [MenuItem("UnDFight/Setup Fase 11 - Pés no Chão & Especiais")]
        public static void ApplyPhase11SetupMenu()
        {
            string summary = ApplyPhase14_1Setup();
            Debug.Log("[FighterArchetypeSetupEditor] " + summary);
        }

        [MenuItem("UnDFight/Setup Fase 10 - Jomps & Rochard")]
        public static void ApplyPhase10SetupMenu()
        {
            string summary = ApplyPhase14_1Setup();
            Debug.Log("[FighterArchetypeSetupEditor] " + summary);
        }

        public static string ApplyPhase10Setup()
        {
            return ApplyPhase14_1Setup();
        }

        public static string ApplyPhase14_1Setup()
        {
            ApplyPhase9Setup();

            SetupCompleteFighter(
                fighterName: "Jomps",
                archetype: FightingArchetype.TechnicalStriker,
                heightMeters: 1.65f,
                weightKg: 70.0f,
                walkForwardSpeed: 3.85f,
                walkBackwardSpeed: 2.95f,
                jumpForce: 10.7f,
                fbxPath: JompsFbxPath,
                expectedTakePrefix: "Jompes_Armature|",
                overridePath: JompsOverridePath,
                materialPath: JompsMatPath,
                textureFolder: JompsTextureFolder,
                prefabPath: JompsPrefabPath,
                fighterDataPath: JompsDataPath,
                fbxBakedHeightMeters: 1.65f);

            SetupCompleteFighter(
                fighterName: "Rochard",
                archetype: FightingArchetype.AgileStriker,
                heightMeters: 1.77f,
                weightKg: 60.0f,
                walkForwardSpeed: 4.00f,
                walkBackwardSpeed: 3.10f,
                jumpForce: 10.95f,
                fbxPath: RochardFbxPath,
                expectedTakePrefix: "Rochard_Armature|",
                overridePath: RochardOverridePath,
                materialPath: RochardMatPath,
                textureFolder: RochardTextureFolder,
                prefabPath: RochardPrefabPath,
                fighterDataPath: RochardDataPath,
                fbxBakedHeightMeters: 1.75f);

            SetupCompleteFighter(
                fighterName: "Isaac",
                archetype: FightingArchetype.AgileStriker,
                heightMeters: 1.70f,
                weightKg: 72.0f,
                walkForwardSpeed: 3.95f,
                walkBackwardSpeed: 3.05f,
                jumpForce: 10.85f,
                fbxPath: IsaacFbxPath,
                expectedTakePrefix: "Isaac_Armature|",
                overridePath: IsaacOverridePath,
                materialPath: IsaacMatPath,
                textureFolder: IsaacTextureFolder,
                prefabPath: IsaacPrefabPath,
                fighterDataPath: IsaacDataPath,
                fbxBakedHeightMeters: 1.73f);

            SetupCompleteFighter(
                fighterName: "Enomoto",
                archetype: FightingArchetype.TechnicalStriker,
                heightMeters: 1.78f,
                weightKg: 81.0f,
                walkForwardSpeed: 3.80f,
                walkBackwardSpeed: 2.90f,
                jumpForce: 10.65f,
                fbxPath: EnomotoFbxPath,
                expectedTakePrefix: "Enomoto_Armature|",
                overridePath: EnomotoOverridePath,
                materialPath: EnomotoMatPath,
                textureFolder: EnomotoTextureFolder,
                prefabPath: EnomotoPrefabPath,
                fighterDataPath: EnomotoDataPath,
                fbxBakedHeightMeters: 1.77f);

            SetupCompleteFighter(
                fighterName: "Gabubu",
                archetype: FightingArchetype.StreetScrappy,
                heightMeters: 1.62f,
                weightKg: 67.0f,
                walkForwardSpeed: 3.90f,
                walkBackwardSpeed: 2.95f,
                jumpForce: 10.80f,
                fbxPath: GabubuFbxPath,
                expectedTakePrefix: "Gabubu_Armature|",
                overridePath: GabubuOverridePath,
                materialPath: GabubuMatPath,
                textureFolder: GabubuTextureFolder,
                prefabPath: GabubuPrefabPath,
                fighterDataPath: GabubuDataPath,
                fbxBakedHeightMeters: 1.62f);

            SetupCompleteFighter(
                fighterName: "Inganeis",
                archetype: FightingArchetype.BossExecutive,
                heightMeters: 1.70f,
                weightKg: 120.0f,
                walkForwardSpeed: 3.55f,
                walkBackwardSpeed: 2.70f,
                jumpForce: 10.50f,
                fbxPath: InganeisFbxPath,
                expectedTakePrefix: "Ibaneis_Armature|",
                overridePath: InganeisOverridePath,
                materialPath: InganeisMatPath,
                textureFolder: InganeisTextureFolder,
                prefabPath: InganeisPrefabPath,
                fighterDataPath: InganeisDataPath,
                maxHealth: 1100,
                isSecretBoss: true,
                unlockedByDefault: false,
                fbxBakedHeightMeters: 1.70f);

            UpdateFighterRoster(
                JamalDataPath,
                TiagoDataPath,
                JompsDataPath,
                RochardDataPath,
                IsaacDataPath,
                EnomotoDataPath,
                GabubuDataPath,
                InganeisDataPath);
            SerializeFightHudInScenes();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            int jamalBones = CountMappedHumanBones(JamalFbxPath);
            int tiagoBones = CountMappedHumanBones(TiagoFbxPath);
            int jompsBones = CountMappedHumanBones(JompsFbxPath);
            int rochardBones = CountMappedHumanBones(RochardFbxPath);
            int isaacBones = CountMappedHumanBones(IsaacFbxPath);
            int enomotoBones = CountMappedHumanBones(EnomotoFbxPath);
            int gabubuBones = CountMappedHumanBones(GabubuFbxPath);
            int inganeisBones = CountMappedHumanBones(InganeisFbxPath);
            return $"Phase 14.2 setup complete: Jamal({jamalBones}), Tiago({tiagoBones}), Jomps({jompsBones}), Rochard({rochardBones}), Isaac({isaacBones}), Enomoto({enomotoBones}), Gabubu({gabubuBones}), Inganeis({inganeisBones}) [26 clips, heightFromFeet=false].";
        }

        [MenuItem("UnDFight/Setup Fase 17.4 - Atualizar Alturas e Pesos Reais")]
        public static void ApplyRealDimensionsSetupMenu()
        {
            string summary = ApplyRealDimensionsSetup();
            Debug.Log("[FighterArchetypeSetupEditor] " + summary);
        }

        public static string ApplyRealDimensionsSetup()
        {
            (string name, string dataPath, string prefabPath, float heightMeters, float weightKg, float fbxBakedHeightMeters)[] specs =
            {
                ("Jamal",   JamalDataPath,   JamalPrefabPath,   1.81f,  95.0f, 1.81f),
                ("Tiago",   TiagoDataPath,   TiagoPrefabPath,   1.78f,  88.0f, 1.79f),
                ("Jomps",  JompsDataPath,  JompsPrefabPath,  1.65f,  70.0f, 1.65f),
                ("Rochard", RochardDataPath, RochardPrefabPath, 1.77f,  60.0f, 1.75f),
                ("Isaac",   IsaacDataPath,   IsaacPrefabPath,   1.70f,  72.0f, 1.73f),
                ("Enomoto", EnomotoDataPath, EnomotoPrefabPath, 1.78f,  81.0f, 1.77f),
                ("Gabubu",  GabubuDataPath,  GabubuPrefabPath,  1.62f,  67.0f, 1.62f),
                ("Inganeis", InganeisDataPath, InganeisPrefabPath, 1.70f, 120.0f, 1.70f),
            };

            int updatedDataCount = 0;
            int updatedPrefabCount = 0;

            foreach (var spec in specs)
            {
                FighterData data = AssetDatabase.LoadAssetAtPath<FighterData>(spec.dataPath);
                if (data == null)
                {
                    throw new InvalidOperationException($"Missing FighterData asset at {spec.dataPath}");
                }

                data.heightMeters = spec.heightMeters;
                data.weightKg = spec.weightKg;
                data.fbxHeightPrebaked = true;
                data.fbxBakedHeightMeters = spec.fbxBakedHeightMeters;
                EditorUtility.SetDirty(data);
                updatedDataCount++;

                GameObject prefabRoot = PrefabUtility.LoadPrefabContents(spec.prefabPath);
                if (prefabRoot == null)
                {
                    throw new InvalidOperationException($"Missing Fighter prefab at {spec.prefabPath}");
                }

                try
                {
                    Vector3 syncedCenter = new Vector3(0f, data.heightMeters * 0.5f, 0f);

                    CapsuleCollider hurtbox = prefabRoot.GetComponent<CapsuleCollider>();
                    if (hurtbox != null)
                    {
                        hurtbox.height = data.heightMeters;
                        hurtbox.center = syncedCenter;
                    }

                    FighterDebrisPusher pusher = prefabRoot.GetComponentInChildren<FighterDebrisPusher>(true);
                    if (pusher != null)
                    {
                        CapsuleCollider pusherCol = pusher.GetComponent<CapsuleCollider>();
                        if (pusherCol != null)
                        {
                            pusherCol.height = data.heightMeters;
                            pusherCol.center = syncedCenter;
                        }
                    }

                    Transform visual = prefabRoot.transform.Find("Visual");
                    if (visual != null)
                    {
                        visual.localScale = Vector3.one;
                    }

                    PrefabUtility.SaveAsPrefabAsset(prefabRoot, spec.prefabPath);
                    updatedPrefabCount++;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(prefabRoot);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return $"Phase 17.4 complete: {updatedDataCount} FighterData assets and {updatedPrefabCount} fighter prefabs updated with real dimensions (Visual.localScale preserved at Vector3.one).";
        }

        [MenuItem("UnDFight/Setup Fase 18.1 - 3 Barras e Golpe Definitivo (8 Lutadores)")]
        public static void ApplyPhase18_1UltimateSetupMenu()
        {
            string summary = ApplyPhase18_1UltimateSetup();
            Debug.Log("[FighterArchetypeSetupEditor] " + summary);
        }

        [MenuItem("UnDFight/Setup Fase 18.3 - Atualizar Golpe Definitivo (8 Lutadores)")]
        public static void ApplyPhase18_3UltimateSetupMenu()
        {
            string summary = ApplyPhase18_1UltimateSetup();
            Debug.Log("[FighterArchetypeSetupEditor] " + summary);
        }

        [MenuItem("UnDFight/Setup Fase 18.5 - Reimportar 29 Animações (8 Lutadores)")]
        public static void ReimportAllEightFightersAnimationsOnlyMenu()
        {
            string summary = ReimportAllEightFightersAnimationsOnly();
            Debug.Log("[FighterArchetypeSetupEditor] " + summary);
        }

        /// <summary>
        /// Phase 18.5 safe reimport: reimports all 8 fighter FBXs with 52 Humanoid bones and 29 60fps clips
        /// (heightFromFeet=false, locked root transforms) and refreshes all 8 AnimatorOverrideControllers
        /// without touching FighterData_*, MoveData_* (RangedSpecial/Ultimate/ProjectileVisualPrefab), or prefab Visual.localScale.
        /// </summary>
        public static string ReimportAllEightFightersAnimationsOnly()
        {
            (string name, string fbxPath, string takePrefix, string overridePath)[] fighters =
            {
                ("Jamal",   JamalFbxPath,   "Lucas_Armature|",   JamalOverridePath),
                ("Tiago",   TiagoFbxPath,   "Tiago_Armature|",   TiagoOverridePath),
                ("Jomps",  JompsFbxPath,  "Jompes_Armature|",  JompsOverridePath),
                ("Rochard", RochardFbxPath, "Rochard_Armature|", RochardOverridePath),
                ("Isaac",   IsaacFbxPath,   "Isaac_Armature|",   IsaacOverridePath),
                ("Enomoto", EnomotoFbxPath, "Enomoto_Armature|", EnomotoOverridePath),
                ("Gabubu",  GabubuFbxPath,  "Gabubu_Armature|",  GabubuOverridePath),
                ("Inganeis", InganeisFbxPath, "Ibaneis_Armature|", InganeisOverridePath),
            };

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var counts = new List<string>(fighters.Length);
            foreach (var (name, fbxPath, takePrefix, overridePath) in fighters)
            {
                ReimportAndConfigureFbxClips(fbxPath, takePrefix);
                CreateOrUpdateOverrideController(overridePath, BaseControllerPath, fbxPath);
                int bones = CountMappedHumanBones(fbxPath);
                counts.Add($"{name}({bones})");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return $"Phase 18.5 animations-only reimport complete ({RequiredClips.Length} clips @ 60fps, heightFromFeet=false): {string.Join(", ", counts)}.";
        }

        [MenuItem("UnDFight/Setup Fase 18.6 - Crossfades & Novos Estados do Animator")]
        public static void ApplyPhase18_6SetupMenu()
        {
            string summary = ApplyPhase18_6Setup();
            Debug.Log("[FighterArchetypeSetupEditor] " + summary);
        }

        /// <summary>
        /// Phase 18.6 safe Animator setup: updates AC_Fighter.controller with surgical crossfades,
        /// BlockCrouch / RangedThrow / HitReactHeavy states, IsCrouchBlocking / IsHeavyHitReact parameters,
        /// and refreshes all 8 AnimatorOverrideControllers without touching FighterData_*, MoveData_*, or prefabs.
        /// </summary>
        public static string ApplyPhase18_6Setup()
        {
            EnsureAttackExitTransitions(BaseControllerPath);

            (string name, string fbxPath, string overridePath)[] fighters =
            {
                ("Jamal",   JamalFbxPath,   JamalOverridePath),
                ("Tiago",   TiagoFbxPath,   TiagoOverridePath),
                ("Jomps",  JompsFbxPath,  JompsOverridePath),
                ("Rochard", RochardFbxPath, RochardOverridePath),
                ("Isaac",   IsaacFbxPath,   IsaacOverridePath),
                ("Enomoto", EnomotoFbxPath, EnomotoOverridePath),
                ("Gabubu",  GabubuFbxPath,  GabubuOverridePath),
                ("Inganeis", InganeisFbxPath, InganeisOverridePath),
            };

            var updated = new List<string>(fighters.Length);
            foreach (var (name, fbxPath, overridePath) in fighters)
            {
                AnimatorOverrideController aoc = CreateOrUpdateOverrideController(overridePath, BaseControllerPath, fbxPath);
                updated.Add($"{name}({aoc.overridesCount})");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return $"Phase 18.6 complete: AC_Fighter.controller updated with surgical crossfades & BlockCrouch/RangedThrow/HitReactHeavy states; 8 AOCs refreshed: {string.Join(", ", updated)}.";
        }

        [MenuItem("UnDFight/Setup Fase 20.3 - Dancas de Vitoria (Mixamo)")]
        public static void ApplyPhase20_3VictoryDancesSetupMenu()
        {
            string summary = ApplyPhase20_3VictoryDancesSetup();
            Debug.Log("[UnDFight] " + summary);
        }

        /// <summary>
        /// Phase 20.3: Configures all 8 Mixamo Victory dance FBX files as Humanoid looping clips
        /// with Bake Into Pose (rotation/Y/XZ) and binds them to each fighter's AnimatorOverrideController.
        /// </summary>
        public static string ApplyPhase20_3VictoryDancesSetup()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            (string name, string fbxPath, string overridePath, string victoryFbxPath)[] fighters =
            {
                ("Jamal",    JamalFbxPath,    JamalOverridePath,    JamalVictoryFbxPath),
                ("Tiago",    TiagoFbxPath,    TiagoOverridePath,    TiagoVictoryFbxPath),
                ("Jomps",    JompsFbxPath,    JompsOverridePath,    JompsVictoryFbxPath),
                ("Rochard",  RochardFbxPath,  RochardOverridePath,  RochardVictoryFbxPath),
                ("Isaac",    IsaacFbxPath,    IsaacOverridePath,    IsaacVictoryFbxPath),
                ("Enomoto",  EnomotoFbxPath,  EnomotoOverridePath,  EnomotoVictoryFbxPath),
                ("Gabubu",   GabubuFbxPath,   GabubuOverridePath,   GabubuVictoryFbxPath),
                ("Inganeis", InganeisFbxPath, InganeisOverridePath, InganeisVictoryFbxPath),
            };

            var details = new List<string>(fighters.Length);
            foreach (var (name, fbxPath, overridePath, victoryFbxPath) in fighters)
            {
                AnimationClip victoryClip = ConfigureMixamoVictoryClip(victoryFbxPath);
                CreateOrUpdateOverrideController(overridePath, BaseControllerPath, fbxPath);
                string fbxFile = Path.GetFileName(victoryFbxPath);
                details.Add($"{name}={fbxFile} ({victoryClip.length:F2}s, loop={victoryClip.isLooping})");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return $"Phase 20.3 complete: 8 Mixamo Victory dances configured & bound to AOCs: {string.Join(" | ", details)}.";
        }

        public static AnimationClip ConfigureMixamoVictoryClip(string victoryFbxPath)
        {
            ModelImporter importer = AssetImporter.GetAtPath(victoryFbxPath) as ModelImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"ModelImporter not found for Mixamo Victory FBX at '{victoryFbxPath}'.");
            }

            // Step 1: Import FBX without animations or avatar to inspect whether the FBX carries a true Rest T-Pose
            // instead of baking Frame 0 of the dance into HumanDescription.skeleton.
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.SaveAndReimport();

            GameObject fbxRoot = AssetDatabase.LoadAssetAtPath<GameObject>(victoryFbxPath);
            if (fbxRoot == null)
            {
                throw new InvalidOperationException($"FBX root GameObject not found at '{victoryFbxPath}'.");
            }

            HumanDescription tPoseDesc;
            bool nativeTPoseValid = IsMixamoHierarchyInCanonicalTPose(fbxRoot.transform, out string tPoseCheckReason);
            if (nativeTPoseValid)
            {
                tPoseDesc = BuildMixamoCanonicalHumanDescription(fbxRoot.transform);
                Debug.Log($"[UnDFight] Mixamo Victory '{Path.GetFileName(victoryFbxPath)}': native Rest T-Pose verified.");
            }
            else
            {
                // Step 2 (Critical fallback): Mixamo 'Without Skin' FBXs often embed Frame 0 in bone transforms
                // even when importAnimation=false. Clone in memory, enforce canonical T-Pose mathematically, and
                // extract HumanDescription.skeleton from the canonical T-Pose hierarchy.
                GameObject tempClone = UnityEngine.Object.Instantiate(fbxRoot);
                try
                {
                    tempClone.name = fbxRoot.name;
                    EnforceMixamoCanonicalTPose(tempClone.transform);
                    if (!IsMixamoHierarchyInCanonicalTPose(tempClone.transform, out string postFixReason))
                    {
                        throw new InvalidOperationException(
                            $"Canonical T-Pose enforcement failed for '{victoryFbxPath}': {postFixReason}");
                    }
                    tPoseDesc = BuildMixamoCanonicalHumanDescription(tempClone.transform);
                    Debug.Log($"[UnDFight] Mixamo Victory '{Path.GetFileName(victoryFbxPath)}': enforced canonical T-Pose (raw check: {tPoseCheckReason}).");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(tempClone);
                }
            }

            // Step 3: Re-enable animation import + Humanoid Avatar with the verified T-Pose HumanDescription.
            importer = AssetImporter.GetAtPath(victoryFbxPath) as ModelImporter ?? importer;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = true;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.humanDescription = tPoseDesc;
            importer.SaveAndReimport();

            // Validate Humanoid Avatar generated from canonical T-Pose X Bot
            Avatar avatar = null;
            foreach (UnityEngine.Object obj in AssetDatabase.LoadAllAssetsAtPath(victoryFbxPath))
            {
                if (obj is Avatar av)
                {
                    avatar = av;
                    break;
                }
            }

            if (avatar == null || !avatar.isValid || !avatar.isHuman)
            {
                throw new InvalidOperationException($"Invalid or non-Humanoid Avatar in Mixamo Victory FBX '{victoryFbxPath}'.");
            }

            importer = AssetImporter.GetAtPath(victoryFbxPath) as ModelImporter ?? importer;
            ModelImporterClipAnimation[] sourceClips = importer.defaultClipAnimations;
            if (sourceClips == null || sourceClips.Length == 0)
            {
                sourceClips = importer.clipAnimations;
            }

            ModelImporterClipAnimation primaryTake = null;
            if (sourceClips != null)
            {
                for (int i = 0; i < sourceClips.Length; i++)
                {
                    ModelImporterClipAnimation candidate = sourceClips[i];
                    if (candidate == null)
                    {
                        continue;
                    }
                    if (!string.IsNullOrEmpty(candidate.name) &&
                        candidate.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    primaryTake = candidate;
                    break;
                }
            }

            if (primaryTake == null)
            {
                throw new InvalidOperationException($"No animation take found in Mixamo Victory FBX '{victoryFbxPath}'.");
            }

            var configured = new ModelImporterClipAnimation
            {
                name = "Victory",
                takeName = primaryTake.takeName,
                firstFrame = primaryTake.firstFrame,
                lastFrame = primaryTake.lastFrame,
                loop = true,
                loopTime = true,
                loopPose = false,
                lockRootRotation = true,
                lockRootHeightY = true,
                lockRootPositionXZ = true,
                keepOriginalOrientation = true,
                keepOriginalPositionY = true,
                keepOriginalPositionXZ = true,
                heightFromFeet = false,
            };

            importer.humanDescription = tPoseDesc;
            importer.clipAnimations = new[] { configured };
            importer.SaveAndReimport();

            AnimationClip clip = LoadMixamoVictoryClip(victoryFbxPath);
            if (clip == null)
            {
                throw new InvalidOperationException($"Configured 'Victory' AnimationClip missing after reimport of '{victoryFbxPath}'.");
            }

            return clip;
        }

        private static Dictionary<string, Transform> CollectBoneMapByName(Transform root)
        {
            var map = new Dictionary<string, Transform>(StringComparer.Ordinal);
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (!map.ContainsKey(t.name))
                {
                    map.Add(t.name, t);
                }
            }
            return map;
        }

        private static bool IsMixamoHierarchyInCanonicalTPose(Transform root, out string reason)
        {
            var bones = CollectBoneMapByName(root);
            string[] required =
            {
                "mixamorig:Hips", "mixamorig:Spine", "mixamorig:Spine1", "mixamorig:Spine2",
                "mixamorig:Neck", "mixamorig:Head",
                "mixamorig:LeftShoulder", "mixamorig:LeftArm", "mixamorig:LeftForeArm", "mixamorig:LeftHand",
                "mixamorig:RightShoulder", "mixamorig:RightArm", "mixamorig:RightForeArm", "mixamorig:RightHand",
                "mixamorig:LeftUpLeg", "mixamorig:LeftLeg", "mixamorig:LeftFoot",
                "mixamorig:RightUpLeg", "mixamorig:RightLeg", "mixamorig:RightFoot"
            };
            foreach (string boneName in required)
            {
                if (!bones.ContainsKey(boneName))
                {
                    reason = $"missing bone '{boneName}'";
                    return false;
                }
            }

            Transform hips = bones["mixamorig:Hips"];
            Transform head = bones["mixamorig:Head"];
            Transform leftArm = bones["mixamorig:LeftArm"];
            Transform leftForeArm = bones["mixamorig:LeftForeArm"];
            Transform leftHand = bones["mixamorig:LeftHand"];
            Transform rightArm = bones["mixamorig:RightArm"];
            Transform rightForeArm = bones["mixamorig:RightForeArm"];
            Transform rightHand = bones["mixamorig:RightHand"];
            Transform leftLeg = bones["mixamorig:LeftLeg"];
            Transform rightLeg = bones["mixamorig:RightLeg"];

            if (hips.position.y < 0.78f)
            {
                reason = $"Hips.y={hips.position.y:F3}m (<0.78m)";
                return false;
            }
            if (Quaternion.Angle(hips.rotation, Quaternion.identity) > 10f)
            {
                reason = $"Hips tilt={Quaternion.Angle(hips.rotation, Quaternion.identity):F1}deg";
                return false;
            }
            if (head.position.y - hips.position.y < 0.45f ||
                Mathf.Abs(head.position.x - hips.position.x) > 0.08f)
            {
                reason = $"Spine/Head not upright (Head={head.position}, Hips={hips.position})";
                return false;
            }

            float leftArmDy = Mathf.Abs(leftHand.position.y - leftArm.position.y);
            float rightArmDy = Mathf.Abs(rightHand.position.y - rightArm.position.y);
            float leftArmDz = Mathf.Abs(leftHand.position.z - leftArm.position.z);
            float rightArmDz = Mathf.Abs(rightHand.position.z - rightArm.position.z);
            if (leftArmDy >= 0.08f || rightArmDy >= 0.08f || leftArmDz >= 0.08f || rightArmDz >= 0.08f)
            {
                reason = $"Arms not horizontal (L dy={leftArmDy:F3},dz={leftArmDz:F3}; R dy={rightArmDy:F3},dz={rightArmDz:F3})";
                return false;
            }

            // On Mixamo X Bot facing +Z: Left arm extends toward -X, Right arm extends toward +X
            if (leftArm.position.x - leftHand.position.x < 0.35f || rightHand.position.x - rightArm.position.x < 0.35f)
            {
                reason = $"Arms not extended laterally (L dx={leftArm.position.x - leftHand.position.x:F3}, R dx={rightHand.position.x - rightArm.position.x:F3})";
                return false;
            }

            float leftArmAngle = Quaternion.Angle(leftArm.localRotation, Quaternion.identity);
            float rightArmAngle = Quaternion.Angle(rightArm.localRotation, Quaternion.identity);
            float leftForeArmAngle = Quaternion.Angle(leftForeArm.localRotation, Quaternion.identity);
            float rightForeArmAngle = Quaternion.Angle(rightForeArm.localRotation, Quaternion.identity);
            if (leftArmAngle > 12f || rightArmAngle > 12f || leftForeArmAngle > 12f || rightForeArmAngle > 12f)
            {
                reason = $"Arm local rotations non-zero (LA={leftArmAngle:F1}, RA={rightArmAngle:F1}, LFA={leftForeArmAngle:F1}, RFA={rightForeArmAngle:F1})";
                return false;
            }

            float leftLegAngle = Quaternion.Angle(leftLeg.localRotation, Quaternion.identity);
            float rightLegAngle = Quaternion.Angle(rightLeg.localRotation, Quaternion.identity);
            if (leftLegAngle > 12f || rightLegAngle > 12f)
            {
                reason = $"Knees bent (LL={leftLegAngle:F1}, RL={rightLegAngle:F1})";
                return false;
            }

            reason = "ok";
            return true;
        }

        private static void EnforceMixamoCanonicalTPose(Transform root)
        {
            root.position = Vector3.zero;
            root.rotation = Quaternion.identity;
            root.localScale = Vector3.one;

            var bones = CollectBoneMapByName(root);

            // Compute standing hips height from invariant bone lengths so inverted animations
            // (e.g. Head Spinning / Flair) still get a valid upright standing T-Pose.
            float standingHipsY = 1.025f;
            if (bones.TryGetValue("mixamorig:LeftUpLeg", out Transform leftUpLegRef) &&
                bones.TryGetValue("mixamorig:LeftLeg", out Transform leftLegRef) &&
                bones.TryGetValue("mixamorig:LeftFoot", out Transform leftFootRef))
            {
                float legSum = Mathf.Abs(leftUpLegRef.localPosition.y) +
                               leftLegRef.localPosition.magnitude +
                               leftFootRef.localPosition.magnitude + 0.068f;
                if (legSum > 0.80f && legSum < 1.30f)
                {
                    standingHipsY = legSum;
                }
            }

            if (bones.TryGetValue("mixamorig:Hips", out Transform hips))
            {
                hips.localPosition = new Vector3(0f, standingHipsY, 0f);
                hips.rotation = Quaternion.identity;
            }

            // Upright spine, neck, head (+Y up, +Z forward)
            string[] uprightChain =
            {
                "mixamorig:Spine", "mixamorig:Spine1", "mixamorig:Spine2",
                "mixamorig:Neck", "mixamorig:Head", "mixamorig:HeadTop_End"
            };
            foreach (string name in uprightChain)
            {
                if (bones.TryGetValue(name, out Transform t))
                {
                    t.localRotation = Quaternion.identity;
                }
            }

            // Right arm chain: bone axis +Y points to +X (character right), palm (+Z) points down (-Y)
            if (bones.TryGetValue("mixamorig:RightShoulder", out Transform rightShoulder))
            {
                rightShoulder.rotation = Quaternion.LookRotation(Vector3.down, Vector3.right);
            }
            string[] rightArmChain =
            {
                "mixamorig:RightArm", "mixamorig:RightForeArm", "mixamorig:RightHand"
            };
            foreach (string name in rightArmChain)
            {
                if (bones.TryGetValue(name, out Transform t))
                {
                    t.localRotation = Quaternion.identity;
                }
            }

            // Left arm chain: bone axis +Y points to -X (character left), palm (+Z) points down (-Y)
            if (bones.TryGetValue("mixamorig:LeftShoulder", out Transform leftShoulder))
            {
                leftShoulder.rotation = Quaternion.LookRotation(Vector3.down, Vector3.left);
            }
            string[] leftArmChain =
            {
                "mixamorig:LeftArm", "mixamorig:LeftForeArm", "mixamorig:LeftHand"
            };
            foreach (string name in leftArmChain)
            {
                if (bones.TryGetValue(name, out Transform t))
                {
                    t.localRotation = Quaternion.identity;
                }
            }

            // Reset finger joints to clean neutral T-Pose extensions
            foreach (var kv in bones)
            {
                if (kv.Key.StartsWith("mixamorig:LeftHand", StringComparison.Ordinal) ||
                    kv.Key.StartsWith("mixamorig:RightHand", StringComparison.Ordinal))
                {
                    if (!string.Equals(kv.Key, "mixamorig:LeftHand", StringComparison.Ordinal) &&
                        !string.Equals(kv.Key, "mixamorig:RightHand", StringComparison.Ordinal))
                    {
                        kv.Value.localRotation = Quaternion.identity;
                    }
                }
            }

            // Legs straight down (-Y) with +Z forward; feet angled forward toward +Z
            Quaternion legDownWorld = Quaternion.LookRotation(Vector3.forward, Vector3.down);
            foreach (string side in new[] { "Left", "Right" })
            {
                if (bones.TryGetValue($"mixamorig:{side}UpLeg", out Transform upLeg))
                {
                    upLeg.rotation = legDownWorld;
                }
                if (bones.TryGetValue($"mixamorig:{side}Leg", out Transform leg))
                {
                    leg.localRotation = Quaternion.identity;
                }
                if (bones.TryGetValue($"mixamorig:{side}Foot", out Transform foot))
                {
                    foot.localRotation = Quaternion.Euler(60f, 0f, 0f);
                }
                if (bones.TryGetValue($"mixamorig:{side}ToeBase", out Transform toeBase))
                {
                    toeBase.localRotation = Quaternion.Euler(30f, 0f, 0f);
                }
                if (bones.TryGetValue($"mixamorig:{side}Toe_End", out Transform toeEnd))
                {
                    toeEnd.localRotation = Quaternion.identity;
                }
            }
        }

        private static readonly (string HumanName, string MixamoBoneName)[] MixamoHumanoidBoneMap =
        {
            ("Hips", "mixamorig:Hips"),
            ("Spine", "mixamorig:Spine"),
            ("Chest", "mixamorig:Spine1"),
            ("UpperChest", "mixamorig:Spine2"),
            ("Neck", "mixamorig:Neck"),
            ("Head", "mixamorig:Head"),
            ("LeftShoulder", "mixamorig:LeftShoulder"),
            ("RightShoulder", "mixamorig:RightShoulder"),
            ("LeftUpperArm", "mixamorig:LeftArm"),
            ("RightUpperArm", "mixamorig:RightArm"),
            ("LeftLowerArm", "mixamorig:LeftForeArm"),
            ("RightLowerArm", "mixamorig:RightForeArm"),
            ("LeftHand", "mixamorig:LeftHand"),
            ("RightHand", "mixamorig:RightHand"),
            ("LeftUpperLeg", "mixamorig:LeftUpLeg"),
            ("RightUpperLeg", "mixamorig:RightUpLeg"),
            ("LeftLowerLeg", "mixamorig:LeftLeg"),
            ("RightLowerLeg", "mixamorig:RightLeg"),
            ("LeftFoot", "mixamorig:LeftFoot"),
            ("RightFoot", "mixamorig:RightFoot"),
            ("LeftToes", "mixamorig:LeftToeBase"),
            ("RightToes", "mixamorig:RightToeBase"),
            ("Left Thumb Proximal", "mixamorig:LeftHandThumb1"),
            ("Left Thumb Intermediate", "mixamorig:LeftHandThumb2"),
            ("Left Thumb Distal", "mixamorig:LeftHandThumb3"),
            ("Left Index Proximal", "mixamorig:LeftHandIndex1"),
            ("Left Index Intermediate", "mixamorig:LeftHandIndex2"),
            ("Left Index Distal", "mixamorig:LeftHandIndex3"),
            ("Left Middle Proximal", "mixamorig:LeftHandMiddle1"),
            ("Left Middle Intermediate", "mixamorig:LeftHandMiddle2"),
            ("Left Middle Distal", "mixamorig:LeftHandMiddle3"),
            ("Left Ring Proximal", "mixamorig:LeftHandRing1"),
            ("Left Ring Intermediate", "mixamorig:LeftHandRing2"),
            ("Left Ring Distal", "mixamorig:LeftHandRing3"),
            ("Left Little Proximal", "mixamorig:LeftHandPinky1"),
            ("Left Little Intermediate", "mixamorig:LeftHandPinky2"),
            ("Left Little Distal", "mixamorig:LeftHandPinky3"),
            ("Right Thumb Proximal", "mixamorig:RightHandThumb1"),
            ("Right Thumb Intermediate", "mixamorig:RightHandThumb2"),
            ("Right Thumb Distal", "mixamorig:RightHandThumb3"),
            ("Right Index Proximal", "mixamorig:RightHandIndex1"),
            ("Right Index Intermediate", "mixamorig:RightHandIndex2"),
            ("Right Index Distal", "mixamorig:RightHandIndex3"),
            ("Right Middle Proximal", "mixamorig:RightHandMiddle1"),
            ("Right Middle Intermediate", "mixamorig:RightHandMiddle2"),
            ("Right Middle Distal", "mixamorig:RightHandMiddle3"),
            ("Right Ring Proximal", "mixamorig:RightHandRing1"),
            ("Right Ring Intermediate", "mixamorig:RightHandRing2"),
            ("Right Ring Distal", "mixamorig:RightHandRing3"),
            ("Right Little Proximal", "mixamorig:RightHandPinky1"),
            ("Right Little Intermediate", "mixamorig:RightHandPinky2"),
            ("Right Little Distal", "mixamorig:RightHandPinky3"),
        };

        private static HumanDescription BuildMixamoCanonicalHumanDescription(Transform root)
        {
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            var availableNames = new HashSet<string>(StringComparer.Ordinal);
            var skeletonList = new List<SkeletonBone>(transforms.Length);

            foreach (Transform t in transforms)
            {
                availableNames.Add(t.name);
                skeletonList.Add(new SkeletonBone
                {
                    name = t.name,
                    position = t.localPosition,
                    rotation = t.localRotation,
                    scale = t.localScale
                });
            }

            var humanList = new List<HumanBone>(MixamoHumanoidBoneMap.Length);
            foreach (var (humanName, mixamoBoneName) in MixamoHumanoidBoneMap)
            {
                if (!availableNames.Contains(mixamoBoneName))
                {
                    continue;
                }

                humanList.Add(new HumanBone
                {
                    humanName = humanName,
                    boneName = mixamoBoneName,
                    limit = new HumanLimit { useDefaultValues = true }
                });
            }

            if (humanList.Count < 22)
            {
                throw new InvalidOperationException(
                    $"Expected at least 22 Mixamo Humanoid bones under '{root.name}', found {humanList.Count}.");
            }

            return new HumanDescription
            {
                human = humanList.ToArray(),
                skeleton = skeletonList.ToArray(),
                upperArmTwist = 0.5f,
                lowerArmTwist = 0.5f,
                upperLegTwist = 0.5f,
                lowerLegTwist = 0.5f,
                armStretch = 0f,
                legStretch = 0f,
                feetSpacing = 0f,
                hasTranslationDoF = false
            };
        }

        private static AnimationClip LoadMixamoVictoryClip(string victoryFbxPath)
        {
            if (string.IsNullOrEmpty(victoryFbxPath))
            {
                return null;
            }

            AnimationClip fallback = null;
            foreach (UnityEngine.Object obj in AssetDatabase.LoadAllAssetsAtPath(victoryFbxPath))
            {
                if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__", StringComparison.Ordinal))
                {
                    if (string.Equals(clip.name, "Victory", StringComparison.Ordinal))
                    {
                        return clip;
                    }
                    fallback ??= clip;
                }
            }
            return fallback;
        }

        public static string ApplyPhase18_1UltimateSetup()
        {
            EnsureAttackExitTransitions(BaseControllerPath);

            (string fighterName, string dataPath)[] roster =
            {
                ("Jamal",   JamalDataPath),
                ("Tiago",   TiagoDataPath),
                ("Jomps",  JompsDataPath),
                ("Rochard", RochardDataPath),
                ("Isaac",   IsaacDataPath),
                ("Enomoto", EnomotoDataPath),
                ("Gabubu",  GabubuDataPath),
                ("Inganeis", InganeisDataPath),
            };

            int configuredCount = 0;
            foreach (var (fighterName, dataPath) in roster)
            {
                FighterData data = AssetDatabase.LoadAssetAtPath<FighterData>(dataPath);
                if (data == null)
                {
                    throw new InvalidOperationException($"Missing FighterData asset at {dataPath}");
                }

                CreateOrUpdateFighterUltimate(fighterName, data);
                configuredCount++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return $"Phase 18.1 complete: AC_Fighter.controller updated for AttackType.Ultimate and {configuredCount} fighters configured with UltimateStarter + 4-step deterministic UltimateMoveDefinition.";
        }

        public static int CountMappedHumanBones(string fbxPath)
        {
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            return importer != null && importer.humanDescription.human != null
                ? importer.humanDescription.human.Length
                : 0;
        }

        private static HumanDescription BuildFullHumanoidDescription(GameObject fbxRoot, HumanDescription existing)
        {
            var transforms = fbxRoot.GetComponentsInChildren<Transform>(true);
            var availableNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (Transform t in transforms)
            {
                availableNames.Add(t.name);
            }

            var humanList = new List<HumanBone>(52);
            foreach (string traitBoneName in HumanTrait.BoneName)
            {
                string rigBoneName = traitBoneName.Replace(" ", string.Empty);
                if (!availableNames.Contains(rigBoneName))
                {
                    continue;
                }

                bool isFinger = traitBoneName.Contains("Thumb", StringComparison.Ordinal) ||
                                traitBoneName.Contains("Index", StringComparison.Ordinal) ||
                                traitBoneName.Contains("Middle", StringComparison.Ordinal) ||
                                traitBoneName.Contains("Ring", StringComparison.Ordinal) ||
                                traitBoneName.Contains("Little", StringComparison.Ordinal);

                // Symmetric [-125, +125] bounds around T-pose zero avoid -45/-50 default clamping regardless of bone roll
                HumanLimit boneLimit = isFinger
                    ? new HumanLimit
                    {
                        useDefaultValues = false,
                        min = new Vector3(-90f, -60f, -125f),
                        max = new Vector3(90f, 60f, 125f),
                        center = Vector3.zero,
                        axisLength = 0f
                    }
                    : new HumanLimit { useDefaultValues = true };

                humanList.Add(new HumanBone
                {
                    humanName = traitBoneName,
                    boneName = rigBoneName,
                    limit = boneLimit
                });
            }

            HumanDescription desc = existing;
            desc.human = humanList.ToArray();
            if (desc.skeleton == null || desc.skeleton.Length == 0)
            {
                var skeletonList = new List<SkeletonBone>(transforms.Length);
                foreach (Transform t in transforms)
                {
                    skeletonList.Add(new SkeletonBone
                    {
                        name = t.name,
                        position = t.localPosition,
                        rotation = t.localRotation,
                        scale = t.localScale
                    });
                }
                desc.skeleton = skeletonList.ToArray();
            }

            desc.upperArmTwist = 0.5f;
            desc.lowerArmTwist = 0.5f;
            desc.upperLegTwist = 0.5f;
            desc.lowerLegTwist = 0.5f;
            desc.armStretch = 0.05f;
            desc.legStretch = 0.05f;
            desc.feetSpacing = 0.0f;
            desc.hasTranslationDoF = false;
            return desc;
        }

        public static void ReimportAndConfigureFbxClips(string fbxPath, string expectedTakePrefix)
        {
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                System.Threading.Thread.Sleep(100);
                importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            }
            if (importer == null)
            {
                throw new InvalidOperationException($"ModelImporter not found at {fbxPath}");
            }

            // Step 1: Import FBX without animations/avatar so Unity exposes the pure Rest T-Pose hierarchy
            // instead of baking alphabetical Take #0 (e.g., BlockCrouch) onto fbxRoot transforms.
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.SaveAndReimport();

            var fbxRoot = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbxRoot == null)
            {
                System.Threading.Thread.Sleep(100);
                importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter ?? importer;
                importer.SaveAndReimport();
                fbxRoot = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            }
            if (fbxRoot == null)
            {
                throw new InvalidOperationException($"FBX root GameObject not found at {fbxPath}");
            }

            Transform hipsTransform = null;
            foreach (Transform t in fbxRoot.GetComponentsInChildren<Transform>(true))
            {
                if (string.Equals(t.name, "Hips", StringComparison.Ordinal))
                {
                    hipsTransform = t;
                    break;
                }
            }
            if (hipsTransform == null)
            {
                throw new InvalidOperationException($"Transform 'Hips' not found in Rest T-Pose FBX at {fbxPath}");
            }
            if (hipsTransform.position.y < 0.78f)
            {
                throw new InvalidOperationException(
                    $"Rest T-Pose sanity check failed for {fbxPath}: Hips.position.y = {hipsTransform.position.y:F4}m (< 0.78m). " +
                    "FBX hierarchy must be in un-animated Rest T-Pose before building HumanDescription.");
            }

            HumanDescription fullDesc = BuildFullHumanoidDescription(fbxRoot, new HumanDescription());
            if (fullDesc.human.Length != 52)
            {
                throw new InvalidOperationException($"Expected 52 mapped Humanoid bones in {fbxPath}, got {fullDesc.human.Length}");
            }

            // Step 2: Re-enable animation import + Humanoid Avatar using the captured Rest T-Pose and configure all 29 clips.
            importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter ?? importer;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = true;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.humanDescription = fullDesc;

            ModelImporterClipAnimation[] defaults = importer.defaultClipAnimations;
            if (defaults == null || defaults.Length < RequiredClips.Length)
            {
                importer.SaveAndReimport();
                importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter ?? importer;
                defaults = importer.defaultClipAnimations;
            }
            var configured = new List<ModelImporterClipAnimation>();

            foreach (string clipName in RequiredClips)
            {
                ModelImporterClipAnimation match = null;
                foreach (ModelImporterClipAnimation def in defaults)
                {
                    string stripped = def.takeName.StartsWith(expectedTakePrefix, StringComparison.Ordinal)
                        ? def.takeName.Substring(expectedTakePrefix.Length)
                        : def.takeName;
                    if (string.Equals(stripped, clipName, StringComparison.Ordinal) ||
                        string.Equals(def.name, clipName, StringComparison.Ordinal))
                    {
                        match = def;
                        break;
                    }
                }

                if (match == null)
                {
                    throw new InvalidOperationException($"Missing animation take '{clipName}' in {fbxPath}");
                }

                bool shouldLoop = LoopClipNames.Contains(clipName);
                match.name = clipName;
                match.loop = shouldLoop;
                match.loopTime = shouldLoop;
                match.loopPose = shouldLoop;
                match.lockRootRotation = true;
                match.lockRootHeightY = true;
                match.lockRootPositionXZ = true;
                match.keepOriginalOrientation = true;
                match.keepOriginalPositionY = true;
                match.keepOriginalPositionXZ = true;
                match.heightFromFeet = false;
                configured.Add(match);
            }

            importer.clipAnimations = configured.ToArray();
            importer.SaveAndReimport();
        }

        public static void EnsureAttackExitTransitions(string controllerPath)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null || controller.layers.Length == 0)
            {
                throw new InvalidOperationException($"AnimatorController not found at {controllerPath}");
            }

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState idleState = FindState(sm, "Idle");
            if (idleState == null)
            {
                throw new InvalidOperationException("Idle state not found in AC_Fighter.controller");
            }

            AnimatorState specialState = EnsureAnimatorStateFromBaseFbx(sm, "Special", new Vector3(480f, 260f, 0f));
            AnimatorState crouchKickState = EnsureAnimatorStateFromBaseFbx(sm, "CrouchKick", new Vector3(480f, 320f, 0f));
            AnimatorState jumpAttackState = EnsureAnimatorStateFromBaseFbx(sm, "JumpAttack", new Vector3(480f, 380f, 0f));
            AnimatorState throwState = EnsureAnimatorStateFromBaseFbx(sm, "Throw", new Vector3(480f, 440f, 0f));
            AnimatorState comboPunchFinisherState = EnsureAnimatorStateFromBaseFbx(sm, "ComboPunchFinisher", new Vector3(480f, 500f, 0f));
            AnimatorState comboKickFinisherState = EnsureAnimatorStateFromBaseFbx(sm, "ComboKickFinisher", new Vector3(480f, 560f, 0f));
            AnimatorState rangedThrowState = EnsureAnimatorStateFromBaseFbx(sm, "RangedThrow", new Vector3(480f, 620f, 0f));
            AnimatorState blockCrouchState = EnsureAnimatorStateFromBaseFbx(sm, "BlockCrouch", new Vector3(480f, 200f, 0f));
            AnimatorState hitReactHeavyState = EnsureAnimatorStateFromBaseFbx(sm, "HitReactHeavy", new Vector3(480f, 680f, 0f));
            _ = (specialState, crouchKickState, jumpAttackState, throwState, comboPunchFinisherState, comboKickFinisherState, rangedThrowState, blockCrouchState, hitReactHeavyState);

            // Phase 18.6: remove legacy AnyState -> Throw transition mapped to AttackType.RangedSpecial (14)
            var obsoleteRangedTransitions = new List<AnimatorStateTransition>();
            foreach (AnimatorStateTransition tr in sm.anyStateTransitions)
            {
                if (tr.destinationState == null || !string.Equals(tr.destinationState.name, "Throw", StringComparison.Ordinal))
                {
                    continue;
                }
                foreach (AnimatorCondition cond in tr.conditions)
                {
                    if (cond.parameter == "AttackType" &&
                        cond.mode == AnimatorConditionMode.Equals &&
                        Mathf.RoundToInt(cond.threshold) == (int)AttackType.RangedSpecial)
                    {
                        obsoleteRangedTransitions.Add(tr);
                        break;
                    }
                }
            }
            foreach (AnimatorStateTransition tr in obsoleteRangedTransitions)
            {
                sm.RemoveAnyStateTransition(tr);
            }

            (string stateName, AttackType atkType)[] attackAnyStates =
            {
                ("LightPunch", AttackType.LightPunch),
                ("HeavyPunch", AttackType.HeavyPunch),
                ("LightKick", AttackType.LightKick),
                ("HeavyKick", AttackType.HeavyKick),
                ("Special", AttackType.Special),
                ("CrouchKick", AttackType.CrouchKick),
                ("JumpAttack", AttackType.JumpAttack),
                ("Throw", AttackType.Throw),
                ("RangedThrow", AttackType.RangedSpecial),
                ("HeavyPunch", AttackType.ExHeavyPunch),
                ("HeavyKick", AttackType.ExHeavyKick),
                ("ComboPunchFinisher", AttackType.ComboPunchFinisher),
                ("ComboKickFinisher", AttackType.ComboKickFinisher),
                ("HeavyPunch", AttackType.Ultimate),
            };

            foreach (var (stateName, atkType) in attackAnyStates)
            {
                AnimatorState dst = FindState(sm, stateName);
                if (dst == null) continue;

                AnimatorStateTransition anyTr = null;
                foreach (AnimatorStateTransition tr in sm.anyStateTransitions)
                {
                    if (tr.destinationState != dst) continue;
                    foreach (AnimatorCondition cond in tr.conditions)
                    {
                        if (cond.parameter == "AttackType" &&
                            cond.mode == AnimatorConditionMode.Equals &&
                            Mathf.RoundToInt(cond.threshold) == (int)atkType)
                        {
                            anyTr = tr;
                            break;
                        }
                    }
                    if (anyTr != null) break;
                }
                if (anyTr == null)
                {
                    anyTr = sm.AddAnyStateTransition(dst);
                    anyTr.AddCondition(AnimatorConditionMode.If, 0f, "AttackTrigger");
                    anyTr.AddCondition(AnimatorConditionMode.Equals, (int)atkType, "AttackType");
                }
                anyTr.hasExitTime = false;
                anyTr.duration = 0.025f;
                anyTr.hasFixedDuration = true;
                anyTr.canTransitionToSelf = true;
            }

            string[] attackStates =
            {
                "LightPunch", "HeavyPunch", "LightKick", "HeavyKick",
                "ComboPunchFinisher", "ComboKickFinisher",
                "Special", "CrouchKick", "JumpAttack", "Throw", "RangedThrow"
            };
            foreach (string stateName in attackStates)
            {
                AnimatorState st = FindState(sm, stateName);
                if (st == null) continue;

                bool hasExitTimeTransition = false;
                bool hasStateExitTransition = false;

                foreach (AnimatorStateTransition tr in st.transitions)
                {
                    if (tr.destinationState != idleState) continue;

                    if (tr.hasExitTime && tr.conditions.Length == 0)
                    {
                        tr.exitTime = 1f;
                        tr.duration = 0.055f;
                        tr.hasFixedDuration = true;
                        hasExitTimeTransition = true;
                    }
                    else if (!tr.hasExitTime && tr.conditions.Length == 1 &&
                             tr.conditions[0].parameter == "State" &&
                             tr.conditions[0].mode == AnimatorConditionMode.NotEqual &&
                             Mathf.RoundToInt(tr.conditions[0].threshold) == (int)FighterState.Attack)
                    {
                        tr.duration = 0.055f;
                        tr.hasFixedDuration = true;
                        hasStateExitTransition = true;
                    }
                }

                if (!hasExitTimeTransition)
                {
                    AnimatorStateTransition tr = st.AddTransition(idleState);
                    tr.hasExitTime = true;
                    tr.exitTime = 1f;
                    tr.duration = 0.055f;
                    tr.hasFixedDuration = true;
                }

                if (!hasStateExitTransition)
                {
                    AnimatorStateTransition tr = st.AddTransition(idleState);
                    tr.hasExitTime = false;
                    tr.duration = 0.055f;
                    tr.hasFixedDuration = true;
                    tr.AddCondition(AnimatorConditionMode.NotEqual, (int)FighterState.Attack, "State");
                }
            }

            EnsureCrouchWalkStatesAndTransitions(sm, "IsTurning");
            EnsureTurn180StateAndTransitions(controller, sm, idleState);
            EnsureCrouchAlreadyCrouchedTransitions(controller, sm, "IsTurning", "AlreadyCrouched");
            EnsureJumpProgressStateAndTransition(controller, sm, "JumpProgress");
            EnsureDashStatesAndTransitions(sm, idleState);
            EnsureBlockAndHitReactTransitions(controller, sm, idleState);
            EnsureLocomotionAndResultCrossfades(sm, idleState);

            EditorUtility.SetDirty(controller);
        }

        private static void EnsureBoolParameter(AnimatorController controller, string paramName, bool defaultBool = false)
        {
            foreach (AnimatorControllerParameter p in controller.parameters)
            {
                if (string.Equals(p.name, paramName, StringComparison.Ordinal))
                {
                    return;
                }
            }

            controller.AddParameter(new AnimatorControllerParameter
            {
                name = paramName,
                type = AnimatorControllerParameterType.Bool,
                defaultBool = defaultBool
            });
        }

        private static void RemoveAnyStateTransitionsTo(AnimatorStateMachine sm, AnimatorState target)
        {
            if (target == null) return;
            var toRemove = new List<AnimatorStateTransition>();
            foreach (AnimatorStateTransition tr in sm.anyStateTransitions)
            {
                if (tr.destinationState == target)
                {
                    toRemove.Add(tr);
                }
            }
            foreach (AnimatorStateTransition tr in toRemove)
            {
                sm.RemoveAnyStateTransition(tr);
            }
        }

        private static void EnsureBlockAndHitReactTransitions(
            AnimatorController controller,
            AnimatorStateMachine sm,
            AnimatorState idleState)
        {
            const string isTurningParam = "IsTurning";
            const string isCrouchBlockingParam = "IsCrouchBlocking";
            const string isHeavyHitReactParam = "IsHeavyHitReact";

            EnsureBoolParameter(controller, isTurningParam, false);
            EnsureBoolParameter(controller, isCrouchBlockingParam, false);
            EnsureBoolParameter(controller, isHeavyHitReactParam, false);

            AnimatorState crouchState = FindState(sm, "Crouch");
            AnimatorState blockState = FindState(sm, "Block");
            AnimatorState blockCrouchState = EnsureAnimatorStateFromBaseFbx(sm, "BlockCrouch", new Vector3(480f, 200f, 0f));
            AnimatorState hitReactState = FindState(sm, "HitReact");
            AnimatorState hitReactHeavyState = EnsureAnimatorStateFromBaseFbx(sm, "HitReactHeavy", new Vector3(480f, 680f, 0f));

            // 1. Block (standing) vs BlockCrouch (crouching)
            if (blockState != null)
            {
                blockState.writeDefaultValues = true;
                RemoveAnyStateTransitionsTo(sm, blockState);

                AnimatorStateTransition anyToBlock = sm.AddAnyStateTransition(blockState);
                anyToBlock.canTransitionToSelf = false;
                anyToBlock.hasExitTime = false;
                anyToBlock.hasFixedDuration = true;
                anyToBlock.duration = 0.035f;
                anyToBlock.conditions = new[]
                {
                    new AnimatorCondition { mode = AnimatorConditionMode.Equals, parameter = "State", threshold = (int)FighterState.Block },
                    new AnimatorCondition { mode = AnimatorConditionMode.IfNot, parameter = isCrouchBlockingParam, threshold = 0f },
                    new AnimatorCondition { mode = AnimatorConditionMode.IfNot, parameter = isTurningParam, threshold = 0f },
                };

                blockState.transitions = Array.Empty<AnimatorStateTransition>();
                AnimatorStateTransition blockToIdle = blockState.AddTransition(idleState);
                blockToIdle.hasExitTime = false;
                blockToIdle.hasFixedDuration = true;
                blockToIdle.duration = 0.05f;
                blockToIdle.AddCondition(AnimatorConditionMode.NotEqual, (int)FighterState.Block, "State");
            }

            if (blockCrouchState != null)
            {
                blockCrouchState.writeDefaultValues = true;
                RemoveAnyStateTransitionsTo(sm, blockCrouchState);

                AnimatorStateTransition anyToBlockCrouch = sm.AddAnyStateTransition(blockCrouchState);
                anyToBlockCrouch.canTransitionToSelf = false;
                anyToBlockCrouch.hasExitTime = false;
                anyToBlockCrouch.hasFixedDuration = true;
                anyToBlockCrouch.duration = 0.035f;
                anyToBlockCrouch.conditions = new[]
                {
                    new AnimatorCondition { mode = AnimatorConditionMode.Equals, parameter = "State", threshold = (int)FighterState.Block },
                    new AnimatorCondition { mode = AnimatorConditionMode.If, parameter = isCrouchBlockingParam, threshold = 0f },
                    new AnimatorCondition { mode = AnimatorConditionMode.IfNot, parameter = isTurningParam, threshold = 0f },
                };

                blockCrouchState.transitions = Array.Empty<AnimatorStateTransition>();
                if (crouchState != null)
                {
                    // Prioritize clean crouched exit before general Idle fallback
                    AnimatorStateTransition blockCrouchToCrouch = blockCrouchState.AddTransition(crouchState);
                    blockCrouchToCrouch.hasExitTime = false;
                    blockCrouchToCrouch.hasFixedDuration = true;
                    blockCrouchToCrouch.duration = 0.04f;
                    blockCrouchToCrouch.offset = 0.25f;
                    blockCrouchToCrouch.AddCondition(AnimatorConditionMode.Equals, (int)FighterState.Crouch, "State");
                }

                AnimatorStateTransition blockCrouchToIdle = blockCrouchState.AddTransition(idleState);
                blockCrouchToIdle.hasExitTime = false;
                blockCrouchToIdle.hasFixedDuration = true;
                blockCrouchToIdle.duration = 0.05f;
                blockCrouchToIdle.AddCondition(AnimatorConditionMode.NotEqual, (int)FighterState.Block, "State");
            }

            // 2. HitReact (light) vs HitReactHeavy (heavy)
            if (hitReactState != null)
            {
                hitReactState.writeDefaultValues = true;
                RemoveAnyStateTransitionsTo(sm, hitReactState);

                AnimatorStateTransition anyToHit = sm.AddAnyStateTransition(hitReactState);
                anyToHit.canTransitionToSelf = false;
                anyToHit.hasExitTime = false;
                anyToHit.hasFixedDuration = true;
                anyToHit.duration = 0.025f;
                anyToHit.conditions = new[]
                {
                    new AnimatorCondition { mode = AnimatorConditionMode.Equals, parameter = "State", threshold = (int)FighterState.Hit },
                    new AnimatorCondition { mode = AnimatorConditionMode.IfNot, parameter = isHeavyHitReactParam, threshold = 0f },
                    new AnimatorCondition { mode = AnimatorConditionMode.IfNot, parameter = isTurningParam, threshold = 0f },
                };

                hitReactState.transitions = Array.Empty<AnimatorStateTransition>();
                AnimatorStateTransition hitExitState = hitReactState.AddTransition(idleState);
                hitExitState.hasExitTime = false;
                hitExitState.hasFixedDuration = true;
                hitExitState.duration = 0.055f;
                hitExitState.AddCondition(AnimatorConditionMode.NotEqual, (int)FighterState.Hit, "State");

                AnimatorStateTransition hitExitTime = hitReactState.AddTransition(idleState);
                hitExitTime.hasExitTime = true;
                hitExitTime.exitTime = 1f;
                hitExitTime.hasFixedDuration = true;
                hitExitTime.duration = 0.055f;
            }

            if (hitReactHeavyState != null)
            {
                hitReactHeavyState.writeDefaultValues = true;
                RemoveAnyStateTransitionsTo(sm, hitReactHeavyState);

                AnimatorStateTransition anyToHitHeavy = sm.AddAnyStateTransition(hitReactHeavyState);
                anyToHitHeavy.canTransitionToSelf = false;
                anyToHitHeavy.hasExitTime = false;
                anyToHitHeavy.hasFixedDuration = true;
                anyToHitHeavy.duration = 0.025f;
                anyToHitHeavy.conditions = new[]
                {
                    new AnimatorCondition { mode = AnimatorConditionMode.Equals, parameter = "State", threshold = (int)FighterState.Hit },
                    new AnimatorCondition { mode = AnimatorConditionMode.If, parameter = isHeavyHitReactParam, threshold = 0f },
                    new AnimatorCondition { mode = AnimatorConditionMode.IfNot, parameter = isTurningParam, threshold = 0f },
                };

                hitReactHeavyState.transitions = Array.Empty<AnimatorStateTransition>();
                AnimatorStateTransition hitHeavyExitState = hitReactHeavyState.AddTransition(idleState);
                hitHeavyExitState.hasExitTime = false;
                hitHeavyExitState.hasFixedDuration = true;
                hitHeavyExitState.duration = 0.055f;
                hitHeavyExitState.AddCondition(AnimatorConditionMode.NotEqual, (int)FighterState.Hit, "State");

                AnimatorStateTransition hitHeavyExitTime = hitReactHeavyState.AddTransition(idleState);
                hitHeavyExitTime.hasExitTime = true;
                hitHeavyExitTime.exitTime = 1f;
                hitHeavyExitTime.hasFixedDuration = true;
                hitHeavyExitTime.duration = 0.055f;
            }
        }

        private static void EnsureLocomotionAndResultCrossfades(
            AnimatorStateMachine sm,
            AnimatorState idleState)
        {
            const string isTurningParam = "IsTurning";

            // Base locomotion: 0.08s surgical crossfade preserving IsTurning == false & canTransitionToSelf = false
            (string stateName, FighterState fState)[] baseLocomotion =
            {
                ("Idle", FighterState.Idle),
                ("WalkForward", FighterState.WalkForward),
                ("WalkBackward", FighterState.WalkBackward),
            };

            foreach (var (stateName, fState) in baseLocomotion)
            {
                AnimatorState dst = FindState(sm, stateName);
                if (dst == null) continue;

                AnimatorStateTransition anyTr = null;
                foreach (AnimatorStateTransition tr in sm.anyStateTransitions)
                {
                    if (tr.destinationState == dst)
                    {
                        anyTr = tr;
                        break;
                    }
                }
                if (anyTr == null)
                {
                    anyTr = sm.AddAnyStateTransition(dst);
                }

                anyTr.canTransitionToSelf = false;
                anyTr.hasExitTime = false;
                anyTr.hasFixedDuration = true;
                anyTr.duration = 0.08f;
                anyTr.conditions = new[]
                {
                    new AnimatorCondition { mode = AnimatorConditionMode.Equals, parameter = "State", threshold = (int)fState },
                    new AnimatorCondition { mode = AnimatorConditionMode.IfNot, parameter = isTurningParam, threshold = 0f },
                };
            }

            // Victory: smooth 0.08s entry and 0.06s exit back to Idle (for Character Select confirm/cancel preview)
            AnimatorState victoryState = FindState(sm, "Victory");
            if (victoryState != null)
            {
                RemoveAnyStateTransitionsTo(sm, victoryState);
                AnimatorStateTransition anyToVictory = sm.AddAnyStateTransition(victoryState);
                anyToVictory.canTransitionToSelf = false;
                anyToVictory.hasExitTime = false;
                anyToVictory.hasFixedDuration = true;
                anyToVictory.duration = 0.08f;
                anyToVictory.conditions = new[]
                {
                    new AnimatorCondition { mode = AnimatorConditionMode.Equals, parameter = "State", threshold = (int)FighterState.Victory },
                };

                bool hasVictoryExit = false;
                foreach (AnimatorStateTransition tr in victoryState.transitions)
                {
                    if (tr.destinationState == idleState && !tr.hasExitTime)
                    {
                        tr.hasFixedDuration = true;
                        tr.duration = 0.06f;
                        tr.conditions = new[]
                        {
                            new AnimatorCondition { mode = AnimatorConditionMode.NotEqual, parameter = "State", threshold = (int)FighterState.Victory },
                        };
                        hasVictoryExit = true;
                        break;
                    }
                }
                if (!hasVictoryExit)
                {
                    AnimatorStateTransition victoryToIdle = victoryState.AddTransition(idleState);
                    victoryToIdle.hasExitTime = false;
                    victoryToIdle.hasFixedDuration = true;
                    victoryToIdle.duration = 0.06f;
                    victoryToIdle.AddCondition(AnimatorConditionMode.NotEqual, (int)FighterState.Victory, "State");
                }
            }

            // GetUp -> Idle smooth recovery blend (replace legacy 0s cut)
            AnimatorState getUpState = FindState(sm, "GetUp");
            if (getUpState != null)
            {
                foreach (AnimatorStateTransition tr in getUpState.transitions)
                {
                    if (tr.destinationState == idleState)
                    {
                        tr.hasFixedDuration = true;
                        if (tr.duration <= 0f)
                        {
                            tr.duration = 0.055f;
                        }
                    }
                }
            }
        }

        private static void EnsureJumpProgressStateAndTransition(
            AnimatorController controller,
            AnimatorStateMachine sm,
            string jumpProgressParam)
        {
            bool hasParam = false;
            foreach (AnimatorControllerParameter p in controller.parameters)
            {
                if (string.Equals(p.name, jumpProgressParam, StringComparison.Ordinal))
                {
                    hasParam = true;
                    break;
                }
            }
            if (!hasParam)
            {
                controller.AddParameter(new AnimatorControllerParameter
                {
                    name = jumpProgressParam,
                    type = AnimatorControllerParameterType.Float,
                    defaultFloat = 0f
                });
            }

            AnimatorState jumpState = EnsureAnimatorStateFromBaseFbx(sm, "Jump", new Vector3(480f, -60f, 0f));
            jumpState.timeParameterActive = true;
            jumpState.timeParameter = jumpProgressParam;
            jumpState.writeDefaultValues = true;

            AnimatorStateTransition anyToJump = null;
            foreach (AnimatorStateTransition tr in sm.anyStateTransitions)
            {
                if (tr.destinationState == jumpState)
                {
                    anyToJump = tr;
                    break;
                }
            }
            if (anyToJump == null)
            {
                anyToJump = sm.AddAnyStateTransition(jumpState);
            }
            anyToJump.canTransitionToSelf = false;
            anyToJump.hasExitTime = false;
            anyToJump.hasFixedDuration = true;
            anyToJump.duration = 0.04f;
            anyToJump.offset = 0f;
            anyToJump.conditions = new[]
            {
                new AnimatorCondition { mode = AnimatorConditionMode.Equals, parameter = "State", threshold = (int)FighterState.Jump },
            };
        }

        private static void EnsureCrouchAlreadyCrouchedTransitions(
            AnimatorController controller,
            AnimatorStateMachine sm,
            string isTurningParam,
            string alreadyCrouchedParam)
        {
            bool hasParam = false;
            foreach (AnimatorControllerParameter p in controller.parameters)
            {
                if (string.Equals(p.name, alreadyCrouchedParam, StringComparison.Ordinal))
                {
                    hasParam = true;
                    break;
                }
            }
            if (!hasParam)
            {
                controller.AddParameter(new AnimatorControllerParameter
                {
                    name = alreadyCrouchedParam,
                    type = AnimatorControllerParameterType.Bool,
                    defaultBool = false
                });
            }

            AnimatorState crouchState = FindState(sm, "Crouch");
            if (crouchState == null)
            {
                return;
            }

            var existingCrouchTransitions = new List<AnimatorStateTransition>();
            foreach (AnimatorStateTransition tr in sm.anyStateTransitions)
            {
                if (tr.destinationState == crouchState)
                {
                    existingCrouchTransitions.Add(tr);
                }
            }
            foreach (AnimatorStateTransition tr in existingCrouchTransitions)
            {
                sm.RemoveAnyStateTransition(tr);
            }

            // 1. Entering Crouch from standing: animate smoothly from frame 1 (offset = 0f)
            AnimatorStateTransition fromStanding = sm.AddAnyStateTransition(crouchState);
            fromStanding.canTransitionToSelf = false;
            fromStanding.hasExitTime = false;
            fromStanding.hasFixedDuration = true;
            fromStanding.duration = 0.05f;
            fromStanding.offset = 0f;
            fromStanding.conditions = new[]
            {
                new AnimatorCondition { mode = AnimatorConditionMode.Equals, parameter = "State", threshold = (int)FighterState.Crouch },
                new AnimatorCondition { mode = AnimatorConditionMode.IfNot, parameter = isTurningParam, threshold = 0f },
                new AnimatorCondition { mode = AnimatorConditionMode.IfNot, parameter = alreadyCrouchedParam, threshold = 0f },
            };

            // 2. Entering Crouch while already crouched (CrouchWalk*, CrouchKick, crouch Block): skip standing startup (offset = 0.25f)
            AnimatorStateTransition fromCrouched = sm.AddAnyStateTransition(crouchState);
            fromCrouched.canTransitionToSelf = false;
            fromCrouched.hasExitTime = false;
            fromCrouched.hasFixedDuration = true;
            fromCrouched.duration = 0.05f;
            fromCrouched.offset = 0.25f;
            fromCrouched.conditions = new[]
            {
                new AnimatorCondition { mode = AnimatorConditionMode.Equals, parameter = "State", threshold = (int)FighterState.Crouch },
                new AnimatorCondition { mode = AnimatorConditionMode.IfNot, parameter = isTurningParam, threshold = 0f },
                new AnimatorCondition { mode = AnimatorConditionMode.If, parameter = alreadyCrouchedParam, threshold = 0f },
            };
        }

        private static void EnsureCrouchWalkStatesAndTransitions(AnimatorStateMachine sm, string isTurningParam)
        {
            (string stateName, FighterState fState, Vector3 pos)[] crouchWalkDefs =
            {
                ("CrouchWalkForward", FighterState.CrouchWalkForward, new Vector3(480f, -300f, 0f)),
                ("CrouchWalkBackward", FighterState.CrouchWalkBackward, new Vector3(480f, -360f, 0f)),
            };

            foreach (var (stateName, fState, pos) in crouchWalkDefs)
            {
                AnimatorState dst = EnsureAnimatorStateFromBaseFbx(sm, stateName, pos);

                AnimatorStateTransition anyTr = null;
                foreach (AnimatorStateTransition tr in sm.anyStateTransitions)
                {
                    if (tr.destinationState == dst)
                    {
                        anyTr = tr;
                        break;
                    }
                }
                if (anyTr == null)
                {
                    anyTr = sm.AddAnyStateTransition(dst);
                }

                anyTr.hasExitTime = false;
                anyTr.duration = 0.06f;
                anyTr.hasFixedDuration = true;
                anyTr.canTransitionToSelf = false;
                anyTr.conditions = new[]
                {
                    new AnimatorCondition { mode = AnimatorConditionMode.Equals, parameter = "State", threshold = (int)fState },
                    new AnimatorCondition { mode = AnimatorConditionMode.IfNot, parameter = isTurningParam, threshold = 0f },
                };
            }
        }

        private static AnimatorState EnsureAnimatorStateFromBaseFbx(
            AnimatorStateMachine sm,
            string stateName,
            Vector3 position)
        {
            AnimatorState st = FindState(sm, stateName);
            if (st == null)
            {
                st = sm.AddState(stateName, position);
            }

            AnimationClip baseClip = null;
            foreach (UnityEngine.Object obj in AssetDatabase.LoadAllAssetsAtPath(JamalFbxPath))
            {
                if (obj is AnimationClip clip && string.Equals(clip.name, stateName, StringComparison.Ordinal))
                {
                    baseClip = clip;
                    break;
                }
            }
            if (baseClip != null)
            {
                st.motion = baseClip;
            }
            st.writeDefaultValues = true;
            return st;
        }

        private static void EnsureDashStatesAndTransitions(AnimatorStateMachine sm, AnimatorState idleState)
        {
            (string stateName, FighterState fState, Vector3 pos)[] dashDefs =
            {
                ("DashForward", FighterState.DashForward, new Vector3(480f, -180f, 0f)),
                ("DashBackward", FighterState.DashBackward, new Vector3(480f, -240f, 0f)),
            };

            foreach (var (stateName, fState, pos) in dashDefs)
            {
                AnimatorState dst = EnsureAnimatorStateFromBaseFbx(sm, stateName, pos);

                AnimatorStateTransition anyTr = null;
                foreach (AnimatorStateTransition tr in sm.anyStateTransitions)
                {
                    if (tr.destinationState == dst)
                    {
                        anyTr = tr;
                        break;
                    }
                }
                if (anyTr == null)
                {
                    anyTr = sm.AddAnyStateTransition(dst);
                }
                anyTr.hasExitTime = false;
                anyTr.duration = 0.03f;
                anyTr.hasFixedDuration = true;
                anyTr.canTransitionToSelf = false;
                anyTr.conditions = new[]
                {
                    new AnimatorCondition { mode = AnimatorConditionMode.Equals, parameter = "State", threshold = (int)fState },
                    new AnimatorCondition { mode = AnimatorConditionMode.IfNot, parameter = "IsTurning", threshold = 0f },
                };

                bool hasExitTime = false;
                bool hasStateExit = false;
                foreach (AnimatorStateTransition tr in dst.transitions)
                {
                    if (tr.destinationState != idleState) continue;
                    if (tr.hasExitTime && tr.conditions.Length == 0)
                    {
                        tr.exitTime = 1f;
                        tr.duration = 0.03f;
                        tr.hasFixedDuration = true;
                        hasExitTime = true;
                    }
                    else if (!tr.hasExitTime && tr.conditions.Length == 1 &&
                             tr.conditions[0].parameter == "State" &&
                             tr.conditions[0].mode == AnimatorConditionMode.NotEqual &&
                             Mathf.RoundToInt(tr.conditions[0].threshold) == (int)fState)
                    {
                        tr.duration = 0.03f;
                        tr.hasFixedDuration = true;
                        hasStateExit = true;
                    }
                }

                if (!hasExitTime)
                {
                    AnimatorStateTransition tr = dst.AddTransition(idleState);
                    tr.hasExitTime = true;
                    tr.exitTime = 1f;
                    tr.duration = 0.03f;
                    tr.hasFixedDuration = true;
                }
                if (!hasStateExit)
                {
                    AnimatorStateTransition tr = dst.AddTransition(idleState);
                    tr.hasExitTime = false;
                    tr.duration = 0.03f;
                    tr.hasFixedDuration = true;
                    tr.AddCondition(AnimatorConditionMode.NotEqual, (int)fState, "State");
                }
            }
        }

        private static void EnsureTurn180StateAndTransitions(
            AnimatorController controller,
            AnimatorStateMachine sm,
            AnimatorState idleState)
        {
            const string isTurningParam = "IsTurning";
            bool hasIsTurningParam = false;
            foreach (AnimatorControllerParameter p in controller.parameters)
            {
                if (string.Equals(p.name, isTurningParam, StringComparison.Ordinal))
                {
                    hasIsTurningParam = true;
                    break;
                }
            }
            if (!hasIsTurningParam)
            {
                controller.AddParameter(new AnimatorControllerParameter
                {
                    name = isTurningParam,
                    type = AnimatorControllerParameterType.Bool,
                    defaultBool = false
                });
            }

            // Guard AnyState grounded-locomotion transitions on IsTurning == false so Turn180 is not immediately aborted
            var guardedAnyTargets = new HashSet<string>(StringComparer.Ordinal)
            {
                "Idle", "WalkForward", "WalkBackward", "Crouch", "CrouchWalkForward", "CrouchWalkBackward"
            };
            foreach (AnimatorStateTransition tr in sm.anyStateTransitions)
            {
                if (tr.destinationState == null || !guardedAnyTargets.Contains(tr.destinationState.name))
                {
                    continue;
                }
                bool hasGuard = false;
                foreach (AnimatorCondition cond in tr.conditions)
                {
                    if (string.Equals(cond.parameter, isTurningParam, StringComparison.Ordinal))
                    {
                        hasGuard = true;
                        break;
                    }
                }
                if (!hasGuard)
                {
                    tr.AddCondition(AnimatorConditionMode.IfNot, 0f, isTurningParam);
                }
            }

            AnimatorState turnState = FindState(sm, "Turn180");
            if (turnState == null)
            {
                turnState = sm.AddState("Turn180", new Vector3(480f, -120f, 0f));
            }

            AnimationClip turnBaseClip = null;
            foreach (UnityEngine.Object obj in AssetDatabase.LoadAllAssetsAtPath(JamalFbxPath))
            {
                if (obj is AnimationClip clip && string.Equals(clip.name, "Turn180", StringComparison.Ordinal))
                {
                    turnBaseClip = clip;
                    break;
                }
            }
            if (turnBaseClip != null)
            {
                turnState.motion = turnBaseClip;
            }
            turnState.writeDefaultValues = true;

            // Natural completion back to Idle
            bool hasIdleExitTime = false;
            foreach (AnimatorStateTransition tr in turnState.transitions)
            {
                if (tr.destinationState == idleState && tr.hasExitTime && tr.conditions.Length == 0)
                {
                    tr.exitTime = 1f;
                    tr.duration = 0.04f;
                    tr.hasFixedDuration = true;
                    hasIdleExitTime = true;
                    break;
                }
            }
            if (!hasIdleExitTime)
            {
                AnimatorStateTransition tr = turnState.AddTransition(idleState);
                tr.hasExitTime = true;
                tr.exitTime = 1f;
                tr.duration = 0.04f;
                tr.hasFixedDuration = true;
            }

            // Immediate exits (duration 0.04s) for locomotion & action states
            (string stateName, FighterState fState, bool requireTurnEnd)[] cancelExits =
            {
                ("Idle", FighterState.Idle, true),
                ("WalkForward", FighterState.WalkForward, true),
                ("WalkBackward", FighterState.WalkBackward, true),
                ("Crouch", FighterState.Crouch, true),
                ("CrouchWalkForward", FighterState.CrouchWalkForward, true),
                ("CrouchWalkBackward", FighterState.CrouchWalkBackward, true),
                ("DashForward", FighterState.DashForward, false),
                ("DashBackward", FighterState.DashBackward, false),
                ("Jump", FighterState.Jump, false),
                ("Block", FighterState.Block, false),
                ("HitReact", FighterState.Hit, false),
                ("KnockDown", FighterState.KnockDown, false),
                ("GetUp", FighterState.GetUp, false),
                ("Victory", FighterState.Victory, false),
                ("Defeat", FighterState.Defeat, false),
            };

            foreach (var (dstName, fState, requireTurnEnd) in cancelExits)
            {
                AnimatorState dst = FindState(sm, dstName);
                if (dst == null) continue;

                AnimatorStateTransition existing = null;
                foreach (AnimatorStateTransition tr in turnState.transitions)
                {
                    if (tr.destinationState != dst || tr.hasExitTime) continue;
                    existing = tr;
                    break;
                }
                if (existing == null)
                {
                    existing = turnState.AddTransition(dst);
                }

                existing.hasExitTime = false;
                existing.duration = 0.04f;
                existing.hasFixedDuration = true;
                existing.offset = string.Equals(dstName, "Crouch", StringComparison.Ordinal) ? 0.25f : 0f;
                existing.conditions = requireTurnEnd
                    ? new[]
                    {
                        new AnimatorCondition { mode = AnimatorConditionMode.Equals, parameter = "State", threshold = (int)fState },
                        new AnimatorCondition { mode = AnimatorConditionMode.IfNot, parameter = isTurningParam, threshold = 0f },
                    }
                    : new[]
                    {
                        new AnimatorCondition { mode = AnimatorConditionMode.Equals, parameter = "State", threshold = (int)fState },
                    };
            }
        }

        private static AnimatorState FindState(AnimatorStateMachine sm, string name)
        {
            foreach (ChildAnimatorState cs in sm.states)
            {
                if (string.Equals(cs.state.name, name, StringComparison.Ordinal))
                {
                    return cs.state;
                }
            }
            return null;
        }

        public static AnimatorOverrideController CreateOrUpdateOverrideController(
            string overridePath,
            string baseControllerPath,
            string fbxPath)
        {
            var baseController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(baseControllerPath);
            if (baseController == null)
            {
                throw new InvalidOperationException($"Base controller missing at {baseControllerPath}");
            }

            var clipsByName = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
            foreach (UnityEngine.Object obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__", StringComparison.Ordinal))
                {
                    clipsByName[clip.name] = clip;
                }
            }

            foreach (string req in RequiredClips)
            {
                if (!clipsByName.ContainsKey(req))
                {
                    throw new InvalidOperationException($"Clip '{req}' missing from {fbxPath}");
                }
            }

            // Phase 20.3: Preserve exclusive Mixamo Victory dance clip whenever present for this fighter
            if (VictoryFbxByOverridePath.TryGetValue(overridePath, out string victoryFbxPath))
            {
                AnimationClip mixamoVictoryClip = LoadMixamoVictoryClip(victoryFbxPath);
                if (mixamoVictoryClip != null)
                {
                    clipsByName["Victory"] = mixamoVictoryClip;
                }
            }

            AnimatorOverrideController aoc = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(overridePath);
            if (aoc == null)
            {
                aoc = new AnimatorOverrideController(baseController);
                AssetDatabase.CreateAsset(aoc, overridePath);
            }
            else
            {
                aoc.runtimeAnimatorController = baseController;
            }

            var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>(aoc.overridesCount);
            aoc.GetOverrides(overrides);
            for (int i = 0; i < overrides.Count; i++)
            {
                AnimationClip orig = overrides[i].Key;
                if (orig != null && clipsByName.TryGetValue(orig.name, out AnimationClip targetClip))
                {
                    overrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(orig, targetClip);
                }
            }
            aoc.ApplyOverrides(overrides);
            EditorUtility.SetDirty(aoc);
            return aoc;
        }

        public static void AssignAnimatorControllerToPrefab(string prefabPath, RuntimeAnimatorController controller)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                Animator anim = root.GetComponentInChildren<Animator>(true);
                if (anim == null)
                {
                    throw new InvalidOperationException($"No Animator found inside {prefabPath}");
                }
                anim.runtimeAnimatorController = controller;
                anim.applyRootMotion = false;
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static void CreateOrUpdateFighterMoveset(
            string fighterName,
            FightingArchetype archetype,
            string fighterDataPath,
            MoveSpec[] specs)
        {
            FighterData data = AssetDatabase.LoadAssetAtPath<FighterData>(fighterDataPath);
            if (data == null)
            {
                throw new InvalidOperationException($"FighterData not found at {fighterDataPath}");
            }

            string folder = $"Assets/UnDFight/Data/Moves/{fighterName}";
            EnsureFolderExists(folder);

            foreach (MoveSpec spec in specs)
            {
                string typeKey = spec.Type.ToString();
                string displayName = string.IsNullOrEmpty(spec.MoveName) ? typeKey : spec.MoveName;
                string assetPath = $"{folder}/MoveData_{fighterName}_{typeKey}.asset";
                MoveData move = AssetDatabase.LoadAssetAtPath<MoveData>(assetPath);
                if (move == null)
                {
                    move = ScriptableObject.CreateInstance<MoveData>();
                    AssetDatabase.CreateAsset(move, assetPath);
                }

                move.Configure(
                    displayName,
                    spec.Type,
                    spec.Startup,
                    spec.Active,
                    spec.Recovery,
                    spec.Damage,
                    spec.Hitstun,
                    spec.Blockstun,
                    spec.Hitstop,
                    spec.Knockback,
                    spec.Height,
                    spec.CausesKnockdown,
                    spec.HitboxOffset,
                    spec.HitboxSize,
                    spec.ChipDamage,
                    spec.LungeSpeed,
                    spec.IsThrow,
                    spec.AirOnly);
                move.specialMechanic = spec.SpecialMechanic;
                move.superCost = spec.SuperCost;
                move.isExMove = spec.IsExMove;
                move.armorStartTick = spec.ArmorStartTick;
                move.armorEndTick = spec.ArmorEndTick;
                move.antiAirInvulnerable = spec.AntiAirInvulnerable;
                move.antiAirStartTick = spec.AntiAirStartTick;
                move.antiAirEndTick = spec.AntiAirEndTick;
                move.secondActiveStartTick = spec.SecondActiveStartTick;
                move.secondActiveEndTick = spec.SecondActiveEndTick;
                move.secondHitDamage = spec.SecondHitDamage;
                move.spawnsProjectile = spec.SpawnsProjectile;
                if (spec.ProjectileSpeed > 0f) move.projectileSpeed = spec.ProjectileSpeed;
                if (spec.ProjectileLifetimeTicks > 0) move.projectileLifetimeTicks = spec.ProjectileLifetimeTicks;
                if (spec.ProjectileSpawnOffset != Vector2.zero) move.projectileSpawnOffset = spec.ProjectileSpawnOffset;
                if (spec.ProjectileHitboxSize != Vector2.zero) move.projectileHitboxSize = spec.ProjectileHitboxSize;
                move.superFreezeTicks = spec.SuperFreezeTicks;
                EditorUtility.SetDirty(move);

                switch (spec.Type)
                {
                    case AttackType.LightPunch:
                        data.lightPunch = move;
                        break;
                    case AttackType.HeavyPunch:
                        data.heavyPunch = move;
                        break;
                    case AttackType.LightKick:
                        data.lightKick = move;
                        break;
                    case AttackType.HeavyKick:
                        data.heavyKick = move;
                        break;
                    case AttackType.CrouchKick:
                        data.crouchKick = move;
                        break;
                    case AttackType.JumpAttack:
                        data.jumpAttack = move;
                        break;
                    case AttackType.Throw:
                        data.throwMove = move;
                        break;
                    case AttackType.ExHeavyPunch:
                        data.exHeavyPunch = move;
                        break;
                    case AttackType.ExHeavyKick:
                        data.exHeavyKick = move;
                        break;
                    case AttackType.Special:
                        data.specialMove = move;
                        break;
                    case AttackType.ComboPunchFinisher:
                        data.comboPunchFinisher = move;
                        break;
                    case AttackType.ComboKickFinisher:
                        data.comboKickFinisher = move;
                        break;
                }
            }

            MoveData overheadFinisher = CreateOrUpdateOverheadFinisherOverride(fighterName, archetype, folder, data.comboPunchFinisher);
            data.comboStrings = BuildArchetypeComboStrings(archetype, overheadFinisher);
            data.archetype = archetype;
            CreateOrUpdateFighterUltimate(fighterName, data);
            EditorUtility.SetDirty(data);
        }

        public static void CreateOrUpdateFighterUltimate(string fighterName, FighterData data)
        {
            if (data == null)
            {
                return;
            }

            string folder = $"Assets/UnDFight/Data/Moves/{fighterName}";
            EnsureFolderExists(folder);

            UltimateMoveDefinition ultDef = BuildFighterUltimateDefinition(fighterName);
            int startup = data.WeightCategory switch
            {
                WeightClass.Light => 10,
                WeightClass.Medium => 11,
                _ => 12
            };
            const int activeTicks = 6;

            string starterPath = $"{folder}/MoveData_{fighterName}_UltimateStarter.asset";
            MoveData starter = AssetDatabase.LoadAssetAtPath<MoveData>(starterPath);
            if (starter == null)
            {
                starter = ScriptableObject.CreateInstance<MoveData>();
                AssetDatabase.CreateAsset(starter, starterPath);
            }

            starter.Configure(
                ultDef.ultimateName,
                AttackType.Ultimate,
                startup: startup,
                active: activeTicks,
                recovery: 26,
                dmg: 0,
                hitstun: 24,
                blockstun: 16,
                hitstop: 10,
                kb: 2.6f,
                height: HitHeight.Mid,
                knockdown: false,
                centerOffset: new Vector2(0.88f, 1.12f),
                size: new Vector2(1.28f, 0.72f),
                chip: 25,
                lungeSpeedValue: 6.4f,
                isThrowValue: false,
                airOnlyValue: false);
            starter.superCost = FighterData.UltimateSuperCost;
            starter.superFreezeTicks = ultDef.flashFreezeTicks;
            starter.armorStartTick = 1;
            starter.armorEndTick = startup + activeTicks;
            EditorUtility.SetDirty(starter);

            data.ultimateStarter = starter;
            data.ultimateMove = ultDef;
            EditorUtility.SetDirty(data);
        }

        private static UltimateMoveDefinition BuildFighterUltimateDefinition(string fighterName)
        {
            return fighterName switch
            {
                "Jamal" => CreateFourStepUltimate(
                    "COLAPSO DO ASFALTO",
                    (AttackType.HeavyPunch, 65),
                    (AttackType.ComboPunchFinisher, 75),
                    (AttackType.ComboKickFinisher, 85),
                    (AttackType.Special, 130),
                    shockwaveRadius: 6.2f,
                    shockwaveImpulse: 9.0f),
                "Tiago" => CreateFourStepUltimate(
                    "ATROPELO DA RUA",
                    (AttackType.LightPunch, 55),
                    (AttackType.HeavyPunch, 70),
                    (AttackType.ComboKickFinisher, 85),
                    (AttackType.Special, 125),
                    shockwaveRadius: 5.8f,
                    shockwaveImpulse: 8.2f),
                "Jomps" => CreateFourStepUltimate(
                    "PRECISÃO CIRÚRGICA",
                    (AttackType.LightKick, 55),
                    (AttackType.ComboPunchFinisher, 70),
                    (AttackType.HeavyKick, 80),
                    (AttackType.Special, 125),
                    shockwaveRadius: 5.6f,
                    shockwaveImpulse: 8.0f),
                "Rochard" => CreateFourStepUltimate(
                    "TEMPESTADE RELÂMPAGO",
                    (AttackType.LightKick, 55),
                    (AttackType.HeavyKick, 70),
                    (AttackType.ComboKickFinisher, 80),
                    (AttackType.Special, 120),
                    shockwaveRadius: 5.6f,
                    shockwaveImpulse: 7.8f),
                "Isaac" => CreateFourStepUltimate(
                    "ASCENSÃO ESMERALDA",
                    (AttackType.LightPunch, 55),
                    (AttackType.ComboPunchFinisher, 70),
                    (AttackType.HeavyKick, 80),
                    (AttackType.Special, 125),
                    shockwaveRadius: 5.8f,
                    shockwaveImpulse: 8.0f),
                "Enomoto" => CreateFourStepUltimate(
                    "DUELO DO CAVALHEIRO",
                    (AttackType.HeavyPunch, 60),
                    (AttackType.ComboPunchFinisher, 75),
                    (AttackType.HeavyKick, 80),
                    (AttackType.Special, 125),
                    shockwaveRadius: 5.8f,
                    shockwaveImpulse: 8.2f),
                "Gabubu" => CreateFourStepUltimate(
                    "SOLO DESTRUIDOR",
                    (AttackType.LightPunch, 55),
                    (AttackType.ComboPunchFinisher, 70),
                    (AttackType.ComboKickFinisher, 80),
                    (AttackType.Special, 125),
                    shockwaveRadius: 5.8f,
                    shockwaveImpulse: 8.2f),
                "Inganeis" => CreateFourStepUltimate(
                    "DECRETO SUPREMO",
                    (AttackType.HeavyPunch, 70),
                    (AttackType.ComboPunchFinisher, 80),
                    (AttackType.ComboKickFinisher, 90),
                    (AttackType.Special, 130),
                    shockwaveRadius: 6.5f,
                    shockwaveImpulse: 9.6f),
                _ => CreateFourStepUltimate(
                    "GOLPE DEFINITIVO",
                    (AttackType.HeavyPunch, 60),
                    (AttackType.ComboPunchFinisher, 70),
                    (AttackType.ComboKickFinisher, 80),
                    (AttackType.Special, 120),
                    shockwaveRadius: 5.8f,
                    shockwaveImpulse: 8.0f),
            };
        }

        private static UltimateMoveDefinition CreateFourStepUltimate(
            string ultimateName,
            (AttackType anim, int dmg) s1,
            (AttackType anim, int dmg) s2,
            (AttackType anim, int dmg) s3,
            (AttackType anim, int dmg) s4,
            float shockwaveRadius,
            float shockwaveImpulse)
        {
            return new UltimateMoveDefinition
            {
                ultimateName = ultimateName,
                flashFreezeTicks = 20,
                minimumComboDamageScale = 0.70f,
                finisherKnockback = 5.8f,
                steps = new[]
                {
                    new UltimateChoreographyStep
                    {
                        animationAttack = s1.anim,
                        durationTicks = 20,
                        impactTick = 10,
                        damage = s1.dmg,
                        hitstopTicks = 7,
                        attackerAdvanceX = 0.24f,
                        defenderPushX = 0.14f,
                        defenderLaunchVelocityY = 0.0f,
                        cameraDistance = 3.55f,
                        cameraSideOffset = 0.30f,
                        cameraHeightBias = 0.00f,
                        cameraYawDegrees = 11.0f,
                        triggerStageShockwave = false,
                        shockwaveRadius = 0f,
                        shockwaveImpulse = 0f,
                        isFinisher = false
                    },
                    new UltimateChoreographyStep
                    {
                        animationAttack = s2.anim,
                        durationTicks = 20,
                        impactTick = 10,
                        damage = s2.dmg,
                        hitstopTicks = 8,
                        attackerAdvanceX = 0.28f,
                        defenderPushX = 0.16f,
                        defenderLaunchVelocityY = 0.0f,
                        cameraDistance = 3.25f,
                        cameraSideOffset = -0.32f,
                        cameraHeightBias = 0.04f,
                        cameraYawDegrees = -11.0f,
                        triggerStageShockwave = false,
                        shockwaveRadius = 0f,
                        shockwaveImpulse = 0f,
                        isFinisher = false
                    },
                    new UltimateChoreographyStep
                    {
                        animationAttack = s3.anim,
                        durationTicks = 22,
                        impactTick = 11,
                        damage = s3.dmg,
                        hitstopTicks = 10,
                        attackerAdvanceX = 0.30f,
                        defenderPushX = 0.12f,
                        defenderLaunchVelocityY = 5.4f,
                        cameraDistance = 3.05f,
                        cameraSideOffset = 0.26f,
                        cameraHeightBias = 0.10f,
                        cameraYawDegrees = 13.0f,
                        triggerStageShockwave = true,
                        shockwaveRadius = 3.8f,
                        shockwaveImpulse = 4.8f,
                        isFinisher = false
                    },
                    new UltimateChoreographyStep
                    {
                        animationAttack = s4.anim,
                        durationTicks = 34,
                        impactTick = 16,
                        damage = s4.dmg,
                        hitstopTicks = 16,
                        attackerAdvanceX = 0.36f,
                        defenderPushX = 0.0f,
                        defenderLaunchVelocityY = 0.0f,
                        cameraDistance = 2.80f,
                        cameraSideOffset = 0.0f,
                        cameraHeightBias = 0.04f,
                        cameraYawDegrees = -10.0f,
                        triggerStageShockwave = true,
                        shockwaveRadius = shockwaveRadius,
                        shockwaveImpulse = shockwaveImpulse,
                        isFinisher = true
                    }
                }
            };
        }

        private static MoveData CreateOrUpdateOverheadFinisherOverride(
            string fighterName,
            FightingArchetype archetype,
            string folder,
            MoveData basePunchFinisher)
        {
            if (basePunchFinisher == null)
            {
                return null;
            }

            string assetPath = $"{folder}/MoveData_{fighterName}_OverheadFinisher.asset";
            MoveData move = AssetDatabase.LoadAssetAtPath<MoveData>(assetPath);
            if (move == null)
            {
                move = ScriptableObject.CreateInstance<MoveData>();
                AssetDatabase.CreateAsset(move, assetPath);
            }

            string displayName = archetype switch
            {
                FightingArchetype.HeavyBrawler => "Quebra-Guarda Pesado",
                FightingArchetype.StreetScrappy => "Martelada de Rua",
                FightingArchetype.TechnicalStriker => "Golpe Celeste",
                FightingArchetype.BossExecutive => "Ordem Executiva",
                _ => "Impacto Relâmpago"
            };

            move.Configure(
                displayName,
                AttackType.ComboPunchFinisher,
                basePunchFinisher.startupTicks,
                basePunchFinisher.activeTicks,
                basePunchFinisher.recoveryTicks,
                basePunchFinisher.damage + 8,
                basePunchFinisher.hitstunTicks + 2,
                basePunchFinisher.blockstunTicks + 1,
                basePunchFinisher.hitstopTicks,
                basePunchFinisher.knockback + 0.3f,
                HitHeight.Overhead,
                knockdown: true,
                basePunchFinisher.hitboxCenterOffset,
                basePunchFinisher.hitboxSize,
                basePunchFinisher.chipDamage + 4,
                Mathf.Max(2.8f, basePunchFinisher.lungeSpeed),
                isThrowValue: false,
                airOnlyValue: false);
            EditorUtility.SetDirty(move);
            return move;
        }

        private static ComboStringDefinition[] BuildArchetypeComboStrings(
            FightingArchetype archetype,
            MoveData overheadFinisherOverride)
        {
            (string overheadName, string kickName, string lowName, string pressureName) = archetype switch
            {
                FightingArchetype.HeavyBrawler => ("QUEBRA-GUARDA", "DEMOLIÇÃO PESADA", "RASTEIRA BRUTAL", "ESMAGAMENTO"),
                FightingArchetype.StreetScrappy => ("QUEBRA-CRÂNIO", "GIRO DE RUA", "CORTE BAIXO", "PRESSÃO DA QUEBRADA"),
                FightingArchetype.TechnicalStriker => ("GOLPE CELESTE", "ROTAÇÃO MARCIAL", "VARREDURA SOMBRIA", "ESTILO PRECISO"),
                FightingArchetype.BossExecutive => ("ORDEM EXECUTIVA", "VETO ABSOLUTO", "CORTE DE VERBA", "DEMISSÃO SUMÁRIA"),
                _ => ("IMPACTO VELOZ", "FURACÃO ÁGIL", "RELÂMPAGO RASTEIRO", "COMBO RELÂMPAGO")
            };

            bool bossPressureKick = archetype == FightingArchetype.BossExecutive;
            return new[]
            {
                // 1. LP -> LP -> HP (ComboPunchFinisher with Overhead stepMoveOverride — breaks crouch guard!)
                new ComboStringDefinition
                {
                    stringName = overheadName,
                    allowSpecialOrExCancelOnEnd = true,
                    steps = new[]
                    {
                        new ComboStringStep { inputButton = FighterInputButton.LightPunch, requireCrouch = false, attackType = AttackType.LightPunch },
                        new ComboStringStep { inputButton = FighterInputButton.LightPunch, requireCrouch = false, attackType = AttackType.LightPunch },
                        new ComboStringStep { inputButton = FighterInputButton.HeavyPunch, requireCrouch = false, attackType = AttackType.ComboPunchFinisher, stepMoveOverride = overheadFinisherOverride },
                    }
                },
                // 2. LP -> LK -> HK (3 distinct attacks ending in ComboKickFinisher knockdown)
                new ComboStringDefinition
                {
                    stringName = kickName,
                    allowSpecialOrExCancelOnEnd = true,
                    steps = new[]
                    {
                        new ComboStringStep { inputButton = FighterInputButton.LightPunch, requireCrouch = false, attackType = AttackType.LightPunch },
                        new ComboStringStep { inputButton = FighterInputButton.LightKick,  requireCrouch = false, attackType = AttackType.LightKick },
                        new ComboStringStep { inputButton = FighterInputButton.HeavyKick,  requireCrouch = false, attackType = AttackType.ComboKickFinisher },
                    }
                },
                // 3. LK -> LP -> Down+HK (Low starter into punch into CrouchKick sweep — breaks standing guard!)
                new ComboStringDefinition
                {
                    stringName = lowName,
                    allowSpecialOrExCancelOnEnd = true,
                    steps = new[]
                    {
                        new ComboStringStep { inputButton = FighterInputButton.LightKick,  requireCrouch = false, attackType = AttackType.LightKick },
                        new ComboStringStep { inputButton = FighterInputButton.LightPunch, requireCrouch = false, attackType = AttackType.LightPunch },
                        new ComboStringStep { inputButton = FighterInputButton.HeavyKick,  requireCrouch = true,  attackType = AttackType.CrouchKick },
                    }
                },
                // 4. LP -> HP -> HP (or LP -> HP -> HK for BossExecutive "DEMISSÃO SUMÁRIA")
                new ComboStringDefinition
                {
                    stringName = pressureName,
                    allowSpecialOrExCancelOnEnd = true,
                    steps = new[]
                    {
                        new ComboStringStep { inputButton = FighterInputButton.LightPunch, requireCrouch = false, attackType = AttackType.LightPunch },
                        new ComboStringStep { inputButton = FighterInputButton.HeavyPunch, requireCrouch = false, attackType = AttackType.HeavyPunch },
                        new ComboStringStep
                        {
                            inputButton = bossPressureKick ? FighterInputButton.HeavyKick : FighterInputButton.HeavyPunch,
                            requireCrouch = false,
                            attackType = bossPressureKick ? AttackType.ComboKickFinisher : AttackType.ComboPunchFinisher
                        },
                    }
                },
            };
        }

        /// <summary>
        /// One-call helper to scaffold a future fighter's moveset and AnimatorOverrideController
        /// using the appropriate weight-class preset.
        /// </summary>
        public static void SetupFighterFromPreset(
            string fighterName,
            FightingArchetype archetype,
            string fighterDataPath,
            string prefabPath,
            string fbxPath,
            string overridePath,
            string expectedTakePrefix)
        {
            FighterData data = AssetDatabase.LoadAssetAtPath<FighterData>(fighterDataPath);
            if (data == null) throw new InvalidOperationException($"FighterData missing at {fighterDataPath}");

            ReimportAndConfigureFbxClips(fbxPath, expectedTakePrefix);
            EnsureAttackExitTransitions(BaseControllerPath);
            AnimatorOverrideController aoc = CreateOrUpdateOverrideController(overridePath, BaseControllerPath, fbxPath);
            AssignAnimatorControllerToPrefab(prefabPath, aoc);
            MoveSpec[] specs = GetWeightClassPresetSpecs(data.WeightCategory);
            CreateOrUpdateFighterMoveset(fighterName, archetype, fighterDataPath, specs);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void SetupCompleteFighter(
            string fighterName,
            FightingArchetype archetype,
            float heightMeters,
            float weightKg,
            float walkForwardSpeed,
            float walkBackwardSpeed,
            float jumpForce,
            string fbxPath,
            string expectedTakePrefix,
            string overridePath,
            string materialPath,
            string textureFolder,
            string prefabPath,
            string fighterDataPath,
            int maxHealth = 1000,
            bool isSecretBoss = false,
            bool unlockedByDefault = true,
            float fbxBakedHeightMeters = 0f)
        {
            Material mat = CreateOrUpdateUrpMaterial(materialPath, textureFolder);
            ReimportAndConfigureFbxClips(fbxPath, expectedTakePrefix);
            EnsureAttackExitTransitions(BaseControllerPath);
            AnimatorOverrideController aoc = CreateOrUpdateOverrideController(overridePath, BaseControllerPath, fbxPath);

            FighterData data = CreateOrUpdateFighterData(
                fighterDataPath,
                fighterName,
                archetype,
                heightMeters,
                weightKg,
                walkForwardSpeed,
                walkBackwardSpeed,
                jumpForce,
                maxHealth,
                isSecretBoss,
                unlockedByDefault,
                fbxBakedHeightMeters);

            MoveSpec[] specs = BuildArchetypeMoveSpecs(data.WeightCategory, archetype, fighterName);
            CreateOrUpdateFighterMoveset(fighterName, archetype, fighterDataPath, specs);

            GameObject prefab = CreateOrUpdateFighterPrefab(prefabPath, fighterName, fbxPath, mat, aoc, data);
            data.prefab = prefab;
            EditorUtility.SetDirty(data);
        }

        private static MoveSpec[] BuildArchetypeMoveSpecs(WeightClass weightClass, FightingArchetype archetype, string fighterName = null)
        {
            var list = new List<MoveSpec>(GetWeightClassPresetSpecs(weightClass));
            MoveSpec[] specs = list.ToArray();

            MoveSpec baseHp = default;
            MoveSpec baseHk = default;
            foreach (MoveSpec s in specs)
            {
                if (s.Type == AttackType.HeavyPunch) baseHp = s;
                else if (s.Type == AttackType.HeavyKick) baseHk = s;
            }

            bool armorExHp = archetype == FightingArchetype.HeavyBrawler ||
                             archetype == FightingArchetype.StreetScrappy ||
                             archetype == FightingArchetype.BossExecutive;
            bool antiAirExHk = archetype == FightingArchetype.AgileStriker || archetype == FightingArchetype.TechnicalStriker;

            var exHpSpec = new MoveSpec
            {
                MoveName = "EX Soco Forte",
                Type = AttackType.ExHeavyPunch,
                Startup = Mathf.Max(4, baseHp.Startup - 2),
                Active = baseHp.Active + 1,
                Recovery = Mathf.Max(10, baseHp.Recovery - 2),
                Damage = Mathf.RoundToInt(baseHp.Damage * 1.30f),
                ChipDamage = 18,
                Hitstun = baseHp.Hitstun + 4,
                Blockstun = baseHp.Blockstun + 3,
                Hitstop = baseHp.Hitstop + 2,
                Knockback = baseHp.Knockback + 0.8f,
                Height = HitHeight.Mid,
                CausesKnockdown = false,
                HitboxOffset = baseHp.HitboxOffset + new Vector2(0.08f, 0f),
                HitboxSize = baseHp.HitboxSize + new Vector2(0.14f, 0.08f),
                LungeSpeed = armorExHp ? 2.2f : 4.2f,
                SuperCost = FighterData.ExSuperCost,
                IsExMove = true,
                ArmorStartTick = armorExHp ? 2 : 0,
                ArmorEndTick = armorExHp ? (Mathf.Max(4, baseHp.Startup - 2) + baseHp.Active + 1) : 0,
            };

            var exHkSpec = new MoveSpec
            {
                MoveName = "EX Chute Forte",
                Type = AttackType.ExHeavyKick,
                Startup = Mathf.Max(5, baseHk.Startup - 2),
                Active = baseHk.Active + 1,
                Recovery = Mathf.Max(12, baseHk.Recovery - 2),
                Damage = Mathf.RoundToInt(baseHk.Damage * 1.30f),
                ChipDamage = 20,
                Hitstun = baseHk.Hitstun + 4,
                Blockstun = baseHk.Blockstun + 3,
                Hitstop = baseHk.Hitstop + 2,
                Knockback = baseHk.Knockback + 0.9f,
                Height = HitHeight.High,
                CausesKnockdown = true,
                HitboxOffset = baseHk.HitboxOffset + new Vector2(0.10f, 0.04f),
                HitboxSize = baseHk.HitboxSize + new Vector2(0.16f, 0.14f),
                LungeSpeed = antiAirExHk ? 3.0f : 2.6f,
                SuperCost = FighterData.ExSuperCost,
                IsExMove = true,
                AntiAirInvulnerable = antiAirExHk,
                AntiAirStartTick = antiAirExHk ? 1 : 0,
                AntiAirEndTick = antiAirExHk ? (Mathf.Max(5, baseHk.Startup - 2) + baseHk.Active + 1) : 0,
            };

            MoveSpec specialSpec;
            switch (archetype)
            {
                case FightingArchetype.HeavyBrawler:
                    specialSpec = new MoveSpec
                    {
                        MoveName = "Martelo do Asfalto",
                        Type = AttackType.Special,
                        Startup = 12,
                        Active = 5,
                        Recovery = 20,
                        Damage = 250,
                        ChipDamage = 35,
                        Hitstun = 27,
                        Blockstun = 18,
                        Hitstop = 14,
                        Knockback = 5.4f,
                        Height = HitHeight.Mid,
                        CausesKnockdown = true,
                        HitboxOffset = new Vector2(0.92f, 1.16f),
                        HitboxSize = new Vector2(1.18f, 0.72f),
                        LungeSpeed = 1.8f,
                        SpecialMechanic = SpecialMechanicType.ArmoredSmash,
                        SuperCost = FighterData.SpecialSuperCost,
                        ArmorStartTick = 2,
                        ArmorEndTick = 16,
                        SuperFreezeTicks = 14,
                    };
                    break;

                case FightingArchetype.BossExecutive:
                    for (int i = 0; i < specs.Length; i++)
                    {
                        if (specs[i].Type == AttackType.HeavyPunch)
                        {
                            specs[i].MoveName = "Martelada do Gabinete";
                            specs[i].HitboxOffset = new Vector2(0.84f, 1.16f);
                            specs[i].HitboxSize = new Vector2(1.06f, 0.54f);
                        }
                        else if (specs[i].Type == AttackType.HeavyKick)
                        {
                            specs[i].MoveName = "Veto Absoluto";
                            specs[i].HitboxOffset = new Vector2(0.92f, 1.22f);
                            specs[i].HitboxSize = new Vector2(1.18f, 0.60f);
                        }
                    }
                    specialSpec = new MoveSpec
                    {
                        MoveName = "Decreto de Ferro",
                        Type = AttackType.Special,
                        Startup = 12,
                        Active = 5,
                        Recovery = 20,
                        Damage = 255,
                        ChipDamage = 35,
                        Hitstun = 28,
                        Blockstun = 18,
                        Hitstop = 14,
                        Knockback = 5.5f,
                        Height = HitHeight.Mid,
                        CausesKnockdown = true,
                        HitboxOffset = new Vector2(0.94f, 1.14f),
                        HitboxSize = new Vector2(1.24f, 0.76f),
                        LungeSpeed = 1.8f,
                        SpecialMechanic = SpecialMechanicType.BossDecree,
                        SuperCost = FighterData.SpecialSuperCost,
                        ArmorStartTick = 2,
                        ArmorEndTick = 16,
                        SpawnsProjectile = true,
                        ProjectileSpeed = 9.0f,
                        ProjectileLifetimeTicks = 55,
                        ProjectileSpawnOffset = new Vector2(0.75f, 1.12f),
                        ProjectileHitboxSize = new Vector2(0.68f, 0.56f),
                        SuperFreezeTicks = 14,
                    };
                    break;

                case FightingArchetype.StreetScrappy:
                    for (int i = 0; i < specs.Length; i++)
                    {
                        if (specs[i].Type == AttackType.HeavyPunch)
                        {
                            specs[i].HitboxOffset = new Vector2(0.82f, 1.18f);
                            specs[i].HitboxSize = new Vector2(1.06f, 0.50f);
                        }
                    }
                    if (string.Equals(fighterName, "Gabubu", StringComparison.Ordinal))
                    {
                        // Light StreetScrappy (29-frame Special clip: 9 + 4 + 16; Hit 1 ticks 10..13, Hit 2 ticks 15..17)
                        specialSpec = new MoveSpec
                        {
                            MoveName = "Riff Destruidor",
                            Type = AttackType.Special,
                            Startup = 9,
                            Active = 4,
                            Recovery = 16,
                            Damage = 95,
                            SecondHitDamage = 135,
                            SecondActiveStartTick = 15,
                            SecondActiveEndTick = 17,
                            ChipDamage = 28,
                            Hitstun = 25,
                            Blockstun = 17,
                            Hitstop = 12,
                            Knockback = 4.4f,
                            Height = HitHeight.Mid,
                            CausesKnockdown = true,
                            HitboxOffset = new Vector2(0.86f, 1.12f),
                            HitboxSize = new Vector2(1.14f, 0.64f),
                            LungeSpeed = 3.6f,
                            SpecialMechanic = SpecialMechanicType.MultiHitRush,
                            SuperCost = FighterData.SpecialSuperCost,
                            SuperFreezeTicks = 14,
                        };
                    }
                    else
                    {
                        // Medium StreetScrappy (33-frame Special clip: 10 + 5 + 18; Hit 1 ticks 11..15, Hit 2 ticks 17..19)
                        specialSpec = new MoveSpec
                        {
                            MoveName = "Sequência de Rua",
                            Type = AttackType.Special,
                            Startup = 10,
                            Active = 5,
                            Recovery = 18,
                            Damage = 105,
                            SecondHitDamage = 145,
                            SecondActiveStartTick = 17,
                            SecondActiveEndTick = 19,
                            ChipDamage = 30,
                            Hitstun = 25,
                            Blockstun = 17,
                            Hitstop = 12,
                            Knockback = 4.6f,
                            Height = HitHeight.Mid,
                            CausesKnockdown = true,
                            HitboxOffset = new Vector2(0.88f, 1.18f),
                            HitboxSize = new Vector2(1.16f, 0.66f),
                            LungeSpeed = 3.5f,
                            SpecialMechanic = SpecialMechanicType.MultiHitRush,
                            SuperCost = FighterData.SpecialSuperCost,
                            SuperFreezeTicks = 14,
                        };
                    }
                    break;

                case FightingArchetype.TechnicalStriker:
                    for (int i = 0; i < specs.Length; i++)
                    {
                        if (specs[i].Type == AttackType.LightPunch)
                        {
                            specs[i].Damage += 2;
                            specs[i].HitboxOffset = new Vector2(0.64f, 1.12f);
                        }
                        else if (specs[i].Type == AttackType.LightKick)
                        {
                            specs[i].Damage += 2;
                            specs[i].HitboxOffset = new Vector2(0.72f, 0.48f);
                        }
                    }
                    if (string.Equals(fighterName, "Enomoto", StringComparison.Ordinal))
                    {
                        // Medium TechnicalStriker (33-frame Special clip: 10 + 5 + 18)
                        specialSpec = new MoveSpec
                        {
                            MoveName = "Estocada do Cavalheiro",
                            Type = AttackType.Special,
                            Startup = 10,
                            Active = 5,
                            Recovery = 18,
                            Damage = 220,
                            ChipDamage = 30,
                            Hitstun = 26,
                            Blockstun = 17,
                            Hitstop = 12,
                            Knockback = 4.5f,
                            Height = HitHeight.Mid,
                            CausesKnockdown = true,
                            HitboxOffset = new Vector2(0.92f, 1.18f),
                            HitboxSize = new Vector2(1.16f, 0.58f),
                            LungeSpeed = 1.6f,
                            SpecialMechanic = SpecialMechanicType.ProjectileShot,
                            SuperCost = FighterData.SpecialSuperCost,
                            SpawnsProjectile = true,
                            ProjectileSpeed = 8.5f,
                            ProjectileLifetimeTicks = 55,
                            ProjectileSpawnOffset = new Vector2(0.72f, 1.20f),
                            ProjectileHitboxSize = new Vector2(0.60f, 0.50f),
                            SuperFreezeTicks = 14,
                        };
                    }
                    else
                    {
                        // Light TechnicalStriker (29-frame Special clip: 9 + 4 + 16)
                        specialSpec = new MoveSpec
                        {
                            MoveName = "Golpe Sombrio",
                            Type = AttackType.Special,
                            Startup = 9,
                            Active = 4,
                            Recovery = 16,
                            Damage = 210,
                            ChipDamage = 28,
                            Hitstun = 25,
                            Blockstun = 16,
                            Hitstop = 12,
                            Knockback = 4.4f,
                            Height = HitHeight.Mid,
                            CausesKnockdown = true,
                            HitboxOffset = new Vector2(0.90f, 1.14f),
                            HitboxSize = new Vector2(1.14f, 0.58f),
                            LungeSpeed = 1.5f,
                            SpecialMechanic = SpecialMechanicType.ProjectileShot,
                            SuperCost = FighterData.SpecialSuperCost,
                            SpawnsProjectile = true,
                            ProjectileSpeed = 8.5f,
                            ProjectileLifetimeTicks = 55,
                            ProjectileSpawnOffset = new Vector2(0.70f, 1.15f),
                            ProjectileHitboxSize = new Vector2(0.58f, 0.48f),
                            SuperFreezeTicks = 14,
                        };
                    }
                    break;

                default: // AgileStriker (Rochard / Isaac)
                    for (int i = 0; i < specs.Length; i++)
                    {
                        if (specs[i].Type == AttackType.LightKick)
                        {
                            specs[i].HitboxOffset = new Vector2(0.78f, 0.54f);
                            specs[i].HitboxSize = new Vector2(0.92f, 0.44f);
                        }
                        else if (specs[i].Type == AttackType.HeavyKick)
                        {
                            specs[i].Knockback = 3.0f;
                            specs[i].HitboxOffset = new Vector2(0.88f, 1.24f);
                            specs[i].HitboxSize = new Vector2(1.08f, 0.56f);
                        }
                    }
                    if (string.Equals(fighterName, "Isaac", StringComparison.Ordinal))
                    {
                        // Light AgileStriker (27-frame Special clip: 8 + 4 + 15)
                        specialSpec = new MoveSpec
                        {
                            MoveName = "Punho Esmeralda",
                            Type = AttackType.Special,
                            Startup = 8,
                            Active = 4,
                            Recovery = 15,
                            Damage = 225,
                            ChipDamage = 28,
                            Hitstun = 25,
                            Blockstun = 16,
                            Hitstop = 12,
                            Knockback = 4.3f,
                            Height = HitHeight.High,
                            CausesKnockdown = true,
                            HitboxOffset = new Vector2(0.84f, 1.30f),
                            HitboxSize = new Vector2(1.22f, 1.08f),
                            LungeSpeed = 4.0f,
                            SpecialMechanic = SpecialMechanicType.AntiAirSpin,
                            SuperCost = FighterData.SpecialSuperCost,
                            AntiAirInvulnerable = true,
                            AntiAirStartTick = 1,
                            AntiAirEndTick = 14,
                            SuperFreezeTicks = 14,
                        };
                    }
                    else
                    {
                        // Light AgileStriker (27-frame Special clip: 8 + 4 + 15)
                        specialSpec = new MoveSpec
                        {
                            MoveName = "Tornado Relâmpago",
                            Type = AttackType.Special,
                            Startup = 8,
                            Active = 4,
                            Recovery = 15,
                            Damage = 225,
                            ChipDamage = 26,
                            Hitstun = 25,
                            Blockstun = 16,
                            Hitstop = 12,
                            Knockback = 4.4f,
                            Height = HitHeight.High,
                            CausesKnockdown = true,
                            HitboxOffset = new Vector2(0.86f, 1.32f),
                            HitboxSize = new Vector2(1.26f, 1.05f),
                            LungeSpeed = 4.2f,
                            SpecialMechanic = SpecialMechanicType.AntiAirSpin,
                            SuperCost = FighterData.SpecialSuperCost,
                            AntiAirInvulnerable = true,
                            AntiAirStartTick = 1,
                            AntiAirEndTick = 14,
                            SuperFreezeTicks = 14,
                        };
                    }
                    break;
            }

            list = new List<MoveSpec>(specs) { exHpSpec, exHkSpec, specialSpec };
            return list.ToArray();
        }

        private static void SetPrebakedHeightFlag(string fighterDataPath, bool prebaked)
        {
            FighterData data = AssetDatabase.LoadAssetAtPath<FighterData>(fighterDataPath);
            if (data != null && data.fbxHeightPrebaked != prebaked)
            {
                data.fbxHeightPrebaked = prebaked;
                EditorUtility.SetDirty(data);
            }
        }

        public static Material CreateOrUpdateUrpMaterial(string materialPath, string textureFolder)
        {
            EnsureFolderExists(Path.GetDirectoryName(materialPath)?.Replace('\\', '/'));

            string baseColorPath = $"{textureFolder}/meshy_basecolor.png";
            string metallicPath = $"{textureFolder}/meshy_metallic_smoothness.png";
            string normalPath = $"{textureFolder}/meshy_normal.png";

            var normalImporter = AssetImporter.GetAtPath(normalPath) as TextureImporter;
            if (normalImporter != null && normalImporter.textureType != TextureImporterType.NormalMap)
            {
                normalImporter.textureType = TextureImporterType.NormalMap;
                normalImporter.SaveAndReimport();
            }

            Texture2D baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(baseColorPath);
            Texture2D metallicTex = AssetDatabase.LoadAssetAtPath<Texture2D>(metallicPath);
            Texture2D normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            if (baseTex == null)
            {
                throw new InvalidOperationException($"Missing basecolor texture at {baseColorPath}");
            }

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                throw new InvalidOperationException("Universal Render Pipeline/Lit shader not found.");
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, materialPath);
            }
            else if (mat.shader != urpLit)
            {
                mat.shader = urpLit;
            }

            mat.SetColor("_BaseColor", Color.white);
            mat.SetColor("_Color", Color.white);
            mat.SetTexture("_BaseMap", baseTex);
            mat.SetTexture("_MainTex", baseTex);

            if (metallicTex != null)
            {
                mat.SetTexture("_MetallicGlossMap", metallicTex);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }

            if (normalTex != null)
            {
                mat.SetTexture("_BumpMap", normalTex);
                mat.SetFloat("_BumpScale", 1.0f);
                mat.EnableKeyword("_NORMALMAP");
            }

            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.35f);
            mat.SetFloat("_GlossMapScale", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static FighterData CreateOrUpdateFighterData(
            string fighterDataPath,
            string fighterName,
            FightingArchetype archetype,
            float heightMeters,
            float weightKg,
            float walkForwardSpeed,
            float walkBackwardSpeed,
            float jumpForce,
            int maxHealth = 1000,
            bool isSecretBoss = false,
            bool unlockedByDefault = true,
            float fbxBakedHeightMeters = 0f)
        {
            EnsureFolderExists(Path.GetDirectoryName(fighterDataPath)?.Replace('\\', '/'));

            FighterData data = AssetDatabase.LoadAssetAtPath<FighterData>(fighterDataPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<FighterData>();
                AssetDatabase.CreateAsset(data, fighterDataPath);
            }

            data.fighterName = fighterName;
            data.archetype = archetype;
            data.isSecretBoss = isSecretBoss;
            data.unlockedByDefault = unlockedByDefault;
            data.heightMeters = heightMeters;
            data.weightKg = weightKg;
            data.fbxHeightPrebaked = true;
            data.fbxBakedHeightMeters = fbxBakedHeightMeters > 0.1f ? fbxBakedHeightMeters : heightMeters;
            data.maxHealth = maxHealth;
            data.walkForwardSpeed = walkForwardSpeed;
            data.walkBackwardSpeed = walkBackwardSpeed;
            data.crouchWalkForwardSpeed = 2.0f;
            data.crouchWalkBackwardSpeed = 1.55f;
            data.dashForwardSpeed = 7.2f;
            data.dashForwardTicks = 14;
            data.dashBackwardSpeed = 6.2f;
            data.dashBackwardTicks = 16;
            data.backdashInvulnerableTicks = 5;
            data.jumpForce = jumpForce;
            data.baseGravity = 28.0f;
            data.crouchHeightRatio = 0.62f;
            data.pushboxRadius = 0.36f;
            EditorUtility.SetDirty(data);
            return data;
        }

        public static GameObject CreateOrUpdateFighterPrefab(
            string prefabPath,
            string fighterName,
            string fbxPath,
            Material material,
            RuntimeAnimatorController controller,
            FighterData fighterData)
        {
            EnsureFolderExists(Path.GetDirectoryName(prefabPath)?.Replace('\\', '/'));

            GameObject fbxRoot = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbxRoot == null)
            {
                throw new InvalidOperationException($"FBX asset not found at {fbxPath}");
            }

            Avatar fbxAvatar = null;
            foreach (UnityEngine.Object subAsset in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (subAsset is Avatar av)
                {
                    fbxAvatar = av;
                    break;
                }
            }

            GameObject root = new GameObject($"Fighter_{fighterName}");
            try
            {
                if (StagePhysicsLayers.HasDedicatedLayers)
                {
                    root.layer = StagePhysicsLayers.FighterHurtboxLayer;
                }

                CapsuleCollider hurtbox = root.AddComponent<CapsuleCollider>();
                hurtbox.isTrigger = true;
                hurtbox.radius = fighterData.pushboxRadius;
                hurtbox.height = fighterData.heightMeters;
                hurtbox.center = new Vector3(0f, fighterData.heightMeters * 0.5f, 0f);

                Rigidbody hurtboxRb = root.AddComponent<Rigidbody>();
                hurtboxRb.isKinematic = true;
                hurtboxRb.useGravity = false;
                hurtboxRb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                hurtboxRb.interpolation = RigidbodyInterpolation.None;

                PlayerInputHandler inputHandler = root.AddComponent<PlayerInputHandler>();
                FighterController controllerComp = root.AddComponent<FighterController>();

                GameObject visual = PrefabUtility.InstantiatePrefab(fbxRoot, root.transform) as GameObject;
                if (visual == null)
                {
                    throw new InvalidOperationException($"Failed to instantiate {fbxPath} into prefab.");
                }

                visual.name = "Visual";
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                visual.transform.localScale = Vector3.one;

                foreach (SkinnedMeshRenderer smr in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    smr.sharedMaterial = material;
                }

                Animator anim = visual.GetComponent<Animator>();
                if (anim == null)
                {
                    anim = visual.AddComponent<Animator>();
                }
                if (fbxAvatar != null)
                {
                    anim.avatar = fbxAvatar;
                }
                anim.runtimeAnimatorController = controller;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                anim.applyRootMotion = false;

                var so = new SerializedObject(controllerComp);
                so.FindProperty("fighterData").objectReferenceValue = fighterData;
                so.FindProperty("visualRoot").objectReferenceValue = visual.transform;
                so.FindProperty("hurtboxCollider").objectReferenceValue = hurtbox;
                so.FindProperty("fighterAnimator").objectReferenceValue = anim;
                so.FindProperty("squashVisualOnCrouch").boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();

                // Dedicated child on FighterDebrisPusher layer (12) for one-way kinematic -> dynamic debris pushing
                GameObject pusherGo = new GameObject(FighterDebrisPusher.DefaultChildName);
                pusherGo.transform.SetParent(root.transform, false);
                pusherGo.transform.localPosition = Vector3.zero;
                pusherGo.transform.localRotation = Quaternion.identity;
                pusherGo.transform.localScale = Vector3.one;
                int pusherLayer = LayerMask.NameToLayer(StagePhysicsLayers.FighterDebrisPusherLayerName);
                if (pusherLayer >= 0) pusherGo.layer = pusherLayer;

                CapsuleCollider pusherCol = pusherGo.AddComponent<CapsuleCollider>();
                pusherCol.isTrigger = false;
                pusherCol.radius = fighterData.pushboxRadius * 1.05f;
                pusherCol.height = fighterData.heightMeters;
                pusherCol.center = new Vector3(0f, fighterData.heightMeters * 0.5f, 0f);

                Rigidbody pusherRb = pusherGo.AddComponent<Rigidbody>();
                pusherRb.isKinematic = true;
                pusherRb.useGravity = false;
                pusherRb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                pusherRb.interpolation = RigidbodyInterpolation.None;

                FighterDebrisPusher pusher = pusherGo.AddComponent<FighterDebrisPusher>();
                var pusherSo = new SerializedObject(pusher);
                pusherSo.FindProperty("fighter").objectReferenceValue = controllerComp;
                pusherSo.FindProperty("body").objectReferenceValue = pusherRb;
                pusherSo.FindProperty("pusherCollider").objectReferenceValue = pusherCol;
                pusherSo.ApplyModifiedPropertiesWithoutUndo();

                _ = inputHandler;
                return PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        public static void UpdateFighterRoster(params string[] orderedDataPaths)
        {
            FighterRoster roster = AssetDatabase.LoadAssetAtPath<FighterRoster>(FighterRosterPath);
            if (roster == null)
            {
                throw new InvalidOperationException($"FighterRoster not found at {FighterRosterPath}");
            }

            var fighters = new List<FighterData>();
            foreach (string path in orderedDataPaths)
            {
                FighterData data = AssetDatabase.LoadAssetAtPath<FighterData>(path);
                if (data == null)
                {
                    throw new InvalidOperationException($"FighterData missing for roster at {path}");
                }
                fighters.Add(data);
            }

            var so = new SerializedObject(roster);
            SerializedProperty listProp = so.FindProperty("fighters");
            listProp.ClearArray();
            listProp.arraySize = fighters.Count;
            for (int i = 0; i < fighters.Count; i++)
            {
                listProp.GetArrayElementAtIndex(i).objectReferenceValue = fighters[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(roster);
        }

        /// <summary>
        /// Ensures serialized Super Gauge and Combo Counter widgets exist in Arena_Favela and Training scenes,
        /// then restores MainMenu as the active scene.
        /// </summary>
        public static void SerializeFightHudInScenes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            string[] fightScenePaths =
            {
                "Assets/UnDFight/Scenes/Arena_Favela.unity",
                "Assets/UnDFight/Scenes/Training.unity"
            };

            foreach (string scenePath in fightScenePaths)
            {
                if (!File.Exists(scenePath))
                {
                    continue;
                }

                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                FightHUD hud = UnityEngine.Object.FindAnyObjectByType<FightHUD>();
                if (hud != null)
                {
                    hud.EnsureSuperAndComboWidgets();
                    EditorUtility.SetDirty(hud);
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }

            const string mainMenuPath = "Assets/UnDFight/Scenes/MainMenu.unity";
            if (File.Exists(mainMenuPath))
            {
                EditorSceneManager.OpenScene(mainMenuPath, OpenSceneMode.Single);
            }
        }

        private static void EnsureFolderExists(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath)) return;
            string parent = Path.GetDirectoryName(assetFolderPath)?.Replace('\\', '/');
            string leaf = Path.GetFileName(assetFolderPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolderExists(parent);
            }
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
