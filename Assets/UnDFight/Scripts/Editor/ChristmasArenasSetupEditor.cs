using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace UnDFight.Editor
{
    /// <summary>
    /// Phase 23.4 idempotent Editor setup utility that applies Christmas 3D trees,
    /// emissive fairy light catenary strands, soft non-shadow point lights, throwable gift props,
    /// persisted URP particle snowfall, and SnowyNight snow piles across all 6 official scenes.
    /// Safe to re-run at any time; cleanly removes prior ChristmasTheme_Root / snow pile containers first.
    /// </summary>
    public static class ChristmasArenasSetupEditor
    {
        public const string ChristmasThemeRootName = "ChristmasTheme_Root";
        public const string FavelaSnowPilesRootName = "Favela_SnowOnlyPiles";
        public const string UnDFSnowPilesRootName = "UnDF_SnowOnlyPiles";

        public const string MainMenuScenePath = "Assets/UnDFight/Scenes/MainMenu.unity";
        public const string CharacterSelectScenePath = "Assets/UnDFight/Scenes/CharacterSelect.unity";
        public const string ArenaFavelaScenePath = "Assets/UnDFight/Scenes/Arena_Favela.unity";
        public const string ArenaUnDFScenePath = "Assets/UnDFight/Scenes/Arena_UnDF.unity";
        public const string ArenaCadeiaScenePath = "Assets/UnDFight/Scenes/Arena_Cadeia.unity";
        public const string TrainingScenePath = "Assets/UnDFight/Scenes/Training.unity";

        public const string SnowflakeTexturePath = "Assets/UnDFight/Art/Textures/Christmas/Tex_SnowflakeSoft.png";
        public const string MatSnowflakeParticlePath = ChristmasAssetsSetupEditor.MaterialsRoot + "/Mat_SnowflakeParticle.mat";

        private static readonly string[] OfficialScenePaths =
        {
            ArenaFavelaScenePath,
            ArenaUnDFScenePath,
            ArenaCadeiaScenePath,
            TrainingScenePath,
            MainMenuScenePath,
            CharacterSelectScenePath
        };

        private sealed class ChristmasScenePalette
        {
            public Material LightRed;
            public Material LightGreen;
            public Material LightGold;
            public Material LightBlue;
            public Material Wire;
            public Material SnowPile;
            public Material SnowflakeParticle;

            public GameObject TreePrefab;
            public GameObject GiftRedPrefab;
            public GameObject GiftGreenPrefab;
            public GameObject GiftBluePrefab;
        }

        private sealed class LightChannelCollector
        {
            public readonly List<Renderer> Red = new List<Renderer>();
            public readonly List<Renderer> Green = new List<Renderer>();
            public readonly List<Renderer> Gold = new List<Renderer>();
            public readonly List<Renderer> Blue = new List<Renderer>();
        }

        [MenuItem("UnDFight/Natal/Fase 23.4 - Aplicar Decoração de Natal nas Cenas", false, 234)]
        public static void ApplyPhase23_4DecorationMenu()
        {
            string summary = ApplyPhase23_4DecorationToAllScenes();
            Debug.Log("[ChristmasArenasSetupEditor] " + summary);
        }

        public static string ApplyPhase23_4DecorationToAllScenes()
        {
            ChristmasScenePalette palette = LoadOrEnsureChristmasPalette();

            string previousScenePath = SceneManager.GetActiveScene().path;
            int updatedCount = 0;

            try
            {
                foreach (string scenePath in OfficialScenePaths)
                {
                    if (!File.Exists(Path.GetFullPath(scenePath)))
                    {
                        throw new FileNotFoundException($"Official scene missing at '{scenePath}'.");
                    }

                    Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                    ApplyToOpenedScene(scene, scenePath, palette);
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene, scenePath))
                    {
                        throw new InvalidOperationException($"Failed to save scene '{scenePath}'.");
                    }
                    updatedCount++;
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }
            finally
            {
                if (!string.IsNullOrEmpty(previousScenePath) && File.Exists(Path.GetFullPath(previousScenePath)))
                {
                    EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
                }
            }

            return $"Fase 23.4 concluida: decoracao natalina aplicada em {updatedCount} cenas oficiais com materiais persistidos em disco.";
        }

        private static ChristmasScenePalette LoadOrEnsureChristmasPalette()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ChristmasAssetsSetupEditor.ChristmasTreePrefabPath) == null ||
                AssetDatabase.LoadAssetAtPath<Material>(ChristmasAssetsSetupEditor.MatSnowPilePath) == null)
            {
                ChristmasAssetsSetupEditor.ApplyPhase23_1Setup();
            }

            Material snowParticleMat = EnsureSnowflakeParticleMaterial();

            var palette = new ChristmasScenePalette
            {
                LightRed = RequireAsset<Material>(ChristmasAssetsSetupEditor.MatChristmasLightRedPath),
                LightGreen = RequireAsset<Material>(ChristmasAssetsSetupEditor.MatChristmasLightGreenPath),
                LightGold = RequireAsset<Material>(ChristmasAssetsSetupEditor.MatChristmasLightGoldPath),
                LightBlue = RequireAsset<Material>(ChristmasAssetsSetupEditor.MatChristmasLightBluePath),
                Wire = RequireAsset<Material>(ChristmasAssetsSetupEditor.MatChristmasWirePath),
                SnowPile = RequireAsset<Material>(ChristmasAssetsSetupEditor.MatSnowPilePath),
                SnowflakeParticle = snowParticleMat,
                TreePrefab = RequireAsset<GameObject>(ChristmasAssetsSetupEditor.ChristmasTreePrefabPath),
                GiftRedPrefab = RequireAsset<GameObject>(ChristmasAssetsSetupEditor.ThrowableGiftRedPrefabPath),
                GiftGreenPrefab = RequireAsset<GameObject>(ChristmasAssetsSetupEditor.ThrowableGiftGreenPrefabPath),
                GiftBluePrefab = RequireAsset<GameObject>(ChristmasAssetsSetupEditor.ThrowableGiftBluePrefabPath)
            };

            AssetDatabase.SaveAssets();
            return palette;
        }

        private static Material EnsureSnowflakeParticleMaterial()
        {
            EnsureFolderExists("Assets/UnDFight/Art/Textures/Christmas");
            EnsureFolderExists(ChristmasAssetsSetupEditor.MaterialsRoot);

            string fullTexPath = Path.GetFullPath(SnowflakeTexturePath);
            if (!File.Exists(fullTexPath))
            {
                const int size = 64;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false);
                float center = (size - 1) * 0.5f;
                float invR = 1f / center;
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                {
                    float dy = (y - center) * invR;
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x - center) * invR;
                        float r = Mathf.Sqrt(dx * dx + dy * dy);
                        float falloff = Mathf.Clamp01(1f - r);
                        float alpha = falloff * falloff * (3f - 2f * falloff);
                        byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                        pixels[y * size + x] = new Color32(255, 255, 255, a);
                    }
                }
                tex.SetPixels32(pixels);
                tex.Apply(updateMipmaps: false, makeNoLongerReadable: false);
                File.WriteAllBytes(fullTexPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(SnowflakeTexturePath, ImportAssetOptions.ForceSynchronousImport);
            }

            var texImporter = AssetImporter.GetAtPath(SnowflakeTexturePath) as TextureImporter;
            if (texImporter != null)
            {
                bool dirty = false;
                if (texImporter.textureType != TextureImporterType.Default) { texImporter.textureType = TextureImporterType.Default; dirty = true; }
                if (!texImporter.alphaIsTransparency) { texImporter.alphaIsTransparency = true; dirty = true; }
                if (texImporter.wrapMode != TextureWrapMode.Clamp) { texImporter.wrapMode = TextureWrapMode.Clamp; dirty = true; }
                if (texImporter.mipmapEnabled) { texImporter.mipmapEnabled = false; dirty = true; }
                if (dirty) texImporter.SaveAndReimport();
            }

            Texture2D softTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SnowflakeTexturePath);
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                            ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                throw new InvalidOperationException("URP particle shader not found for Mat_SnowflakeParticle.mat.");
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(MatSnowflakeParticlePath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, MatSnowflakeParticlePath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            Color tint = new Color(0.94f, 0.97f, 1.00f, 0.85f);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
            if (softTex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", softTex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", softTex);
            }
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ApplyToOpenedScene(Scene scene, string scenePath, ChristmasScenePalette palette)
        {
            DestroyAllRootObjectsNamed(scene, ChristmasThemeRootName);

            switch (scenePath)
            {
                case ArenaFavelaScenePath:
                    SetupArenaFavela(scene, palette);
                    break;
                case ArenaUnDFScenePath:
                    SetupArenaUnDF(scene, palette);
                    break;
                case ArenaCadeiaScenePath:
                    SetupArenaCadeia(scene, palette);
                    break;
                case TrainingScenePath:
                    SetupTraining(scene, palette);
                    break;
                case MainMenuScenePath:
                    SetupMainMenu(scene, palette);
                    break;
                case CharacterSelectScenePath:
                    SetupCharacterSelect(scene, palette);
                    break;
                default:
                    throw new InvalidOperationException($"Unhandled scene path '{scenePath}'.");
            }
        }

        // ==================== A) ARENA FAVELA ====================
        private static void SetupArenaFavela(Scene scene, ChristmasScenePalette palette)
        {
            // 1. Snow piles for SnowyNight weather (separated >= 0.025m above roofs/awnings/sidewalks; off in Day)
            DestroyAllRootObjectsNamed(scene, FavelaSnowPilesRootName);
            var snowRoot = new GameObject(FavelaSnowPilesRootName);
            SceneManager.MoveGameObjectToScene(snowRoot, scene);

            // Sidewalk_Back top Y = 0.11, Z in [2.33..4.05] -> place snow slabs from Y_bottom = 0.138 (sep 0.028m)
            CreateSnowCapBox("Snow_Sidewalk_Left", snowRoot.transform, new Vector3(-11.2f, 0.158f, 3.05f), new Vector3(4.2f, 0.04f, 1.10f), palette.SnowPile);
            CreateSnowCapBox("Snow_Sidewalk_CenterLeft", snowRoot.transform, new Vector3(-2.1f, 0.158f, 2.95f), new Vector3(3.0f, 0.04f, 0.95f), palette.SnowPile);
            CreateSnowCapBox("Snow_Sidewalk_Right", snowRoot.transform, new Vector3(3.4f, 0.158f, 3.05f), new Vector3(5.6f, 0.04f, 1.05f), palette.SnowPile);
            CreateSnowCapBox("Snow_Sidewalk_FarRight", snowRoot.transform, new Vector3(11.6f, 0.158f, 3.10f), new Vector3(5.2f, 0.04f, 1.10f), palette.SnowPile);
            // Bar do Jorge corrugated awning top Y = 3.34 -> Y_bottom = 3.368
            CreateSnowCapBox("Snow_BarAwning", snowRoot.transform, new Vector3(-6.40f, 3.400f, 2.38f), new Vector3(5.10f, 0.064f, 0.68f), palette.SnowPile);
            // Bar 2F Roof top Y = 5.98 -> Y_bottom = 6.008
            CreateSnowCapBox("Snow_Bar2FRoof", snowRoot.transform, new Vector3(-6.65f, 6.048f, 4.65f), new Vector3(6.00f, 0.08f, 3.60f), palette.SnowPile);
            // MidBrickHouse Awning top Y = 2.40 -> Y_bottom = 2.428
            CreateSnowCapBox("Snow_MidBrickAwning", snowRoot.transform, new Vector3(1.45f, 2.455f, 3.08f), new Vector3(2.05f, 0.054f, 0.60f), palette.SnowPile);
            // GreenHouse Roof top Y = 5.59 -> Y_bottom = 5.618
            CreateSnowCapBox("Snow_GreenHouseRoof", snowRoot.transform, new Vector3(-0.95f, 5.658f, 5.35f), new Vector3(2.95f, 0.08f, 2.70f), palette.SnowPile);
            // RightFarHouse & LeftFarHouse edge snow drifts
            CreateSnowCapBox("Snow_LeftFarRoof", snowRoot.transform, new Vector3(-18.10f, 6.335f, 5.10f), new Vector3(4.60f, 0.08f, 3.40f), palette.SnowPile);
            CreateSnowCapBox("Snow_RightFarRoof", snowRoot.transform, new Vector3(15.40f, 6.305f, 5.05f), new Vector3(5.20f, 0.08f, 3.55f), palette.SnowPile);

            snowRoot.SetActive(false);

            StageWeatherController weather = UnityEngine.Object.FindAnyObjectByType<StageWeatherController>();
            if (weather != null)
            {
                AssignSnowWeatherConfig(weather, snowRoot);
            }

            // 2. ChristmasTheme_Root (saved active; SeasonalSceneObject handles runtime toggle)
            GameObject root = CreateChristmasRoot(scene, out LightChannelCollector collector);

            // Christmas Tree next to Bar do Jorge (Z > 1.8m, clear of UtilityPole_Main and stair steps)
            InstantiateTree("Tree_Favela", root.transform, palette.TreePrefab, new Vector3(-1.05f, 0.11f, 2.75f), 0.84f, 18f);

            // Fairy lights: Bar do Jorge front eave (hugging awning lip cleanly above sign text) + overhead festive strands
            CreateCatenaryStrand("Lights_BarEave", root.transform,
                new Vector3(-8.80f, 3.22f, 1.96f), new Vector3(-3.95f, 3.22f, 1.96f),
                sagMeters: 0.11f, bulbCount: 16, palette, collector);
            CreateCatenaryStrand("Lights_BarToPole", root.transform,
                new Vector3(-4.20f, 4.10f, 2.38f), new Vector3(-2.35f, 4.85f, 2.45f),
                sagMeters: 0.18f, bulbCount: 8, palette, collector);
            CreateCatenaryStrand("Lights_PoleToRampPole", root.transform,
                new Vector3(-2.35f, 5.05f, 2.45f), new Vector3(6.15f, 4.85f, 6.70f),
                sagMeters: 0.55f, bulbCount: 24, palette, collector);

            // 2 Accessible Throwable Gifts (Red + Green) clear of existing chair (-3.35) & bottle (+3.45)
            InstantiateThrowableGift("Throwable_Gift_Red_Favela", root.transform, palette.GiftRedPrefab,
                new Vector3(-2.15f, 0f, 1.30f), yawDeg: 14f, respawnTraining: false);
            InstantiateThrowableGift("Throwable_Gift_Green_Favela", root.transform, palette.GiftGreenPrefab,
                new Vector3(2.05f, 0f, 1.30f), yawDeg: -18f, respawnTraining: false);

            // Max 2 soft PointLights (LightShadows.None)
            CreateSoftPointLight("XmasLight_FavelaTree", root.transform, new Vector3(-1.05f, 2.55f, 1.65f),
                new Color(1.00f, 0.80f, 0.42f, 1f), intensity: 3.4f, range: 7.5f);
            CreateSoftPointLight("XmasLight_FavelaBar", root.transform, new Vector3(-6.30f, 2.55f, 2.15f),
                new Color(1.00f, 0.56f, 0.32f, 1f), intensity: 3.5f, range: 7.0f);

            FinalizeLightsController(root, collector);
        }

        // ==================== B) ARENA UNDF ====================
        private static void SetupArenaUnDF(Scene scene, ChristmasScenePalette palette)
        {
            // 1. Snow piles for SnowyNight weather
            DestroyAllRootObjectsNamed(scene, UnDFSnowPilesRootName);
            var snowRoot = new GameObject(UnDFSnowPilesRootName);
            SceneManager.MoveGameObjectToScene(snowRoot, scene);

            // Sidewalk_Campus top Y = 0.12 -> Y_bottom = 0.148 (sep 0.028m)
            CreateSnowCapBox("Snow_UnDF_SidewalkL", snowRoot.transform, new Vector3(-10.2f, 0.168f, 3.70f), new Vector3(7.2f, 0.04f, 1.35f), palette.SnowPile);
            CreateSnowCapBox("Snow_UnDF_SidewalkR", snowRoot.transform, new Vector3(11.4f, 0.168f, 3.65f), new Vector3(6.8f, 0.04f, 1.30f), palette.SnowPile);
            CreateSnowCapBox("Snow_UnDF_PlazaCenterL", snowRoot.transform, new Vector3(-3.0f, 0.168f, 3.28f), new Vector3(3.2f, 0.04f, 0.65f), palette.SnowPile);
            CreateSnowCapBox("Snow_UnDF_PlazaCenterR", snowRoot.transform, new Vector3(2.8f, 0.168f, 3.28f), new Vector3(3.4f, 0.04f, 0.65f), palette.SnowPile);
            // Marquee top snow cap along MarqueeArch_1..2 (yMax ~ 3.44 -> Y_bottom = 3.468)
            CreateSnowCapBox("Snow_UnDF_MarqueeCap", snowRoot.transform, new Vector3(0.05f, 3.495f, 4.70f), new Vector3(8.75f, 0.054f, 1.05f), palette.SnowPile);
            // Left & Right 3-story wing roofs (yMax = 9.14 -> Y_bottom = 9.168)
            CreateSnowCapBox("Snow_UnDF_LeftWingRoof", snowRoot.transform, new Vector3(-10.60f, 9.210f, 8.20f), new Vector3(10.60f, 0.084f, 4.80f), palette.SnowPile);
            CreateSnowCapBox("Snow_UnDF_RightWingRoof", snowRoot.transform, new Vector3(10.60f, 9.210f, 8.20f), new Vector3(10.60f, 0.084f, 4.80f), palette.SnowPile);

            snowRoot.SetActive(false);

            StageWeatherController weather = UnityEngine.Object.FindAnyObjectByType<StageWeatherController>();
            if (weather != null)
            {
                AssignSnowWeatherConfig(weather, snowRoot);
            }

            // 2. ChristmasTheme_Root
            GameObject root = CreateChristmasRoot(scene, out LightChannelCollector collector);

            // Christmas Tree on front campus plaza left of central logo (Z = 3.45 > 2.2m, clear of central UnDF lettering)
            InstantiateTree("Tree_UnDF", root.transform, palette.TreePrefab, new Vector3(-5.65f, 0.12f, 3.45f), 0.96f, -15f);

            // Fairy lights along the entrance curved marquee & entrance piers/columns
            CreateCatenaryStrand("Lights_UnDF_MarqueeFront", root.transform,
                new Vector3(-4.40f, 3.12f, 3.55f), new Vector3(4.45f, 3.12f, 3.55f),
                sagMeters: 0.24f, bulbCount: 22, palette, collector);
            CreateCatenaryStrand("Lights_UnDF_MarqueeSideL", root.transform,
                new Vector3(-4.40f, 3.12f, 3.55f), new Vector3(-4.95f, 3.05f, 5.55f),
                sagMeters: 0.14f, bulbCount: 7, palette, collector);
            CreateCatenaryStrand("Lights_UnDF_MarqueeSideR", root.transform,
                new Vector3(4.45f, 3.12f, 3.55f), new Vector3(4.95f, 3.05f, 5.55f),
                sagMeters: 0.14f, bulbCount: 7, palette, collector);
            CreateCatenaryStrand("Lights_UnDF_EntranceHeader", root.transform,
                new Vector3(-4.95f, 2.98f, 5.52f), new Vector3(4.95f, 2.98f, 5.52f),
                sagMeters: 0.26f, bulbCount: 20, palette, collector);

            // 2 Throwable Gifts (Blue UnDF + Red) clear of TrashBin (-3.90) & Cone (+3.40)
            InstantiateThrowableGift("Throwable_Gift_Blue_UnDF", root.transform, palette.GiftBluePrefab,
                new Vector3(-2.05f, 0f, 1.35f), yawDeg: 16f, respawnTraining: false);
            InstantiateThrowableGift("Throwable_Gift_Red_UnDF", root.transform, palette.GiftRedPrefab,
                new Vector3(1.95f, 0f, 1.35f), yawDeg: -14f, respawnTraining: false);

            // 2 Soft PointLights (LightShadows.None)
            CreateSoftPointLight("XmasLight_UnDFTree", root.transform, new Vector3(-5.65f, 2.60f, 2.35f),
                new Color(1.00f, 0.80f, 0.42f, 1f), intensity: 3.4f, range: 7.5f);
            CreateSoftPointLight("XmasLight_UnDFMarquee", root.transform, new Vector3(0.05f, 2.85f, 3.85f),
                new Color(0.55f, 0.78f, 1.00f, 1f), intensity: 3.6f, range: 8.0f);

            FinalizeLightsController(root, collector);
        }

        // ==================== C) ARENA CADEIA ====================
        private static void SetupArenaCadeia(Scene scene, ChristmasScenePalette palette)
        {
            GameObject root = CreateChristmasRoot(scene, out LightChannelCollector collector);

            // Improvised prison Christmas tree in back-right hall (Z = 2.55 > 2.0m, clear of locker & catwalk)
            InstantiateTree("Tree_Cadeia", root.transform, palette.TreePrefab, new Vector3(5.15f, 0.0f, 2.55f), 0.86f, -22f);

            // Fairy lights draped along 2nd-floor catwalk railing & lower cell grilles
            CreateCatenaryStrand("Lights_Cadeia_CatwalkL", root.transform,
                new Vector3(-7.40f, 4.88f, 3.36f), new Vector3(0.00f, 4.88f, 3.36f),
                sagMeters: 0.28f, bulbCount: 16, palette, collector);
            CreateCatenaryStrand("Lights_Cadeia_CatwalkR", root.transform,
                new Vector3(0.00f, 4.88f, 3.36f), new Vector3(7.40f, 4.88f, 3.36f),
                sagMeters: 0.28f, bulbCount: 16, palette, collector);
            CreateCatenaryStrand("Lights_Cadeia_BackCells", root.transform,
                new Vector3(-5.40f, 2.95f, 3.30f), new Vector3(3.80f, 2.95f, 3.30f),
                sagMeters: 0.30f, bulbCount: 18, palette, collector);

            // 2 Throwable Gifts (Red + Blue) clear of MetalStool (-3.90) & MetalBucket (+3.60)
            InstantiateThrowableGift("Throwable_Gift_Red_Cadeia", root.transform, palette.GiftRedPrefab,
                new Vector3(-2.15f, 0f, 1.35f), yawDeg: 18f, respawnTraining: false);
            InstantiateThrowableGift("Throwable_Gift_Blue_Cadeia", root.transform, palette.GiftBluePrefab,
                new Vector3(2.05f, 0f, 1.35f), yawDeg: -16f, respawnTraining: false);

            // Subtle skylight snow flurries strictly under the skylight beam in background (uses persisted .mat)
            CreateSceneSnowParticleSystem(
                "Cadeia_SkylightSnow_PS",
                root.transform,
                position: new Vector3(-3.60f, 8.60f, 2.80f),
                boxSize: new Vector3(2.6f, 0.35f, 1.6f),
                emissionRate: 34f,
                fallSpeedMin: 1.0f,
                fallSpeedMax: 1.6f,
                lifetimeMin: 4.2f,
                lifetimeMax: 5.5f,
                particleSizeMin: 0.035f,
                particleSizeMax: 0.065f,
                noiseStrength: 0.16f,
                material: palette.SnowflakeParticle);

            // 2 Soft PointLights (LightShadows.None)
            CreateSoftPointLight("XmasLight_CadeiaTree", root.transform, new Vector3(5.15f, 1.80f, 2.15f),
                new Color(1.00f, 0.78f, 0.40f, 1f), intensity: 3.5f, range: 5.5f);
            CreateSoftPointLight("XmasLight_CadeiaCatwalk", root.transform, new Vector3(0.0f, 4.35f, 2.95f),
                new Color(0.55f, 0.78f, 1.00f, 1f), intensity: 2.6f, range: 7.0f);

            FinalizeLightsController(root, collector);
        }

        // ==================== D) TRAINING ====================
        private static void SetupTraining(Scene scene, ChristmasScenePalette palette)
        {
            GameObject root = CreateChristmasRoot(scene, out LightChannelCollector collector);

            // Tree in back-left corner (Z = 2.95 > 2.5m)
            InstantiateTree("Tree_Training", root.transform, palette.TreePrefab, new Vector3(-5.80f, 0.0f, 2.95f), 0.92f, 22f);

            // Subtle fairy light strand across background upper line
            CreateCatenaryStrand("Lights_Training_BackL", root.transform,
                new Vector3(-7.60f, 3.65f, 3.45f), new Vector3(0.00f, 3.65f, 3.45f),
                sagMeters: 0.30f, bulbCount: 16, palette, collector);
            CreateCatenaryStrand("Lights_Training_BackR", root.transform,
                new Vector3(0.00f, 3.65f, 3.45f), new Vector3(7.60f, 3.65f, 3.45f),
                sagMeters: 0.30f, bulbCount: 16, palette, collector);

            // 2 Throwable Gifts (autoRespawnInTraining enabled)
            InstantiateThrowableGift("Throwable_Gift_Red_Training", root.transform, palette.GiftRedPrefab,
                new Vector3(-4.40f, 0f, 1.28f), yawDeg: 15f, respawnTraining: true);
            InstantiateThrowableGift("Throwable_Gift_Green_Training", root.transform, palette.GiftGreenPrefab,
                new Vector3(4.40f, 0f, 1.28f), yawDeg: -15f, respawnTraining: true);

            // 2 Soft PointLights (LightShadows.None)
            CreateSoftPointLight("XmasLight_TrainingTree", root.transform, new Vector3(-5.80f, 2.05f, 2.35f),
                new Color(1.00f, 0.80f, 0.42f, 1f), intensity: 3.8f, range: 6.5f);
            CreateSoftPointLight("XmasLight_TrainingRight", root.transform, new Vector3(4.40f, 2.40f, 2.75f),
                new Color(0.55f, 0.82f, 1.00f, 1f), intensity: 2.5f, range: 6.5f);

            FinalizeLightsController(root, collector);
        }

        // ==================== E1) MAIN MENU ====================
        private static void SetupMainMenu(Scene scene, ChristmasScenePalette palette)
        {
            GameObject root = CreateChristmasRoot(scene, out LightChannelCollector collector);

            // Tree framed cleanly on campus sidewalk right of central entrance in camera view
            InstantiateTree("Tree_MainMenu", root.transform, palette.TreePrefab, new Vector3(4.85f, 0.12f, 3.25f), 0.96f, -20f);

            // Fairy lights on the MainMenu_UnDFBackdrop marquee & header
            CreateCatenaryStrand("Lights_MainMenu_Marquee", root.transform,
                new Vector3(-4.40f, 3.12f, 3.55f), new Vector3(4.45f, 3.12f, 3.55f),
                sagMeters: 0.24f, bulbCount: 22, palette, collector);
            CreateCatenaryStrand("Lights_MainMenu_Entrance", root.transform,
                new Vector3(-4.95f, 2.98f, 5.52f), new Vector3(4.95f, 2.98f, 5.52f),
                sagMeters: 0.24f, bulbCount: 18, palette, collector);

            // Gentle background snowfall in front of the UnDF building (safely ahead of Z = -8.8 camera)
            CreateSceneSnowParticleSystem(
                "MainMenu_Snow_PS",
                root.transform,
                position: new Vector3(1.50f, 7.60f, 2.00f),
                boxSize: new Vector3(18f, 0.5f, 6.5f),
                emissionRate: 135f,
                fallSpeedMin: 1.2f,
                fallSpeedMax: 2.0f,
                lifetimeMin: 4.5f,
                lifetimeMax: 6.0f,
                particleSizeMin: 0.045f,
                particleSizeMax: 0.085f,
                noiseStrength: 0.28f,
                material: palette.SnowflakeParticle);

            // 2 Soft PointLights (LightShadows.None)
            CreateSoftPointLight("XmasLight_MainMenuTree", root.transform, new Vector3(4.85f, 2.60f, 2.10f),
                new Color(1.00f, 0.80f, 0.42f, 1f), intensity: 3.5f, range: 7.5f);
            CreateSoftPointLight("XmasLight_MainMenuMarquee", root.transform, new Vector3(0.0f, 2.90f, 3.70f),
                new Color(0.45f, 0.72f, 1.00f, 1f), intensity: 3.4f, range: 7.5f);

            FinalizeLightsController(root, collector);
        }

        // ==================== E2) CHARACTER SELECT ====================
        private static void SetupCharacterSelect(Scene scene, ChristmasScenePalette palette)
        {
            GameObject root = CreateChristmasRoot(scene, out LightChannelCollector collector);

            // Subtle top-back perimeter fairy lights safely behind fighters (Z > 3.6) above head sightlines
            CreateCatenaryStrand("Lights_CharSelect_BackPerimeter", root.transform,
                new Vector3(-4.40f, 3.05f, 3.75f), new Vector3(4.40f, 3.05f, 3.75f),
                sagMeters: 0.18f, bulbCount: 20, palette, collector);

            // Subtle snowfall strictly behind Z = 0 fighters and in front of StageBackdropQuad (Z = 4.20)
            CreateSceneSnowParticleSystem(
                "CharSelect_Snow_PS",
                root.transform,
                position: new Vector3(0f, 3.85f, 2.35f),
                boxSize: new Vector3(8.5f, 0.25f, 1.3f),
                emissionRate: 52f,
                fallSpeedMin: 0.9f,
                fallSpeedMax: 1.5f,
                lifetimeMin: 3.0f,
                lifetimeMax: 4.2f,
                particleSizeMin: 0.032f,
                particleSizeMax: 0.062f,
                noiseStrength: 0.12f,
                material: palette.SnowflakeParticle);

            // 2 Soft background festive rim PointLights (behind Z = 0 fighters, LightShadows.None)
            CreateSoftPointLight("XmasLight_SelectBackWarm", root.transform, new Vector3(-3.20f, 2.00f, 2.40f),
                new Color(1.00f, 0.78f, 0.40f, 1f), intensity: 3.2f, range: 6.5f);
            CreateSoftPointLight("XmasLight_SelectBackCool", root.transform, new Vector3(3.20f, 2.00f, 2.40f),
                new Color(0.55f, 0.80f, 1.00f, 1f), intensity: 3.2f, range: 6.5f);

            FinalizeLightsController(root, collector);
        }

        // ==================== HELPERS ====================
        private static GameObject CreateChristmasRoot(Scene scene, out LightChannelCollector collector)
        {
            var root = new GameObject(ChristmasThemeRootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            root.SetActive(true);
            root.AddComponent<SeasonalSceneObject>();
            collector = root.AddComponent<ChristmasLightsController>() != null ? new LightChannelCollector() : new LightChannelCollector();
            return root;
        }

        private static void FinalizeLightsController(GameObject root, LightChannelCollector collector)
        {
            var ctrl = root.GetComponent<ChristmasLightsController>();
            if (ctrl == null) ctrl = root.AddComponent<ChristmasLightsController>();
            ctrl.ConfigureChannels(
                collector.Red.ToArray(),
                collector.Green.ToArray(),
                collector.Gold.ToArray(),
                collector.Blue.ToArray());
        }

        private static GameObject InstantiateTree(
            string objName,
            Transform parent,
            GameObject prefab,
            Vector3 worldPos,
            float uniformScale,
            float yawDeg)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = objName;
            inst.transform.SetParent(parent, false);
            inst.transform.position = worldPos;
            inst.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            inst.transform.localScale = Vector3.one * uniformScale;
            return inst;
        }

        private static GameObject InstantiateThrowableGift(
            string objName,
            Transform parent,
            GameObject prefab,
            Vector3 worldPos,
            float yawDeg,
            bool respawnTraining)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = objName;
            inst.transform.SetParent(parent, false);
            inst.transform.position = worldPos;
            inst.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            inst.transform.localScale = Vector3.one;

            var throwable = inst.GetComponent<StageThrowableProp>();
            if (throwable != null && respawnTraining)
            {
                var so = new SerializedObject(throwable);
                so.FindProperty("autoRespawnInTraining").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            return inst;
        }

        private static void CreateSnowCapBox(
            string objName,
            Transform parent,
            Vector3 worldPos,
            Vector3 scale,
            Material snowMat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = objName;
            StripCollider(go);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = scale;

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = snowMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = true;
            }
        }

        private static void CreateCatenaryStrand(
            string groupName,
            Transform parent,
            Vector3 startPos,
            Vector3 endPos,
            float sagMeters,
            int bulbCount,
            ChristmasScenePalette palette,
            LightChannelCollector collector)
        {
            var group = new GameObject(groupName);
            group.transform.SetParent(parent, false);

            int wireSegments = Mathf.Max(4, bulbCount - 1);
            Vector3 prevPoint = EvalCatenary(startPos, endPos, sagMeters, 0f);
            for (int i = 1; i <= wireSegments; i++)
            {
                float t = i / (float)wireSegments;
                Vector3 nextPoint = EvalCatenary(startPos, endPos, sagMeters, t);
                Vector3 delta = nextPoint - prevPoint;
                float len = delta.magnitude;
                if (len > 1e-4f)
                {
                    var seg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    seg.name = $"WireSeg_{i - 1}";
                    StripCollider(seg);
                    seg.transform.SetParent(group.transform, false);
                    seg.transform.position = (prevPoint + nextPoint) * 0.5f;
                    seg.transform.up = delta / len;
                    seg.transform.localScale = new Vector3(0.016f, len * 0.5f + 0.004f, 0.016f);
                    var mr = seg.GetComponent<MeshRenderer>();
                    if (mr != null)
                    {
                        mr.sharedMaterial = palette.Wire;
                        mr.shadowCastingMode = ShadowCastingMode.Off;
                        mr.receiveShadows = false;
                    }
                }
                prevPoint = nextPoint;
            }

            Material[] bulbMats = { palette.LightRed, palette.LightGreen, palette.LightGold, palette.LightBlue };
            List<Renderer>[] bulbLists = { collector.Red, collector.Green, collector.Gold, collector.Blue };

            for (int b = 0; b < bulbCount; b++)
            {
                float t = bulbCount == 1 ? 0.5f : (b + 0.5f) / bulbCount;
                Vector3 p = EvalCatenary(startPos, endPos, sagMeters, t);
                int ch = b % 4;

                var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bulb.name = $"Bulb_{b:00}";
                StripCollider(bulb);
                bulb.transform.SetParent(group.transform, false);
                bulb.transform.position = p + new Vector3(0f, -0.028f, 0f);
                bulb.transform.localScale = Vector3.one * 0.068f;

                var mr = bulb.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    mr.sharedMaterial = bulbMats[ch];
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    bulbLists[ch].Add(mr);
                }
            }
        }

        private static Vector3 EvalCatenary(Vector3 start, Vector3 end, float sagMeters, float t)
        {
            Vector3 p = Vector3.Lerp(start, end, t);
            float parabola = 4f * t * (1f - t);
            p.y -= sagMeters * parabola;
            return p;
        }

        private static void CreateSceneSnowParticleSystem(
            string psName,
            Transform parent,
            Vector3 position,
            Vector3 boxSize,
            float emissionRate,
            float fallSpeedMin,
            float fallSpeedMax,
            float lifetimeMin,
            float lifetimeMax,
            float particleSizeMin,
            float particleSizeMax,
            float noiseStrength,
            Material material)
        {
            var go = new GameObject(psName);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.identity;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetimeMin, lifetimeMax);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(particleSizeMin, particleSizeMax);
            main.startColor = new Color(0.94f, 0.97f, 1.00f, 0.80f);
            main.maxParticles = 600;
            main.gravityModifier = 0f;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = emissionRate;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxSize;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.y = new ParticleSystem.MinMaxCurve(-Mathf.Max(fallSpeedMin, fallSpeedMax), -Mathf.Min(fallSpeedMin, fallSpeedMax));
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.separateAxes = true;
            noise.strengthX = noiseStrength;
            noise.strengthY = noiseStrength * 0.35f;
            noise.strengthZ = 0f; // Keep menu/select flakes strictly inside their Z band
            noise.frequency = 0.45f;
            noise.scrollSpeed = 0.30f;
            noise.damping = true;

            var psr = go.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                psr.renderMode = ParticleSystemRenderMode.Billboard;
                psr.shadowCastingMode = ShadowCastingMode.Off;
                psr.receiveShadows = false;
                psr.sharedMaterial = material;
            }
        }

        private static Light CreateSoftPointLight(
            string lightName,
            Transform parent,
            Vector3 worldPos,
            Color color,
            float intensity,
            float range)
        {
            var go = new GameObject(lightName);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;

            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            return l;
        }

        private static void AssignSnowWeatherConfig(StageWeatherController weather, GameObject snowRoot)
        {
            var so = new SerializedObject(weather);
            SerializedProperty snowObjsProp = so.FindProperty("snowOnlyObjects");
            if (snowObjsProp != null)
            {
                snowObjsProp.arraySize = 1;
                snowObjsProp.GetArrayElementAtIndex(0).objectReferenceValue = snowRoot;
            }

            StageWeatherController.WeatherProfile snowProfile = StageWeatherController.WeatherProfile.CreateDefaultSnowyNight();
            SerializedProperty profProp = so.FindProperty("snowyNightProfile");
            if (profProp != null)
            {
                SetProfileProperty(profProp, snowProfile);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(weather);
        }

        private static void SetProfileProperty(SerializedProperty prop, StageWeatherController.WeatherProfile profile)
        {
            prop.FindPropertyRelative("directionalLightColor").colorValue = profile.directionalLightColor;
            prop.FindPropertyRelative("directionalLightIntensity").floatValue = profile.directionalLightIntensity;
            prop.FindPropertyRelative("directionalLightEuler").vector3Value = profile.directionalLightEuler;
            prop.FindPropertyRelative("ambientSkyColor").colorValue = profile.ambientSkyColor;
            prop.FindPropertyRelative("ambientEquatorColor").colorValue = profile.ambientEquatorColor;
            prop.FindPropertyRelative("ambientGroundColor").colorValue = profile.ambientGroundColor;
            prop.FindPropertyRelative("fogEnabled").boolValue = profile.fogEnabled;
            prop.FindPropertyRelative("fogColor").colorValue = profile.fogColor;
            prop.FindPropertyRelative("fogDensity").floatValue = profile.fogDensity;
            prop.FindPropertyRelative("cameraBackgroundColor").colorValue = profile.cameraBackgroundColor;
            prop.FindPropertyRelative("skyTintColor").colorValue = profile.skyTintColor;
            prop.FindPropertyRelative("skyGroundColor").colorValue = profile.skyGroundColor;
            prop.FindPropertyRelative("skyExposure").floatValue = profile.skyExposure;
            prop.FindPropertyRelative("skyAtmosphereThickness").floatValue = profile.skyAtmosphereThickness;
            prop.FindPropertyRelative("windBaseSpeed").floatValue = profile.windBaseSpeed;
            prop.FindPropertyRelative("windGustAmplitude").floatValue = profile.windGustAmplitude;
            prop.FindPropertyRelative("windGustFrequency").floatValue = profile.windGustFrequency;
            prop.FindPropertyRelative("secondaryLightsMultiplier").floatValue = profile.secondaryLightsMultiplier;
        }

        private static void DestroyAllRootObjectsNamed(Scene scene, string targetName)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root != null && string.Equals(root.name, targetName, StringComparison.Ordinal))
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }
        }

        private static void StripCollider(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                UnityEngine.Object.DestroyImmediate(col);
            }
        }

        private static T RequireAsset<T>(string assetPath) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (asset == null)
            {
                throw new InvalidOperationException($"Required asset of type {typeof(T).Name} missing at '{assetPath}'. Run Fase 23.1 setup first.");
            }
            return asset;
        }

        private static void EnsureFolderExists(string folderPath)
        {
            string normalized = folderPath.Replace('\\', '/').TrimEnd('/');
            if (AssetDatabase.IsValidFolder(normalized)) return;
            string parent = Path.GetDirectoryName(normalized)?.Replace('\\', '/');
            string leaf = Path.GetFileName(normalized);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolderExists(parent);
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(leaf)) AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
