using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace UnDFight.Tests
{
    public class WeightClassAndMovesetTests
    {
        private readonly List<UnityEngine.Object> _createdObjects = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            _createdObjects.Add(obj);
            return obj;
        }

        [Test]
        public void GetWeightClass_Boundaries_ClassifyLightMediumAndHeavy()
        {
            Assert.AreEqual(WeightClass.Light, FighterScaling.GetWeightClass(62f));
            Assert.AreEqual(WeightClass.Light, FighterScaling.GetWeightClass(75f));
            Assert.AreEqual(WeightClass.Medium, FighterScaling.GetWeightClass(75.1f));
            Assert.AreEqual(WeightClass.Medium, FighterScaling.GetWeightClass(87f));
            Assert.AreEqual(WeightClass.Medium, FighterScaling.GetWeightClass(90f));
            Assert.AreEqual(WeightClass.Heavy, FighterScaling.GetWeightClass(90.1f));
            Assert.AreEqual(WeightClass.Heavy, FighterScaling.GetWeightClass(92f));

            Assert.AreEqual("LEVE", FighterScaling.GetWeightClassLabel(WeightClass.Light));
            Assert.AreEqual("MÉDIO", FighterScaling.GetWeightClassLabel(WeightClass.Medium));
            Assert.AreEqual("PESADO", FighterScaling.GetWeightClassLabel(WeightClass.Heavy));
            Assert.AreEqual("BRUTAMONTES", FighterScaling.GetArchetypeLabel(FightingArchetype.HeavyBrawler));
            Assert.AreEqual("BRIGUENTO DE RUA", FighterScaling.GetArchetypeLabel(FightingArchetype.StreetScrappy));
            Assert.AreEqual("ÁGIL", FighterScaling.GetArchetypeLabel(FightingArchetype.AgileStriker));
            Assert.AreEqual("TÉCNICO", FighterScaling.GetArchetypeLabel(FightingArchetype.TechnicalStriker));
            Assert.AreEqual("CHEFE EXECUTIVO", FighterScaling.GetArchetypeLabel(FightingArchetype.BossExecutive));
        }

        [Test]
        public void FighterRoster_ContainsSevenPlayableFightersInExpectedOrder()
        {
            var roster = AssetDatabase.LoadAssetAtPath<FighterRoster>("Assets/UnDFight/Data/FighterRoster.asset");
            Assert.IsNotNull(roster);
            Assert.AreEqual(8, roster.Count);
            Assert.AreEqual("Jamal", roster.GetFighter(0).fighterName);
            Assert.AreEqual("Tiago", roster.GetFighter(1).fighterName);
            Assert.AreEqual("Jomps", roster.GetFighter(2).fighterName);
            Assert.AreEqual("Rochard", roster.GetFighter(3).fighterName);
            Assert.AreEqual("Isaac", roster.GetFighter(4).fighterName);
            Assert.AreEqual("Enomoto", roster.GetFighter(5).fighterName);
            Assert.AreEqual("Gabubu", roster.GetFighter(6).fighterName);
            Assert.AreEqual("Inganeis", roster.GetFighter(7).fighterName);
        }

        [Test]
        public void FighterAssets_InganeisBossExecutive_HasHeavyMoveset52Bones26ClipsAndBossDecree()
        {
            var inganeis = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Inganeis.asset");
            Assert.IsNotNull(inganeis, "Missing FighterData_Inganeis");

            Assert.AreEqual("Inganeis", inganeis.fighterName);
            Assert.AreEqual(1.70f, inganeis.heightMeters, 0.001f);
            Assert.AreEqual(120f, inganeis.weightKg, 0.01f);
            Assert.AreEqual(1100, inganeis.maxHealth);
            Assert.AreEqual(WeightClass.Heavy, inganeis.WeightCategory);
            Assert.AreEqual(FightingArchetype.BossExecutive, inganeis.archetype);
            Assert.IsTrue(inganeis.isSecretBoss);
            Assert.IsFalse(inganeis.unlockedByDefault);
            Assert.IsTrue(inganeis.fbxHeightPrebaked);
            Assert.AreEqual(1.0f, inganeis.VisualScale, 1e-5f);
            Assert.AreEqual(1.70f / 1.81f, inganeis.HurtboxScale, 1e-5f);

            Assert.AreEqual(24, inganeis.lightPunch.TotalTicks);
            Assert.AreEqual(39, inganeis.heavyPunch.TotalTicks);
            Assert.AreEqual(27, inganeis.lightKick.TotalTicks);
            Assert.AreEqual(45, inganeis.heavyKick.TotalTicks);
            Assert.AreEqual(37, inganeis.comboPunchFinisher.TotalTicks);
            Assert.AreEqual(40, inganeis.comboKickFinisher.TotalTicks);
            Assert.AreEqual(37, inganeis.crouchKick.TotalTicks);
            Assert.AreEqual(21, inganeis.jumpAttack.TotalTicks);
            Assert.AreEqual(25, inganeis.throwMove.TotalTicks);

            Assert.AreEqual("Decreto de Ferro", inganeis.specialMove.moveName);
            Assert.AreEqual(SpecialMechanicType.BossDecree, inganeis.specialMove.specialMechanic);
            Assert.AreEqual(37, inganeis.specialMove.TotalTicks);
            Assert.AreEqual(255, inganeis.specialMove.damage);
            Assert.AreEqual(35, inganeis.specialMove.chipDamage);
            Assert.AreEqual(2, inganeis.specialMove.armorStartTick);
            Assert.AreEqual(16, inganeis.specialMove.armorEndTick);
            Assert.IsTrue(inganeis.specialMove.spawnsProjectile);
            Assert.AreEqual(9.0f, inganeis.specialMove.projectileSpeed, 0.01f);
            Assert.IsTrue(inganeis.specialMove.causesKnockdown);
            Assert.AreEqual(14, inganeis.specialMove.hitstopTicks);
            Assert.AreEqual(14, inganeis.specialMove.superFreezeTicks);

            Assert.IsNotNull(inganeis.comboStrings);
            Assert.AreEqual(4, inganeis.comboStrings.Length);
            Assert.AreEqual("ORDEM EXECUTIVA", inganeis.comboStrings[0].stringName);
            Assert.AreEqual("VETO ABSOLUTO", inganeis.comboStrings[1].stringName);
            Assert.AreEqual("CORTE DE VERBA", inganeis.comboStrings[2].stringName);
            Assert.AreEqual("DEMISSÃO SUMÁRIA", inganeis.comboStrings[3].stringName);
            Assert.AreEqual(FighterInputButton.HeavyKick, inganeis.comboStrings[3].steps[2].inputButton);
            Assert.AreEqual(AttackType.ComboKickFinisher, inganeis.comboStrings[3].steps[2].attackType);

            string inganeisFbx = "Assets/UnDFight/Art/Models/Inganeis/Inganeis.fbx";
            AssertMovesetMatchesFbx(inganeis, inganeisFbx, "AOC_Inganeis");
            Assert.AreEqual(52, ((ModelImporter)AssetImporter.GetAtPath(inganeisFbx)).humanDescription.human.Length);
            AssertPrefabHurtboxPhysics(inganeis.prefab);
        }

        [Test]
        public void FighterAssets_IsaacEnomotoAndGabubu_HaveCompleteMovesets52Bones24ClipsAndHurtboxPhysics()
        {
            var isaac = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Isaac.asset");
            var enomoto = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Enomoto.asset");
            var gabubu = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Gabubu.asset");
            Assert.IsNotNull(isaac, "Missing FighterData_Isaac");
            Assert.IsNotNull(enomoto, "Missing FighterData_Enomoto");
            Assert.IsNotNull(gabubu, "Missing FighterData_Gabubu");

            // Isaac: 1.70 m / 72 kg / Light / AgileStriker — Punho Esmeralda
            Assert.AreEqual(1.70f, isaac.heightMeters, 0.001f);
            Assert.AreEqual(72f, isaac.weightKg, 0.01f);
            Assert.AreEqual(WeightClass.Light, isaac.WeightCategory);
            Assert.AreEqual(FightingArchetype.AgileStriker, isaac.archetype);
            Assert.IsTrue(isaac.fbxHeightPrebaked);
            Assert.AreEqual(1.70f / 1.81f, isaac.HurtboxScale, 1e-5f);
            Assert.AreEqual(1.70f / 1.73f, isaac.VisualScale, 1e-5f);
            AssertLightTicks(isaac);
            Assert.AreEqual("Punho Esmeralda", isaac.specialMove.moveName);
            Assert.AreEqual(SpecialMechanicType.AntiAirSpin, isaac.specialMove.specialMechanic);
            Assert.IsTrue(isaac.specialMove.antiAirInvulnerable);
            Assert.AreEqual(4.0f, isaac.specialMove.lungeSpeed, 0.01f);
            Assert.AreEqual(14, isaac.specialMove.superFreezeTicks);
            Assert.AreEqual(27, isaac.specialMove.TotalTicks);

            // Enomoto: 1.78 m / 81 kg / Medium / TechnicalStriker — Estocada do Cavalheiro
            Assert.AreEqual(1.78f, enomoto.heightMeters, 0.001f);
            Assert.AreEqual(81f, enomoto.weightKg, 0.01f);
            Assert.AreEqual(WeightClass.Medium, enomoto.WeightCategory);
            Assert.AreEqual(FightingArchetype.TechnicalStriker, enomoto.archetype);
            Assert.IsTrue(enomoto.fbxHeightPrebaked);
            Assert.AreEqual(1.78f / 1.81f, enomoto.HurtboxScale, 1e-5f);
            Assert.AreEqual(1.78f / 1.77f, enomoto.VisualScale, 1e-5f);
            AssertMediumTicks(enomoto);
            Assert.AreEqual("Estocada do Cavalheiro", enomoto.specialMove.moveName);
            Assert.AreEqual(SpecialMechanicType.ProjectileShot, enomoto.specialMove.specialMechanic);
            Assert.IsTrue(enomoto.specialMove.spawnsProjectile);
            Assert.AreEqual(8.5f, enomoto.specialMove.projectileSpeed, 0.01f);
            Assert.AreEqual(14, enomoto.specialMove.superFreezeTicks);
            Assert.AreEqual(33, enomoto.specialMove.TotalTicks);

            // Gabubu: 1.62 m / 67 kg / Light / StreetScrappy — Riff Destruidor
            Assert.AreEqual(1.62f, gabubu.heightMeters, 0.001f);
            Assert.AreEqual(67f, gabubu.weightKg, 0.01f);
            Assert.AreEqual(WeightClass.Light, gabubu.WeightCategory);
            Assert.AreEqual(FightingArchetype.StreetScrappy, gabubu.archetype);
            Assert.IsTrue(gabubu.fbxHeightPrebaked);
            Assert.AreEqual(1.0f, gabubu.VisualScale, 1e-5f);
            AssertLightTicks(gabubu);
            Assert.AreEqual("Riff Destruidor", gabubu.specialMove.moveName);
            Assert.AreEqual(SpecialMechanicType.MultiHitRush, gabubu.specialMove.specialMechanic);
            Assert.Greater(gabubu.specialMove.secondActiveStartTick, gabubu.specialMove.LastActiveTick);
            Assert.GreaterOrEqual(gabubu.specialMove.secondActiveEndTick, gabubu.specialMove.secondActiveStartTick);
            Assert.Greater(gabubu.specialMove.secondHitDamage, 0);
            Assert.AreEqual(3.6f, gabubu.specialMove.lungeSpeed, 0.01f);
            Assert.AreEqual(14, gabubu.specialMove.superFreezeTicks);
            Assert.AreEqual(29, gabubu.specialMove.TotalTicks);

            // Verify 52 Humanoid bones, 24 60fps clips (heightFromFeet=false), AOC_*, and PhysX FighterHurtbox setup
            string isaacFbx = "Assets/UnDFight/Art/Models/Isaac/Isaac.fbx";
            string enomotoFbx = "Assets/UnDFight/Art/Models/Enomoto/Enomoto.fbx";
            string gabubuFbx = "Assets/UnDFight/Art/Models/Gabubu/Gabubu.fbx";

            AssertMovesetMatchesFbx(isaac, isaacFbx, "AOC_Isaac");
            AssertMovesetMatchesFbx(enomoto, enomotoFbx, "AOC_Enomoto");
            AssertMovesetMatchesFbx(gabubu, gabubuFbx, "AOC_Gabubu");

            Assert.AreEqual(52, ((ModelImporter)AssetImporter.GetAtPath(isaacFbx)).humanDescription.human.Length);
            Assert.AreEqual(52, ((ModelImporter)AssetImporter.GetAtPath(enomotoFbx)).humanDescription.human.Length);
            Assert.AreEqual(52, ((ModelImporter)AssetImporter.GetAtPath(gabubuFbx)).humanDescription.human.Length);

            AssertPrefabHurtboxPhysics(isaac.prefab);
            AssertPrefabHurtboxPhysics(enomoto.prefab);
            AssertPrefabHurtboxPhysics(gabubu.prefab);
        }

        private static void AssertMediumTicks(FighterData data)
        {
            Assert.AreEqual(20, data.lightPunch.TotalTicks);
            Assert.AreEqual(33, data.heavyPunch.TotalTicks);
            Assert.AreEqual(24, data.lightKick.TotalTicks);
            Assert.AreEqual(39, data.heavyKick.TotalTicks);
            Assert.AreEqual(31, data.comboPunchFinisher.TotalTicks);
            Assert.AreEqual(35, data.comboKickFinisher.TotalTicks);
            Assert.AreEqual(33, data.crouchKick.TotalTicks);
            Assert.AreEqual(21, data.jumpAttack.TotalTicks);
            Assert.AreEqual(25, data.throwMove.TotalTicks);
        }

        private static void AssertPrefabHurtboxPhysics(GameObject prefab)
        {
            Assert.IsNotNull(prefab);
            Assert.AreEqual(StagePhysicsLayers.FighterHurtboxLayer, prefab.layer, $"{prefab.name} must be on FighterHurtbox layer (10)");

            CapsuleCollider col = prefab.GetComponent<CapsuleCollider>();
            Assert.IsNotNull(col, $"{prefab.name} missing CapsuleCollider");
            Assert.IsTrue(col.isTrigger, $"{prefab.name} CapsuleCollider must be trigger");

            Rigidbody rb = prefab.GetComponent<Rigidbody>();
            Assert.IsNotNull(rb, $"{prefab.name} missing Rigidbody");
            Assert.IsTrue(rb.isKinematic, $"{prefab.name} Rigidbody must be kinematic");
            Assert.IsFalse(rb.useGravity, $"{prefab.name} Rigidbody must disable gravity");
            Assert.AreEqual(CollisionDetectionMode.ContinuousSpeculative, rb.collisionDetectionMode);
        }

        [Test]
        public void FighterAssets_JompsAndRochard_HaveLightMovesets52BonesAndExactScaling()
        {
            var jomps = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Jomps.asset");
            var rochard = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Rochard.asset");
            Assert.IsNotNull(jomps);
            Assert.IsNotNull(rochard);

            Assert.AreEqual(1.65f, jomps.heightMeters, 0.001f);
            Assert.AreEqual(70f, jomps.weightKg, 0.01f);
            Assert.AreEqual(WeightClass.Light, jomps.WeightCategory);
            Assert.AreEqual(FightingArchetype.TechnicalStriker, jomps.archetype);
            Assert.AreEqual(1.65f / 1.81f, jomps.ModelScale, 1e-5f);
            Assert.AreEqual(1.65f / 1.81f, jomps.HurtboxScale, 1e-5f);
            Assert.AreEqual(1.0f, jomps.VisualScale, 1e-5f);

            Assert.AreEqual(1.77f, rochard.heightMeters, 0.001f);
            Assert.AreEqual(60f, rochard.weightKg, 0.01f);
            Assert.AreEqual(WeightClass.Light, rochard.WeightCategory);
            Assert.AreEqual(FightingArchetype.AgileStriker, rochard.archetype);
            Assert.AreEqual(1.77f / 1.81f, rochard.ModelScale, 1e-5f);
            Assert.AreEqual(1.77f / 1.81f, rochard.HurtboxScale, 1e-5f);
            Assert.AreEqual(1.77f / 1.75f, rochard.VisualScale, 1e-5f);

            Assert.AreNotSame(jomps.lightPunch, rochard.lightPunch);
            Assert.AreNotSame(jomps.heavyPunch, rochard.heavyPunch);
            Assert.AreNotSame(jomps.lightKick, rochard.lightKick);
            Assert.AreNotSame(jomps.heavyKick, rochard.heavyKick);
            Assert.AreNotSame(jomps.crouchKick, rochard.crouchKick);
            Assert.AreNotSame(jomps.jumpAttack, rochard.jumpAttack);
            Assert.AreNotSame(jomps.throwMove, rochard.throwMove);
            Assert.AreNotSame(jomps.exHeavyPunch, rochard.exHeavyPunch);
            Assert.AreNotSame(jomps.exHeavyKick, rochard.exHeavyKick);
            Assert.AreNotSame(jomps.specialMove, rochard.specialMove);

            Assert.AreEqual(SpecialMechanicType.ProjectileShot, jomps.specialMove.specialMechanic);
            Assert.IsTrue(jomps.specialMove.spawnsProjectile);
            Assert.AreEqual(8.5f, jomps.specialMove.projectileSpeed, 0.01f);
            Assert.AreEqual(14, jomps.specialMove.superFreezeTicks);

            Assert.AreEqual(SpecialMechanicType.AntiAirSpin, rochard.specialMove.specialMechanic);
            Assert.IsTrue(rochard.specialMove.antiAirInvulnerable);
            Assert.AreEqual(14, rochard.specialMove.superFreezeTicks);

            AssertLightTicks(jomps);
            AssertLightTicks(rochard);
            Assert.AreEqual(29, jomps.specialMove.TotalTicks);
            Assert.AreEqual(27, rochard.specialMove.TotalTicks);

            string jompsFbx = "Assets/UnDFight/Art/Models/Jomps/Jomps.fbx";
            string rochardFbx = "Assets/UnDFight/Art/Models/Rochard/Rochard.fbx";
            AssertMovesetMatchesFbx(jomps, jompsFbx, "AOC_Jomps");
            AssertMovesetMatchesFbx(rochard, rochardFbx, "AOC_Rochard");

            Assert.AreEqual(52, ((ModelImporter)AssetImporter.GetAtPath(jompsFbx)).humanDescription.human.Length);
            Assert.AreEqual(52, ((ModelImporter)AssetImporter.GetAtPath(rochardFbx)).humanDescription.human.Length);
        }

        private static void AssertLightTicks(FighterData data)
        {
            Assert.AreEqual(17, data.lightPunch.TotalTicks);
            Assert.AreEqual(27, data.heavyPunch.TotalTicks);
            Assert.AreEqual(20, data.lightKick.TotalTicks);
            Assert.AreEqual(33, data.heavyKick.TotalTicks);
            Assert.AreEqual(28, data.comboPunchFinisher.TotalTicks);
            Assert.AreEqual(31, data.comboKickFinisher.TotalTicks);
            Assert.AreEqual(30, data.crouchKick.TotalTicks);
            Assert.AreEqual(21, data.jumpAttack.TotalTicks);
            Assert.AreEqual(25, data.throwMove.TotalTicks);
        }

        [Test]
        public void FighterAssets_JamalAndTiago_HaveDistinctMovesetsMatching60FpsFbxClips()
        {
            var jamal = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Jamal.asset");
            var tiago = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Tiago.asset");

            Assert.IsNotNull(jamal);
            Assert.IsNotNull(tiago);

            Assert.AreEqual(1.81f, jamal.heightMeters, 0.001f);
            Assert.AreEqual(95f, jamal.weightKg, 0.01f);
            Assert.AreEqual(WeightClass.Heavy, jamal.WeightCategory);
            Assert.AreEqual(FightingArchetype.HeavyBrawler, jamal.archetype);
            Assert.IsTrue(jamal.fbxHeightPrebaked);
            Assert.AreEqual(1.0f, jamal.ModelScale, 1e-5f);
            Assert.AreEqual(1.0f, jamal.HurtboxScale, 1e-5f);
            Assert.AreEqual(1.0f, jamal.VisualScale, 1e-5f);

            Assert.AreEqual(1.78f, tiago.heightMeters, 0.001f);
            Assert.AreEqual(88f, tiago.weightKg, 0.01f);
            Assert.AreEqual(WeightClass.Medium, tiago.WeightCategory);
            Assert.AreEqual(FightingArchetype.StreetScrappy, tiago.archetype);
            Assert.IsTrue(tiago.fbxHeightPrebaked);
            Assert.AreEqual(1.78f / 1.81f, tiago.ModelScale, 1e-5f);
            Assert.AreEqual(1.78f / 1.81f, tiago.HurtboxScale, 1e-5f);
            Assert.AreEqual(1.78f / 1.79f, tiago.VisualScale, 1e-5f);

            // Distinct MoveData assets
            Assert.AreNotSame(jamal.lightPunch, tiago.lightPunch);
            Assert.AreNotSame(jamal.heavyPunch, tiago.heavyPunch);
            Assert.AreNotSame(jamal.lightKick, tiago.lightKick);
            Assert.AreNotSame(jamal.heavyKick, tiago.heavyKick);
            Assert.AreNotSame(jamal.crouchKick, tiago.crouchKick);
            Assert.AreNotSame(jamal.jumpAttack, tiago.jumpAttack);
            Assert.AreNotSame(jamal.throwMove, tiago.throwMove);
            Assert.AreNotSame(jamal.exHeavyPunch, tiago.exHeavyPunch);
            Assert.AreNotSame(jamal.exHeavyKick, tiago.exHeavyKick);
            Assert.AreNotSame(jamal.specialMove, tiago.specialMove);

            Assert.AreEqual(SpecialMechanicType.ArmoredSmash, jamal.specialMove.specialMechanic);
            Assert.Greater(jamal.specialMove.armorStartTick, 0);
            Assert.AreEqual(14, jamal.specialMove.superFreezeTicks);
            Assert.AreEqual(37, jamal.specialMove.TotalTicks);
            Assert.AreEqual(24, jamal.lightPunch.TotalTicks);
            Assert.AreEqual(39, jamal.heavyPunch.TotalTicks);
            Assert.AreEqual(27, jamal.lightKick.TotalTicks);
            Assert.AreEqual(45, jamal.heavyKick.TotalTicks);
            Assert.AreEqual(37, jamal.comboPunchFinisher.TotalTicks);
            Assert.AreEqual(40, jamal.comboKickFinisher.TotalTicks);
            Assert.AreEqual(37, jamal.crouchKick.TotalTicks);
            Assert.AreEqual(21, jamal.jumpAttack.TotalTicks);
            Assert.AreEqual(25, jamal.throwMove.TotalTicks);
            Assert.AreEqual(3.7f, jamal.walkForwardSpeed, 0.01f);
            Assert.AreEqual(2.8f, jamal.walkBackwardSpeed, 0.01f);
            Assert.AreEqual(2.0f, jamal.crouchWalkForwardSpeed, 0.01f);
            Assert.AreEqual(1.55f, jamal.crouchWalkBackwardSpeed, 0.01f);
            Assert.AreEqual(7.2f, jamal.dashForwardSpeed, 0.01f);
            Assert.AreEqual(6.2f, jamal.dashBackwardSpeed, 0.01f);
            Assert.AreEqual(10.6f, jamal.jumpForce, 0.01f);
            Assert.AreEqual(28.0f, jamal.baseGravity, 0.01f);

            Assert.AreEqual(SpecialMechanicType.MultiHitRush, tiago.specialMove.specialMechanic);
            Assert.AreEqual(17, tiago.specialMove.secondActiveStartTick);
            Assert.AreEqual(14, tiago.specialMove.superFreezeTicks);
            Assert.AreEqual(33, tiago.specialMove.TotalTicks);
            AssertMediumTicks(tiago);

            AssertMovesetMatchesFbx(jamal, "Assets/UnDFight/Art/Models/Jamal/Jamal.fbx", "AOC_Jamal");
            AssertMovesetMatchesFbx(tiago, "Assets/UnDFight/Art/Models/Tiago/Tiago.fbx", "AOC_Tiago");
        }

        private static void AssertMovesetMatchesFbx(FighterData data, string fbxPath, string expectedControllerName)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(fbxPath);
            Assert.IsNotNull(importer, $"Missing ModelImporter at {fbxPath}");
            foreach (ModelImporterClipAnimation clipMeta in importer.clipAnimations)
            {
                Assert.IsFalse(clipMeta.heightFromFeet, $"{fbxPath} clip {clipMeta.name} must keep heightFromFeet=false");
                Assert.IsTrue(clipMeta.lockRootHeightY, $"{fbxPath} clip {clipMeta.name} must lockRootHeightY=true");
            }

            var clips = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
            foreach (UnityEngine.Object obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__", StringComparison.Ordinal))
                {
                    clips[clip.name] = clip;
                }
            }

            Assert.AreEqual(29, clips.Count, $"Expected 29 clips in {fbxPath}");
            Assert.IsTrue(clips.TryGetValue("Turn180", out AnimationClip turnClip), $"Missing Turn180 clip in {fbxPath}");
            Assert.IsFalse(turnClip.isLooping, $"{fbxPath} Turn180 must not loop");
            Assert.AreEqual(60, Mathf.RoundToInt(turnClip.frameRate), $"Turn180 clip must be 60 fps in {fbxPath}");
            Assert.AreEqual(8, Mathf.RoundToInt(turnClip.length * 60f), $"Turn180 clip must be 8 frames in {fbxPath}");

            foreach (var (newClipName, expectedFrames) in new[]
                     {
                         ("BlockCrouch", 24),
                         ("RangedThrow", 25),
                         ("HitReactHeavy", 26)
                     })
            {
                Assert.IsTrue(clips.TryGetValue(newClipName, out AnimationClip extraClip), $"Missing {newClipName} clip in {fbxPath}");
                Assert.IsFalse(extraClip.isLooping, $"{fbxPath} {newClipName} must not loop");
                Assert.AreEqual(60, Mathf.RoundToInt(extraClip.frameRate), $"{newClipName} clip must be 60 fps in {fbxPath}");
                Assert.AreEqual(expectedFrames, Mathf.RoundToInt(extraClip.length * 60f), $"{newClipName} clip must be {expectedFrames} frames in {fbxPath}");
            }

            foreach (string crouchWalkClipName in new[] { "CrouchWalkForward", "CrouchWalkBackward" })
            {
                Assert.IsTrue(clips.TryGetValue(crouchWalkClipName, out AnimationClip cwClip), $"Missing {crouchWalkClipName} clip in {fbxPath}");
                Assert.IsTrue(cwClip.isLooping, $"{fbxPath} {crouchWalkClipName} must loop");
                Assert.AreEqual(60, Mathf.RoundToInt(cwClip.frameRate), $"{crouchWalkClipName} clip must be 60 fps in {fbxPath}");
                Assert.AreEqual(48, Mathf.RoundToInt(cwClip.length * 60f), $"{crouchWalkClipName} clip must be 48 frames in {fbxPath}");
            }

            foreach (var (clipName, expectedFrames) in new[] { ("DashForward", 14), ("DashBackward", 16), ("Jump", 48) })
            {
                Assert.IsTrue(clips.TryGetValue(clipName, out AnimationClip dashClip), $"Missing {clipName} clip in {fbxPath}");
                Assert.IsFalse(dashClip.isLooping, $"{fbxPath} {clipName} must not loop");
                Assert.AreEqual(60, Mathf.RoundToInt(dashClip.frameRate), $"{clipName} clip must be 60 fps in {fbxPath}");
                Assert.AreEqual(expectedFrames, Mathf.RoundToInt(dashClip.length * 60f), $"{clipName} clip must be {expectedFrames} frames in {fbxPath}");
            }

            foreach (AttackType attackType in new[]
                     {
                         AttackType.LightPunch, AttackType.HeavyPunch, AttackType.LightKick, AttackType.HeavyKick,
                         AttackType.ComboPunchFinisher, AttackType.ComboKickFinisher,
                         AttackType.CrouchKick, AttackType.JumpAttack, AttackType.Throw, AttackType.Special
                     })
            {
                MoveData move = data.GetMoveData(attackType);
                Assert.IsNotNull(move, $"{data.fighterName} missing {attackType}");
                Assert.Greater(move.TotalTicks, 0);
                Assert.Greater(move.damage, 0);
                Assert.IsTrue(clips.TryGetValue(attackType.ToString(), out AnimationClip clip), $"Missing clip {attackType} in {fbxPath}");
                Assert.IsFalse(clip.isLooping, $"{fbxPath} {attackType} must not loop");
                Assert.AreEqual(60, Mathf.RoundToInt(clip.frameRate), $"Clip {clip.name} must be 60 fps");
                int clipFrames = Mathf.RoundToInt(clip.length * 60f);
                Assert.AreEqual(move.TotalTicks, clipFrames, $"{data.fighterName} {attackType} MoveData.TotalTicks must equal FBX clip frame length");
            }

            Assert.IsNotNull(data.comboStrings, $"{data.fighterName} missing comboStrings");
            Assert.GreaterOrEqual(data.comboStrings.Length, 3, $"{data.fighterName} must have at least 3 comboStrings");
            bool hasOverheadFinisher = false;
            bool hasLowFinisher = false;
            foreach (ComboStringDefinition def in data.comboStrings)
            {
                Assert.IsNotNull(def);
                Assert.IsFalse(string.IsNullOrWhiteSpace(def.stringName), $"{data.fighterName} has comboString without stringName");
                Assert.IsNotNull(def.steps);
                Assert.GreaterOrEqual(def.steps.Length, 3, $"{data.fighterName} comboString '{def.stringName}' must have >= 3 steps");

                ComboStringStep lastStep = def.steps[def.steps.Length - 1];
                MoveData lastMove = lastStep.stepMoveOverride != null
                    ? lastStep.stepMoveOverride
                    : data.GetMoveData(lastStep.attackType);
                Assert.IsNotNull(lastMove, $"{data.fighterName} comboString '{def.stringName}' final step missing MoveData");
                if (lastMove.hitHeight == HitHeight.Overhead)
                {
                    hasOverheadFinisher = true;
                }
                if (lastMove.hitHeight == HitHeight.Low || (lastStep.requireCrouch && lastStep.attackType == AttackType.CrouchKick))
                {
                    hasLowFinisher = true;
                }
            }
            Assert.IsTrue(hasOverheadFinisher, $"{data.fighterName} comboStrings must include at least one Overhead finisher mix-up");
            Assert.IsTrue(hasLowFinisher, $"{data.fighterName} comboStrings must include at least one Low/CrouchKick finisher mix-up");

            Assert.IsNotNull(data.exHeavyPunch, $"{data.fighterName} missing exHeavyPunch");
            Assert.IsTrue(data.exHeavyPunch.isExMove);
            Assert.AreEqual(FighterData.ExSuperCost, data.exHeavyPunch.superCost);
            Assert.Greater(data.exHeavyPunch.damage, data.heavyPunch.damage);

            Assert.IsNotNull(data.exHeavyKick, $"{data.fighterName} missing exHeavyKick");
            Assert.IsTrue(data.exHeavyKick.isExMove);
            Assert.AreEqual(FighterData.ExSuperCost, data.exHeavyKick.superCost);
            Assert.Greater(data.exHeavyKick.damage, data.heavyKick.damage);

            Assert.IsNotNull(data.prefab);
            Animator anim = data.prefab.GetComponentInChildren<Animator>(true);
            Assert.IsNotNull(anim);
            Assert.IsInstanceOf<AnimatorOverrideController>(anim.runtimeAnimatorController);
            Assert.AreEqual(expectedControllerName, anim.runtimeAnimatorController.name);

            CapsuleCollider rootHurtbox = data.prefab.GetComponent<CapsuleCollider>();
            Assert.IsNotNull(rootHurtbox, $"{data.fighterName} prefab missing root CapsuleCollider");
            Assert.AreEqual(data.heightMeters, rootHurtbox.height, 0.001f, $"{data.fighterName} root CapsuleCollider.height must match heightMeters");
            Assert.AreEqual(data.heightMeters * 0.5f, rootHurtbox.center.y, 0.001f, $"{data.fighterName} root CapsuleCollider.center.y must match heightMeters * 0.5");

            FighterDebrisPusher pusher = data.prefab.GetComponentInChildren<FighterDebrisPusher>(true);
            if (pusher != null)
            {
                CapsuleCollider pusherCol = pusher.GetComponent<CapsuleCollider>();
                Assert.IsNotNull(pusherCol, $"{data.fighterName} FighterDebrisPusher missing CapsuleCollider");
                Assert.AreEqual(data.heightMeters, pusherCol.height, 0.001f, $"{data.fighterName} FighterDebrisPusher height must match heightMeters");
                Assert.AreEqual(data.heightMeters * 0.5f, pusherCol.center.y, 0.001f, $"{data.fighterName} FighterDebrisPusher center.y must match heightMeters * 0.5");
            }

            Transform visual = data.prefab.transform.Find("Visual");
            Assert.IsNotNull(visual, $"{data.fighterName} prefab missing Visual child");
            Assert.AreEqual(Vector3.one, visual.localScale, $"{data.fighterName} Visual.localScale must stay Vector3.one to avoid double-scaling");
        }

        [Test]
        public void HeavyPunch_JamalDealsMoreDamageKnockbackAndLongerDurationThanTiago()
        {
            var jamalData = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Jamal.asset");
            var tiagoData = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Tiago.asset");
            Assert.IsNotNull(jamalData);
            Assert.IsNotNull(tiagoData);

            Assert.Greater(jamalData.heavyPunch.TotalTicks, tiagoData.heavyPunch.TotalTicks);
            Assert.Greater(jamalData.heavyPunch.damage, tiagoData.heavyPunch.damage);
            Assert.Greater(jamalData.heavyPunch.knockback, tiagoData.heavyPunch.knockback);

            // Simulate both fighters' HeavyPunch against identical Medium (87 kg) defender
            SimulateHeavyPunch(jamalData, tiagoData, out int jamalDmg, out float jamalKb, out int jamalTotalTicks);
            SimulateHeavyPunch(tiagoData, tiagoData, out int tiagoDmg, out float tiagoKb, out int tiagoTotalTicks);

            Assert.AreEqual(140, jamalDmg);
            Assert.AreEqual(108, tiagoDmg);
            Assert.Greater(jamalDmg, tiagoDmg);
            Assert.Greater(jamalKb, tiagoKb);
            Assert.Greater(jamalTotalTicks, tiagoTotalTicks);
        }

        private void SimulateHeavyPunch(
            FighterData attackerData,
            FighterData defenderData,
            out int damageDealt,
            out float knockbackDistance,
            out int totalTicks)
        {
            var simGo = Track(new GameObject("Test_WeightSim"));
            var sim = simGo.AddComponent<FightSimulation>();

            var p1Go = Track(new GameObject("Attacker"));
            p1Go.transform.position = new Vector3(-0.55f, 0f, 0f);
            p1Go.AddComponent<PlayerInputHandler>();
            var p1 = p1Go.AddComponent<FighterController>();
            p1.SetFighterData(attackerData);

            var p2Go = Track(new GameObject("Defender"));
            p2Go.transform.position = new Vector3(0.55f, 0f, 0f);
            p2Go.AddComponent<PlayerInputHandler>();
            var p2 = p2Go.AddComponent<FighterController>();
            p2.SetFighterData(defenderData);

            sim.SetParticipants(p1, p2);
            p1.InputHandler.SetSimulatedInput(default, true);
            p2.InputHandler.SetSimulatedInput(default, true);

            MoveData hp = attackerData.heavyPunch;
            totalTicks = hp.TotalTicks;

            float defStartX = p2.SimPosition.x;
            p1.InputHandler.BufferButton(FighterInputButton.HeavyPunch);

            // Step until first active tick + hitstop + full hitstun
            sim.StepSimulationTicks(1 + hp.FirstActiveTick + hp.hitstopTicks + hp.hitstunTicks + 2);

            damageDealt = p2.MaxHealth - p2.CurrentHealth;
            knockbackDistance = p2.SimPosition.x - defStartX;
        }

        [Test]
        public void AnimatorController_ContainsTurn180StateAndCancelTransitions()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/UnDFight/Art/Animations/AC_Fighter.controller");
            Assert.IsNotNull(controller, "AC_Fighter.controller missing");

            bool hasIsTurning = false;
            foreach (var p in controller.parameters)
            {
                if (p.name == "IsTurning" && p.type == AnimatorControllerParameterType.Bool)
                {
                    hasIsTurning = true;
                    break;
                }
            }
            Assert.IsTrue(hasIsTurning, "AC_Fighter must expose Bool parameter 'IsTurning'");

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState turnState = null;
            foreach (var cs in sm.states)
            {
                if (cs.state.name == "Turn180")
                {
                    turnState = cs.state;
                    break;
                }
            }
            Assert.IsNotNull(turnState, "AC_Fighter must contain Turn180 state");
            Assert.IsNotNull(turnState.motion, "Turn180 state must have an AnimationClip assigned");
            Assert.IsTrue(turnState.writeDefaultValues, "Turn180 state must keep writeDefaultValues=true");

            var transitionTargets = new HashSet<string>(StringComparer.Ordinal);
            foreach (var tr in turnState.transitions)
            {
                if (tr.destinationState != null)
                {
                    transitionTargets.Add(tr.destinationState.name);
                }
            }

            foreach (string requiredTarget in new[]
                     { "Idle", "WalkForward", "WalkBackward", "Crouch", "CrouchWalkForward", "CrouchWalkBackward", "DashForward", "DashBackward", "Jump", "Block", "HitReact", "KnockDown", "GetUp", "Victory", "Defeat" })
            {
                Assert.IsTrue(transitionTargets.Contains(requiredTarget), $"Turn180 missing exit transition to {requiredTarget}");
            }

            var stateNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (var cs in sm.states)
            {
                stateNames.Add(cs.state.name);
            }

            foreach (string requiredState in new[]
                     {
                         "CrouchWalkForward", "CrouchWalkBackward", "DashForward", "DashBackward",
                         "CrouchKick", "JumpAttack", "Throw", "ComboPunchFinisher", "ComboKickFinisher"
                     })
            {
                Assert.IsTrue(stateNames.Contains(requiredState), $"AC_Fighter missing required state '{requiredState}'");
            }

            // Phase 13.5: AlreadyCrouched parameter & dual AnyState -> Crouch transitions
            bool hasAlreadyCrouched = false;
            foreach (var p in controller.parameters)
            {
                if (p.name == "AlreadyCrouched" && p.type == AnimatorControllerParameterType.Bool)
                {
                    hasAlreadyCrouched = true;
                    break;
                }
            }
            Assert.IsTrue(hasAlreadyCrouched, "AC_Fighter must expose Bool parameter 'AlreadyCrouched'");

            bool foundStandingToCrouch = false;
            bool foundAlreadyCrouchedToCrouch = false;
            foreach (var tr in sm.anyStateTransitions)
            {
                if (tr.destinationState == null || tr.destinationState.name != "Crouch") continue;
                foreach (var cond in tr.conditions)
                {
                    if (cond.parameter == "AlreadyCrouched")
                    {
                        if (cond.mode == AnimatorConditionMode.IfNot && Mathf.Approximately(tr.offset, 0f))
                        {
                            foundStandingToCrouch = true;
                        }
                        else if (cond.mode == AnimatorConditionMode.If && tr.offset >= 0.2f)
                        {
                            foundAlreadyCrouchedToCrouch = true;
                        }
                    }
                }
            }
            Assert.IsTrue(foundStandingToCrouch, "AC_Fighter missing AnyState->Crouch transition with AlreadyCrouched=false and offset=0");
            Assert.IsTrue(foundAlreadyCrouchedToCrouch, "AC_Fighter missing AnyState->Crouch transition with AlreadyCrouched=true and offset>=0.2");

            // Phase 14.1.3: JumpProgress Float parameter & Jump state Motion Time driven by JumpProgress
            bool hasJumpProgress = false;
            foreach (var p in controller.parameters)
            {
                if (p.name == "JumpProgress" && p.type == AnimatorControllerParameterType.Float)
                {
                    hasJumpProgress = true;
                    break;
                }
            }
            Assert.IsTrue(hasJumpProgress, "AC_Fighter must expose Float parameter 'JumpProgress'");

            AnimatorState jumpState = null;
            foreach (var cs in sm.states)
            {
                if (cs.state.name == "Jump")
                {
                    jumpState = cs.state;
                    break;
                }
            }
            Assert.IsNotNull(jumpState, "AC_Fighter must contain Jump state");
            Assert.IsTrue(jumpState.timeParameterActive, "Jump state must enable timeParameterActive");
            Assert.AreEqual("JumpProgress", jumpState.timeParameter, "Jump state must use JumpProgress as Motion Time parameter");

            bool foundAnyToJump = false;
            foreach (var tr in sm.anyStateTransitions)
            {
                if (tr.destinationState == jumpState)
                {
                    Assert.IsFalse(tr.canTransitionToSelf, "AnyState -> Jump must keep canTransitionToSelf=false");
                    foundAnyToJump = true;
                }
            }
            Assert.IsTrue(foundAnyToJump, "AC_Fighter missing AnyState -> Jump transition");
        }

        [Test]
        public void CrouchWalkToCrouch_EntersCrouchAtAlreadyCrouchedOffset_WithoutStandingUp()
        {
            var jamalData = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Jamal.asset");
            var tiagoData = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Tiago.asset");
            Assert.IsNotNull(jamalData);
            Assert.IsNotNull(jamalData.prefab);

            var simGo = Track(new GameObject("Sim_CrouchOffset"));
            var sim = simGo.AddComponent<FightSimulation>();

            var p1Go = Track(UnityEngine.Object.Instantiate(jamalData.prefab));
            p1Go.transform.position = new Vector3(-1.5f, 0f, 0f);
            var p1 = p1Go.GetComponent<FighterController>();
            p1.SetFighterData(jamalData);

            var p2Go = Track(UnityEngine.Object.Instantiate(tiagoData.prefab));
            p2Go.transform.position = new Vector3(1.5f, 0f, 0f);
            var p2 = p2Go.GetComponent<FighterController>();
            p2.SetFighterData(tiagoData);

            sim.SetParticipants(p1, p2);
            p1.InputHandler.SetSimulatedInput(default, true);
            p2.InputHandler.SetSimulatedInput(default, true);

            Animator anim = p1Go.GetComponentInChildren<Animator>();
            Assert.IsNotNull(anim);

            // 1. Idle -> Crouch (coming from standing): normalizedTime starts < 0.20f
            p1.InputHandler.SetSimulatedInput(new FighterInputState { MoveX = 0f, MoveY = -1f }, true);
            sim.StepSimulationTicks(1);
            Assert.AreEqual(FighterState.Crouch, p1.State);
            Assert.IsFalse(anim.GetBool("AlreadyCrouched"));

            AnimatorStateInfo fromIdleInfo = anim.IsInTransition(0)
                ? anim.GetNextAnimatorStateInfo(0)
                : anim.GetCurrentAnimatorStateInfo(0);
            Assert.IsTrue(fromIdleInfo.IsName("Crouch"));
            Assert.Less(fromIdleInfo.normalizedTime, 0.20f, "Idle -> Crouch must start near frame 1 (normalizedTime < 0.20f)");

            // 2. Advance into CrouchWalkForward for 10 ticks
            p1.InputHandler.SetSimulatedInput(new FighterInputState { MoveX = 1f, MoveY = -1f }, true);
            sim.StepSimulationTicks(10);
            Assert.AreEqual(FighterState.CrouchWalkForward, p1.State);

            // 3. Release MoveX while keeping MoveY = -1 -> enters Crouch with AlreadyCrouched = true and normalizedTime >= 0.20f
            p1.InputHandler.SetSimulatedInput(new FighterInputState { MoveX = 0f, MoveY = -1f }, true);
            for (int tick = 1; tick <= 6; tick++)
            {
                sim.StepSimulationTicks(1);
                Assert.AreEqual(FighterState.Crouch, p1.State);
                Assert.IsTrue(anim.GetBool("AlreadyCrouched"));

                AnimatorStateInfo crouchInfo = anim.IsInTransition(0)
                    ? anim.GetNextAnimatorStateInfo(0)
                    : anim.GetCurrentAnimatorStateInfo(0);
                Assert.IsTrue(crouchInfo.IsName("Crouch"), $"Tick {tick}: expected Crouch state");
                Assert.GreaterOrEqual(crouchInfo.normalizedTime, 0.20f, $"Tick {tick}: CrouchWalkForward -> Crouch must skip standing frames (normalizedTime >= 0.20f)");
            }
        }

        [Test]
        public void NewFighters_SpecialMoves_ExecuteDistinctMechanicsDeterministically_AndSelectCardsAutoSize()
        {
            var isaacData = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Isaac.asset");
            var enomotoData = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Enomoto.asset");
            var gabubuData = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Gabubu.asset");
            var roster = AssetDatabase.LoadAssetAtPath<FighterRoster>("Assets/UnDFight/Data/FighterRoster.asset");

            // 1. CharacterSelectController 4x2 grid card auto-sizing (13..24, NoWrap) for all 8 fighters
            string tempProgress = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "UnDFight_WeightTest_" + System.IO.Path.GetRandomFileName() + ".json");
            try
            {
                ProgressionManager.SetCustomFilePathForTesting(tempProgress);
                ProgressionManager.ResetProgress(tempProgress, save: true);

                var canvasGo = Track(new GameObject("TestSelectCanvas", typeof(RectTransform), typeof(Canvas)));
                var selectCtrl = canvasGo.AddComponent<CharacterSelectController>();
                var tex = Track(new Texture2D(2, 2));
                var sprite = Track(Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f)));
                selectCtrl.ConfigureReferences(roster, null, sprite, null, null);
                selectCtrl.BuildUI(canvasGo.transform, sprite);

                Transform grid = canvasGo.transform.Find("RosterGridPanel/Grid");
                Assert.IsNotNull(grid);
                Assert.AreEqual(8, grid.childCount);
                for (int i = 0; i < grid.childCount; i++)
                {
                    var nameTmp = grid.GetChild(i).Find("Name")?.GetComponent<TMPro.TextMeshProUGUI>();
                    Assert.IsNotNull(nameTmp);
                    Assert.IsTrue(nameTmp.enableAutoSizing, $"Card {i} Name must enable auto-sizing");
                    Assert.AreEqual(13f, nameTmp.fontSizeMin, 0.01f);
                    Assert.AreEqual(24f, nameTmp.fontSizeMax, 0.01f);
                    Assert.AreEqual(TMPro.TextWrappingModes.NoWrap, nameTmp.textWrappingMode);
                }
                var inganeisBadge = grid.GetChild(7).Find("Badge")?.GetComponent<TMPro.TextMeshProUGUI>();
                Assert.IsNotNull(inganeisBadge);
                Assert.AreEqual("BLOQUEADO", inganeisBadge.text);

                // After unlocking Inganeis, card displays CHEFE badge
                ProgressionManager.UnlockFighter(roster.GetFighter(7), tempProgress);
                selectCtrl.RefreshAll();
                StringAssert.Contains("CHEFE", inganeisBadge.text);
            }
            finally
            {
                ProgressionManager.SetCustomFilePathForTesting(null);
                if (System.IO.File.Exists(tempProgress)) System.IO.File.Delete(tempProgress);
            }

            // 2. Gabubu's Riff Destruidor (MultiHitRush): 2 distinct active hits + knockdown
            {
                var simGo = Track(new GameObject("Sim_Gabubu"));
                var sim = simGo.AddComponent<FightSimulation>();
                var p1Go = Track(new GameObject("Gabubu"));
                p1Go.transform.position = new Vector3(-0.65f, 0f, 0f);
                p1Go.AddComponent<PlayerInputHandler>();
                var p1 = p1Go.AddComponent<FighterController>();
                p1.SetFighterData(gabubuData);

                var p2Go = Track(new GameObject("Defender"));
                p2Go.transform.position = new Vector3(0.45f, 0f, 0f);
                p2Go.AddComponent<PlayerInputHandler>();
                var p2 = p2Go.AddComponent<FighterController>();
                p2.SetFighterData(isaacData);

                sim.SetParticipants(p1, p2);
                p1.InputHandler.SetSimulatedInput(default, true);
                p2.InputHandler.SetSimulatedInput(default, true);
                p1.SetSuperGauge(100);

                var hits = new List<CombatHitEvent>();
                sim.OnCombatHit += e => hits.Add(e);

                p1.InputHandler.BufferButton(FighterInputButton.Special);
                sim.StepSimulationTicks(1 + 14 + 34); // 1 start + 14 superFreeze + hit1/hitstop/hit2

                Assert.AreEqual(2, hits.Count, "Gabubu's Riff Destruidor must register 2 distinct hits");
                Assert.AreEqual(2, hits[1].ComboCount);
                Assert.AreEqual(FighterState.KnockDown, p2.State);
            }

            // 3. Enomoto's Estocada do Cavalheiro (ProjectileShot): spawns projectile at 8.5 m/s and hits from afar
            {
                var simGo = Track(new GameObject("Sim_Enomoto"));
                var sim = simGo.AddComponent<FightSimulation>();
                var p1Go = Track(new GameObject("Enomoto"));
                p1Go.transform.position = new Vector3(-1.50f, 0f, 0f);
                p1Go.AddComponent<PlayerInputHandler>();
                var p1 = p1Go.AddComponent<FighterController>();
                p1.SetFighterData(enomotoData);

                var p2Go = Track(new GameObject("Defender"));
                p2Go.transform.position = new Vector3(1.50f, 0f, 0f);
                p2Go.AddComponent<PlayerInputHandler>();
                var p2 = p2Go.AddComponent<FighterController>();
                p2.SetFighterData(isaacData);

                sim.SetParticipants(p1, p2);
                p1.InputHandler.SetSimulatedInput(default, true);
                p2.InputHandler.SetSimulatedInput(default, true);
                p1.SetSuperGauge(100);

                var hits = new List<CombatHitEvent>();
                sim.OnCombatHit += e => hits.Add(e);

                p1.InputHandler.BufferButton(FighterInputButton.Special);
                sim.StepSimulationTicks(1 + 14 + 42); // start + freeze + startup(10) + projectile flight

                Assert.AreEqual(1, hits.Count, "Enomoto's projectile must hit distant opponent");
                Assert.Less(p2.CurrentHealth, p2.MaxHealth);
                Assert.AreEqual(FighterState.KnockDown, p2.State);
            }

            // 4. Isaac's Punho Esmeralda (AntiAirSpin): anti-air invulnerability + knockdown hit
            {
                var simGo = Track(new GameObject("Sim_Isaac"));
                var sim = simGo.AddComponent<FightSimulation>();
                var p1Go = Track(new GameObject("Isaac"));
                p1Go.transform.position = new Vector3(-0.55f, 0f, 0f);
                p1Go.AddComponent<PlayerInputHandler>();
                var p1 = p1Go.AddComponent<FighterController>();
                p1.SetFighterData(isaacData);

                var p2Go = Track(new GameObject("Jumper"));
                p2Go.transform.position = new Vector3(0.55f, 0f, 0f);
                p2Go.AddComponent<PlayerInputHandler>();
                var p2 = p2Go.AddComponent<FighterController>();
                p2.SetFighterData(gabubuData);

                sim.SetParticipants(p1, p2);
                p1.InputHandler.SetSimulatedInput(default, true);
                p2.InputHandler.SetSimulatedInput(new FighterInputState { MoveX = -1f, MoveY = 1f }, true);
                p1.SetSuperGauge(100);

                sim.StepSimulationTicks(3); // P2 jumps forward
                p2.InputHandler.SetSimulatedInput(default, true);
                p2.InputHandler.BufferButton(FighterInputButton.HeavyKick); // JumpAttack!
                p1.InputHandler.BufferButton(FighterInputButton.Special);   // Punho Esmeralda!

                sim.StepSimulationTicks(1 + 14 + 16);
                Assert.AreEqual(p1.MaxHealth, p1.CurrentHealth, "Isaac must evade aerial JumpAttack during Punho Esmeralda");
                Assert.Less(p2.CurrentHealth, p2.MaxHealth, "Isaac's Punho Esmeralda must punish jumping attacker");
            }
        }

        [Test]
        public void AllSevenFighterAssets_ComboStringsChainThreeHitsWithRecalibratedFrameDataAndHitstop()
        {
            var roster = AssetDatabase.LoadAssetAtPath<FighterRoster>("Assets/UnDFight/Data/FighterRoster.asset");
            Assert.IsNotNull(roster);
            Assert.AreEqual(8, roster.Count);

            for (int i = 0; i < roster.Count; i++)
            {
                FighterData attackerData = roster.GetFighter(i);
                FighterData defenderData = roster.GetFighter((i + 1) % roster.Count);
                Assert.IsNotNull(attackerData);
                Assert.IsNotNull(defenderData);

                var simGo = Track(new GameObject($"Sim_String_{attackerData.fighterName}"));
                var sim = simGo.AddComponent<FightSimulation>();
                var p1Go = Track(new GameObject($"Attacker_{attackerData.fighterName}"));
                p1Go.transform.position = new Vector3(-0.55f, 0f, 0f);
                p1Go.AddComponent<PlayerInputHandler>();
                var p1 = p1Go.AddComponent<FighterController>();
                p1.SetFighterData(attackerData);

                var p2Go = Track(new GameObject($"Defender_{defenderData.fighterName}"));
                p2Go.transform.position = new Vector3(0.55f, 0f, 0f);
                p2Go.AddComponent<PlayerInputHandler>();
                var p2 = p2Go.AddComponent<FighterController>();
                p2.SetFighterData(defenderData);

                sim.SetParticipants(p1, p2);
                p1.InputHandler.SetSimulatedInput(default, true);
                p2.InputHandler.SetSimulatedInput(default, true);

                var hits = new List<CombatHitEvent>();
                sim.OnCombatHit += e => hits.Add(e);

                // Dial 3-hit string LP -> LK -> HK (ComboKickFinisher)
                p1.InputHandler.BufferDialComboSequence(
                    FighterInputButton.LightPunch,
                    FighterInputButton.LightKick,
                    FighterInputButton.HeavyKick);

                sim.StepSimulationTicks(65);

                Assert.AreEqual(3, hits.Count, $"{attackerData.fighterName} LP->LK->HK combo string must connect all 3 hits with recalibrated frame data");
                Assert.AreEqual(3, hits[2].ComboCount, $"{attackerData.fighterName} 3rd hit must remain a true 3-hit combo (hitstun > startup)");
                Assert.AreEqual(AttackType.ComboKickFinisher, hits[2].Move.attackType);
                Assert.AreEqual(FighterState.KnockDown, p2.State);
            }
        }

        [Test]
        public void Phase18_6_AnimatorControllerAndAllEightOverrides_HaveSurgicalCrossfadesNewStatesAnd29Clips()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/UnDFight/Art/Animations/AC_Fighter.controller");
            Assert.IsNotNull(controller, "AC_Fighter.controller missing");

            // 1. Required Phase 18.6 Bool parameters
            var boolParams = new HashSet<string>(StringComparer.Ordinal);
            foreach (AnimatorControllerParameter p in controller.parameters)
            {
                if (p.type == AnimatorControllerParameterType.Bool)
                {
                    boolParams.Add(p.name);
                }
            }
            Assert.IsTrue(boolParams.Contains("IsCrouchBlocking"), "AC_Fighter missing Bool parameter 'IsCrouchBlocking'");
            Assert.IsTrue(boolParams.Contains("IsHeavyHitReact"), "AC_Fighter missing Bool parameter 'IsHeavyHitReact'");
            Assert.IsTrue(boolParams.Contains("IsTurning"), "AC_Fighter missing Bool parameter 'IsTurning'");
            Assert.IsTrue(boolParams.Contains("AlreadyCrouched"), "AC_Fighter missing Bool parameter 'AlreadyCrouched'");

            // 2. New states exist with valid clips & writeDefaultValues=true
            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            var statesByName = new Dictionary<string, AnimatorState>(StringComparer.Ordinal);
            foreach (ChildAnimatorState cs in sm.states)
            {
                statesByName[cs.state.name] = cs.state;
            }

            foreach (string requiredState in new[] { "BlockCrouch", "RangedThrow", "HitReactHeavy", "Turn180", "Victory", "Block", "HitReact" })
            {
                Assert.IsTrue(statesByName.TryGetValue(requiredState, out AnimatorState st), $"AC_Fighter missing state '{requiredState}'");
                Assert.IsNotNull(st.motion, $"AC_Fighter state '{requiredState}' missing AnimationClip motion");
                Assert.IsTrue(st.writeDefaultValues, $"AC_Fighter state '{requiredState}' must have writeDefaultValues=true");
            }

            // 3. Surgical crossfades: every transition uses fixed duration > 0s and <= 0.1s (no harsh 0s cuts)
            foreach (AnimatorStateTransition tr in sm.anyStateTransitions)
            {
                string dstName = tr.destinationState != null ? tr.destinationState.name : "<null>";
                Assert.IsTrue(tr.hasFixedDuration, $"AnyState -> {dstName} must use hasFixedDuration=true");
                Assert.Greater(tr.duration, 0f, $"AnyState -> {dstName} must not use 0s cut");
                Assert.LessOrEqual(tr.duration, 0.1f, $"AnyState -> {dstName} duration {tr.duration}s exceeds surgical 0.1s cap");
            }

            foreach (ChildAnimatorState cs in sm.states)
            {
                foreach (AnimatorStateTransition tr in cs.state.transitions)
                {
                    string dstName = tr.destinationState != null ? tr.destinationState.name : "<null>";
                    Assert.IsTrue(tr.hasFixedDuration, $"{cs.state.name} -> {dstName} must use hasFixedDuration=true");
                    Assert.Greater(tr.duration, 0f, $"{cs.state.name} -> {dstName} must not use 0s cut");
                    Assert.LessOrEqual(tr.duration, 0.1f, $"{cs.state.name} -> {dstName} duration {tr.duration}s exceeds surgical 0.1s cap");
                }
            }

            // 4. Specific transition wiring checks (BlockCrouch, HitReactHeavy, RangedThrow, Victory -> Idle)
            bool hasAnyToBlockStand = false;
            bool hasAnyToBlockCrouch = false;
            bool hasAnyToHitLight = false;
            bool hasAnyToHitHeavy = false;
            bool hasAnyToRangedThrow = false;
            bool hasAnyToVictory = false;
            foreach (AnimatorStateTransition tr in sm.anyStateTransitions)
            {
                if (tr.destinationState == null) continue;
                string dst = tr.destinationState.name;
                if (dst == "Block")
                {
                    bool hasCrouchFalse = Array.Exists(tr.conditions, c => c.parameter == "IsCrouchBlocking" && c.mode == AnimatorConditionMode.IfNot);
                    if (hasCrouchFalse)
                    {
                        hasAnyToBlockStand = true;
                        Assert.AreEqual(0.035f, tr.duration, 0.001f);
                        Assert.IsFalse(tr.canTransitionToSelf);
                    }
                }
                else if (dst == "BlockCrouch")
                {
                    bool hasCrouchTrue = Array.Exists(tr.conditions, c => c.parameter == "IsCrouchBlocking" && c.mode == AnimatorConditionMode.If);
                    if (hasCrouchTrue)
                    {
                        hasAnyToBlockCrouch = true;
                        Assert.AreEqual(0.035f, tr.duration, 0.001f);
                        Assert.IsFalse(tr.canTransitionToSelf);
                    }
                }
                else if (dst == "HitReact")
                {
                    bool hasHeavyFalse = Array.Exists(tr.conditions, c => c.parameter == "IsHeavyHitReact" && c.mode == AnimatorConditionMode.IfNot);
                    if (hasHeavyFalse)
                    {
                        hasAnyToHitLight = true;
                        Assert.AreEqual(0.025f, tr.duration, 0.001f);
                        Assert.IsFalse(tr.canTransitionToSelf);
                    }
                }
                else if (dst == "HitReactHeavy")
                {
                    bool hasHeavyTrue = Array.Exists(tr.conditions, c => c.parameter == "IsHeavyHitReact" && c.mode == AnimatorConditionMode.If);
                    if (hasHeavyTrue)
                    {
                        hasAnyToHitHeavy = true;
                        Assert.AreEqual(0.025f, tr.duration, 0.001f);
                        Assert.IsFalse(tr.canTransitionToSelf);
                    }
                }
                else if (dst == "RangedThrow")
                {
                    bool hasRangedType = Array.Exists(tr.conditions, c => c.parameter == "AttackType" && c.mode == AnimatorConditionMode.Equals && Mathf.RoundToInt(c.threshold) == (int)AttackType.RangedSpecial);
                    if (hasRangedType)
                    {
                        hasAnyToRangedThrow = true;
                        Assert.AreEqual(0.025f, tr.duration, 0.001f);
                        Assert.IsTrue(tr.canTransitionToSelf);
                    }
                }
                else if (dst == "Victory")
                {
                    hasAnyToVictory = true;
                    Assert.AreEqual(0.08f, tr.duration, 0.001f);
                    Assert.IsFalse(tr.canTransitionToSelf);
                }
            }
            Assert.IsTrue(hasAnyToBlockStand, "Missing AnyState -> Block (IsCrouchBlocking=false)");
            Assert.IsTrue(hasAnyToBlockCrouch, "Missing AnyState -> BlockCrouch (IsCrouchBlocking=true)");
            Assert.IsTrue(hasAnyToHitLight, "Missing AnyState -> HitReact (IsHeavyHitReact=false)");
            Assert.IsTrue(hasAnyToHitHeavy, "Missing AnyState -> HitReactHeavy (IsHeavyHitReact=true)");
            Assert.IsTrue(hasAnyToRangedThrow, "Missing AnyState -> RangedThrow (AttackType=RangedSpecial)");
            Assert.IsTrue(hasAnyToVictory, "Missing AnyState -> Victory");

            bool hasBlockCrouchToCrouch = Array.Exists(statesByName["BlockCrouch"].transitions,
                t => t.destinationState != null && t.destinationState.name == "Crouch" && t.offset >= 0.2f);
            Assert.IsTrue(hasBlockCrouchToCrouch, "Missing clean BlockCrouch -> Crouch transition with offset >= 0.2f");

            bool hasVictoryToIdle = Array.Exists(statesByName["Victory"].transitions,
                t => t.destinationState != null && t.destinationState.name == "Idle" && !t.hasExitTime);
            Assert.IsTrue(hasVictoryToIdle, "Missing Victory -> Idle smooth cancel transition");

            // 5. All 8 AOC_*.overrideController map all 29 clips cleanly to their own FBX
            string[] fighters = { "Jamal", "Tiago", "Jomps", "Rochard", "Isaac", "Enomoto", "Gabubu", "Inganeis" };
            string[] spotlightClips = { "BlockCrouch", "RangedThrow", "HitReactHeavy", "Idle", "Victory" };

            foreach (string fighter in fighters)
            {
                string aocPath = $"Assets/UnDFight/Art/Animations/AOC_{fighter}.overrideController";
                string expectedFbxPath = $"Assets/UnDFight/Art/Models/{fighter}/{fighter}.fbx";
                var aoc = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(aocPath);
                Assert.IsNotNull(aoc, $"Missing {aocPath}");
                Assert.AreEqual(29, aoc.overridesCount, $"{aocPath} must expose all 29 clip slots from AC_Fighter");

                var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>(aoc.overridesCount);
                aoc.GetOverrides(overrides);

                var mappedByOrigName = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
                foreach (var pair in overrides)
                {
                    Assert.IsNotNull(pair.Key, $"{aocPath} has null original clip slot");
                    Assert.IsNotNull(pair.Value, $"{aocPath} slot '{pair.Key.name}' has null override clip");
                    mappedByOrigName[pair.Key.name] = pair.Value;
                }

                foreach (string clipName in spotlightClips)
                {
                    Assert.IsTrue(mappedByOrigName.TryGetValue(clipName, out AnimationClip mapped), $"{aocPath} missing override for '{clipName}'");
                    string mappedAssetPath = AssetDatabase.GetAssetPath(mapped);
                    if (string.Equals(clipName, "Victory", StringComparison.Ordinal))
                    {
                        string expectedVictoryPrefix = $"Assets/UnDFight/Art/Animations/Victory/Victory_{fighter}_";
                        Assert.IsTrue(
                            mappedAssetPath.StartsWith(expectedVictoryPrefix, StringComparison.OrdinalIgnoreCase),
                            $"{aocPath} clip 'Victory' must point to Mixamo Victory FBX '{expectedVictoryPrefix}*', got {mappedAssetPath}");
                    }
                    else
                    {
                        Assert.AreEqual(expectedFbxPath, mappedAssetPath, $"{aocPath} clip '{clipName}' must point to {expectedFbxPath}, got {mappedAssetPath}");
                    }
                }
            }
        }

        [Test]
        public void Phase18_6_RuntimeAnimatorIntegration_BlockCrouchHeavyHitReactAndRangedThrow()
        {
            var tiagoData = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Tiago.asset");
            var jamalData = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Jamal.asset");
            Assert.IsNotNull(tiagoData?.prefab);
            Assert.IsNotNull(jamalData?.prefab);

            var simGo = Track(new GameObject("Sim_Phase18_6"));
            var sim = simGo.AddComponent<FightSimulation>();

            var p1Go = Track(UnityEngine.Object.Instantiate(tiagoData.prefab));
            p1Go.transform.position = new Vector3(-0.55f, 0f, 0f);
            var p1 = p1Go.GetComponent<FighterController>();
            p1.SetFighterData(tiagoData);

            var p2Go = Track(UnityEngine.Object.Instantiate(jamalData.prefab));
            p2Go.transform.position = new Vector3(0.55f, 0f, 0f);
            var p2 = p2Go.GetComponent<FighterController>();
            p2.SetFighterData(jamalData);

            sim.SetParticipants(p1, p2);
            Animator p1Anim = p1Go.GetComponentInChildren<Animator>();
            Animator p2Anim = p2Go.GetComponentInChildren<Animator>();
            Assert.IsNotNull(p1Anim);
            Assert.IsNotNull(p2Anim);

            static bool IsAnimatorInOrTransitioningTo(Animator anim, string stateName)
            {
                if (anim.IsInTransition(0) && anim.GetNextAnimatorStateInfo(0).IsName(stateName))
                {
                    return true;
                }
                return anim.GetCurrentAnimatorStateInfo(0).IsName(stateName);
            }

            // --- 1. Low attack blocked with Down + HoldBlock -> BlockCrouch ---
            p1.ResetForRound(-0.55f, 1, 0f);
            p2.ResetForRound(0.55f, -1, 0f);
            p1.InputHandler.SetSimulatedInput(default, true);
            p2.InputHandler.SetSimulatedInput(new FighterInputState { MoveY = -1f, HoldBlock = true }, true);

            // Let P2 settle into crouched stance, then Tiago executes LightKick (HitHeight.Low, startup 7)
            sim.StepSimulationTicks(2);
            p1.InputHandler.SyncSimulationTick(sim.CurrentTick + 1);
            p1.InputHandler.BufferButton(FighterInputButton.LightKick);

            // Step through startup + active + hitstop + 1 tick for Animator evaluation
            MoveData lk = tiagoData.lightKick;
            sim.StepSimulationTicks(1 + lk.FirstActiveTick + lk.hitstopTicks + 1);

            Assert.AreEqual(FighterState.Block, p2.State, "P2 must be in Block state after crouch-blocking LightKick");
            Assert.IsTrue(p2.IsCrouchBlocking, "P2.IsCrouchBlocking must be true during low block");
            Assert.IsTrue(p2Anim.GetBool("IsCrouchBlocking"), "Animator parameter IsCrouchBlocking must be true");
            Assert.IsTrue(IsAnimatorInOrTransitioningTo(p2Anim, "BlockCrouch"), "Defender Animator must enter BlockCrouch when crouch-blocking");

            // --- 2. LightPunch clean hit -> HitReact (IsHeavyHitReact == false) ---
            sim.ClearHitstop();
            p1.ResetForRound(-0.55f, 1, 0f);
            p2.ResetForRound(0.55f, -1, 0f);
            p1.InputHandler.SetSimulatedInput(default, true);
            p2.InputHandler.SetSimulatedInput(default, true);

            p1.InputHandler.SyncSimulationTick(sim.CurrentTick + 1);
            p1.InputHandler.BufferButton(FighterInputButton.LightPunch);

            MoveData lp = tiagoData.lightPunch;
            sim.StepSimulationTicks(1 + lp.FirstActiveTick + lp.hitstopTicks + 1);

            Assert.AreEqual(FighterState.Hit, p2.State, "P2 must be in Hit state after LightPunch");
            Assert.IsFalse(p2.UseHeavyHitReact, "LightPunch must not trigger HeavyHitReact");
            Assert.IsFalse(p2Anim.GetBool("IsHeavyHitReact"), "Animator parameter IsHeavyHitReact must be false for LightPunch");
            Assert.IsTrue(IsAnimatorInOrTransitioningTo(p2Anim, "HitReact"), "Defender Animator must enter HitReact for LightPunch");

            // --- 3. HeavyPunch clean hit -> HitReactHeavy (IsHeavyHitReact == true) ---
            sim.ClearHitstop();
            p1.ResetForRound(-0.55f, 1, 0f);
            p2.ResetForRound(0.55f, -1, 0f);
            p1.InputHandler.SetSimulatedInput(default, true);
            p2.InputHandler.SetSimulatedInput(default, true);

            p1.InputHandler.SyncSimulationTick(sim.CurrentTick + 1);
            p1.InputHandler.BufferButton(FighterInputButton.HeavyPunch);

            MoveData hp = tiagoData.heavyPunch;
            sim.StepSimulationTicks(1 + hp.FirstActiveTick + hp.hitstopTicks + 1);

            Assert.AreEqual(FighterState.Hit, p2.State, "P2 must be in Hit state after HeavyPunch");
            Assert.IsTrue(p2.UseHeavyHitReact, "HeavyPunch must trigger UseHeavyHitReact");
            Assert.IsTrue(p2Anim.GetBool("IsHeavyHitReact"), "Animator parameter IsHeavyHitReact must be true for HeavyPunch");
            Assert.IsTrue(IsAnimatorInOrTransitioningTo(p2Anim, "HitReactHeavy"), "Defender Animator must enter HitReactHeavy for HeavyPunch");

            // --- 4. Tiago RangedSpecial (Down + Special with >= 50 gauge) -> RangedThrow ---
            sim.ClearHitstop();
            p1.ResetForRound(-2.0f, 1, 0f);
            p2.ResetForRound(2.0f, -1, 0f);
            p1.SetSuperGauge(50);
            p1.InputHandler.SetSimulatedInput(new FighterInputState { MoveY = -1f }, true);
            p2.InputHandler.SetSimulatedInput(default, true);
            p1.InputHandler.SyncSimulationTick(sim.CurrentTick + 1);
            p1.InputHandler.BufferButton(FighterInputButton.Special);

            sim.StepSimulationTicks(2);
            Assert.AreEqual(FighterState.Attack, p1.State, "Tiago must enter Attack for RangedSpecial");
            Assert.AreEqual(AttackType.RangedSpecial, p1.CurrentAttack, "Tiago must execute AttackType.RangedSpecial");
            Assert.IsTrue(IsAnimatorInOrTransitioningTo(p1Anim, "RangedThrow"), "Tiago Animator must transition to RangedThrow on RangedSpecial");
        }

        private static bool IsAnimatorInOrTransitioningTo(Animator anim, string stateName)
        {
            if (anim.IsInTransition(0) && anim.GetNextAnimatorStateInfo(0).IsName(stateName))
            {
                return true;
            }
            return anim.GetCurrentAnimatorStateInfo(0).IsName(stateName);
        }

        private static void MeasureHumanoidPose(
            Animator anim,
            string context,
            out float hipsY,
            out float leftFootY,
            out float rightFootY)
        {
            Transform hips = anim.GetBoneTransform(HumanBodyBones.Hips);
            Transform leftFoot = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
            Transform rightFoot = anim.GetBoneTransform(HumanBodyBones.RightFoot);
            Assert.IsNotNull(hips, $"{context}: Missing Humanoid Hips bone");
            Assert.IsNotNull(leftFoot, $"{context}: Missing Humanoid LeftFoot bone");
            Assert.IsNotNull(rightFoot, $"{context}: Missing Humanoid RightFoot bone");

            hipsY = hips.position.y;
            leftFootY = leftFoot.position.y;
            rightFootY = rightFoot.position.y;
        }

        [Test]
        public void Fix18_6_AllEightFbxAvatars_HaveValidRestTPoseSkeleton()
        {
            string[] fighters = { "Jamal", "Tiago", "Jomps", "Rochard", "Isaac", "Enomoto", "Gabubu", "Inganeis" };

            foreach (string fighter in fighters)
            {
                string fbxPath = $"Assets/UnDFight/Art/Models/{fighter}/{fighter}.fbx";
                var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                Assert.IsNotNull(importer, $"Missing ModelImporter at {fbxPath}");
                Assert.AreEqual(ModelImporterAnimationType.Human, importer.animationType, $"{fighter}.fbx must be Humanoid");
                Assert.AreEqual(ModelImporterAvatarSetup.CreateFromThisModel, importer.avatarSetup, $"{fighter}.fbx must build Avatar from this model");

                SkeletonBone[] skeleton = importer.humanDescription.skeleton;
                Assert.IsNotNull(skeleton, $"{fighter}.fbx missing humanDescription.skeleton");

                int hipsIdx = Array.FindIndex(skeleton, b => string.Equals(b.name, "Hips", StringComparison.Ordinal));
                Assert.GreaterOrEqual(hipsIdx, 0, $"{fighter}.fbx skeleton missing 'Hips' bone");

                // All 8 armatures carry -90deg X rotation, mapping local +Z to world +Y height.
                float hipsRestZ = skeleton[hipsIdx].position.z;
                Assert.GreaterOrEqual(
                    hipsRestZ,
                    0.78f,
                    $"{fighter}.fbx HumanDescription Hips Rest height (skeleton position.z={hipsRestZ:F4}m) must be >= 0.78m (pure T-Pose, not crouched Take #0)");

                Avatar avatar = AssetDatabase.LoadAssetAtPath<Avatar>(fbxPath);
                Assert.IsNotNull(avatar, $"{fighter}.fbx missing Avatar sub-asset");
                Assert.IsTrue(avatar.isValid && avatar.isHuman, $"{fighter}.fbx Avatar must be valid Humanoid");

                var data = AssetDatabase.LoadAssetAtPath<FighterData>($"Assets/UnDFight/Data/FighterData_{fighter}.asset");
                Assert.IsNotNull(data?.prefab, $"Missing FighterData/prefab for {fighter}");
                Transform visual = data.prefab.transform.Find("Visual");
                Assert.IsNotNull(visual, $"{fighter} prefab missing Visual child");
                Assert.AreEqual(Vector3.one, visual.localScale, $"{fighter} Visual.localScale must stay Vector3.one");
            }
        }

        [Test]
        public void Fix18_6_RuntimePoses_AllEightFighters_IdleFeetGroundedAndStatePosesValid()
        {
            string[] allFighters = { "Jamal", "Tiago", "Jomps", "Rochard", "Isaac", "Enomoto", "Gabubu", "Inganeis" };
            var dataByName = new Dictionary<string, FighterData>(StringComparer.Ordinal);
            foreach (string fighter in allFighters)
            {
                var d = AssetDatabase.LoadAssetAtPath<FighterData>($"Assets/UnDFight/Data/FighterData_{fighter}.asset");
                Assert.IsNotNull(d?.prefab, $"Missing FighterData/prefab for {fighter}");
                dataByName[fighter] = d;
            }

            // 1. Validate Idle pose across all 8 fighters (grounded feet, upright Hips)
            foreach (string fighter in allFighters)
            {
                FighterData d = dataByName[fighter];
                var simGo = Track(new GameObject($"Sim_Idle_{fighter}"));
                var sim = simGo.AddComponent<FightSimulation>();

                var p1Go = Track(UnityEngine.Object.Instantiate(d.prefab));
                var p1 = p1Go.GetComponent<FighterController>();
                p1.SetFighterData(d);

                var p2Go = Track(UnityEngine.Object.Instantiate(dataByName["Jamal"].prefab));
                var p2 = p2Go.GetComponent<FighterController>();
                p2.SetFighterData(dataByName["Jamal"]);

                sim.SetParticipants(p1, p2);
                p1.ResetForRound(-0.8f, 1, 0f);
                p2.ResetForRound(0.8f, -1, 0f);
                p1.InputHandler.SetSimulatedInput(default, true);
                p2.InputHandler.SetSimulatedInput(default, true);

                sim.StepSimulationTicks(12);

                Animator p1Anim = p1Go.GetComponentInChildren<Animator>();
                Assert.IsNotNull(p1Anim);
                Assert.IsTrue(IsAnimatorInOrTransitioningTo(p1Anim, "Idle"), $"{fighter} should settle in Idle");

                MeasureHumanoidPose(p1Anim, $"{fighter}.Idle", out float hipsY, out float leftFootY, out float rightFootY);
                Debug.Log($"[PoseAudit][Idle] {fighter}: Hips.y={hipsY:F4}, LeftFoot.y={leftFootY:F4}, RightFoot.y={rightFootY:F4}");

                Assert.GreaterOrEqual(hipsY, 0.72f, $"{fighter} Idle Hips.y={hipsY:F4}m is too low / deformed");
                Assert.Less(leftFootY, 0.25f, $"{fighter} Idle LeftFoot.y={leftFootY:F4}m should be near ground (<0.25m)");
                Assert.Less(rightFootY, 0.25f, $"{fighter} Idle RightFoot.y={rightFootY:F4}m should be near ground (<0.25m)");
            }

            // 2. Validate WalkForward & Victory across all 8 fighters (Phase 20.3 Mixamo Victory dances)
            foreach (string fighter in new[] { "Jamal", "Tiago", "Jomps", "Rochard", "Isaac", "Enomoto", "Gabubu", "Inganeis" })
            {
                FighterData d = dataByName[fighter];
                var simGo = Track(new GameObject($"Sim_LocomotionVictory_{fighter}"));
                var sim = simGo.AddComponent<FightSimulation>();

                var p1Go = Track(UnityEngine.Object.Instantiate(d.prefab));
                var p1 = p1Go.GetComponent<FighterController>();
                p1.SetFighterData(d);

                var p2Go = Track(UnityEngine.Object.Instantiate(dataByName["Jamal"].prefab));
                var p2 = p2Go.GetComponent<FighterController>();
                p2.SetFighterData(dataByName["Jamal"]);

                sim.SetParticipants(p1, p2);
                p1.ResetForRound(-1.5f, 1, 0f);
                p2.ResetForRound(1.5f, -1, 0f);
                p1.InputHandler.SetSimulatedInput(new FighterInputState { MoveX = 1f }, true);
                p2.InputHandler.SetSimulatedInput(default, true);

                sim.StepSimulationTicks(15);

                Animator p1Anim = p1Go.GetComponentInChildren<Animator>();
                Assert.IsTrue(IsAnimatorInOrTransitioningTo(p1Anim, "WalkForward"), $"{fighter} should enter WalkForward");
                MeasureHumanoidPose(p1Anim, $"{fighter}.WalkForward", out float walkHipsY, out float walkLFY, out float walkRFY);
                Assert.GreaterOrEqual(walkHipsY, 0.70f, $"{fighter} WalkForward Hips.y={walkHipsY:F4}m too low");
                Assert.Less(walkLFY, 0.35f, $"{fighter} WalkForward LeftFoot.y={walkLFY:F4}m too high");
                Assert.Less(walkRFY, 0.35f, $"{fighter} WalkForward RightFoot.y={walkRFY:F4}m too high");

                p1.SetMatchResultPose(FighterState.Victory);

                // Phase 20.4: Multi-tick Victory dance PoseAudit (ticks 10, 30, 60, 100)
                int[] sampleTicks = { 10, 30, 60, 100 };
                int prevTick = 0;
                float minBoneY = float.MaxValue;
                float minHandToTorsoDist = float.MaxValue;
                float minForearmToTorsoDist = float.MaxValue;
                float sumHandToTorsoDist = 0f;
                int handSamples = 0;

                foreach (int targetTick in sampleTicks)
                {
                    sim.StepSimulationTicks(targetTick - prevTick);
                    prevTick = targetTick;
                    Assert.IsTrue(IsAnimatorInOrTransitioningTo(p1Anim, "Victory"), $"{fighter} should stay in Victory at tick {targetTick}");

                    MeasureHumanoidPose(p1Anim, $"{fighter}.Victory@{targetTick}", out float vicHipsY, out float vicLFY, out float vicRFY);
                    Transform hipsT = p1Anim.GetBoneTransform(HumanBodyBones.Hips);
                    Transform chestT = p1Anim.GetBoneTransform(HumanBodyBones.Chest);
                    Transform headT = p1Anim.GetBoneTransform(HumanBodyBones.Head);
                    Transform leftHandT = p1Anim.GetBoneTransform(HumanBodyBones.LeftHand);
                    Transform rightHandT = p1Anim.GetBoneTransform(HumanBodyBones.RightHand);
                    Transform leftLowerArmT = p1Anim.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                    Transform rightLowerArmT = p1Anim.GetBoneTransform(HumanBodyBones.RightLowerArm);

                    Assert.IsNotNull(chestT, $"{fighter} missing Chest bone");
                    Assert.IsNotNull(headT, $"{fighter} missing Head bone");
                    Assert.IsNotNull(leftHandT, $"{fighter} missing LeftHand bone");
                    Assert.IsNotNull(rightHandT, $"{fighter} missing RightHand bone");
                    Assert.IsNotNull(leftLowerArmT, $"{fighter} missing LeftLowerArm bone");
                    Assert.IsNotNull(rightLowerArmT, $"{fighter} missing RightLowerArm bone");

                    Vector3 chestPos = chestT.position;
                    Vector3 headPos = headT.position;
                    Vector3 hipsPos = hipsT.position;
                    Vector3 lhPos = leftHandT.position;
                    Vector3 rhPos = rightHandT.position;
                    Vector3 lfaPos = leftLowerArmT.position;
                    Vector3 rfaPos = rightLowerArmT.position;

                    foreach (Vector3 pt in new[] { hipsPos, chestPos, headPos, lhPos, rhPos, lfaPos, rfaPos })
                    {
                        Assert.IsFalse(float.IsNaN(pt.x) || float.IsNaN(pt.y) || float.IsNaN(pt.z), $"{fighter} Victory@{targetTick} bone position must be finite");
                        Assert.IsFalse(float.IsInfinity(pt.x) || float.IsInfinity(pt.y) || float.IsInfinity(pt.z), $"{fighter} Victory@{targetTick} bone position must be finite");
                    }

                    minBoneY = Mathf.Min(minBoneY, vicHipsY, vicLFY, vicRFY, chestPos.y, headPos.y, lhPos.y, rhPos.y, lfaPos.y, rfaPos.y);

                    // Horizontal/3D distance from hands & forearms to torso center (Chest)
                    float lhDist = Vector3.Distance(lhPos, chestPos);
                    float rhDist = Vector3.Distance(rhPos, chestPos);
                    float lfaDist = Vector3.Distance(lfaPos, chestPos);
                    float rfaDist = Vector3.Distance(rfaPos, chestPos);

                    minHandToTorsoDist = Mathf.Min(minHandToTorsoDist, lhDist, rhDist);
                    minForearmToTorsoDist = Mathf.Min(minForearmToTorsoDist, lfaDist, rfaDist);
                    sumHandToTorsoDist += lhDist + rhDist;
                    handSamples += 2;
                }

                float avgHandToTorsoDist = sumHandToTorsoDist / Mathf.Max(1, handSamples);
                Debug.Log($"[PoseAudit][VictoryMultiTick] {fighter}: minBoneY={minBoneY:F3}m, minHandToChest={minHandToTorsoDist:F3}m, avgHandToChest={avgHandToTorsoDist:F3}m, minForearmToChest={minForearmToTorsoDist:F3}m");

                Assert.GreaterOrEqual(minBoneY, -0.15f, $"{fighter} Victory bone sank below arena floor (minBoneY={minBoneY:F3}m)");
                Assert.GreaterOrEqual(avgHandToTorsoDist, 0.18f, $"{fighter} Victory hands collapsed into torso (avgHandToChest={avgHandToTorsoDist:F3}m)");
                Assert.GreaterOrEqual(minForearmToTorsoDist, 0.14f, $"{fighter} Victory forearm collapsed into chest center (minForearmToChest={minForearmToTorsoDist:F3}m)");
            }

            // 3. Validate Crouch, BlockCrouch, HitReactHeavy, RangedThrow, and ComboKickFinisher
            {
                var simGo = Track(new GameObject("Sim_PoseAudit_Combat"));
                var sim = simGo.AddComponent<FightSimulation>();

                var tiagoGo = Track(UnityEngine.Object.Instantiate(dataByName["Tiago"].prefab));
                var tiago = tiagoGo.GetComponent<FighterController>();
                tiago.SetFighterData(dataByName["Tiago"]);

                var jamalGo = Track(UnityEngine.Object.Instantiate(dataByName["Jamal"].prefab));
                var jamal = jamalGo.GetComponent<FighterController>();
                jamal.SetFighterData(dataByName["Jamal"]);

                sim.SetParticipants(tiago, jamal);
                Animator tiagoAnim = tiagoGo.GetComponentInChildren<Animator>();
                Animator jamalAnim = jamalGo.GetComponentInChildren<Animator>();

                // Crouch
                tiago.ResetForRound(-0.8f, 1, 0f);
                jamal.ResetForRound(0.8f, -1, 0f);
                tiago.InputHandler.SetSimulatedInput(default, true);
                jamal.InputHandler.SetSimulatedInput(new FighterInputState { MoveY = -1f }, true);
                sim.StepSimulationTicks(16);
                Assert.IsTrue(IsAnimatorInOrTransitioningTo(jamalAnim, "Crouch"), "Jamal must enter Crouch");
                MeasureHumanoidPose(jamalAnim, "Jamal.Crouch", out float crouchHipsY, out float crouchLFY, out float crouchRFY);
                Debug.Log($"[PoseAudit][Crouch] Jamal: Hips.y={crouchHipsY:F4}, LeftFoot.y={crouchLFY:F4}, RightFoot.y={crouchRFY:F4}");
                Assert.Less(crouchHipsY, 0.72f, $"Jamal Crouch Hips.y={crouchHipsY:F4}m must be genuinely crouched (<0.72m)");

                // BlockCrouch (low LightKick blocked while holding Down + Block)
                sim.ClearHitstop();
                tiago.ResetForRound(-0.55f, 1, 0f);
                jamal.ResetForRound(0.55f, -1, 0f);
                tiago.InputHandler.SetSimulatedInput(default, true);
                jamal.InputHandler.SetSimulatedInput(new FighterInputState { MoveY = -1f, HoldBlock = true }, true);
                sim.StepSimulationTicks(3);
                tiago.InputHandler.SyncSimulationTick(sim.CurrentTick + 1);
                tiago.InputHandler.BufferButton(FighterInputButton.LightKick);
                MoveData lk = dataByName["Tiago"].lightKick;
                sim.StepSimulationTicks(1 + lk.FirstActiveTick + lk.hitstopTicks + 5);
                Assert.IsTrue(IsAnimatorInOrTransitioningTo(jamalAnim, "BlockCrouch"), "Jamal must enter BlockCrouch");
                MeasureHumanoidPose(jamalAnim, "Jamal.BlockCrouch", out float bcHipsY, out float bcLFY, out float bcRFY);
                Debug.Log($"[PoseAudit][BlockCrouch] Jamal: Hips.y={bcHipsY:F4}, LeftFoot.y={bcLFY:F4}, RightFoot.y={bcRFY:F4}");
                Assert.Less(bcHipsY, 0.72f, $"Jamal BlockCrouch Hips.y={bcHipsY:F4}m must be crouched (<0.72m)");
                Assert.Less(bcLFY, 0.25f, $"Jamal BlockCrouch LeftFoot.y={bcLFY:F4}m must be near ground");
                Assert.Less(bcRFY, 0.25f, $"Jamal BlockCrouch RightFoot.y={bcRFY:F4}m must be near ground");

                // HitReactHeavy
                sim.ClearHitstop();
                tiago.ResetForRound(-0.55f, 1, 0f);
                jamal.ResetForRound(0.55f, -1, 0f);
                tiago.InputHandler.SetSimulatedInput(default, true);
                jamal.InputHandler.SetSimulatedInput(default, true);
                tiago.InputHandler.SyncSimulationTick(sim.CurrentTick + 1);
                tiago.InputHandler.BufferButton(FighterInputButton.HeavyPunch);
                MoveData hp = dataByName["Tiago"].heavyPunch;
                sim.StepSimulationTicks(1 + hp.FirstActiveTick + hp.hitstopTicks + 6);
                Assert.IsTrue(IsAnimatorInOrTransitioningTo(jamalAnim, "HitReactHeavy"), "Jamal must enter HitReactHeavy");
                MeasureHumanoidPose(jamalAnim, "Jamal.HitReactHeavy", out float hitHeavyHipsY, out float hitHeavyLFY, out float hitHeavyRFY);
                Debug.Log($"[PoseAudit][HitReactHeavy] Jamal: Hips.y={hitHeavyHipsY:F4}, LeftFoot.y={hitHeavyLFY:F4}, RightFoot.y={hitHeavyRFY:F4}");
                Assert.GreaterOrEqual(hitHeavyHipsY, 0.70f, $"Jamal HitReactHeavy Hips.y={hitHeavyHipsY:F4}m deformed");

                // RangedThrow (Tiago RangedSpecial at release tick)
                sim.ClearHitstop();
                tiago.ResetForRound(-2.0f, 1, 0f);
                jamal.ResetForRound(2.0f, -1, 0f);
                tiago.SetSuperGauge(50);
                tiago.InputHandler.SetSimulatedInput(new FighterInputState { MoveY = -1f }, true);
                jamal.InputHandler.SetSimulatedInput(default, true);
                tiago.InputHandler.SyncSimulationTick(sim.CurrentTick + 1);
                tiago.InputHandler.BufferButton(FighterInputButton.Special);
                sim.StepSimulationTicks(10);
                Assert.AreEqual(AttackType.RangedSpecial, tiago.CurrentAttack);
                Assert.IsTrue(IsAnimatorInOrTransitioningTo(tiagoAnim, "RangedThrow"), "Tiago must be in RangedThrow");
                MeasureHumanoidPose(tiagoAnim, "Tiago.RangedThrow", out float throwHipsY, out float throwLFY, out float throwRFY);
                Debug.Log($"[PoseAudit][RangedThrow] Tiago: Hips.y={throwHipsY:F4}, LeftFoot.y={throwLFY:F4}, RightFoot.y={throwRFY:F4}");
                Assert.GreaterOrEqual(throwHipsY, 0.70f, $"Tiago RangedThrow Hips.y={throwHipsY:F4}m deformed");

                // ComboKickFinisher (Jamal LP -> LK -> HK sampled at active kick peak)
                sim.ClearHitstop();
                jamal.ResetForRound(-0.55f, 1, 0f);
                tiago.ResetForRound(0.55f, -1, 0f);
                jamal.InputHandler.SetSimulatedInput(default, true);
                tiago.InputHandler.SetSimulatedInput(default, true);
                jamal.InputHandler.BufferDialComboSequence(
                    FighterInputButton.LightPunch,
                    FighterInputButton.LightKick,
                    FighterInputButton.HeavyKick);
                bool enteredComboFinisher = false;
                for (int t = 0; t < 60; t++)
                {
                    sim.StepSimulationTicks(1);
                    if (jamal.State == FighterState.Attack && jamal.CurrentAttack == AttackType.ComboKickFinisher)
                    {
                        sim.StepSimulationTicks(dataByName["Jamal"].comboKickFinisher.FirstActiveTick);
                        enteredComboFinisher = true;
                        break;
                    }
                }
                Assert.IsTrue(enteredComboFinisher, "Jamal must reach AttackType.ComboKickFinisher during LP->LK->HK string");
                Assert.IsTrue(IsAnimatorInOrTransitioningTo(jamalAnim, "ComboKickFinisher"), "Jamal Animator must be in ComboKickFinisher");
                MeasureHumanoidPose(jamalAnim, "Jamal.ComboKickFinisher", out float ckfHipsY, out float ckfLFY, out float ckfRFY);
                Debug.Log($"[PoseAudit][ComboKickFinisher] Jamal: Hips.y={ckfHipsY:F4}, LeftFoot.y={ckfLFY:F4}, RightFoot.y={ckfRFY:F4}");
                Assert.GreaterOrEqual(ckfHipsY, 0.70f, $"Jamal ComboKickFinisher Hips.y={ckfHipsY:F4}m deformed");
            }
        }

        [Test]
        public void Phase20_3_AllEightFighters_HaveDistinctLoopingMixamoVictoryDanceClips()
        {
            string[] fighters = { "Jamal", "Tiago", "Jomps", "Rochard", "Isaac", "Enomoto", "Gabubu", "Inganeis" };
            var uniqueClips = new HashSet<AnimationClip>();
            var uniquePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (string fighter in fighters)
            {
                string aocPath = $"Assets/UnDFight/Art/Animations/AOC_{fighter}.overrideController";
                var aoc = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(aocPath);
                Assert.IsNotNull(aoc, $"Missing AnimatorOverrideController at {aocPath}");

                var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>(aoc.overridesCount);
                aoc.GetOverrides(overrides);

                AnimationClip victoryOverride = null;
                for (int i = 0; i < overrides.Count; i++)
                {
                    if (overrides[i].Key != null && string.Equals(overrides[i].Key.name, "Victory", StringComparison.Ordinal))
                    {
                        victoryOverride = overrides[i].Value;
                        break;
                    }
                }

                Assert.IsNotNull(victoryOverride, $"{fighter} AOC must bind a non-null 'Victory' override clip");
                Assert.IsTrue(victoryOverride.isLooping, $"{fighter} Victory clip must have loopTime enabled (isLooping == true)");
                Assert.Greater(victoryOverride.length, 0.5f, $"{fighter} Victory clip duration must be > 0.5s");

                string clipAssetPath = AssetDatabase.GetAssetPath(victoryOverride);
                Assert.IsTrue(
                    clipAssetPath.StartsWith("Assets/UnDFight/Art/Animations/Victory/", StringComparison.OrdinalIgnoreCase),
                    $"{fighter} Victory clip must come from Assets/UnDFight/Art/Animations/Victory/, got '{clipAssetPath}'");

                Assert.IsTrue(uniqueClips.Add(victoryOverride), $"Duplicate Victory AnimationClip detected on {fighter}: {clipAssetPath}");
                Assert.IsTrue(uniquePaths.Add(clipAssetPath), $"Duplicate Victory FBX path detected on {fighter}: {clipAssetPath}");
            }

            Assert.AreEqual(8, uniqueClips.Count, "All 8 fighters must have distinct Mixamo Victory dance clips.");
        }

        [Test]
        public void Phase20_4_MixamoVictoryAvatars_HaveCanonicalTPoseAndZeroStretch()
        {
            string[] victoryFbxPaths =
            {
                "Assets/UnDFight/Art/Animations/Victory/Victory_Jamal_Macarena.fbx",
                "Assets/UnDFight/Art/Animations/Victory/Victory_Tiago_ChickenDance.fbx",
                "Assets/UnDFight/Art/Animations/Victory/Victory_Jomps_MaraschinoStep.fbx",
                "Assets/UnDFight/Art/Animations/Victory/Victory_Rochard_HeadSpinning.fbx",
                "Assets/UnDFight/Art/Animations/Victory/Victory_Isaac_SnakeHipHop.fbx",
                "Assets/UnDFight/Art/Animations/Victory/Victory_Enomoto_GangnamStyle.fbx",
                "Assets/UnDFight/Art/Animations/Victory/Victory_Gabubu_Dancing.fbx",
                "Assets/UnDFight/Art/Animations/Victory/Victory_Inganeis_Flair.fbx",
            };

            string[] zeroLocalRotationBones =
            {
                "mixamorig:Hips",
                "mixamorig:Spine",
                "mixamorig:Spine1",
                "mixamorig:Spine2",
                "mixamorig:LeftArm",
                "mixamorig:LeftForeArm",
                "mixamorig:RightArm",
                "mixamorig:RightForeArm",
            };

            foreach (string path in victoryFbxPaths)
            {
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                Assert.IsNotNull(importer, $"Missing ModelImporter at {path}");
                Assert.AreEqual(ModelImporterAnimationType.Human, importer.animationType, $"{path} must be Humanoid");

                HumanDescription desc = importer.humanDescription;
                Assert.AreEqual(0f, desc.armStretch, 0.0001f, $"{path} must have armStretch == 0");
                Assert.AreEqual(0f, desc.legStretch, 0.0001f, $"{path} must have legStretch == 0");
                Assert.IsNotNull(desc.skeleton, $"{path} missing HumanDescription.skeleton");

                var byName = new Dictionary<string, SkeletonBone>(StringComparer.Ordinal);
                foreach (SkeletonBone sb in desc.skeleton)
                {
                    if (!byName.ContainsKey(sb.name))
                    {
                        byName.Add(sb.name, sb);
                    }
                }

                foreach (string boneName in zeroLocalRotationBones)
                {
                    Assert.IsTrue(byName.ContainsKey(boneName), $"{path} skeleton missing '{boneName}'");
                    float angle = Quaternion.Angle(byName[boneName].rotation, Quaternion.identity);
                    Assert.Less(angle, 1.0f, $"{path} skeleton '{boneName}' is not in canonical T-Pose (angle={angle:F2}deg)");
                }
            }
        }
    }
}
