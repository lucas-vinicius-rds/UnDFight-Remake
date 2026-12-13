using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnDFight.Editor;

namespace UnDFight.Tests
{
    public class ChristmasArenasTests
    {
        private readonly List<UnityEngine.Object> _createdObjects = new List<UnityEngine.Object>();
        private GameSettingsData _savedSettingsBackup;

        [SetUp]
        public void SetUp()
        {
            _savedSettingsBackup = SettingsManager.Current.Clone();
        }

        [TearDown]
        public void TearDown()
        {
            if (_savedSettingsBackup != null)
            {
                SettingsManager.ApplySettings(_savedSettingsBackup, applyResolution: false);
            }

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
        public void Phase23_4_AllSixOfficialScenes_HaveChristmasThemeRootPersistedMaterialsAndCleanAudit()
        {
            string[] scenePaths =
            {
                ChristmasArenasSetupEditor.ArenaFavelaScenePath,
                ChristmasArenasSetupEditor.ArenaUnDFScenePath,
                ChristmasArenasSetupEditor.ArenaCadeiaScenePath,
                ChristmasArenasSetupEditor.TrainingScenePath,
                ChristmasArenasSetupEditor.MainMenuScenePath,
                ChristmasArenasSetupEditor.CharacterSelectScenePath
            };

            string[] arenaPaths =
            {
                ChristmasArenasSetupEditor.ArenaFavelaScenePath,
                ChristmasArenasSetupEditor.ArenaUnDFScenePath,
                ChristmasArenasSetupEditor.ArenaCadeiaScenePath,
                ChristmasArenasSetupEditor.TrainingScenePath
            };

            Scene originalActive = SceneManager.GetActiveScene();
            foreach (string path in scenePaths)
            {
                Scene loaded = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    GameObject[] roots = loaded.GetRootGameObjects();
                    GameObject xmasRoot = roots.FirstOrDefault(r => r != null && r.name == ChristmasArenasSetupEditor.ChristmasThemeRootName);
                    Assert.IsNotNull(xmasRoot, $"Scene '{path}' must contain '{ChristmasArenasSetupEditor.ChristmasThemeRootName}'.");
                    Assert.IsTrue(xmasRoot.activeSelf, $"'{ChristmasArenasSetupEditor.ChristmasThemeRootName}' in '{path}' must be saved active so StageInteractableManager discovers throwables.");
                    Assert.IsNotNull(xmasRoot.GetComponent<SeasonalSceneObject>(), $"'{ChristmasArenasSetupEditor.ChristmasThemeRootName}' in '{path}' must have SeasonalSceneObject.");
                    Assert.IsNotNull(xmasRoot.GetComponent<ChristmasLightsController>(), $"'{ChristmasArenasSetupEditor.ChristmasThemeRootName}' in '{path}' must have ChristmasLightsController.");

                    // Zero missing scripts, null materials, error shaders, or unsaved non-persisted materials under ChristmasTheme_Root
                    int pointLightCount = 0;
                    foreach (Transform tr in xmasRoot.GetComponentsInChildren<Transform>(true))
                    {
                        Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tr.gameObject),
                            $"Missing script on '{tr.name}' in '{path}'.");
                    }

                    foreach (Renderer r in xmasRoot.GetComponentsInChildren<Renderer>(true))
                    {
                        foreach (Material mat in r.sharedMaterials)
                        {
                            Assert.IsNotNull(mat, $"Null material on '{r.name}' in '{path}'.");
                            Assert.IsNotNull(mat.shader, $"Missing shader on '{mat.name}' in '{path}'.");
                            Assert.AreNotEqual("Hidden/InternalErrorShader", mat.shader.name, $"Broken shader on '{mat.name}' in '{path}'.");
                            string matAssetPath = AssetDatabase.GetAssetPath(mat);
                            StringAssert.StartsWith("Assets/UnDFight/Art/Materials/Christmas/", matAssetPath,
                                $"Material '{mat.name}' on '{r.name}' in '{path}' must be persisted under Assets/UnDFight/Art/Materials/Christmas/.");
                        }
                    }

                    foreach (Light l in xmasRoot.GetComponentsInChildren<Light>(true))
                    {
                        Assert.AreEqual(LightType.Point, l.type);
                        Assert.AreEqual(LightShadows.None, l.shadows, $"Christmas light '{l.name}' in '{path}' must use LightShadows.None.");
                        pointLightCount++;
                    }
                    Assert.LessOrEqual(pointLightCount, 3, $"Scene '{path}' must add at most 2-3 Christmas PointLights.");

                    if (arenaPaths.Contains(path))
                    {
                        StageThrowableProp[] gifts = xmasRoot.GetComponentsInChildren<StageThrowableProp>(true);
                        Assert.AreEqual(2, gifts.Length, $"Playable arena '{path}' must have 2 throwable Christmas gifts under '{ChristmasArenasSetupEditor.ChristmasThemeRootName}'.");
                        foreach (StageThrowableProp gift in gifts)
                        {
                            Assert.IsTrue(Mathf.Abs(gift.transform.position.z) <= gift.MaxZDistanceFromFightPlane,
                                $"Gift '{gift.name}' in '{path}' must sit within MaxZDistanceFromFightPlane.");
                            Assert.AreEqual("PRESENTE!", gift.PromptLabel);
                        }

                        // Ensure tree stays behind fight plane Z = 0
                        foreach (Transform t in xmasRoot.GetComponentsInChildren<Transform>(true))
                        {
                            if (t.name.StartsWith("Tree_", StringComparison.Ordinal))
                            {
                                Assert.GreaterOrEqual(t.position.z, 1.8f, $"Tree '{t.name}' in '{path}' must stay behind fight plane.");
                            }
                        }

                        // Ensure StageFramingStandards floor coverage stays valid on built arenas
                        if (path != ChristmasArenasSetupEditor.TrainingScenePath)
                        {
                            Camera cam = roots.Select(r => r.GetComponentInChildren<Camera>(true)).FirstOrDefault(c => c != null);
                            FightCameraController camCtrl = roots.Select(r => r.GetComponentInChildren<FightCameraController>(true)).FirstOrDefault(c => c != null);
                            Bounds combinedFloor = default;
                            bool hasBounds = false;
                            foreach (GameObject root in roots)
                            {
                                foreach (MeshRenderer mr in root.GetComponentsInChildren<MeshRenderer>(true))
                                {
                                    if (!mr.gameObject.activeInHierarchy) continue;
                                    string n = mr.name;
                                    if (n.Contains("Street") || n.Contains("SandShoulder") || n.Contains("Sidewalk") ||
                                        n.Contains("Asphalt") || n.Contains("PrisonFloor"))
                                    {
                                        if (!hasBounds) { combinedFloor = mr.bounds; hasBounds = true; }
                                        else combinedFloor.Encapsulate(mr.bounds);
                                    }
                                }
                            }
                            Assert.IsTrue(hasBounds && cam != null && camCtrl != null);
                            Assert.IsTrue(StageFramingStandards.ValidateCameraBottomFloorCoverage(cam, camCtrl, combinedFloor, out string reason),
                                $"Scene '{path}' failed StageFramingStandards: {reason}");
                        }
                    }

                    if (path == ChristmasArenasSetupEditor.ArenaFavelaScenePath || path == ChristmasArenasSetupEditor.ArenaUnDFScenePath)
                    {
                        StageWeatherController weather = roots.Select(r => r.GetComponentInChildren<StageWeatherController>(true)).FirstOrDefault(w => w != null);
                        Assert.IsNotNull(weather);
                        Assert.IsNotNull(weather.SnowOnlyObjects);
                        Assert.GreaterOrEqual(weather.SnowOnlyObjects.Length, 1, $"Weather-enabled arena '{path}' must wire snowOnlyObjects.");
                        Assert.IsFalse(weather.SnowOnlyObjects[0].activeSelf, $"Snow piles in '{path}' should start off during Day default.");
                    }

                    if (path == ChristmasArenasSetupEditor.CharacterSelectScenePath)
                    {
                        ParticleSystem ps = xmasRoot.GetComponentInChildren<ParticleSystem>(true);
                        Assert.IsNotNull(ps, "CharacterSelect must include background snow ParticleSystem.");
                        Assert.Greater(ps.transform.position.z - ps.shape.scale.z * 0.5f, 0.5f,
                            "CharacterSelect snowfall emitter must stay strictly behind Z = 0 fighters.");
                    }
                }
                finally
                {
                    EditorSceneManager.CloseScene(loaded, removeScene: true);
                }
            }

            if (originalActive.IsValid())
            {
                SceneManager.SetActiveScene(originalActive);
            }
        }

        [Test]
        public void Phase23_4_SeasonalSceneObject_AndThrowableGifts_RespectThemeEnabledAndDisabled()
        {
            var simGo = Track(new GameObject("Test_Sim"));
            var sim = simGo.AddComponent<FightSimulation>();
            var mgrGo = Track(new GameObject("Test_StageInteractables"));
            var mgr = mgrGo.AddComponent<StageInteractableManager>();

            var xmasRoot = Track(new GameObject(ChristmasArenasSetupEditor.ChristmasThemeRootName));
            var seasonal = xmasRoot.AddComponent<SeasonalSceneObject>();

            var lightsCtrl = xmasRoot.AddComponent<ChristmasLightsController>();
            var bulbGo = Track(GameObject.CreatePrimitive(PrimitiveType.Sphere));
            bulbGo.transform.SetParent(xmasRoot.transform, false);
            var bulbRenderer = bulbGo.GetComponent<MeshRenderer>();
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var bulbMat = Track(new Material(lit));
            bulbMat.EnableKeyword("_EMISSION");
            bulbMat.SetColor("_EmissionColor", Color.red);
            bulbRenderer.sharedMaterial = bulbMat;
            lightsCtrl.ConfigureChannels(new[] { bulbRenderer }, Array.Empty<Renderer>(), Array.Empty<Renderer>(), Array.Empty<Renderer>());
            lightsCtrl.ApplyPatternAtTime(1.25f);
            Assert.IsTrue(bulbRenderer.HasPropertyBlock(), "ChristmasLightsController must drive emission via MaterialPropertyBlock.");

            GameObject giftPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChristmasAssetsSetupEditor.ThrowableGiftRedPrefabPath);
            Assert.IsNotNull(giftPrefab);
            GameObject giftInst = Track(UnityEngine.Object.Instantiate(giftPrefab, new Vector3(0f, 0f, 1.3f), Quaternion.identity, xmasRoot.transform));
            var throwable = giftInst.GetComponent<StageThrowableProp>();
            Assert.IsNotNull(throwable);

            var fighterGo = Track(new GameObject("Test_Fighter"));
            fighterGo.AddComponent<PlayerInputHandler>();
            var fighter = fighterGo.AddComponent<FighterController>();
            var fighterData = ScriptableObject.CreateInstance<FighterData>();
            fighterData.maxHealth = 1000;
            _createdObjects.Add(fighterData);
            fighter.SetFighterData(fighterData);
            fighter.InitializeSimulation(sim, 0);
            fighter.SetSimPositionX(0f);

            mgr.Configure(sim, null);
            Assert.Contains(throwable, mgr.ThrowableProps.ToArray(), "StageInteractableManager must discover throwable Christmas gifts.");

            // Theme Enabled -> active & selectable
            var enabledData = _savedSettingsBackup.Clone();
            enabledData.christmasThemeMode = ChristmasThemeMode.Enabled;
            SettingsManager.ApplySettings(enabledData, applyResolution: false);
            seasonal.RefreshFromThemeManager();
            Assert.IsTrue(xmasRoot.activeSelf);
            Assert.IsTrue(throwable.IsAvailableForInteraction);
            Assert.IsTrue(throwable.IsFighterInRange(fighter), "Enabled gift within range must be interactable.");

            // Theme Disabled -> hidden & non-interactable
            var disabledData = _savedSettingsBackup.Clone();
            disabledData.christmasThemeMode = ChristmasThemeMode.Disabled;
            SettingsManager.ApplySettings(disabledData, applyResolution: false);
            seasonal.RefreshFromThemeManager();
            Assert.IsFalse(xmasRoot.activeSelf);
            Assert.IsFalse(throwable.IsAvailableForInteraction);
            Assert.IsFalse(throwable.IsFighterInRange(fighter), "Disabled gift must return false for IsFighterInRange so HUD prompt never appears.");
            Assert.IsFalse(throwable.BeginGrab(fighter), "Disabled gift must reject BeginGrab.");
            Assert.IsNull(mgr.FindNearestReadyThrowable(fighter), "StageInteractableManager must ignore disabled gifts.");

            // Re-enable live -> active & interactable again
            SettingsManager.ApplySettings(enabledData, applyResolution: false);
            seasonal.RefreshFromThemeManager();
            Assert.IsTrue(xmasRoot.activeSelf);
            Assert.IsTrue(throwable.IsFighterInRange(fighter), "Re-enabling Christmas theme must restore gift interaction cleanly.");
        }
    }
}
