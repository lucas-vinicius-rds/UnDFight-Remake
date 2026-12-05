using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnDFight.Editor
{
    /// <summary>
    /// Phase 22 idempotent Editor utilities:
    /// 1) Renders a clean 16:9 (1280x720) preview screenshot from Training.unity, imports it as a Sprite
    ///    at Assets/UnDFight/Art/Textures/Stage_Training_Preview.jpg, and assigns it to StageData_SalaDeTreino.asset.
    /// 2) Audits all 6 official scenes for missing scripts, broken serialized object references,
    ///    null/error shaders, and verifies the 8-fighter roster + 4-stage roster integrity.
    /// </summary>
    public static class Phase22PolishAndQaEditor
    {
        public const string TrainingScenePath = "Assets/UnDFight/Scenes/Training.unity";
        public const string TrainingPreviewAssetPath = "Assets/UnDFight/Art/Textures/Stage_Training_Preview.jpg";
        public const string TrainingStageDataPath = "Assets/UnDFight/Data/StageData_SalaDeTreino.asset";

        private const int PreviewWidth = 1280;
        private const int PreviewHeight = 720;
        private const int JpgQuality = 92;

        [MenuItem("UnDFight/Fase 22 - Gerar Preview Sala de Treino", false, 220)]
        public static void GenerateTrainingStagePreviewMenu()
        {
            string summary = GenerateTrainingStagePreview();
            Debug.Log("[Phase22PolishAndQaEditor] " + summary);
        }

        public static string GenerateTrainingStagePreview()
        {
            string previousScenePath = SceneManager.GetActiveScene().path;

            try
            {
                Scene trainingScene = EditorSceneManager.OpenScene(TrainingScenePath, OpenSceneMode.Single);
                if (!trainingScene.IsValid())
                {
                    throw new InvalidOperationException($"Failed to open '{TrainingScenePath}'.");
                }

                Camera cam = Camera.main;
                if (cam == null)
                {
                    cam = UnityEngine.Object.FindFirstObjectByType<Camera>();
                }
                if (cam == null)
                {
                    throw new InvalidOperationException($"No Camera found in '{TrainingScenePath}'.");
                }

                // Hide any ScreenSpaceOverlay / UI Canvas objects and EditMode fighter placeholders
                // so the preview is a clean stage shot (matching the other stage previews).
                var disabledCanvases = new List<Canvas>();
                foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    if (canvas.enabled)
                    {
                        canvas.enabled = false;
                        disabledCanvases.Add(canvas);
                    }
                }

                var disabledFighterRenderers = new List<Renderer>();
                foreach (Animator anim in UnityEngine.Object.FindObjectsByType<Animator>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    foreach (Renderer r in anim.GetComponentsInChildren<Renderer>(false))
                    {
                        if (r.enabled)
                        {
                            r.enabled = false;
                            disabledFighterRenderers.Add(r);
                        }
                    }
                }

                var rt = new RenderTexture(PreviewWidth, PreviewHeight, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                rt.antiAliasing = 4;
                RenderTexture prevActive = RenderTexture.active;
                RenderTexture prevTarget = cam.targetTexture;

                Texture2D captured = null;
                try
                {
                    cam.targetTexture = rt;
                    cam.Render();
                    RenderTexture.active = rt;

                    captured = new Texture2D(PreviewWidth, PreviewHeight, TextureFormat.RGB24, false, false);
                    captured.ReadPixels(new Rect(0, 0, PreviewWidth, PreviewHeight), 0, 0);
                    captured.Apply(false, false);

                    string fullOutputPath = Path.GetFullPath(TrainingPreviewAssetPath);
                    Directory.CreateDirectory(Path.GetDirectoryName(fullOutputPath) ?? ".");
                    byte[] jpgBytes = captured.EncodeToJPG(JpgQuality);
                    File.WriteAllBytes(fullOutputPath, jpgBytes);
                }
                finally
                {
                    cam.targetTexture = prevTarget;
                    RenderTexture.active = prevActive;
                    UnityEngine.Object.DestroyImmediate(rt);
                    if (captured != null)
                    {
                        UnityEngine.Object.DestroyImmediate(captured);
                    }

                    foreach (Canvas canvas in disabledCanvases)
                    {
                        if (canvas != null)
                        {
                            canvas.enabled = true;
                        }
                    }

                    foreach (Renderer r in disabledFighterRenderers)
                    {
                        if (r != null)
                        {
                            r.enabled = true;
                        }
                    }
                }

                AssetDatabase.ImportAsset(TrainingPreviewAssetPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);

                var importer = AssetImporter.GetAtPath(TrainingPreviewAssetPath) as TextureImporter;
                if (importer == null)
                {
                    throw new InvalidOperationException($"TextureImporter not found for '{TrainingPreviewAssetPath}'.");
                }

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.sRGBTexture = true;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.compressionQuality = 50;
                importer.SaveAndReimport();

                Sprite previewSprite = AssetDatabase.LoadAssetAtPath<Sprite>(TrainingPreviewAssetPath);
                if (previewSprite == null)
                {
                    throw new InvalidOperationException($"Failed to load Sprite from '{TrainingPreviewAssetPath}'.");
                }

                StageData stageData = AssetDatabase.LoadAssetAtPath<StageData>(TrainingStageDataPath);
                if (stageData == null)
                {
                    throw new InvalidOperationException($"Failed to load StageData at '{TrainingStageDataPath}'.");
                }

                stageData.previewImage = previewSprite;
                EditorUtility.SetDirty(stageData);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                return $"Generated '{TrainingPreviewAssetPath}' ({PreviewWidth}x{PreviewHeight} JPG) from camera '{cam.name}' and assigned Sprite to '{TrainingStageDataPath}'.";
            }
            finally
            {
                if (!string.IsNullOrEmpty(previousScenePath) && File.Exists(Path.GetFullPath(previousScenePath)))
                {
                    EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
                }
            }
        }

        [MenuItem("UnDFight/Fase 22 - Auditar 6 Cenas Oficiais e Elenco", false, 221)]
        public static void AuditAllOfficialScenesAndRosterMenu()
        {
            string report = AuditAllOfficialScenesAndRoster();
            Debug.Log(report);
        }

        public static string AuditAllOfficialScenesAndRoster()
        {
            string previousScenePath = SceneManager.GetActiveScene().path;
            var sb = new StringBuilder();
            sb.AppendLine("[Phase22PolishAndQaEditor] === AUDITORIA COMPLETA DAS 6 CENAS OFICIAIS E ELENCO ===");

            int totalIssues = 0;

            try
            {
                foreach (string scenePath in BuildStandaloneEditor.OfficialBuildScenes)
                {
                    Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                    int missingScripts = 0;
                    int brokenObjectRefs = 0;
                    int brokenMaterials = 0;
                    int brokenShaders = 0;
                    var issueDetails = new List<string>();

                    foreach (GameObject root in scene.GetRootGameObjects())
                    {
                        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                        {
                            GameObject go = t.gameObject;
                            int ms = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
                            if (ms > 0)
                            {
                                missingScripts += ms;
                                issueDetails.Add($"MissingScript x{ms} on '{GetHierarchyPath(t)}'");
                            }

                            Component[] components = go.GetComponents<Component>();
                            foreach (Component comp in components)
                            {
                                if (comp == null)
                                {
                                    continue;
                                }

                                // Check broken serialized object references (missing sprite/material/mesh/etc.)
                                var so = new SerializedObject(comp);
                                SerializedProperty prop = so.GetIterator();
                                bool enterChildren = true;
                                while (prop.NextVisible(enterChildren))
                                {
                                    enterChildren = true;
                                    if (prop.propertyType == SerializedPropertyType.ObjectReference &&
                                        prop.objectReferenceValue == null &&
                                        prop.objectReferenceEntityIdValue != default)
                                    {
                                        brokenObjectRefs++;
                                        issueDetails.Add($"BrokenRef '{comp.GetType().Name}.{prop.propertyPath}' on '{GetHierarchyPath(t)}'");
                                    }
                                }

                                if (comp is Renderer renderer)
                                {
                                    Material[] mats = renderer.sharedMaterials;
                                    for (int i = 0; i < mats.Length; i++)
                                    {
                                        Material mat = mats[i];
                                        if (mat == null)
                                        {
                                            brokenMaterials++;
                                            issueDetails.Add($"NullMaterial[{i}] on '{GetHierarchyPath(t)}'");
                                        }
                                        else if (mat.shader == null || mat.shader.name == "Hidden/InternalErrorShader")
                                        {
                                            brokenShaders++;
                                            issueDetails.Add($"ErrorShader on '{GetHierarchyPath(t)}' mat='{mat.name}'");
                                        }
                                    }
                                }
                            }
                        }
                    }

                    int sceneIssues = missingScripts + brokenObjectRefs + brokenMaterials + brokenShaders;
                    totalIssues += sceneIssues;
                    sb.AppendLine(
                        $"Scene '{Path.GetFileNameWithoutExtension(scenePath)}': " +
                        $"missingScripts={missingScripts}, brokenRefs={brokenObjectRefs}, nullMats={brokenMaterials}, errorShaders={brokenShaders}");
                    foreach (string detail in issueDetails)
                    {
                        sb.AppendLine("  ! " + detail);
                    }
                }

                // Verify 8 fighters & Mixamo victory clips
                FighterRoster fighterRoster = AssetDatabase.LoadAssetAtPath<FighterRoster>("Assets/UnDFight/Data/FighterRoster.asset");
                if (fighterRoster == null || fighterRoster.Count != 8)
                {
                    totalIssues++;
                    sb.AppendLine($"! FighterRoster invalid: count={(fighterRoster != null ? fighterRoster.Count : -1)}");
                }
                else
                {
                    sb.AppendLine($"FighterRoster: {fighterRoster.Count} fighters:");
                    foreach (FighterData fighter in fighterRoster.Fighters)
                    {
                        Animator anim = fighter != null && fighter.prefab != null
                            ? fighter.prefab.GetComponentInChildren<Animator>(true)
                            : null;
                        var aoc = anim != null ? anim.runtimeAnimatorController as AnimatorOverrideController : null;
                        string victoryClipPath = "(missing)";
                        if (aoc != null)
                        {
                            var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
                            aoc.GetOverrides(overrides);
                            foreach (var kv in overrides)
                            {
                                if (kv.Key != null && kv.Key.name.IndexOf("Victory", StringComparison.OrdinalIgnoreCase) >= 0 && kv.Value != null)
                                {
                                    victoryClipPath = AssetDatabase.GetAssetPath(kv.Value);
                                    break;
                                }
                            }
                        }

                        bool victoryOk = victoryClipPath.StartsWith("Assets/UnDFight/Art/Animations/Victory/", StringComparison.OrdinalIgnoreCase);
                        if (!victoryOk)
                        {
                            totalIssues++;
                        }

                        sb.AppendLine($"  - {fighter?.fighterName}: prefab={(fighter?.prefab != null ? "OK" : "NULL")}, victory='{victoryClipPath}' ({(victoryOk ? "OK" : "FAIL")})");
                    }
                }

                // Verify 4 stages & previews
                StageRoster stageRoster = AssetDatabase.LoadAssetAtPath<StageRoster>("Assets/UnDFight/Data/StageRoster.asset");
                if (stageRoster == null || stageRoster.Count != 4)
                {
                    totalIssues++;
                    sb.AppendLine($"! StageRoster invalid: count={(stageRoster != null ? stageRoster.Count : -1)}");
                }
                else
                {
                    sb.AppendLine($"StageRoster: {stageRoster.Count} stages:");
                    foreach (StageData stage in stageRoster.Stages)
                    {
                        string spritePath = stage != null && stage.previewImage != null
                            ? AssetDatabase.GetAssetPath(stage.previewImage)
                            : "(NULL)";
                        if (stage == null || stage.previewImage == null)
                        {
                            totalIssues++;
                        }

                        sb.AppendLine($"  - {stage?.displayName} ({stage?.sceneName}): preview='{spritePath}'");
                    }
                }

                sb.AppendLine($"=== TOTAL DE PROBLEMAS ENCONTRADOS: {totalIssues} ===");
            }
            finally
            {
                if (!string.IsNullOrEmpty(previousScenePath) && File.Exists(Path.GetFullPath(previousScenePath)))
                {
                    EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
                }
            }

            return sb.ToString();
        }

        private static string GetHierarchyPath(Transform t)
        {
            var stack = new Stack<string>();
            while (t != null)
            {
                stack.Push(t.name);
                t = t.parent;
            }

            return string.Join("/", stack);
        }
    }
}
