using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using TMPro;
using UnDFight.Editor;
using UnityEditor;
using UnityEngine;

namespace UnDFight.Tests
{
    /// <summary>
    /// Phase 23.2 Edit Mode tests covering ChristmasThemeMode JSON persistence & legacy fallback,
    /// SeasonalThemeManager evaluation & change events, OptionsPanelController row integration,
    /// and FighterSeasonalAccessory Santa Hat attachment across all 8 fighters.
    /// </summary>
    public class ChristmasThemeAndHatsTests
    {
        private readonly List<UnityEngine.Object> _createdObjects = new List<UnityEngine.Object>();
        private string _tempDir;
        private GameSettingsData _savedSettingsBackup;

        [SetUp]
        public void SetUp()
        {
            _savedSettingsBackup = SettingsManager.Current.Clone();
            _tempDir = Path.Combine(Path.GetTempPath(), "UnDFight_Phase23_2_" + Path.GetRandomFileName());
            Directory.CreateDirectory(_tempDir);
        }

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

            if (_savedSettingsBackup != null)
            {
                SettingsManager.Save(_savedSettingsBackup);
                SettingsManager.ApplySettings(_savedSettingsBackup, applyResolution: false);
            }

            if (!string.IsNullOrEmpty(_tempDir) && Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            _createdObjects.Add(obj);
            return obj;
        }

        [Test]
        public void Phase23_2_SettingsManager_PersistsChristmasThemeMode_AndFallsBackCleanlyOnLegacyJson()
        {
            string filePath = Path.Combine(_tempDir, "christmas_settings.json");

            foreach (ChristmasThemeMode mode in new[]
                     {
                         ChristmasThemeMode.Enabled,
                         ChristmasThemeMode.Disabled,
                         ChristmasThemeMode.AutoDecember
                     })
            {
                GameSettingsData data = GameSettingsData.CreateDefaults();
                data.christmasThemeMode = mode;
                SettingsManager.Save(data, filePath);

                GameSettingsData reloaded = SettingsManager.Load(filePath);
                Assert.AreEqual(mode, reloaded.christmasThemeMode, $"Failed round-trip for {mode}");
            }

            // Legacy JSON without christmasThemeMode field must default to Enabled
            string legacyPath = Path.Combine(_tempDir, "legacy_settings.json");
            File.WriteAllText(legacyPath, "{\"masterVolume\":0.65,\"musicVolume\":0.5,\"sfxVolume\":0.8,\"resolutionWidth\":1280,\"resolutionHeight\":720,\"fullscreen\":false}");
            GameSettingsData legacyLoaded = SettingsManager.Load(legacyPath);
            Assert.AreEqual(ChristmasThemeMode.Enabled, legacyLoaded.christmasThemeMode);
            Assert.AreEqual(0.65f, legacyLoaded.masterVolume, 1e-4f);

            // Invalid enum value must clamp to Enabled
            GameSettingsData invalid = GameSettingsData.CreateDefaults();
            invalid.christmasThemeMode = (ChristmasThemeMode)999;
            invalid.ClampAndValidate();
            Assert.AreEqual(ChristmasThemeMode.Enabled, invalid.christmasThemeMode);
        }

        [Test]
        public void Phase23_2_SeasonalThemeManager_EvaluatesModesAndFiresEventOnEffectiveChange()
        {
            Assert.IsTrue(SeasonalThemeManager.EvaluateMode(ChristmasThemeMode.Enabled, 1));
            Assert.IsTrue(SeasonalThemeManager.EvaluateMode(ChristmasThemeMode.Enabled, 7));
            Assert.IsFalse(SeasonalThemeManager.EvaluateMode(ChristmasThemeMode.Disabled, 12));
            Assert.IsFalse(SeasonalThemeManager.EvaluateMode(ChristmasThemeMode.Disabled, 6));
            Assert.IsTrue(SeasonalThemeManager.EvaluateMode(ChristmasThemeMode.AutoDecember, 12));
            Assert.IsFalse(SeasonalThemeManager.EvaluateMode(ChristmasThemeMode.AutoDecember, 11));
            Assert.IsFalse(SeasonalThemeManager.EvaluateMode(ChristmasThemeMode.AutoDecember, 1));

            var observedEvents = new List<bool>();
            void Handler(bool isActive) => observedEvents.Add(isActive);

            SeasonalThemeManager.OnChristmasThemeChanged += Handler;
            try
            {
                GameSettingsData enabledData = GameSettingsData.CreateDefaults();
                enabledData.christmasThemeMode = ChristmasThemeMode.Enabled;
                SettingsManager.ApplySettings(enabledData, applyResolution: false);
                Assert.IsTrue(SeasonalThemeManager.IsChristmasActive);

                observedEvents.Clear();

                GameSettingsData disabledData = GameSettingsData.CreateDefaults();
                disabledData.christmasThemeMode = ChristmasThemeMode.Disabled;
                SettingsManager.ApplySettings(disabledData, applyResolution: false);
                Assert.IsFalse(SeasonalThemeManager.IsChristmasActive);
                CollectionAssert.AreEqual(new[] { false }, observedEvents);

                // Applying same disabled state again must NOT emit duplicate event
                SettingsManager.ApplySettings(disabledData, applyResolution: false);
                Assert.AreEqual(1, observedEvents.Count);

                SettingsManager.ApplySettings(enabledData, applyResolution: false);
                Assert.IsTrue(SeasonalThemeManager.IsChristmasActive);
                CollectionAssert.AreEqual(new[] { false, true }, observedEvents);
            }
            finally
            {
                SeasonalThemeManager.OnChristmasThemeChanged -= Handler;
            }
        }

        [Test]
        public void Phase23_2_OptionsPanelController_IncludesChristmasThemeCyclerRowAndAppliesLive()
        {
            Sprite white = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UnDFight/Art/Textures/UI_White.png");
            var canvasGo = Track(new GameObject("Test_OptionsCanvas", typeof(RectTransform), typeof(Canvas)));
            var panelGo = Track(new GameObject("OptionsPanel", typeof(RectTransform)));
            panelGo.transform.SetParent(canvasGo.transform, false);

            var options = panelGo.AddComponent<OptionsPanelController>();
            options.BuildUI(white);

            GameSettingsData initial = GameSettingsData.CreateDefaults();
            initial.christmasThemeMode = ChristmasThemeMode.Enabled;
            SettingsManager.Save(initial);
            SettingsManager.ApplySettings(initial, applyResolution: false);

            options.Open();

            Transform rowTr = panelGo.transform.Find("ModalBox/Opt_Tema Natalino");
            Assert.IsNotNull(rowTr, "OptionsPanelController must contain Opt_Tema Natalino cycler row.");
            var rowRt = (RectTransform)rowTr;
            Assert.AreEqual(-300f, rowRt.anchoredPosition.y, 0.5f);

            TextMeshProUGUI valText = rowTr.Find("Val")?.GetComponent<TextMeshProUGUI>();
            Assert.IsNotNull(valText);
            StringAssert.Contains("ATIVADO", valText.text);

            var navGroup = panelGo.GetComponent<MenuNavigationGroup>();
            Assert.IsNotNull(navGroup);
            navGroup.SetInputLocked(false);

            var btn = rowTr.GetComponent<UnityEngine.UI.Button>();
            Assert.IsNotNull(btn);
            btn.onClick.Invoke();

            StringAssert.Contains("DESATIVADO", valText.text);
            Assert.AreEqual(ChristmasThemeMode.Disabled, SeasonalThemeManager.CurrentMode);
            Assert.IsFalse(SeasonalThemeManager.IsChristmasActive);

            btn.onClick.Invoke();
            StringAssert.Contains("AUTO (DEZ)", valText.text);
            Assert.AreEqual(ChristmasThemeMode.AutoDecember, SeasonalThemeManager.CurrentMode);
        }

        [Test]
        public void Phase23_2_AllEightFighters_HaveCalibratedSantaHatAccessoryWithZeroPhysicsAndLiveToggle()
        {
            GameObject expectedHatPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChristmasAssetsSetupEditor.SantaHatPrefabPath);
            Assert.IsNotNull(expectedHatPrefab);

            GameSettingsData enabled = GameSettingsData.CreateDefaults();
            enabled.christmasThemeMode = ChristmasThemeMode.Enabled;
            SettingsManager.ApplySettings(enabled, applyResolution: false);

            foreach (string fighterName in ChristmasFightersSetupEditor.AllFighterNames)
            {
                FighterData data = AssetDatabase.LoadAssetAtPath<FighterData>($"Assets/UnDFight/Data/FighterData_{fighterName}.asset");
                Assert.IsNotNull(data, $"Missing FighterData_{fighterName}");
                Assert.IsNotNull(data.prefab, $"Missing prefab on {fighterName}");
                Assert.That(data.santaHatLocalScale, Is.InRange(0.88f, 1.08f), $"Out-of-range santaHatLocalScale on {fighterName}");
                Assert.AreEqual(0f, data.santaHatLocalEuler.x, 0.01f, $"SantaHat on {fighterName} should stay upright (0 deg X tilt)");

                // Prefab asset itself must remain clean without baked hat instances
                Transform visualAsset = data.prefab.transform.Find("Visual");
                Assert.IsNotNull(visualAsset);
                Assert.AreEqual(Vector3.one, visualAsset.localScale, $"{fighterName} Visual.localScale must stay Vector3.one");

                FighterSeasonalAccessory prefabAcc = data.prefab.GetComponent<FighterSeasonalAccessory>();
                Assert.IsNotNull(prefabAcc, $"{fighterName} prefab missing FighterSeasonalAccessory");
                Assert.AreSame(expectedHatPrefab, prefabAcc.SantaHatPrefab,
                    $"{fighterName} FighterSeasonalAccessory must reference Prefab_Christmas_SantaHat");

                // Instantiate as CharacterSelect preview (FighterController disabled, Animator enabled)
                GameObject instance = Track(UnityEngine.Object.Instantiate(data.prefab));
                FighterController fc = instance.GetComponent<FighterController>();
                if (fc != null) fc.enabled = false;
                Animator anim = instance.GetComponentInChildren<Animator>(true);
                Assert.IsNotNull(anim);
                Assert.IsTrue(anim.isHuman, $"{fighterName} Animator must be Humanoid");

                Transform headBone = anim.GetBoneTransform(HumanBodyBones.Head);
                Assert.IsNotNull(headBone, $"{fighterName} must resolve HumanBodyBones.Head");

                FighterSeasonalAccessory acc = instance.GetComponent<FighterSeasonalAccessory>();
                Assert.IsNotNull(acc);
                Assert.AreSame(headBone, acc.ResolveHeadBone());

                acc.RefreshAttachment();
                GameObject hat = acc.HatInstance;
                Assert.IsNotNull(hat, $"{fighterName} failed to instantiate Santa hat");
                Assert.IsTrue(hat.activeSelf, $"{fighterName} Santa hat should be active when Enabled");
                Assert.AreSame(headBone, hat.transform.parent, $"{fighterName} Santa hat must be child of Head bone");
                Assert.AreEqual(0, hat.GetComponentsInChildren<Collider>(true).Length,
                    $"{fighterName} Santa hat must have ZERO Colliders");
                Assert.AreEqual(0, hat.GetComponentsInChildren<Rigidbody>(true).Length,
                    $"{fighterName} Santa hat must have ZERO Rigidbodies");

                // Live toggle off -> on even while FighterController is disabled
                GameSettingsData disabled = GameSettingsData.CreateDefaults();
                disabled.christmasThemeMode = ChristmasThemeMode.Disabled;
                SettingsManager.ApplySettings(disabled, applyResolution: false);
                Assert.IsFalse(hat.activeSelf, $"{fighterName} Santa hat must deactivate immediately on Disabled");

                SettingsManager.ApplySettings(enabled, applyResolution: false);
                Assert.IsTrue(hat.activeSelf, $"{fighterName} Santa hat must reactivate immediately on Enabled");
            }
        }
    }
}
