using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace UnDFight.Editor
{
    /// <summary>
    /// Phase 23.2 idempotent Editor setup utility that attaches FighterSeasonalAccessory
    /// to all 8 fighter prefabs and calibrates santaHatLocalOffset, santaHatLocalEuler,
    /// and santaHatLocalScale on all 8 FighterData assets from real Head-local skull bounds
    /// without altering heightMeters, weightKg, fbxBakedHeightMeters, Visual.localScale, or MoveData.
    /// </summary>
    public static class ChristmasFightersSetupEditor
    {
        public static readonly string[] AllFighterNames =
        {
            "Jamal", "Tiago", "Jomps", "Rochard", "Isaac", "Enomoto", "Gabubu", "Inganeis"
        };

        private const float HatBrimInnerDiameterMeters = 0.210f;

        [MenuItem("UnDFight/Natal/Fase 23.2 - Configurar Gorros nos 8 Lutadores", false, 231)]
        public static void ApplyPhase23_2SetupMenu()
        {
            string summary = ApplyPhase23_2Setup();
            Debug.Log("[ChristmasFightersSetupEditor] " + summary);
        }

        public static string ApplyPhase23_2Setup()
        {
            GameObject santaHatPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChristmasAssetsSetupEditor.SantaHatPrefabPath);
            if (santaHatPrefab == null)
            {
                throw new InvalidOperationException(
                    $"Missing SantaHat prefab at '{ChristmasAssetsSetupEditor.SantaHatPrefabPath}'. Run Fase 23.1 setup first.");
            }

            var report = new StringBuilder();
            report.AppendLine("Fase 23.2 concluida — gorros calibrados nos 8 lutadores:");

            for (int i = 0; i < AllFighterNames.Length; i++)
            {
                string fighterName = AllFighterNames[i];
                string dataPath = $"Assets/UnDFight/Data/FighterData_{fighterName}.asset";
                string prefabPath = $"Assets/UnDFight/Prefabs/Fighter_{fighterName}.prefab";

                FighterData data = AssetDatabase.LoadAssetAtPath<FighterData>(dataPath);
                if (data == null)
                {
                    throw new InvalidOperationException($"Missing FighterData asset at '{dataPath}'.");
                }

                CalibrateFighterSantaHat(data, out Vector3 offset, out Vector3 euler, out float scale);
                data.santaHatLocalOffset = offset;
                data.santaHatLocalEuler = euler;
                data.santaHatLocalScale = scale;
                EditorUtility.SetDirty(data);

                ConfigureFighterPrefabAccessory(prefabPath, santaHatPrefab, data);

                report.AppendLine(
                    $"  - {fighterName}: offset=({offset.x:F3}, {offset.y:F3}, {offset.z:F3}), " +
                    $"euler=({euler.x:F1}, {euler.y:F1}, {euler.z:F1}), scale={scale:F3}, VisualScale={data.VisualScale:F4}");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            return report.ToString().TrimEnd();
        }

        private static void CalibrateFighterSantaHat(
            FighterData data,
            out Vector3 localOffset,
            out Vector3 localEuler,
            out float localScale)
        {
            if (data.prefab == null)
            {
                throw new InvalidOperationException($"FighterData '{data.fighterName}' has null prefab.");
            }

            GameObject tempInstance = UnityEngine.Object.Instantiate(data.prefab);
            try
            {
                // Disable FighterSeasonalAccessory during measurement so we only measure the fighter's own skull mesh.
                FighterSeasonalAccessory acc = tempInstance.GetComponent<FighterSeasonalAccessory>();
                if (acc != null)
                {
                    acc.enabled = false;
                }

                Animator anim = tempInstance.GetComponentInChildren<Animator>(true);
                if (anim == null || !anim.isHuman)
                {
                    throw new InvalidOperationException($"Fighter '{data.fighterName}' lacks a valid Humanoid Animator.");
                }

                anim.enabled = true;
                anim.applyRootMotion = false;
                anim.Update(0f);
                anim.SetInteger("State", 0);
                anim.Update(0.25f);

                Transform headBone = anim.GetBoneTransform(HumanBodyBones.Head);
                if (headBone == null)
                {
                    throw new InvalidOperationException($"Fighter '{data.fighterName}' could not resolve HumanBodyBones.Head.");
                }

                Transform visual = anim.transform;
                var headLocalPoints = new List<Vector3>(2048);
                float maxY = float.MinValue;

                foreach (SkinnedMeshRenderer smr in tempInstance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (smr.sharedMesh == null)
                    {
                        continue;
                    }

                    Mesh baked = new Mesh();
                    try
                    {
                        smr.BakeMesh(baked);
                        Vector3[] verts = baked.vertices;
                        BoneWeight[] weights = smr.sharedMesh.boneWeights;
                        Transform[] bones = smr.bones;

                        int headBoneIndex = -1;
                        for (int b = 0; b < bones.Length; b++)
                        {
                            if (bones[b] == headBone)
                            {
                                headBoneIndex = b;
                                break;
                            }
                        }

                        if (headBoneIndex < 0 || weights == null || weights.Length != verts.Length)
                        {
                            continue;
                        }

                        for (int v = 0; v < verts.Length; v++)
                        {
                            BoneWeight bw = weights[v];
                            float headWeight =
                                (bw.boneIndex0 == headBoneIndex ? bw.weight0 : 0f) +
                                (bw.boneIndex1 == headBoneIndex ? bw.weight1 : 0f) +
                                (bw.boneIndex2 == headBoneIndex ? bw.weight2 : 0f) +
                                (bw.boneIndex3 == headBoneIndex ? bw.weight3 : 0f);

                            if (headWeight < 0.50f)
                            {
                                continue;
                            }

                            Vector3 worldPos = smr.transform.TransformPoint(verts[v]);
                            // InverseTransformPoint maps into Head-local space, inherently discounting headBone.lossyScale / VisualScale.
                            Vector3 headLocal = headBone.InverseTransformPoint(worldPos);
                            headLocalPoints.Add(headLocal);
                            if (headLocal.y > maxY)
                            {
                                maxY = headLocal.y;
                            }
                        }
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(baked);
                    }
                }

                if (headLocalPoints.Count == 0 || maxY <= -100f)
                {
                    localOffset = new Vector3(0f, 0.14f, -0.01f);
                    localEuler = new Vector3(-8f, 0f, 0f);
                    localScale = 1.0f;
                    return;
                }

                // Measure upper skull/forehead band [maxY - 0.105, maxY - 0.030] in Head-local space
                // using inner percentiles (15%-85% for XZ width, 90% for crown Y) so voluminous afro/spiky
                // hair tips do not inflate hat scale or push the brim up like a floating tower.
                float bandLow = maxY - 0.105f;
                float bandHigh = maxY - 0.030f;
                var xs = new List<float>(headLocalPoints.Count);
                var zs = new List<float>(headLocalPoints.Count);
                var upperYs = new List<float>(headLocalPoints.Count);

                for (int i = 0; i < headLocalPoints.Count; i++)
                {
                    Vector3 p = headLocalPoints[i];
                    if (p.y >= maxY - 0.120f)
                    {
                        upperYs.Add(p.y);
                    }
                    if (p.y >= bandLow && p.y <= bandHigh)
                    {
                        xs.Add(p.x);
                        zs.Add(p.z);
                    }
                }

                xs.Sort();
                zs.Sort();
                upperYs.Sort();

                float centerX = xs.Count > 0 ? 0.5f * (Percentile(xs, 0.10f) + Percentile(xs, 0.90f)) : 0f;
                float centerZ = zs.Count > 0 ? 0.5f * (Percentile(zs, 0.10f) + Percentile(zs, 0.90f)) : 0f;
                float widthX = xs.Count > 0 ? (Percentile(xs, 0.90f) - Percentile(xs, 0.10f)) : HatBrimInnerDiameterMeters;
                float widthZ = zs.Count > 0 ? (Percentile(zs, 0.90f) - Percentile(zs, 0.10f)) : HatBrimInnerDiameterMeters;
                float crownY = upperYs.Count > 0 ? Percentile(upperYs, 0.90f) : maxY;

                // effectiveDiameter is already in Head-local meters (InverseTransformPoint discounted headBone.lossyScale).
                // Clamp to a realistic [0.90, 1.08] range so thick hair never inflates the hat into a tower.
                float effectiveDiameter = 0.5f * (widthX + widthZ);
                localScale = Mathf.Clamp(effectiveDiameter / HatBrimInnerDiameterMeters, 0.90f, 1.08f);

                // Keep hat practically upright relative to the top of the head (0 deg tilt; 180 deg yaw aligns local orientation)
                Vector3 headFwdInVisual = visual.InverseTransformDirection(headBone.forward);
                bool headPlusZIsFront = headFwdInVisual.z >= 0f;

                float yaw = headPlusZIsFront ? 0f : 180f;
                localEuler = new Vector3(0f, yaw, 0f);
                localOffset = new Vector3(
                    centerX,
                    crownY - 0.056f * localScale,
                    centerZ);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tempInstance);
            }
        }

        private static float Percentile(List<float> sorted, float t)
        {
            if (sorted == null || sorted.Count == 0) return 0f;
            int idx = Mathf.Clamp(Mathf.RoundToInt((sorted.Count - 1) * t), 0, sorted.Count - 1);
            return sorted[idx];
        }

        private static void ConfigureFighterPrefabAccessory(string prefabPath, GameObject santaHatPrefab, FighterData data)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null)
            {
                throw new InvalidOperationException($"Failed to load fighter prefab at '{prefabPath}'.");
            }

            try
            {
                // Ensure no baked Seasonal_SantaHat instance lingers inside the prefab asset
                Transform[] allTransforms = root.GetComponentsInChildren<Transform>(true);
                for (int i = allTransforms.Length - 1; i >= 0; i--)
                {
                    Transform t = allTransforms[i];
                    if (t != null && string.Equals(t.name, FighterSeasonalAccessory.HatInstanceName, StringComparison.Ordinal))
                    {
                        UnityEngine.Object.DestroyImmediate(t.gameObject);
                    }
                }

                Animator anim = root.GetComponentInChildren<Animator>(true);
                FighterSeasonalAccessory acc = root.GetComponent<FighterSeasonalAccessory>();
                if (acc == null)
                {
                    acc = root.AddComponent<FighterSeasonalAccessory>();
                }

                var so = new SerializedObject(acc);
                so.FindProperty("santaHatPrefab").objectReferenceValue = santaHatPrefab;
                so.FindProperty("fighterData").objectReferenceValue = data;
                so.FindProperty("targetAnimator").objectReferenceValue = anim;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
