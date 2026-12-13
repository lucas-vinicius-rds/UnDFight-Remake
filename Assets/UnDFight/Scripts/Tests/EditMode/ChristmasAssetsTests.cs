using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnDFight.Editor;
using UnityEditor;
using UnityEngine;

namespace UnDFight.Tests
{
    /// <summary>
    /// Phase 23.1 Edit Mode tests verifying the Blender-generated Christmas FBXs,
    /// persisted URP/Lit materials, visual-only hat/tree prefabs, and throwable gift
    /// prefabs with StageThrowableProp + colored StageDebrisFragment pools.
    /// </summary>
    public class ChristmasAssetsTests
    {
        private readonly List<Object> _createdObjects = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();
        }

        [Test]
        public void Phase23_1_ChristmasFbxAssets_ExistWithValidImportSettingsTrianglesUVsAndBounds()
        {
            VerifyFbx(
                ChristmasAssetsSetupEditor.SantaHatFbxPath,
                maxTris: 1500,
                expectedSubmeshes: 2);
            VerifyFbx(
                ChristmasAssetsSetupEditor.ChristmasTreeFbxPath,
                maxTris: 4500,
                expectedSubmeshes: 6);
            VerifyFbx(
                ChristmasAssetsSetupEditor.ChristmasGiftFbxPath,
                maxTris: 1200,
                expectedSubmeshes: 2);

            Mesh treeMesh = AssetDatabase.LoadAssetAtPath<GameObject>(ChristmasAssetsSetupEditor.ChristmasTreeFbxPath)
                .GetComponentInChildren<MeshFilter>(true).sharedMesh;
            Assert.AreEqual(0f, treeMesh.bounds.min.y, 0.02f, "Prop_ChristmasTree pivot must be at trunk base (y = 0).");
            Assert.That(treeMesh.bounds.size.y, Is.InRange(3.20f, 3.60f), "Prop_ChristmasTree height should be ~3.4 m.");

            Mesh giftMesh = AssetDatabase.LoadAssetAtPath<GameObject>(ChristmasAssetsSetupEditor.ChristmasGiftFbxPath)
                .GetComponentInChildren<MeshFilter>(true).sharedMesh;
            Assert.AreEqual(0f, giftMesh.bounds.min.y, 0.02f, "Prop_ChristmasGift pivot must be at base (y = 0).");
            Assert.That(giftMesh.bounds.size.x, Is.InRange(0.40f, 0.48f), "Prop_ChristmasGift width should be ~0.44 m.");
            Assert.That(giftMesh.bounds.size.z, Is.InRange(0.40f, 0.48f), "Prop_ChristmasGift depth should be ~0.44 m.");

            Bounds hatBounds = ComputeCombinedMeshBounds(
                AssetDatabase.LoadAssetAtPath<GameObject>(ChristmasAssetsSetupEditor.SantaHatFbxPath));
            Assert.That(hatBounds.size.y, Is.InRange(0.20f, 0.28f), "Prop_SantaHat Y height should be compact (~0.24 m).");
            Assert.That(hatBounds.size.x, Is.InRange(0.21f, 0.28f), "Prop_SantaHat head-fit X width should be ~0.25 m.");
            Assert.That(hatBounds.size.z, Is.InRange(0.21f, 0.28f), "Prop_SantaHat head-fit Z width should be ~0.25 m.");
        }

        [Test]
        public void Phase23_1_ChristmasMaterials_ArePersistedUrpLitAssetsWithoutBrokenShaders()
        {
            string[] allMaterialPaths =
            {
                ChristmasAssetsSetupEditor.MatSantaHatRedPath,
                ChristmasAssetsSetupEditor.MatSantaHatWhitePath,
                ChristmasAssetsSetupEditor.MatTreeTrunkPath,
                ChristmasAssetsSetupEditor.MatTreeFoliagePath,
                ChristmasAssetsSetupEditor.MatTreeOrnamentRedPath,
                ChristmasAssetsSetupEditor.MatTreeOrnamentGoldPath,
                ChristmasAssetsSetupEditor.MatTreeOrnamentBluePath,
                ChristmasAssetsSetupEditor.MatTreeStarGlowPath,
                ChristmasAssetsSetupEditor.MatGiftWrapRedPath,
                ChristmasAssetsSetupEditor.MatGiftRibbonGoldPath,
                ChristmasAssetsSetupEditor.MatGiftWrapGreenPath,
                ChristmasAssetsSetupEditor.MatGiftRibbonRedPath,
                ChristmasAssetsSetupEditor.MatGiftWrapBluePath,
                ChristmasAssetsSetupEditor.MatGiftRibbonSilverPath,
                ChristmasAssetsSetupEditor.MatChristmasLightRedPath,
                ChristmasAssetsSetupEditor.MatChristmasLightGreenPath,
                ChristmasAssetsSetupEditor.MatChristmasLightGoldPath,
                ChristmasAssetsSetupEditor.MatChristmasLightBluePath,
                ChristmasAssetsSetupEditor.MatChristmasWirePath,
                ChristmasAssetsSetupEditor.MatSnowPilePath
            };

            foreach (string path in allMaterialPaths)
            {
                Assert.IsTrue(File.Exists(Path.GetFullPath(path)), $"Missing persisted material file: {path}");
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                Assert.IsNotNull(mat, $"Failed to load Material at {path}");
                Assert.IsNotNull(mat.shader, $"Material shader is null on {path}");
                Assert.AreNotEqual("Hidden/InternalErrorShader", mat.shader.name, $"Error shader on {path}");
                Assert.AreEqual("Universal Render Pipeline/Lit", mat.shader.name, $"Expected URP/Lit shader on {path}");
            }

            string[] emissivePaths =
            {
                ChristmasAssetsSetupEditor.MatTreeStarGlowPath,
                ChristmasAssetsSetupEditor.MatChristmasLightRedPath,
                ChristmasAssetsSetupEditor.MatChristmasLightGreenPath,
                ChristmasAssetsSetupEditor.MatChristmasLightGoldPath,
                ChristmasAssetsSetupEditor.MatChristmasLightBluePath
            };
            foreach (string path in emissivePaths)
            {
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                Assert.IsTrue(mat.IsKeywordEnabled("_EMISSION"), $"Expected _EMISSION enabled on {path}");
                Assert.Greater(mat.GetColor("_EmissionColor").maxColorComponent, 0.5f,
                    $"Expected bright _EmissionColor on {path}");
            }

            Material blueWrap = AssetDatabase.LoadAssetAtPath<Material>(ChristmasAssetsSetupEditor.MatGiftWrapBluePath);
            Color baseCol = blueWrap.GetColor("_BaseColor");
            Assert.AreEqual(30f / 255f, baseCol.r, 0.02f);
            Assert.AreEqual(86f / 255f, baseCol.g, 0.02f);
            Assert.AreEqual(153f / 255f, baseCol.b, 0.02f);
        }

        [Test]
        public void Phase23_1_VisualChristmasPrefabs_HavePersistedMaterialsAndZeroPhysics()
        {
            GameObject santaHatPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChristmasAssetsSetupEditor.SantaHatPrefabPath);
            Assert.IsNotNull(santaHatPrefab);
            Assert.AreEqual(0, santaHatPrefab.GetComponentsInChildren<Collider>(true).Length,
                "Prefab_Christmas_SantaHat must have ZERO Colliders.");
            Assert.AreEqual(0, santaHatPrefab.GetComponentsInChildren<Rigidbody>(true).Length,
                "Prefab_Christmas_SantaHat must have ZERO Rigidbodies.");

            Material expectedRed = AssetDatabase.LoadAssetAtPath<Material>(ChristmasAssetsSetupEditor.MatSantaHatRedPath);
            Material expectedWhite = AssetDatabase.LoadAssetAtPath<Material>(ChristmasAssetsSetupEditor.MatSantaHatWhitePath);
            Transform coneTr = santaHatPrefab.transform.Find("SantaHat_Cone");
            Transform trimTr = santaHatPrefab.transform.Find("SantaHat_Trim");
            Assert.IsNotNull(coneTr, "Prefab_Christmas_SantaHat must contain child 'SantaHat_Cone'.");
            Assert.IsNotNull(trimTr, "Prefab_Christmas_SantaHat must contain child 'SantaHat_Trim'.");

            MeshRenderer coneMr = coneTr.GetComponent<MeshRenderer>();
            MeshRenderer trimMr = trimTr.GetComponent<MeshRenderer>();
            Assert.IsNotNull(coneMr);
            Assert.IsNotNull(trimMr);
            Assert.AreSame(expectedRed, coneMr.sharedMaterial, "SantaHat_Cone must use Mat_SantaHat_Red.");
            Assert.AreSame(expectedWhite, trimMr.sharedMaterial, "SantaHat_Trim (brim + pompom) must use Mat_SantaHat_White.");

            VerifyVisualOnlyPrefab(
                ChristmasAssetsSetupEditor.ChristmasTreePrefabPath,
                new[]
                {
                    ChristmasAssetsSetupEditor.MatTreeTrunkPath,
                    ChristmasAssetsSetupEditor.MatTreeFoliagePath,
                    ChristmasAssetsSetupEditor.MatTreeOrnamentRedPath,
                    ChristmasAssetsSetupEditor.MatTreeOrnamentGoldPath,
                    ChristmasAssetsSetupEditor.MatTreeOrnamentBluePath,
                    ChristmasAssetsSetupEditor.MatTreeStarGlowPath
                });
        }

        [Test]
        public void Phase23_1_ThrowableGiftPrefabs_HaveValidStageThrowablePropAndColoredDebris()
        {
            VerifyThrowableGiftPrefab(
                ChristmasAssetsSetupEditor.ThrowableGiftRedPrefabPath,
                ChristmasAssetsSetupEditor.MatGiftWrapRedPath,
                ChristmasAssetsSetupEditor.MatGiftRibbonGoldPath);

            VerifyThrowableGiftPrefab(
                ChristmasAssetsSetupEditor.ThrowableGiftGreenPrefabPath,
                ChristmasAssetsSetupEditor.MatGiftWrapGreenPath,
                ChristmasAssetsSetupEditor.MatGiftRibbonRedPath);

            VerifyThrowableGiftPrefab(
                ChristmasAssetsSetupEditor.ThrowableGiftBluePrefabPath,
                ChristmasAssetsSetupEditor.MatGiftWrapBluePath,
                ChristmasAssetsSetupEditor.MatGiftRibbonSilverPath);

            // Runtime initialization check on an instantiated gift prefab
            GameObject bluePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChristmasAssetsSetupEditor.ThrowableGiftBluePrefabPath);
            GameObject instance = Object.Instantiate(bluePrefab, new Vector3(-2.5f, 0f, 1.2f), Quaternion.identity);
            _createdObjects.Add(instance);

            StageThrowableProp prop = instance.GetComponent<StageThrowableProp>();
            Assert.IsNotNull(prop);
            prop.InitializeIfNeeded();
            Assert.IsTrue(prop.IsAvailableForInteraction);
            Assert.AreEqual("PRESENTE!", prop.PromptLabel);
            Assert.AreEqual(80, prop.Damage);
            Assert.IsTrue(prop.CausesKnockdown);
            Assert.AreEqual(6, prop.Fragments.Count);
        }

        private static void VerifyFbx(string fbxPath, int maxTris, int expectedSubmeshes)
        {
            Assert.IsTrue(File.Exists(Path.GetFullPath(fbxPath)), $"Missing FBX on disk: {fbxPath}");

            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            Assert.IsNotNull(importer, $"Missing ModelImporter for {fbxPath}");
            Assert.AreEqual(ModelImporterAnimationType.None, importer.animationType);
            Assert.IsFalse(importer.importAnimation);
            Assert.IsFalse(importer.addCollider);
            Assert.AreEqual(1.0f, importer.globalScale, 1e-4f);

            GameObject fbxGo = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            Assert.IsNotNull(fbxGo, $"Failed to load FBX GameObject: {fbxPath}");

            MeshFilter[] filters = fbxGo.GetComponentsInChildren<MeshFilter>(true);
            Assert.GreaterOrEqual(filters.Length, 1, $"Missing MeshFilter in {fbxPath}");

            int totalTris = 0;
            int totalSubmeshes = 0;
            foreach (MeshFilter mf in filters)
            {
                Assert.IsNotNull(mf.sharedMesh, $"Missing sharedMesh in {fbxPath}");
                totalSubmeshes += mf.sharedMesh.subMeshCount;
                int tris = mf.sharedMesh.triangles.Length / 3;
                Assert.Greater(tris, 0, $"Empty mesh in {fbxPath}");
                totalTris += tris;
                Assert.Greater(mf.sharedMesh.uv.Length, 0, $"Missing UVs in {fbxPath}");
                Assert.Greater(mf.sharedMesh.normals.Length, 0, $"Missing normals in {fbxPath}");
            }

            Assert.AreEqual(expectedSubmeshes, totalSubmeshes, $"Unexpected total submesh count in {fbxPath}");
            Assert.LessOrEqual(totalTris, maxTris, $"Triangle budget exceeded in {fbxPath}: {totalTris} > {maxTris}");
        }

        private static Bounds ComputeCombinedMeshBounds(GameObject root)
        {
            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            Bounds combined = filters[0].sharedMesh.bounds;
            for (int i = 1; i < filters.Length; i++)
            {
                combined.Encapsulate(filters[i].sharedMesh.bounds);
            }
            return combined;
        }

        private static void VerifyVisualOnlyPrefab(string prefabPath, string[] expectedMaterialPaths)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.IsNotNull(prefab, $"Missing prefab at {prefabPath}");
            Assert.AreEqual(0, prefab.GetComponentsInChildren<Collider>(true).Length,
                $"Visual prefab {prefabPath} must have ZERO Colliders.");
            Assert.AreEqual(0, prefab.GetComponentsInChildren<Rigidbody>(true).Length,
                $"Visual prefab {prefabPath} must have ZERO Rigidbodies.");

            MeshRenderer mr = prefab.GetComponentInChildren<MeshRenderer>(true);
            Assert.IsNotNull(mr, $"Missing MeshRenderer in {prefabPath}");
            Assert.AreEqual(expectedMaterialPaths.Length, mr.sharedMaterials.Length,
                $"Material slot count mismatch in {prefabPath}");

            for (int i = 0; i < expectedMaterialPaths.Length; i++)
            {
                Material expected = AssetDatabase.LoadAssetAtPath<Material>(expectedMaterialPaths[i]);
                Assert.AreSame(expected, mr.sharedMaterials[i],
                    $"Material slot {i} mismatch on {prefabPath}");
            }
        }

        private static void VerifyThrowableGiftPrefab(string prefabPath, string expectedWrapMatPath, string expectedRibbonMatPath)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.IsNotNull(prefab, $"Missing throwable gift prefab at {prefabPath}");
            Assert.AreEqual(StagePhysicsLayers.StageProjectileLayer, prefab.layer,
                $"Root layer must be StageProjectile on {prefabPath}");

            Rigidbody rb = prefab.GetComponent<Rigidbody>();
            Assert.IsNotNull(rb, $"Missing root Rigidbody on {prefabPath}");
            Assert.IsTrue(rb.isKinematic);
            Assert.IsFalse(rb.useGravity);

            BoxCollider box = prefab.GetComponent<BoxCollider>();
            Assert.IsNotNull(box, $"Missing root BoxCollider on {prefabPath}");
            Assert.IsTrue(box.isTrigger);

            Transform intactTr = prefab.transform.Find("IntactVisual");
            Assert.IsNotNull(intactTr, $"Missing IntactVisual child on {prefabPath}");
            Assert.AreEqual(0, intactTr.GetComponentsInChildren<Collider>(true).Length);
            Assert.AreEqual(0, intactTr.GetComponentsInChildren<Rigidbody>(true).Length);

            MeshRenderer intactMr = intactTr.GetComponentInChildren<MeshRenderer>(true);
            Assert.IsNotNull(intactMr);
            Assert.AreEqual(2, intactMr.sharedMaterials.Length);
            Material wrapMat = AssetDatabase.LoadAssetAtPath<Material>(expectedWrapMatPath);
            Material ribbonMat = AssetDatabase.LoadAssetAtPath<Material>(expectedRibbonMatPath);
            Assert.AreSame(wrapMat, intactMr.sharedMaterials[0], $"Wrap material mismatch on {prefabPath}");
            Assert.AreSame(ribbonMat, intactMr.sharedMaterials[1], $"Ribbon material mismatch on {prefabPath}");

            StageThrowableProp prop = prefab.GetComponent<StageThrowableProp>();
            Assert.IsNotNull(prop, $"Missing StageThrowableProp on {prefabPath}");
            Assert.AreEqual("PRESENTE!", prop.PromptLabel);
            Assert.AreEqual(80, prop.Damage);
            Assert.IsTrue(prop.CausesKnockdown);
            Assert.AreEqual(StagePropMaterialType.Plastic, prop.MaterialType);

            var so = new SerializedObject(prop);
            Assert.AreEqual(12, so.FindProperty("chipDamage").intValue);
            Assert.IsTrue(so.FindProperty("breakOnFighterHit").boolValue);
            Assert.IsFalse(so.FindProperty("breakOnStageHit").boolValue);
            Assert.AreSame(rb, so.FindProperty("body").objectReferenceValue);
            Assert.AreSame(box, so.FindProperty("propCollider").objectReferenceValue);
            Assert.AreSame(intactTr.gameObject, so.FindProperty("intactVisualRoot").objectReferenceValue);

            Transform debrisPool = prefab.transform.Find("DebrisPool");
            Assert.IsNotNull(debrisPool, $"Missing DebrisPool on {prefabPath}");
            Assert.AreSame(debrisPool, so.FindProperty("debrisPoolRoot").objectReferenceValue);

            StageDebrisFragment[] shards = debrisPool.GetComponentsInChildren<StageDebrisFragment>(true);
            Assert.AreEqual(6, shards.Length, $"Expected 6 debris fragments on {prefabPath}");
            foreach (StageDebrisFragment shard in shards)
            {
                Assert.IsFalse(shard.gameObject.activeSelf, "Pooled debris shards must start inactive.");
                Assert.AreEqual(StagePhysicsLayers.StageDebrisLayer, shard.gameObject.layer);
                Assert.IsNotNull(shard.GetComponent<Rigidbody>());
                Assert.IsNotNull(shard.GetComponent<StageWindAffectable>());
                Material shardMat = shard.GetComponent<MeshRenderer>().sharedMaterial;
                Assert.IsTrue(shardMat == wrapMat || shardMat == ribbonMat,
                    $"Debris shard material should match gift wrap or ribbon on {prefabPath}");
            }
        }
    }
}
