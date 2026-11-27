using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnDFight.Editor
{
    /// <summary>
    /// Phase 20 Editor utility: idempotently configures Standalone Windows x64 PlayerSettings,
    /// generates/assigns the square 512x512 UnDF app icon, validates the 6 official build scenes,
    /// protects runtime dynamically-loaded shaders from stripping in GraphicsSettings, and builds
    /// the standalone presentation executable at Builds/UnDFight_Remake/UnDFightRemake.exe.
    /// </summary>
    public static class BuildStandaloneEditor
    {
        public const string ProductName = "UnDFight Remake";
        public const string CompanyName = "UnDF";
        public const string BundleVersion = "1.0.0";

        public const string SourceEmblemPath = "Assets/UnDFight/Art/UI/Logo_UnDF_Emblem.png";
        public const string SquareAppIconPath = "Assets/UnDFight/Art/UI/Icon_UnDFight_App.png";
        public const string BuildOutputFolder = "Builds/UnDFight_Remake";
        public const string BuildExePath = "Builds/UnDFight_Remake/UnDFightRemake.exe";

        public static readonly string[] OfficialBuildScenes =
        {
            "Assets/UnDFight/Scenes/MainMenu.unity",
            "Assets/UnDFight/Scenes/CharacterSelect.unity",
            "Assets/UnDFight/Scenes/Arena_Favela.unity",
            "Assets/UnDFight/Scenes/Arena_UnDF.unity",
            "Assets/UnDFight/Scenes/Arena_Cadeia.unity",
            "Assets/UnDFight/Scenes/Training.unity"
        };

        public static readonly string[] RuntimeAlwaysIncludedShaderNames =
        {
            "Universal Render Pipeline/Lit",
            "Universal Render Pipeline/Unlit",
            "Universal Render Pipeline/Particles/Unlit",
            "Sprites/Default",
            "Unlit/Texture",
            "Skybox/Procedural"
        };

        [MenuItem("UnDFight/Fase 20 - Configurar PlayerSettings & Ícone", false, 200)]
        public static void ConfigureStandaloneSettings()
        {
            string iconPath = EnsureAndImportSquareAppIcon();
            Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath);
            if (iconTex == null)
            {
                throw new InvalidOperationException($"Failed to load Standalone application icon at '{iconPath}'.");
            }

            PlayerSettings.productName = ProductName;
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.bundleVersion = BundleVersion;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            // Unity Personal may restrict disabling SplashScreen depending on license entitlement.
            if (Application.HasProLicense())
            {
                PlayerSettings.SplashScreen.show = false;
            }
            else
            {
                PlayerSettings.SplashScreen.showUnityLogo = false;
                PlayerSettings.SplashScreen.backgroundColor = new Color(0.043f, 0.055f, 0.078f, 1f);
            }

            AssignStandaloneAppIcons(iconTex);
            EnsureOfficialBuildScenes();
            int addedShaders = EnsureAlwaysIncludedRuntimeShaders();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Debug.Log(
                $"[BuildStandaloneEditor] PlayerSettings configurados: '{PlayerSettings.productName}' ({PlayerSettings.companyName} v{PlayerSettings.bundleVersion}), " +
                $"1920x1080 FullScreenWindow (resizable={PlayerSettings.resizableWindow}, runInBackground={PlayerSettings.runInBackground}), " +
                $"ícone='{iconPath}' ({iconTex.width}x{iconTex.height}), {OfficialBuildScenes.Length} cenas ativas, +{addedShaders} shader(s) protegidos.");
        }

        [MenuItem("UnDFight/Fase 20 - Gerar Build Windows (.exe)", false, 201)]
        public static void BuildWindowsStandalone()
        {
            ConfigureStandaloneSettings();

            string fullOutputDir = Path.GetFullPath(BuildOutputFolder);
            Directory.CreateDirectory(fullOutputDir);

            var buildOptions = new BuildPlayerOptions
            {
                scenes = OfficialBuildScenes,
                locationPathName = BuildExePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
            if (report == null)
            {
                throw new InvalidOperationException("BuildPipeline.BuildPlayer returned a null BuildReport.");
            }

            BuildSummary summary = report.summary;
            if (summary.result != BuildResult.Succeeded || summary.totalErrors > 0)
            {
                throw new InvalidOperationException(
                    $"Windows Standalone build failed: result={summary.result}, errors={summary.totalErrors}, warnings={summary.totalWarnings}.");
            }

            string fullExePath = Path.GetFullPath(BuildExePath);
            if (!File.Exists(fullExePath))
            {
                throw new InvalidOperationException($"Build reported Succeeded, but executable was not found at '{fullExePath}'.");
            }

            double totalSizeMb = summary.totalSize / (1024.0 * 1024.0);
            Debug.Log(
                $"[BuildStandaloneEditor] Build Windows x64 concluído com sucesso! " +
                $"EXE='{fullExePath}', TamanhoTotal={totalSizeMb:F2} MB ({summary.totalSize} bytes), " +
                $"Tempo={summary.totalTime.TotalSeconds:F1}s, Erros={summary.totalErrors}, Warnings={summary.totalWarnings}.");
        }

        private static string EnsureAndImportSquareAppIcon()
        {
            string fullSrcEmblem = Path.GetFullPath(SourceEmblemPath);
            if (!File.Exists(fullSrcEmblem))
            {
                throw new FileNotFoundException($"Emblema oficial UnDF não encontrado em '{SourceEmblemPath}'.", fullSrcEmblem);
            }

            byte[] srcBytes = File.ReadAllBytes(fullSrcEmblem);
            var srcTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!srcTex.LoadImage(srcBytes))
                {
                    throw new InvalidOperationException($"Falha ao decodificar '{SourceEmblemPath}'.");
                }

                // If emblem were already square >= 256px, we could reuse it; otherwise generate 512x512 icon on #0B0E14 matte backdrop.
                if (srcTex.width == srcTex.height && srcTex.width >= 256)
                {
                    ConfigureIconImporter(SourceEmblemPath);
                    return SourceEmblemPath;
                }

                const int size = 512;
                var iconTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                try
                {
                    var matteBg = new Color(11f / 255f, 14f / 255f, 20f / 255f, 1f); // #0B0E14
                    var borderBlue = new Color(30f / 255f, 86f / 255f, 153f / 255f, 1f); // #1E5699
                    var slateHighlight = new Color(22f / 255f, 30f / 255f, 44f / 255f, 1f);
                    Color[] pixels = new Color[size * size];

                    Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
                    float maxDist = size * 0.5f;

                    for (int y = 0; y < size; y++)
                    {
                        for (int x = 0; x < size; x++)
                        {
                            float dx = (x - center.x) / maxDist;
                            float dy = (y - center.y) / maxDist;
                            float radial = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                            Color bg = Color.Lerp(matteBg, slateHighlight, Mathf.Pow(radial, 1.8f) * 0.65f);

                            // Subtle outer frame in UnDF institutional blue (#1E5699)
                            int margin = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                            if (margin >= 10 && margin <= 16)
                            {
                                bg = Color.Lerp(bg, borderBlue, 0.72f);
                            }

                            pixels[y * size + x] = bg;
                        }
                    }

                    // Center and fit the UnDF emblem proportionally inside a ~404 px width box
                    float maxEmblemWidth = size * 0.79f;
                    float maxEmblemHeight = size * 0.62f;
                    float scale = Mathf.Min(maxEmblemWidth / srcTex.width, maxEmblemHeight / srcTex.height);
                    int targetW = Mathf.RoundToInt(srcTex.width * scale);
                    int targetH = Mathf.RoundToInt(srcTex.height * scale);
                    int startX = (size - targetW) / 2;
                    int startY = (size - targetH) / 2;

                    for (int dy = 0; dy < targetH; dy++)
                    {
                        float v = (dy + 0.5f) / targetH;
                        for (int dx = 0; dx < targetW; dx++)
                        {
                            float u = (dx + 0.5f) / targetW;
                            Color sample = srcTex.GetPixelBilinear(u, v);
                            if (sample.a <= 0.002f)
                            {
                                continue;
                            }

                            int px = startX + dx;
                            int py = startY + dy;
                            if (px < 0 || px >= size || py < 0 || py >= size)
                            {
                                continue;
                            }

                            int idx = py * size + px;
                            Color dst = pixels[idx];
                            float a = Mathf.Clamp01(sample.a);
                            pixels[idx] = new Color(
                                dst.r * (1f - a) + sample.r * a,
                                dst.g * (1f - a) + sample.g * a,
                                dst.b * (1f - a) + sample.b * a,
                                1f);
                        }
                    }

                    iconTex.SetPixels(pixels);
                    iconTex.Apply(false, false);

                    string fullDstIcon = Path.GetFullPath(SquareAppIconPath);
                    Directory.CreateDirectory(Path.GetDirectoryName(fullDstIcon) ?? ".");
                    File.WriteAllBytes(fullDstIcon, iconTex.EncodeToPNG());
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(iconTex);
                }

                AssetDatabase.ImportAsset(SquareAppIconPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                ConfigureIconImporter(SquareAppIconPath);
                return SquareAppIconPath;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(srcTex);
            }
        }

        private static void ConfigureIconImporter(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            }

            if (importer == null)
            {
                throw new InvalidOperationException($"TextureImporter not found for '{assetPath}'.");
            }

            bool dirty = false;
            if (importer.textureType != TextureImporterType.Default)
            {
                importer.textureType = TextureImporterType.Default;
                dirty = true;
            }
            if (importer.npotScale != TextureImporterNPOTScale.None)
            {
                importer.npotScale = TextureImporterNPOTScale.None;
                dirty = true;
            }
            if (!importer.mipmapEnabled)
            {
                importer.mipmapEnabled = true;
                dirty = true;
            }
            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                dirty = true;
            }
            if (importer.wrapMode != TextureWrapMode.Clamp)
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                dirty = true;
            }
            if (importer.maxTextureSize < 512)
            {
                importer.maxTextureSize = 512;
                dirty = true;
            }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                dirty = true;
            }

            if (dirty)
            {
                importer.SaveAndReimport();
            }
        }

        private static void AssignStandaloneAppIcons(Texture2D iconTex)
        {
            int[] iconSizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application);
            int slotCount = (iconSizes != null && iconSizes.Length > 0) ? iconSizes.Length : 1;
            var icons = new Texture2D[slotCount];
            for (int i = 0; i < slotCount; i++)
            {
                icons[i] = iconTex;
            }

            PlayerSettings.SetIcons(NamedBuildTarget.Standalone, icons, IconKind.Application);
        }

        private static void EnsureOfficialBuildScenes()
        {
            var expected = new EditorBuildSettingsScene[OfficialBuildScenes.Length];
            for (int i = 0; i < OfficialBuildScenes.Length; i++)
            {
                string path = OfficialBuildScenes[i];
                if (!File.Exists(Path.GetFullPath(path)))
                {
                    throw new FileNotFoundException($"Build scene not found at '{path}'.", path);
                }

                expected[i] = new EditorBuildSettingsScene(path, true);
            }

            EditorBuildSettingsScene[] current = EditorBuildSettings.scenes;
            bool matches = current != null && current.Length == expected.Length;
            if (matches)
            {
                for (int i = 0; i < expected.Length; i++)
                {
                    if (!current[i].enabled || !string.Equals(current[i].path, expected[i].path, StringComparison.Ordinal))
                    {
                        matches = false;
                        break;
                    }
                }
            }

            if (!matches)
            {
                EditorBuildSettings.scenes = expected;
            }
        }

        private static int EnsureAlwaysIncludedRuntimeShaders()
        {
            UnityEngine.Object graphicsSettings = GraphicsSettings.GetGraphicsSettings();
            if (graphicsSettings == null)
            {
                throw new InvalidOperationException("GraphicsSettings.GetGraphicsSettings() returned null.");
            }

            var serialized = new SerializedObject(graphicsSettings);
            SerializedProperty arrayProp = serialized.FindProperty("m_AlwaysIncludedShaders");
            if (arrayProp == null)
            {
                throw new InvalidOperationException("Could not find 'm_AlwaysIncludedShaders' in GraphicsSettings.");
            }

            var existing = new HashSet<Shader>();
            for (int i = 0; i < arrayProp.arraySize; i++)
            {
                var sh = arrayProp.GetArrayElementAtIndex(i).objectReferenceValue as Shader;
                if (sh != null)
                {
                    existing.Add(sh);
                }
            }

            int addedCount = 0;
            for (int i = 0; i < RuntimeAlwaysIncludedShaderNames.Length; i++)
            {
                string shaderName = RuntimeAlwaysIncludedShaderNames[i];
                Shader shader = Shader.Find(shaderName);
                if (shader == null)
                {
                    throw new InvalidOperationException($"Required runtime shader '{shaderName}' could not be found.");
                }

                if (existing.Contains(shader))
                {
                    continue;
                }

                int index = arrayProp.arraySize;
                arrayProp.InsertArrayElementAtIndex(index);
                arrayProp.GetArrayElementAtIndex(index).objectReferenceValue = shader;
                existing.Add(shader);
                addedCount++;
            }

            if (addedCount > 0)
            {
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            return addedCount;
        }
    }
}
