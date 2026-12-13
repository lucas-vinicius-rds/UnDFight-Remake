using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace UnDFight
{
    /// <summary>
    /// Attaches seasonal cosmetics (Christmas Santa Hat) onto a Humanoid fighter's Head bone.
    /// Operates independently of FighterController.enabled so it works in live combat,
    /// CharacterSelect 3D previews, and Mixamo victory dances, reacting live to SeasonalThemeManager.
    /// </summary>
    [DisallowMultipleComponent]
    public class FighterSeasonalAccessory : MonoBehaviour
    {
        public const string DefaultSantaHatPrefabPath = "Assets/UnDFight/Prefabs/Christmas/Prefab_Christmas_SantaHat.prefab";
        public const string HatInstanceName = "Seasonal_SantaHat";

        [SerializeField] private GameObject santaHatPrefab;
        [SerializeField] private FighterData fighterData;
        [SerializeField] private Animator targetAnimator;

        private GameObject _hatInstance;
        private bool _subscribed;

        public GameObject SantaHatPrefab => santaHatPrefab;
        public GameObject HatInstance => _hatInstance;

        private void OnEnable()
        {
            SubscribeThemeEvent();
            RefreshAttachment();
        }

        private void Start()
        {
            SubscribeThemeEvent();
            RefreshAttachment();
        }

        private void OnDisable()
        {
            UnsubscribeThemeEvent();
        }

        private void OnDestroy()
        {
            UnsubscribeThemeEvent();
            DestroyHatInstance();
        }

        public void ConfigureReferences(GameObject hatPrefab, FighterData data, Animator animator)
        {
            santaHatPrefab = hatPrefab;
            fighterData = data;
            targetAnimator = animator;
        }

        public Transform ResolveHeadBone()
        {
            Animator anim = ResolveAnimator();
            if (anim != null && anim.isHuman)
            {
                Transform humanHead = anim.GetBoneTransform(HumanBodyBones.Head);
                if (humanHead != null)
                {
                    return humanHead;
                }
            }

            return FindHeadBoneFallback(anim != null ? anim.transform : transform);
        }

        public void RefreshAttachment()
        {
            SubscribeThemeEvent();
            bool active = SeasonalThemeManager.IsChristmasActive;
            if (!active)
            {
                if (_hatInstance != null)
                {
                    _hatInstance.SetActive(false);
                }
                return;
            }

            Transform headBone = ResolveHeadBone();
            if (headBone == null)
            {
                return;
            }

            GameObject prefab = ResolveHatPrefab();
            if (prefab == null)
            {
                return;
            }

            if (_hatInstance == null)
            {
                Transform existing = headBone.Find(HatInstanceName);
                if (existing != null)
                {
                    _hatInstance = existing.gameObject;
                }
                else
                {
                    _hatInstance = Instantiate(prefab, headBone, false);
                    _hatInstance.name = HatInstanceName;
                }

                StripPhysicsComponents(_hatInstance);
            }
            else if (_hatInstance.transform.parent != headBone)
            {
                _hatInstance.transform.SetParent(headBone, false);
            }

            ApplyHatTransform();
            _hatInstance.SetActive(true);
        }

        private void HandleChristmasThemeChanged(bool isActive)
        {
            if (this == null)
            {
                UnsubscribeThemeEvent();
                return;
            }

            if (isActive)
            {
                RefreshAttachment();
            }
            else if (_hatInstance != null)
            {
                _hatInstance.SetActive(false);
            }
        }

        private void ApplyHatTransform()
        {
            if (_hatInstance == null)
            {
                return;
            }

            FighterData data = ResolveFighterData();
            Vector3 offset = data != null ? data.santaHatLocalOffset : new Vector3(0f, 0.14f, -0.01f);
            Vector3 euler = data != null ? data.santaHatLocalEuler : new Vector3(-8f, 0f, 0f);
            float scale = data != null ? Mathf.Max(0.1f, data.santaHatLocalScale) : 1.0f;

            _hatInstance.transform.localPosition = offset;
            _hatInstance.transform.localRotation = Quaternion.Euler(euler);
            _hatInstance.transform.localScale = Vector3.one * scale;
        }

        private FighterData ResolveFighterData()
        {
            if (fighterData != null)
            {
                return fighterData;
            }

            FighterController fc = GetComponent<FighterController>();
            if (fc != null && fc.Data != null)
            {
                fighterData = fc.Data;
            }
            return fighterData;
        }

        private Animator ResolveAnimator()
        {
            if (targetAnimator != null)
            {
                return targetAnimator;
            }

            targetAnimator = GetComponentInChildren<Animator>(true);
            return targetAnimator;
        }

        private GameObject ResolveHatPrefab()
        {
            if (santaHatPrefab != null)
            {
                return santaHatPrefab;
            }

#if UNITY_EDITOR
            santaHatPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DefaultSantaHatPrefabPath);
#endif
            return santaHatPrefab;
        }

        private void SubscribeThemeEvent()
        {
            if (_subscribed)
            {
                return;
            }

            SeasonalThemeManager.OnChristmasThemeChanged -= HandleChristmasThemeChanged;
            SeasonalThemeManager.OnChristmasThemeChanged += HandleChristmasThemeChanged;
            _subscribed = true;
        }

        private void UnsubscribeThemeEvent()
        {
            if (!_subscribed)
            {
                return;
            }

            SeasonalThemeManager.OnChristmasThemeChanged -= HandleChristmasThemeChanged;
            _subscribed = false;
        }

        private void DestroyHatInstance()
        {
            if (_hatInstance == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(_hatInstance);
            }
            else
            {
                DestroyImmediate(_hatInstance);
            }
            _hatInstance = null;
        }

        private static void StripPhysicsComponents(GameObject root)
        {
            if (root == null)
            {
                return;
            }

            foreach (Collider col in root.GetComponentsInChildren<Collider>(true))
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }
            foreach (Rigidbody rb in root.GetComponentsInChildren<Rigidbody>(true))
            {
                if (Application.isPlaying) Destroy(rb);
                else DestroyImmediate(rb);
            }
        }

        private static Transform FindHeadBoneFallback(Transform root)
        {
            if (root == null)
            {
                return null;
            }

            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                string name = children[i].name;
                if (string.Equals(name, "Head", System.StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(name, "mixamorig:Head", System.StringComparison.OrdinalIgnoreCase))
                {
                    return children[i];
                }
            }
            return null;
        }
    }
}
