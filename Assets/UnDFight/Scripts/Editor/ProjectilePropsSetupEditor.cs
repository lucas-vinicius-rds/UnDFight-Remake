using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnDFight.Editor
{
    /// <summary>
    /// Phase 18.4 Editor utility: configures ModelImporters, creates clean URP/Lit materials
    /// and zero-collider 3D projectile prefabs for Doritos, StackOfMoney, Mango, and SushiRoll,
    /// wires projectile visuals onto Jomps/Enomoto/Inganeis specials, and creates Tiago's
    /// separate RangedSpecial ("Arremesso de Doritos") plus AC_Fighter.controller transition.
    /// </summary>
    public static class ProjectilePropsSetupEditor
    {
        public const string PropsArtRoot = "Assets/UnDFight/Art/Props/Projectiles";
        public const string PrefabsRoot = "Assets/UnDFight/Prefabs/Projectiles";
        private const string BaseControllerPath = "Assets/UnDFight/Art/Animations/AC_Fighter.controller";

        public const string DoritosPrefabPath = PrefabsRoot + "/Prefab_Projectile_Doritos.prefab";
        public const string StackOfMoneyPrefabPath = PrefabsRoot + "/Prefab_Projectile_StackOfMoney.prefab";
        public const string MangoPrefabPath = PrefabsRoot + "/Prefab_Projectile_Mango.prefab";
        public const string SushiRollPrefabPath = PrefabsRoot + "/Prefab_Projectile_SushiRoll.prefab";

        private const string JompsSpecialPath = "Assets/UnDFight/Data/Moves/Jomps/MoveData_Jomps_Special.asset";
        private const string EnomotoSpecialPath = "Assets/UnDFight/Data/Moves/Enomoto/MoveData_Enomoto_Special.asset";
        private const string InganeisSpecialPath = "Assets/UnDFight/Data/Moves/Inganeis/MoveData_Inganeis_Special.asset";
        private const string TiagoDataPath = "Assets/UnDFight/Data/FighterData_Tiago.asset";
        public const string TiagoRangedSpecialPath = "Assets/UnDFight/Data/Moves/Tiago/MoveData_Tiago_RangedSpecial.asset";

        [MenuItem("UnDFight/Setup Fase 18.4 - Props 3D de Projéteis & RangedSpecial do Tiago")]
        public static void ApplyPhase18_4SetupMenu()
        {
            string summary = ApplyPhase18_4Setup();
            Debug.Log("[ProjectilePropsSetupEditor] " + summary);
        }

        public static string ApplyPhase18_4Setup()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            EnsureFolderExists(PrefabsRoot);

            GameObject doritosPrefab = SetupProjectileProp("Doritos", DoritosPrefabPath);
            GameObject moneyPrefab = SetupProjectileProp("StackOfMoney", StackOfMoneyPrefabPath);
            GameObject mangoPrefab = SetupProjectileProp("Mango", MangoPrefabPath);
            GameObject sushiPrefab = SetupProjectileProp("SushiRoll", SushiRollPrefabPath);

            // Bind 3D props onto existing projectile specials
            ConfigureMoveProjectileVisual(JompsSpecialPath, mangoPrefab, 1.0f, new Vector3(40f, 160f, -240f));
            ConfigureMoveProjectileVisual(EnomotoSpecialPath, sushiPrefab, 1.0f, new Vector3(30f, 140f, -220f));
            ConfigureMoveProjectileVisual(InganeisSpecialPath, moneyPrefab, 1.0f, new Vector3(25f, 130f, -210f));

            // Create / update Tiago's separate RangedSpecial ("Arremesso de Doritos") without touching his Special ("Sequência de Rua")
            ConfigureTiagoRangedSpecial(doritosPrefab);

            // Ensure AC_Fighter.controller maps AttackType.RangedSpecial -> Throw (25 frames @ 60 fps)
            FighterArchetypeSetupEditor.EnsureAttackExitTransitions(BaseControllerPath);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return "Phase 18.4 complete: 4 URP/Lit projectile prefabs (Doritos, StackOfMoney, Mango, SushiRoll) created, " +
                   "Jomps/Enomoto/Inganeis specials updated, Tiago RangedSpecial ('Arremesso de Doritos') wired, and AC_Fighter updated.";
        }

        private static GameObject SetupProjectileProp(string propName, string prefabPath)
        {
            string propFolder = $"{PropsArtRoot}/{propName}";
            string fbxPath = $"{propFolder}/Prop_{propName}.fbx";
            string texFolder = $"{propFolder}/Textures";
            string matPath = $"{propFolder}/Mat_{propName}.mat";

            if (!File.Exists(fbxPath))
            {
                throw new InvalidOperationException($"Missing exported prop FBX at {fbxPath}. Run Tools/blender/prop_pipeline.py first.");
            }

            // 1. Configure ModelImporter cleanly
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            }
            if (importer == null)
            {
                throw new InvalidOperationException($"ModelImporter not found for {fbxPath}");
            }

            bool importerChanged = false;
            if (importer.animationType != ModelImporterAnimationType.None)
            {
                importer.animationType = ModelImporterAnimationType.None;
                importerChanged = true;
            }
            if (importer.importAnimation)
            {
                importer.importAnimation = false;
                importerChanged = true;
            }
            if (importer.importCameras)
            {
                importer.importCameras = false;
                importerChanged = true;
            }
            if (importer.importLights)
            {
                importer.importLights = false;
                importerChanged = true;
            }
            if (importer.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importerChanged = true;
            }
            if (importer.addCollider)
            {
                importer.addCollider = false;
                importerChanged = true;
            }
            if (importerChanged)
            {
                importer.SaveAndReimport();
            }

            // 2. Create / update clean URP/Lit material
            Material mat = CreateOrUpdatePropUrpMaterial(propName, matPath, texFolder);

            // 3. Build / update clean zero-collider Prefab
            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbxAsset == null)
            {
                throw new InvalidOperationException($"Could not load FBX GameObject at {fbxPath}");
            }

            GameObject tempRoot = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            try
            {
                PrefabUtility.UnpackPrefabInstance(tempRoot, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                tempRoot.name = Path.GetFileNameWithoutExtension(prefabPath);
                tempRoot.transform.position = Vector3.zero;
                tempRoot.transform.rotation = Quaternion.identity;
                tempRoot.transform.localScale = Vector3.one;

                // Strip any Collider, Rigidbody, Animator, Light, Camera
                foreach (Collider col in tempRoot.GetComponentsInChildren<Collider>(true))
                {
                    UnityEngine.Object.DestroyImmediate(col);
                }
                foreach (Rigidbody rb in tempRoot.GetComponentsInChildren<Rigidbody>(true))
                {
                    UnityEngine.Object.DestroyImmediate(rb);
                }
                foreach (Animator anim in tempRoot.GetComponentsInChildren<Animator>(true))
                {
                    UnityEngine.Object.DestroyImmediate(anim);
                }

                MeshRenderer[] renderers = tempRoot.GetComponentsInChildren<MeshRenderer>(true);
                if (renderers == null || renderers.Length == 0)
                {
                    throw new InvalidOperationException($"No MeshRenderer found inside {fbxPath}");
                }

                foreach (MeshRenderer mr in renderers)
                {
                    int slotCount = Mathf.Max(1, mr.sharedMaterials != null ? mr.sharedMaterials.Length : 1);
                    Material[] mats = new Material[slotCount];
                    for (int i = 0; i < slotCount; i++)
                    {
                        mats[i] = mat;
                    }
                    mr.sharedMaterials = mats;
                    mr.shadowCastingMode = ShadowCastingMode.On;
                    mr.receiveShadows = true;
                }

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(tempRoot, prefabPath);
                if (saved == null)
                {
                    throw new InvalidOperationException($"Failed to save projectile prefab at {prefabPath}");
                }
                return saved;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tempRoot);
            }
        }

        private static Material CreateOrUpdatePropUrpMaterial(string propName, string matPath, string texFolder)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                throw new InvalidOperationException("Universal Render Pipeline/Lit shader not found.");
            }

            string baseColorPath = $"{texFolder}/{propName}_BaseColor.png";
            string normalPath = $"{texFolder}/{propName}_Normal.png";

            if (File.Exists(normalPath))
            {
                var normImp = AssetImporter.GetAtPath(normalPath) as TextureImporter;
                if (normImp != null && normImp.textureType != TextureImporterType.NormalMap)
                {
                    normImp.textureType = TextureImporterType.NormalMap;
                    normImp.SaveAndReimport();
                }
            }

            Texture2D baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(baseColorPath);
            if (baseTex == null)
            {
                throw new InvalidOperationException($"Missing BaseColor texture at {baseColorPath}");
            }
            Texture2D normalTex = File.Exists(normalPath) ? AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath) : null;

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

            mat.SetColor("_BaseColor", Color.white);
            mat.SetColor("_Color", Color.white);
            mat.SetTexture("_BaseMap", baseTex);
            mat.SetTexture("_MainTex", baseTex);

            if (normalTex != null)
            {
                mat.SetTexture("_BumpMap", normalTex);
                mat.SetFloat("_BumpScale", 1.0f);
                mat.EnableKeyword("_NORMALMAP");
            }
            else
            {
                mat.SetTexture("_BumpMap", null);
                mat.DisableKeyword("_NORMALMAP");
            }

            mat.SetTexture("_MetallicGlossMap", null);
            mat.DisableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetFloat("_Metallic", 0.0f);
            mat.SetFloat("_Smoothness", 0.28f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ConfigureMoveProjectileVisual(
            string moveAssetPath,
            GameObject prefab,
            float scale,
            Vector3 spinDegreesPerSec)
        {
            MoveData move = AssetDatabase.LoadAssetAtPath<MoveData>(moveAssetPath);
            if (move == null)
            {
                throw new InvalidOperationException($"Missing MoveData asset at {moveAssetPath}");
            }

            move.projectileVisualPrefab = prefab;
            move.projectileVisualScale = Mathf.Max(0.1f, scale);
            move.projectileSpinDegreesPerSec = spinDegreesPerSec;
            EditorUtility.SetDirty(move);
        }

        private static void ConfigureTiagoRangedSpecial(GameObject doritosPrefab)
        {
            FighterData tiagoData = AssetDatabase.LoadAssetAtPath<FighterData>(TiagoDataPath);
            if (tiagoData == null)
            {
                throw new InvalidOperationException($"Missing FighterData_Tiago at {TiagoDataPath}");
            }

            EnsureFolderExists(Path.GetDirectoryName(TiagoRangedSpecialPath)?.Replace('\\', '/'));

            MoveData move = AssetDatabase.LoadAssetAtPath<MoveData>(TiagoRangedSpecialPath);
            if (move == null)
            {
                move = ScriptableObject.CreateInstance<MoveData>();
                AssetDatabase.CreateAsset(move, TiagoRangedSpecialPath);
            }

            move.Configure(
                nameValue: "Arremesso de Doritos",
                type: AttackType.RangedSpecial,
                startup: 9,
                active: 4,
                recovery: 12,
                dmg: 105,
                hitstun: 18,
                blockstun: 13,
                hitstop: 7,
                kb: 2.6f,
                height: HitHeight.Mid,
                knockdown: false,
                centerOffset: new Vector2(0.75f, 1.18f),
                size: new Vector2(0.54f, 0.46f),
                chip: 16,
                lungeSpeedValue: 0f,
                isThrowValue: false,
                airOnlyValue: false);

            move.specialMechanic = SpecialMechanicType.ProjectileShot;
            move.isExMove = true;
            move.superCost = 50;
            move.superFreezeTicks = 0;
            move.spawnsProjectile = true;
            move.projectileSpeed = 8.8f;
            move.projectileLifetimeTicks = 60;
            move.projectileSpawnOffset = new Vector2(0.75f, 1.18f);
            move.projectileHitboxSize = new Vector2(0.54f, 0.46f);
            move.projectileVisualPrefab = doritosPrefab;
            move.projectileVisualScale = 1.0f;
            move.projectileSpinDegreesPerSec = new Vector3(35f, 150f, -230f);

            EditorUtility.SetDirty(move);

            tiagoData.rangedSpecialMove = move;
            EditorUtility.SetDirty(tiagoData);
        }

        private static void EnsureFolderExists(string assetFolderPath)
        {
            if (string.IsNullOrEmpty(assetFolderPath) || AssetDatabase.IsValidFolder(assetFolderPath))
            {
                return;
            }

            string[] parts = assetFolderPath.Split('/');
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
