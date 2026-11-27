using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnDFight.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnDFight.Tests
{
    /// <summary>
    /// Phase 20 Edit Mode QA tests verifying build readiness: official 6-scene order in EditorBuildSettings,
    /// Standalone Windows x64 PlayerSettings & UnDF square icon assignment, runtime shader protection against stripping,
    /// and complete asset integrity across all 8 fighters, 4 stages, and 4 3D projectile prefabs.
    /// </summary>
    public class BuildReadinessTests
    {
        [Test]
        public void Phase20_BuildSettings_ContainsAllSixScenesInOfficialOrderWithMainMenuAtIndexZero()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            Assert.IsNotNull(scenes);
            Assert.AreEqual(6, scenes.Length, "Expected exact 6 official scenes in EditorBuildSettings.");

            for (int i = 0; i < BuildStandaloneEditor.OfficialBuildScenes.Length; i++)
            {
                Assert.IsTrue(scenes[i].enabled, $"Scene index {i} ({scenes[i].path}) must be enabled.");
                Assert.AreEqual(BuildStandaloneEditor.OfficialBuildScenes[i], scenes[i].path,
                    $"Unexpected scene order at build index {i}.");
                Assert.IsTrue(File.Exists(Path.GetFullPath(scenes[i].path)),
                    $"Scene asset missing on disk: {scenes[i].path}");
            }

            Assert.AreEqual("Assets/UnDFight/Scenes/MainMenu.unity", scenes[0].path);
        }

        [Test]
        public void Phase20_PlayerSettingsAndAlwaysIncludedShaders_AreConfiguredWithUnDFIcon()
        {
            Assert.AreEqual(BuildStandaloneEditor.ProductName, PlayerSettings.productName);
            Assert.AreEqual(BuildStandaloneEditor.CompanyName, PlayerSettings.companyName);
            Assert.AreEqual(BuildStandaloneEditor.BundleVersion, PlayerSettings.bundleVersion);
            Assert.IsTrue(PlayerSettings.defaultIsNativeResolution);
            Assert.AreEqual(1920, PlayerSettings.defaultScreenWidth);
            Assert.AreEqual(1080, PlayerSettings.defaultScreenHeight);
            Assert.AreEqual(FullScreenMode.FullScreenWindow, PlayerSettings.fullScreenMode);
            Assert.IsTrue(PlayerSettings.resizableWindow);
            Assert.IsTrue(PlayerSettings.runInBackground);

            Texture2D[] icons = PlayerSettings.GetIcons(NamedBuildTarget.Standalone, IconKind.Application);
            Assert.IsNotNull(icons);
            Assert.GreaterOrEqual(icons.Length, 1);
            Assert.IsNotNull(icons[0], "Standalone application icon must be assigned.");
            Assert.AreEqual(icons[0].width, icons[0].height, "Standalone application icon must be square (1:1).");
            Assert.GreaterOrEqual(icons[0].width, 256, "Standalone application icon should be at least 256x256.");

            UnityEngine.Object graphicsSettings = GraphicsSettings.GetGraphicsSettings();
            Assert.IsNotNull(graphicsSettings);
            var so = new SerializedObject(graphicsSettings);
            SerializedProperty prop = so.FindProperty("m_AlwaysIncludedShaders");
            Assert.IsNotNull(prop);

            var includedNames = new HashSet<string>();
            for (int i = 0; i < prop.arraySize; i++)
            {
                var shader = prop.GetArrayElementAtIndex(i).objectReferenceValue as Shader;
                if (shader != null)
                {
                    includedNames.Add(shader.name);
                }
            }

            foreach (string requiredShader in BuildStandaloneEditor.RuntimeAlwaysIncludedShaderNames)
            {
                Assert.IsTrue(includedNames.Contains(requiredShader),
                    $"Shader '{requiredShader}' must be in GraphicsSettings m_AlwaysIncludedShaders to prevent runtime stripping.");
            }
        }

        [Test]
        public void Phase20_AllFightersStagesAndProjectileAssets_HaveNoBrokenReferences()
        {
            FighterRoster fighterRoster = AssetDatabase.LoadAssetAtPath<FighterRoster>("Assets/UnDFight/Data/FighterRoster.asset");
            Assert.IsNotNull(fighterRoster, "FighterRoster.asset missing.");
            Assert.AreEqual(8, fighterRoster.Count, "Expected 8 fighters in FighterRoster.");

            foreach (FighterData fighter in fighterRoster.Fighters)
            {
                Assert.IsNotNull(fighter, "Null FighterData entry in FighterRoster.");
                Assert.IsNotNull(fighter.prefab, $"Missing prefab on {fighter.fighterName}");
                Animator anim = fighter.prefab.GetComponentInChildren<Animator>(true);
                Assert.IsNotNull(anim, $"Missing Animator inside prefab on {fighter.fighterName}");
                Assert.IsNotNull(anim.runtimeAnimatorController, $"Missing runtimeAnimatorController on {fighter.fighterName}");
                Assert.IsNotNull(fighter.lightPunch, $"Missing lightPunch on {fighter.fighterName}");
                Assert.IsNotNull(fighter.heavyPunch, $"Missing heavyPunch on {fighter.fighterName}");
                Assert.IsNotNull(fighter.lightKick, $"Missing lightKick on {fighter.fighterName}");
                Assert.IsNotNull(fighter.heavyKick, $"Missing heavyKick on {fighter.fighterName}");
                Assert.IsNotNull(fighter.crouchKick, $"Missing crouchKick on {fighter.fighterName}");
                Assert.IsNotNull(fighter.jumpAttack, $"Missing jumpAttack on {fighter.fighterName}");
                Assert.IsNotNull(fighter.throwMove, $"Missing throwMove on {fighter.fighterName}");
                Assert.IsNotNull(fighter.specialMove, $"Missing specialMove on {fighter.fighterName}");
                Assert.IsNotNull(fighter.ultimateStarter, $"Missing ultimateStarter on {fighter.fighterName}");
                Assert.IsNotNull(fighter.ultimateMove, $"Missing ultimateMove on {fighter.fighterName}");

                if (fighter.specialMove.spawnsProjectile && fighter.specialMove.projectileVisualPrefab != null)
                {
                    VerifyProjectileVisualPrefab(fighter.specialMove.projectileVisualPrefab, fighter.fighterName + ".specialMove");
                }
                if (fighter.rangedSpecialMove != null && fighter.rangedSpecialMove.projectileVisualPrefab != null)
                {
                    VerifyProjectileVisualPrefab(fighter.rangedSpecialMove.projectileVisualPrefab, fighter.fighterName + ".rangedSpecialMove");
                }
            }

            StageRoster stageRoster = AssetDatabase.LoadAssetAtPath<StageRoster>("Assets/UnDFight/Data/StageRoster.asset");
            Assert.IsNotNull(stageRoster, "StageRoster.asset missing.");
            Assert.AreEqual(4, stageRoster.Count, "Expected 4 stages in StageRoster.");

            foreach (StageData stage in stageRoster.Stages)
            {
                Assert.IsNotNull(stage, "Null StageData entry in StageRoster.");
                Assert.IsFalse(string.IsNullOrEmpty(stage.displayName), $"Stage {stage.name} missing displayName.");
                Assert.IsFalse(string.IsNullOrEmpty(stage.sceneName), $"Stage {stage.name} missing sceneName.");
                if (stage.sceneName != "Training")
                {
                    Assert.IsNotNull(stage.previewImage, $"Stage {stage.displayName} missing previewImage.");
                }
                Assert.IsTrue(File.Exists(Path.GetFullPath($"Assets/UnDFight/Scenes/{stage.sceneName}.unity")),
                    $"Scene file missing for Stage {stage.displayName}: {stage.sceneName}");
            }

            string[] projectilePrefabs =
            {
                "Assets/UnDFight/Prefabs/Projectiles/Prefab_Projectile_Doritos.prefab",
                "Assets/UnDFight/Prefabs/Projectiles/Prefab_Projectile_StackOfMoney.prefab",
                "Assets/UnDFight/Prefabs/Projectiles/Prefab_Projectile_Mango.prefab",
                "Assets/UnDFight/Prefabs/Projectiles/Prefab_Projectile_SushiRoll.prefab"
            };

            foreach (string path in projectilePrefabs)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab, $"Missing projectile prefab: {path}");
                VerifyProjectileVisualPrefab(prefab, path);
            }
        }

        private static void VerifyProjectileVisualPrefab(GameObject prefab, string context)
        {
            MeshFilter[] filters = prefab.GetComponentsInChildren<MeshFilter>(true);
            MeshRenderer[] renderers = prefab.GetComponentsInChildren<MeshRenderer>(true);
            Assert.GreaterOrEqual(filters.Length, 1, $"Expected MeshFilter in {context}");
            Assert.GreaterOrEqual(renderers.Length, 1, $"Expected MeshRenderer in {context}");

            foreach (MeshFilter mf in filters)
            {
                Assert.IsNotNull(mf.sharedMesh, $"Broken MeshFilter.sharedMesh in {context}");
            }

            foreach (MeshRenderer mr in renderers)
            {
                Assert.IsNotNull(mr.sharedMaterial, $"Null material in {context}");
                Assert.IsNotNull(mr.sharedMaterial.shader, $"Null shader in {context}");
                Assert.AreNotEqual("Hidden/InternalErrorShader", mr.sharedMaterial.shader.name,
                    $"Error shader detected in {context}");
            }
        }
    }
}
