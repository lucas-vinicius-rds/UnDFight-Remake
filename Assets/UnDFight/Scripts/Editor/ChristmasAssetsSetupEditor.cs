using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnDFight.Editor
{
    /// <summary>
    /// Phase 23.1 idempotent Editor setup utility for Christmas 3D assets:
    /// configures FBX ModelImporters, creates/updates all persisted URP/Lit materials in
    /// Assets/UnDFight/Art/Materials/Christmas/, and builds visual & throwable Christmas prefabs in
    /// Assets/UnDFight/Prefabs/Christmas/.
    /// </summary>
    public static class ChristmasAssetsSetupEditor
    {
        public const string PropsArtRoot = "Assets/UnDFight/Art/Props/Christmas";
        public const string MaterialsRoot = "Assets/UnDFight/Art/Materials/Christmas";
        public const string PrefabsRoot = "Assets/UnDFight/Prefabs/Christmas";

        public const string SantaHatFbxPath = PropsArtRoot + "/Prop_SantaHat.fbx";
        public const string ChristmasTreeFbxPath = PropsArtRoot + "/Prop_ChristmasTree.fbx";
        public const string ChristmasGiftFbxPath = PropsArtRoot + "/Prop_ChristmasGift.fbx";

        // Materials: Santa Hat
        public const string MatSantaHatRedPath = MaterialsRoot + "/Mat_SantaHat_Red.mat";
        public const string MatSantaHatWhitePath = MaterialsRoot + "/Mat_SantaHat_White.mat";

        // Materials: Christmas Tree
        public const string MatTreeTrunkPath = MaterialsRoot + "/Mat_Tree_Trunk.mat";
        public const string MatTreeFoliagePath = MaterialsRoot + "/Mat_Tree_Foliage.mat";
        public const string MatTreeOrnamentRedPath = MaterialsRoot + "/Mat_Tree_OrnamentRed.mat";
        public const string MatTreeOrnamentGoldPath = MaterialsRoot + "/Mat_Tree_OrnamentGold.mat";
        public const string MatTreeOrnamentBluePath = MaterialsRoot + "/Mat_Tree_OrnamentBlue.mat";
        public const string MatTreeStarGlowPath = MaterialsRoot + "/Mat_Tree_StarGlow.mat";

        // Materials: Gift Variants
        public const string MatGiftWrapRedPath = MaterialsRoot + "/Mat_Gift_Wrap_Red.mat";
        public const string MatGiftRibbonGoldPath = MaterialsRoot + "/Mat_Gift_Ribbon_Gold.mat";
        public const string MatGiftWrapGreenPath = MaterialsRoot + "/Mat_Gift_Wrap_Green.mat";
        public const string MatGiftRibbonRedPath = MaterialsRoot + "/Mat_Gift_Ribbon_Red.mat";
        public const string MatGiftWrapBluePath = MaterialsRoot + "/Mat_Gift_Wrap_Blue.mat";
        public const string MatGiftRibbonSilverPath = MaterialsRoot + "/Mat_Gift_Ribbon_Silver.mat";

        // Materials: String Lights, Wire & Snow
        public const string MatChristmasLightRedPath = MaterialsRoot + "/Mat_ChristmasLight_Red.mat";
        public const string MatChristmasLightGreenPath = MaterialsRoot + "/Mat_ChristmasLight_Green.mat";
        public const string MatChristmasLightGoldPath = MaterialsRoot + "/Mat_ChristmasLight_Gold.mat";
        public const string MatChristmasLightBluePath = MaterialsRoot + "/Mat_ChristmasLight_Blue.mat";
        public const string MatChristmasWirePath = MaterialsRoot + "/Mat_ChristmasWire.mat";
        public const string MatSnowPilePath = MaterialsRoot + "/Mat_SnowPile.mat";

        // Prefabs
        public const string SantaHatPrefabPath = PrefabsRoot + "/Prefab_Christmas_SantaHat.prefab";
        public const string ChristmasTreePrefabPath = PrefabsRoot + "/Prop_ChristmasTree.prefab";
        public const string ThrowableGiftRedPrefabPath = PrefabsRoot + "/Prop_Christmas_ThrowableGift_Red.prefab";
        public const string ThrowableGiftGreenPrefabPath = PrefabsRoot + "/Prop_Christmas_ThrowableGift_Green.prefab";
        public const string ThrowableGiftBluePrefabPath = PrefabsRoot + "/Prop_Christmas_ThrowableGift_Blue.prefab";

        private static readonly Color UndfBlue = new Color(30f / 255f, 86f / 255f, 153f / 255f, 1f); // #1E5699

        [MenuItem("UnDFight/Natal/Fase 23.1 - Configurar Materiais e Prefabs de Natal", false, 230)]
        public static void ApplyPhase23_1SetupMenu()
        {
            string summary = ApplyPhase23_1Setup();
            Debug.Log("[ChristmasAssetsSetupEditor] " + summary);
        }

        public static string ApplyPhase23_1Setup()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            StagePhysicsSetupEditor.EnsurePhysicsLayersAndMatrix();
            EnsureFolderExists(MaterialsRoot);
            EnsureFolderExists(PrefabsRoot);

            // 1. Configure FBX ModelImporters cleanly (scale 1.0, no animations/rig/colliders, read/write off)
            ConfigureChristmasModelImporter(SantaHatFbxPath);
            ConfigureChristmasModelImporter(ChristmasTreeFbxPath);
            ConfigureChristmasModelImporter(ChristmasGiftFbxPath);

            // 2. Create/update all persisted URP/Lit materials on disk
            Material hatRedMat = CreateOrUpdateUrpLitMaterial(
                MatSantaHatRedPath,
                new Color(214f / 255f, 30f / 255f, 36f / 255f, 1f), // #D61E24
                metallic: 0.0f,
                smoothness: 0.14f);
            Material hatWhiteMat = CreateOrUpdateUrpLitMaterial(
                MatSantaHatWhitePath,
                new Color(245f / 255f, 245f / 255f, 247f / 255f, 1f), // #F5F5F7
                metallic: 0.0f,
                smoothness: 0.14f);

            Material treeTrunkMat = CreateOrUpdateUrpLitMaterial(
                MatTreeTrunkPath,
                new Color(0.30f, 0.17f, 0.08f, 1f),
                metallic: 0.0f,
                smoothness: 0.14f);
            Material treeFoliageMat = CreateOrUpdateUrpLitMaterial(
                MatTreeFoliagePath,
                new Color(0.07f, 0.33f, 0.12f, 1f),
                metallic: 0.0f,
                smoothness: 0.22f);
            Material treeOrnRedMat = CreateOrUpdateUrpLitMaterial(
                MatTreeOrnamentRedPath,
                new Color(0.84f, 0.09f, 0.12f, 1f),
                metallic: 0.65f,
                smoothness: 0.80f);
            Material treeOrnGoldMat = CreateOrUpdateUrpLitMaterial(
                MatTreeOrnamentGoldPath,
                new Color(0.92f, 0.72f, 0.18f, 1f),
                metallic: 0.82f,
                smoothness: 0.84f);
            Material treeOrnBlueMat = CreateOrUpdateUrpLitMaterial(
                MatTreeOrnamentBluePath,
                UndfBlue,
                metallic: 0.65f,
                smoothness: 0.80f);
            Material treeStarGlowMat = CreateOrUpdateUrpLitMaterial(
                MatTreeStarGlowPath,
                new Color(1.0f, 0.86f, 0.28f, 1f),
                metallic: 0.45f,
                smoothness: 0.76f,
                emissionColor: new Color(1.0f, 0.78f, 0.20f, 1f) * 2.2f);

            Material giftWrapRedMat = CreateOrUpdateUrpLitMaterial(
                MatGiftWrapRedPath,
                new Color(0.79f, 0.09f, 0.12f, 1f),
                metallic: 0.05f,
                smoothness: 0.42f);
            Material giftRibbonGoldMat = CreateOrUpdateUrpLitMaterial(
                MatGiftRibbonGoldPath,
                new Color(0.93f, 0.73f, 0.19f, 1f),
                metallic: 0.72f,
                smoothness: 0.78f);

            Material giftWrapGreenMat = CreateOrUpdateUrpLitMaterial(
                MatGiftWrapGreenPath,
                new Color(0.09f, 0.44f, 0.18f, 1f),
                metallic: 0.05f,
                smoothness: 0.42f);
            Material giftRibbonRedMat = CreateOrUpdateUrpLitMaterial(
                MatGiftRibbonRedPath,
                new Color(0.86f, 0.10f, 0.13f, 1f),
                metallic: 0.45f,
                smoothness: 0.74f);

            Material giftWrapBlueMat = CreateOrUpdateUrpLitMaterial(
                MatGiftWrapBluePath,
                UndfBlue,
                metallic: 0.08f,
                smoothness: 0.46f);
            Material giftRibbonSilverMat = CreateOrUpdateUrpLitMaterial(
                MatGiftRibbonSilverPath,
                new Color(0.91f, 0.94f, 0.97f, 1f),
                metallic: 0.78f,
                smoothness: 0.82f);

            // Emissive string lights + wire + snow pile for upcoming phases
            CreateOrUpdateUrpLitMaterial(
                MatChristmasLightRedPath,
                new Color(1.0f, 0.16f, 0.16f, 1f),
                metallic: 0.0f,
                smoothness: 0.65f,
                emissionColor: new Color(1.0f, 0.14f, 0.14f, 1f) * 2.6f);
            CreateOrUpdateUrpLitMaterial(
                MatChristmasLightGreenPath,
                new Color(0.14f, 0.88f, 0.34f, 1f),
                metallic: 0.0f,
                smoothness: 0.65f,
                emissionColor: new Color(0.14f, 0.90f, 0.34f, 1f) * 2.4f);
            CreateOrUpdateUrpLitMaterial(
                MatChristmasLightGoldPath,
                new Color(1.0f, 0.76f, 0.18f, 1f),
                metallic: 0.0f,
                smoothness: 0.65f,
                emissionColor: new Color(1.0f, 0.75f, 0.18f, 1f) * 2.6f);
            CreateOrUpdateUrpLitMaterial(
                MatChristmasLightBluePath,
                UndfBlue,
                metallic: 0.0f,
                smoothness: 0.65f,
                emissionColor: new Color(0.24f, 0.56f, 0.90f, 1f) * 2.6f);
            CreateOrUpdateUrpLitMaterial(
                MatChristmasWirePath,
                new Color(0.09f, 0.10f, 0.12f, 1f),
                metallic: 0.0f,
                smoothness: 0.18f);
            CreateOrUpdateUrpLitMaterial(
                MatSnowPilePath,
                new Color(0.91f, 0.95f, 0.99f, 1f),
                metallic: 0.0f,
                smoothness: 0.14f);

            // 3. Build visual-only prefabs (no Colliders, no Rigidbodies)
            BuildSantaHatPrefab(hatRedMat, hatWhiteMat);

            BuildVisualOnlyPropPrefab(
                ChristmasTreeFbxPath,
                ChristmasTreePrefabPath,
                new[] { treeTrunkMat, treeFoliageMat, treeOrnRedMat, treeOrnGoldMat, treeOrnBlueMat, treeStarGlowMat },
                ShadowCastingMode.On);

            // 4. Build 3 throwable gift prefabs following StagePhysicsSetupEditor pattern
            BuildThrowableGiftPrefab(
                ThrowableGiftRedPrefabPath,
                giftWrapRedMat,
                giftRibbonGoldMat);
            BuildThrowableGiftPrefab(
                ThrowableGiftGreenPrefabPath,
                giftWrapGreenMat,
                giftRibbonRedMat);
            BuildThrowableGiftPrefab(
                ThrowableGiftBluePrefabPath,
                giftWrapBlueMat,
                giftRibbonSilverMat);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            return "Fase 23.1 concluida: 3 FBXs configurados, 20 materiais URP/Lit persistidos e 5 prefabs natalinos criados em Assets/UnDFight/Prefabs/Christmas/.";
        }

        private static void ConfigureChristmasModelImporter(string fbxPath)
        {
            if (!File.Exists(Path.GetFullPath(fbxPath)))
            {
                throw new InvalidOperationException($"Missing exported Christmas FBX at '{fbxPath}'. Run Tools/blender/christmas_assets_generator.py first.");
            }

            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            }
            if (importer == null)
            {
                throw new InvalidOperationException($"ModelImporter not found for '{fbxPath}'.");
            }

            bool dirty = false;
            if (importer.animationType != ModelImporterAnimationType.None)
            {
                importer.animationType = ModelImporterAnimationType.None;
                dirty = true;
            }
            if (importer.importAnimation)
            {
                importer.importAnimation = false;
                dirty = true;
            }
            if (importer.importCameras)
            {
                importer.importCameras = false;
                dirty = true;
            }
            if (importer.importLights)
            {
                importer.importLights = false;
                dirty = true;
            }
            if (importer.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                dirty = true;
            }
            if (importer.addCollider)
            {
                importer.addCollider = false;
                dirty = true;
            }
            if (importer.isReadable)
            {
                importer.isReadable = false;
                dirty = true;
            }
            if (Mathf.Abs(importer.globalScale - 1.0f) > 1e-4f)
            {
                importer.globalScale = 1.0f;
                dirty = true;
            }
            if (!importer.useFileScale)
            {
                importer.useFileScale = true;
                dirty = true;
            }

            if (dirty)
            {
                importer.SaveAndReimport();
            }
        }

        private static Material CreateOrUpdateUrpLitMaterial(
            string matPath,
            Color baseColor,
            float metallic,
            float smoothness,
            Color? emissionColor = null)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                throw new InvalidOperationException("Shader 'Universal Render Pipeline/Lit' not found.");
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != urpLit)
            {
                mat.shader = urpLit;
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.SetColor("_Color", baseColor);
            mat.SetFloat("_Metallic", Mathf.Clamp01(metallic));
            mat.SetFloat("_Smoothness", Mathf.Clamp01(smoothness));
            mat.SetTexture("_BaseMap", null);
            mat.SetTexture("_BumpMap", null);
            mat.SetTexture("_MetallicGlossMap", null);
            mat.DisableKeyword("_NORMALMAP");
            mat.DisableKeyword("_METALLICSPECGLOSSMAP");

            if (emissionColor.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emissionColor.Value);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject BuildSantaHatPrefab(Material hatRedMat, Material hatWhiteMat)
        {
            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(SantaHatFbxPath);
            if (fbxAsset == null)
            {
                throw new InvalidOperationException($"Could not load SantaHat FBX at '{SantaHatFbxPath}'.");
            }

            GameObject tempRoot = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            try
            {
                PrefabUtility.UnpackPrefabInstance(tempRoot, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                tempRoot.name = Path.GetFileNameWithoutExtension(SantaHatPrefabPath);
                tempRoot.transform.position = Vector3.zero;
                tempRoot.transform.rotation = Quaternion.identity;
                tempRoot.transform.localScale = Vector3.one;

                StripNonVisualComponents(tempRoot);

                MeshRenderer coneMr = null;
                MeshRenderer trimMr = null;
                foreach (MeshRenderer mr in tempRoot.GetComponentsInChildren<MeshRenderer>(true))
                {
                    mr.shadowCastingMode = ShadowCastingMode.On;
                    mr.receiveShadows = true;

                    MeshFilter mf = mr.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null)
                    {
                        throw new InvalidOperationException($"SantaHat mesh child '{mr.name}' is missing MeshFilter/sharedMesh.");
                    }

                    if (string.Equals(mr.name, "SantaHat_Cone", StringComparison.Ordinal))
                    {
                        coneMr = mr;
                        mr.sharedMaterials = new[] { hatRedMat };
                    }
                    else if (string.Equals(mr.name, "SantaHat_Trim", StringComparison.Ordinal))
                    {
                        trimMr = mr;
                        mr.sharedMaterials = new[] { hatWhiteMat };
                    }
                    else
                    {
                        throw new InvalidOperationException(
                            $"Unexpected mesh child '{mr.name}' in '{SantaHatFbxPath}'. Expected 'SantaHat_Cone' and 'SantaHat_Trim'.");
                    }
                }

                if (coneMr == null || trimMr == null)
                {
                    throw new InvalidOperationException(
                        $"SantaHat FBX '{SantaHatFbxPath}' must contain both 'SantaHat_Cone' and 'SantaHat_Trim' child meshes.");
                }

                if (coneMr.sharedMaterial != hatRedMat || trimMr.sharedMaterial != hatWhiteMat)
                {
                    throw new InvalidOperationException("SantaHat material validation failed: Cone must be Red and Trim must be White.");
                }

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(tempRoot, SantaHatPrefabPath);
                if (saved == null)
                {
                    throw new InvalidOperationException($"Failed to save prefab at '{SantaHatPrefabPath}'.");
                }
                return saved;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tempRoot);
            }
        }

        private static GameObject BuildVisualOnlyPropPrefab(
            string fbxPath,
            string prefabPath,
            Material[] orderedSlotMaterials,
            ShadowCastingMode shadowCasting)
        {
            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbxAsset == null)
            {
                throw new InvalidOperationException($"Could not load FBX GameObject at '{fbxPath}'.");
            }

            GameObject tempRoot = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            try
            {
                PrefabUtility.UnpackPrefabInstance(tempRoot, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                tempRoot.name = Path.GetFileNameWithoutExtension(prefabPath);
                tempRoot.transform.position = Vector3.zero;
                tempRoot.transform.rotation = Quaternion.identity;
                tempRoot.transform.localScale = Vector3.one;

                StripNonVisualComponents(tempRoot);
                ApplyOrderedMaterials(tempRoot, orderedSlotMaterials, shadowCasting, fbxPath);

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(tempRoot, prefabPath);
                if (saved == null)
                {
                    throw new InvalidOperationException($"Failed to save prefab at '{prefabPath}'.");
                }
                return saved;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tempRoot);
            }
        }

        private static GameObject BuildThrowableGiftPrefab(
            string prefabPath,
            Material wrapMat,
            Material ribbonMat)
        {
            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ChristmasGiftFbxPath);
            if (fbxAsset == null)
            {
                throw new InvalidOperationException($"Could not load FBX GameObject at '{ChristmasGiftFbxPath}'.");
            }

            string prefabName = Path.GetFileNameWithoutExtension(prefabPath);
            var root = new GameObject(prefabName);
            root.layer = StagePhysicsLayers.StageProjectileLayer;

            try
            {
                GameObject intactVisual = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
                PrefabUtility.UnpackPrefabInstance(intactVisual, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                intactVisual.name = "IntactVisual";
                intactVisual.transform.SetParent(root.transform, false);
                intactVisual.transform.localPosition = Vector3.zero;
                intactVisual.transform.localRotation = Quaternion.identity;
                intactVisual.transform.localScale = Vector3.one;
                intactVisual.layer = StagePhysicsLayers.StageProjectileLayer;

                StripNonVisualComponents(intactVisual);
                ApplyOrderedMaterials(intactVisual, new[] { wrapMat, ribbonMat }, ShadowCastingMode.On, ChristmasGiftFbxPath);

                var col = root.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.center = new Vector3(0f, 0.24f, 0f);
                col.size = new Vector3(0.46f, 0.48f, 0.46f);

                var rb = root.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
                rb.mass = 1.0f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;

                var pool = new GameObject("DebrisPool");
                pool.transform.SetParent(root.transform, false);

                // 6 colored debris shards matching wrap & ribbon materials
                CreateDebrisShard("GiftWrapShard_0", pool.transform, new Vector3(-0.11f, 0.14f, -0.09f), new Vector3(12f, 22f, -15f), new Vector3(0.18f, 0.14f, 0.18f), wrapMat);
                CreateDebrisShard("GiftWrapShard_1", pool.transform, new Vector3(0.11f, 0.14f, 0.09f), new Vector3(-14f, -18f, 18f), new Vector3(0.18f, 0.14f, 0.18f), wrapMat);
                CreateDebrisShard("GiftLidShard_0", pool.transform, new Vector3(-0.10f, 0.36f, 0.08f), new Vector3(8f, 32f, -10f), new Vector3(0.22f, 0.06f, 0.22f), wrapMat);
                CreateDebrisShard("GiftLidShard_1", pool.transform, new Vector3(0.10f, 0.36f, -0.08f), new Vector3(-10f, -26f, 14f), new Vector3(0.22f, 0.06f, 0.22f), wrapMat);
                CreateDebrisShard("GiftRibbonShard_0", pool.transform, new Vector3(0f, 0.42f, 0.06f), new Vector3(18f, 40f, 12f), new Vector3(0.14f, 0.04f, 0.07f), ribbonMat);
                CreateDebrisShard("GiftRibbonShard_1", pool.transform, new Vector3(0.05f, 0.26f, -0.14f), new Vector3(-20f, -34f, -16f), new Vector3(0.07f, 0.16f, 0.04f), ribbonMat);

                var throwable = root.AddComponent<StageThrowableProp>();
                var so = new SerializedObject(throwable);
                so.FindProperty("interactionRadiusX").floatValue = 1.65f;
                so.FindProperty("maxZDistanceFromFightPlane").floatValue = 2.0f;
                so.FindProperty("fightPlaneZ").floatValue = 0f;
                so.FindProperty("promptLabel").stringValue = "PRESENTE!";
                so.FindProperty("damage").intValue = 80;
                so.FindProperty("chipDamage").intValue = 12;
                so.FindProperty("causesKnockdown").boolValue = true;
                so.FindProperty("breakOnFighterHit").boolValue = true;
                so.FindProperty("breakOnStageHit").boolValue = false;
                so.FindProperty("materialType").enumValueIndex = (int)StagePropMaterialType.Plastic;
                so.FindProperty("body").objectReferenceValue = rb;
                so.FindProperty("propCollider").objectReferenceValue = col;
                so.FindProperty("intactVisualRoot").objectReferenceValue = intactVisual;
                so.FindProperty("debrisPoolRoot").objectReferenceValue = pool.transform;
                so.ApplyModifiedPropertiesWithoutUndo();

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                if (saved == null)
                {
                    throw new InvalidOperationException($"Failed to save throwable gift prefab at '{prefabPath}'.");
                }
                return saved;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void StripNonVisualComponents(GameObject root)
        {
            foreach (Collider col in root.GetComponentsInChildren<Collider>(true))
            {
                UnityEngine.Object.DestroyImmediate(col);
            }
            foreach (Rigidbody rb in root.GetComponentsInChildren<Rigidbody>(true))
            {
                UnityEngine.Object.DestroyImmediate(rb);
            }
            foreach (Animator anim in root.GetComponentsInChildren<Animator>(true))
            {
                UnityEngine.Object.DestroyImmediate(anim);
            }
        }

        private static void ApplyOrderedMaterials(
            GameObject root,
            Material[] orderedSlotMaterials,
            ShadowCastingMode shadowCasting,
            string contextPath)
        {
            MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            if (renderers == null || renderers.Length == 0 || filters == null || filters.Length == 0)
            {
                throw new InvalidOperationException($"No MeshRenderer/MeshFilter found inside '{contextPath}'.");
            }

            foreach (MeshFilter mf in filters)
            {
                if (mf.sharedMesh == null)
                {
                    throw new InvalidOperationException($"Null sharedMesh inside '{contextPath}'.");
                }
                if (mf.sharedMesh.subMeshCount != orderedSlotMaterials.Length)
                {
                    throw new InvalidOperationException(
                        $"Expected {orderedSlotMaterials.Length} submeshes on '{contextPath}', found {mf.sharedMesh.subMeshCount}.");
                }
            }

            foreach (MeshRenderer mr in renderers)
            {
                var mats = new Material[orderedSlotMaterials.Length];
                Array.Copy(orderedSlotMaterials, mats, orderedSlotMaterials.Length);
                mr.sharedMaterials = mats;
                mr.shadowCastingMode = shadowCasting;
                mr.receiveShadows = true;
            }
        }

        private static void CreateDebrisShard(
            string name,
            Transform poolParent,
            Vector3 localPos,
            Vector3 localRot,
            Vector3 localScale,
            Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.layer = StagePhysicsLayers.StageDebrisLayer;
            go.transform.SetParent(poolParent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localRot);
            go.transform.localScale = localScale;

            if (mat != null)
            {
                go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }

            Rigidbody rb = go.AddComponent<Rigidbody>();
            rb.useGravity = true;
            rb.sleepThreshold = 0.08f;
            rb.linearDamping = 0.45f;
            rb.angularDamping = 0.65f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            var wind = go.AddComponent<StageWindAffectable>();
            wind.Configure(cd: 1.05f, areaM2: 0.09f, sensitivity: 0.90f, wakeThreshold: 4.8f, bodyOverride: rb);

            var frag = go.AddComponent<StageDebrisFragment>();
            frag.PersistUntilReset = true;
            frag.EnsureComponents();
            go.SetActive(false);
        }

        private static void EnsureFolderExists(string assetFolderPath)
        {
            if (string.IsNullOrEmpty(assetFolderPath))
            {
                return;
            }

            string normalized = assetFolderPath.Replace('\\', '/').TrimEnd('/');
            if (AssetDatabase.IsValidFolder(normalized))
            {
                return;
            }

            string[] parts = normalized.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
