using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace UnDFight
{
    /// <summary>
    /// Spawns procedural Hit (orange/yellow) and Block (blue) impact sparks at contact points
    /// and draws optional F1-toggleable world-space Debug Hitbox (red) & Hurtbox (green) rectangles.
    /// </summary>
    public class CombatVfxController : MonoBehaviour
    {
        private sealed class ActiveBurst
        {
            public GameObject Root;
            public Transform Core;
            public Material CoreMat;
            public Color BaseColor;
            public readonly List<Transform> Rays = new List<Transform>();
            public readonly List<Vector3> RayDirs = new List<Vector3>();
            public Material RayMat;
            public Color RayBaseColor;
            public float Elapsed;
            public float Duration;
            public float InitialCoreScale;
            public float MaxCoreScale;
            public float RaySpeed;
            public float BaseRayLength;
            public float BaseRayThickness;
            public bool FastCoreFade;
            public bool StretchRaysOverTime;
        }

        private sealed class ActiveShockwaveRing
        {
            public GameObject Root;
            public LineRenderer Line;
            public Material Mat;
            public Color BaseColor;
            public Vector3 Center;
            public float StartRadius;
            public float EndRadius;
            public float StartWidth;
            public float Elapsed;
            public float Duration;
            public int Segments;
        }

        [Header("References")]
        [SerializeField] private FightSimulation simulation;
        [SerializeField] private MatchManager matchManager;
        [SerializeField] private TrainingDebugHUD debugHud;

        [Header("Debug Visualization (F1)")]
        [SerializeField] private bool showDebugBoxes = false;

        private readonly List<ActiveBurst> _activeBursts = new List<ActiveBurst>();
        private readonly List<ActiveShockwaveRing> _activeRings = new List<ActiveShockwaveRing>();
        private Shader _unlitShader;
        private Mesh _sphereMesh;
        private Mesh _cubeMesh;

        private LineRenderer _p1HurtboxLine;
        private LineRenderer _p2HurtboxLine;
        private LineRenderer _p1HitboxLine;
        private LineRenderer _p2HitboxLine;
        private Material _hurtboxLineMat;
        private Material _hitboxLineMat;

        public bool ShowDebugBoxes => showDebugBoxes;

        public void Configure(FightSimulation sim, TrainingDebugHUD hud = null)
        {
            if (simulation != null)
            {
                simulation.OnCombatHit -= HandleCombatHit;
                simulation.OnSuperFlashTriggered -= HandleSuperFlashTriggered;
                simulation.OnProjectileClashed -= HandleProjectileClashed;
                simulation.OnUltimateFlashTriggered -= HandleUltimateFlashTriggered;
                simulation.OnUltimateSequenceStepImpact -= HandleUltimateSequenceStepImpact;
            }
            simulation = sim;
            if (hud != null)
            {
                debugHud = hud;
            }
            if (simulation != null && isActiveAndEnabled)
            {
                simulation.OnCombatHit += HandleCombatHit;
                simulation.OnSuperFlashTriggered += HandleSuperFlashTriggered;
                simulation.OnProjectileClashed += HandleProjectileClashed;
                simulation.OnUltimateFlashTriggered += HandleUltimateFlashTriggered;
                simulation.OnUltimateSequenceStepImpact += HandleUltimateSequenceStepImpact;
            }
        }

        private void Awake()
        {
            if (simulation == null)
            {
                simulation = FindAnyObjectByType<FightSimulation>();
            }
            if (matchManager == null)
            {
                matchManager = FindAnyObjectByType<MatchManager>();
            }
            if (debugHud == null)
            {
                debugHud = FindAnyObjectByType<TrainingDebugHUD>();
            }

            _unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (_unlitShader == null)
            {
                _unlitShader = Shader.Find("Sprites/Default");
            }

            CachePrimitiveMeshes();
            CreateDebugLineRenderers();
        }

        private void OnEnable()
        {
            if (simulation != null)
            {
                simulation.OnCombatHit -= HandleCombatHit;
                simulation.OnCombatHit += HandleCombatHit;
                simulation.OnSuperFlashTriggered -= HandleSuperFlashTriggered;
                simulation.OnSuperFlashTriggered += HandleSuperFlashTriggered;
                simulation.OnProjectileClashed -= HandleProjectileClashed;
                simulation.OnProjectileClashed += HandleProjectileClashed;
                simulation.OnUltimateFlashTriggered -= HandleUltimateFlashTriggered;
                simulation.OnUltimateFlashTriggered += HandleUltimateFlashTriggered;
                simulation.OnUltimateSequenceStepImpact -= HandleUltimateSequenceStepImpact;
                simulation.OnUltimateSequenceStepImpact += HandleUltimateSequenceStepImpact;
            }
            if (matchManager != null)
            {
                matchManager.OnMatchStateChanged -= HandleMatchStateChanged;
                matchManager.OnMatchStateChanged += HandleMatchStateChanged;
            }
        }

        private void OnDisable()
        {
            if (simulation != null)
            {
                simulation.OnCombatHit -= HandleCombatHit;
                simulation.OnSuperFlashTriggered -= HandleSuperFlashTriggered;
                simulation.OnProjectileClashed -= HandleProjectileClashed;
                simulation.OnUltimateFlashTriggered -= HandleUltimateFlashTriggered;
                simulation.OnUltimateSequenceStepImpact -= HandleUltimateSequenceStepImpact;
            }
            if (matchManager != null)
            {
                matchManager.OnMatchStateChanged -= HandleMatchStateChanged;
            }
        }

        private void HandleMatchStateChanged(MatchManager manager)
        {
            if (manager.Phase == MatchPhase.RoundIntro)
            {
                ClearActiveBursts();
            }
        }

        public void ClearActiveBursts()
        {
            for (int i = 0; i < _activeBursts.Count; i++)
            {
                DestroyBurst(_activeBursts[i]);
            }
            _activeBursts.Clear();

            for (int i = 0; i < _activeRings.Count; i++)
            {
                DestroyShockwaveRing(_activeRings[i]);
            }
            _activeRings.Clear();
        }

        private void OnDestroy()
        {
            ClearActiveBursts();

            if (_hurtboxLineMat != null) DestroyObjectSafe(_hurtboxLineMat);
            if (_hitboxLineMat != null) DestroyObjectSafe(_hitboxLineMat);
        }

        public void SetDebugBoxesVisible(bool visible)
        {
            showDebugBoxes = visible;
            if (debugHud != null)
            {
                debugHud.SetDebugBoxesIndicator(visible);
            }
            UpdateDebugBoxes();
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.f1Key.wasPressedThisFrame)
            {
                SetDebugBoxesVisible(!showDebugBoxes);
            }

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            UpdateActiveBursts(dt);
            UpdateActiveRings(dt);
            UpdateDebugBoxes();
        }

        private static bool IsBossExecutiveFighter(FighterController fighter)
        {
            return fighter != null &&
                   fighter.Data != null &&
                   (fighter.Data.isSecretBoss || fighter.Data.archetype == FightingArchetype.BossExecutive);
        }

        private void HandleUltimateFlashTriggered(FighterController caster, string moveName, int freezeTicks)
        {
            if (caster == null) return;

            Vector2 center = caster.SimPosition + new Vector2(0f, caster.CurrentHurtboxHeight * 0.62f);
            bool isBoss = IsBossExecutiveFighter(caster);

            Color coreColor = isBoss
                ? new Color(0.980f, 0.800f, 0.082f, 1.0f)   // #FACC15 Boss Gold
                : new Color(0.929f, 0.949f, 0.969f, 1.0f);  // #EDF2F7 Matte White
            Color rayColor = isBoss
                ? new Color(0.863f, 0.149f, 0.149f, 1.0f)   // #DC2626 Boss Crimson
                : new Color(0.239f, 0.541f, 0.780f, 1.0f);  // #3D8AC7 UnDF Blue
            Color ringColor = isBoss
                ? new Color(0.980f, 0.800f, 0.082f, 0.96f)
                : new Color(0.545f, 0.788f, 0.933f, 0.96f); // #8BC9EE UnDF Sky

            float duration = Mathf.Max(0.34f, freezeTicks * FightSimulation.TickDeltaTime * 1.10f);
            SpawnCustomSparkBurst(
                "VFX_UltimateFlash",
                center,
                coreColor,
                rayColor,
                duration: duration,
                initialScale: 0.22f,
                maxCoreScale: 0.65f,
                rayCount: 28,
                raySpeed: 9.2f,
                rayLength: 0.92f,
                rayThickness: 0.032f,
                fastCoreFade: true,
                stretchRaysOverTime: true);

            SpawnShockwaveRing(
                "VFX_UltimateFlashRing",
                center,
                ringColor,
                startRadius: 0.22f,
                endRadius: 2.45f,
                startWidth: 0.085f,
                duration: 0.36f);
        }

        private void HandleUltimateSequenceStepImpact(
            FighterController attacker,
            FighterController defender,
            int stepIndex,
            int totalSteps,
            Vector2 contactPoint,
            int damageDealt,
            bool isFinisher,
            UltimateChoreographyStep step)
        {
            bool isBoss = IsBossExecutiveFighter(attacker);
            Color coreColor = isBoss
                ? new Color(0.980f, 0.800f, 0.082f, 1.0f)   // #FACC15
                : new Color(0.929f, 0.949f, 0.969f, 1.0f);  // #EDF2F7
            Color rayColor = isBoss
                ? new Color(0.863f, 0.149f, 0.149f, 1.0f)   // #DC2626
                : new Color(0.239f, 0.541f, 0.780f, 1.0f);  // #3D8AC7
            Color ringPrimary = isBoss
                ? new Color(0.980f, 0.800f, 0.082f, 0.96f)
                : new Color(0.545f, 0.788f, 0.933f, 0.96f); // #8BC9EE
            Color ringSecondary = isBoss
                ? new Color(0.863f, 0.149f, 0.149f, 0.92f)
                : new Color(0.929f, 0.949f, 0.969f, 0.92f); // #EDF2F7

            if (isFinisher)
            {
                SpawnCustomSparkBurst(
                    "VFX_UltimateFinisher",
                    contactPoint,
                    coreColor,
                    rayColor,
                    duration: 0.46f,
                    initialScale: 0.22f,
                    maxCoreScale: 0.65f,
                    rayCount: 34,
                    raySpeed: 10.4f,
                    rayLength: 1.15f,
                    rayThickness: 0.032f,
                    fastCoreFade: true,
                    stretchRaysOverTime: true);

                SpawnShockwaveRing(
                    "VFX_UltimateFinisherRingOuter",
                    contactPoint,
                    ringPrimary,
                    startRadius: 0.24f,
                    endRadius: 3.45f,
                    startWidth: 0.10f,
                    duration: 0.42f);

                SpawnShockwaveRing(
                    "VFX_UltimateFinisherRingInner",
                    contactPoint,
                    ringSecondary,
                    startRadius: 0.16f,
                    endRadius: 2.35f,
                    startWidth: 0.068f,
                    duration: 0.34f);
                return;
            }

            int clampedStep = Mathf.Clamp(stepIndex, 0, 2);
            SpawnCustomSparkBurst(
                "VFX_UltimateHit",
                contactPoint,
                coreColor,
                clampedStep == 2 ? ringPrimary : rayColor,
                duration: 0.26f + clampedStep * 0.04f,
                initialScale: 0.18f + clampedStep * 0.02f,
                maxCoreScale: 0.48f + clampedStep * 0.07f,
                rayCount: 16 + clampedStep * 4,
                raySpeed: 6.4f + clampedStep * 1.1f,
                rayLength: 0.72f + clampedStep * 0.14f,
                rayThickness: 0.028f,
                fastCoreFade: true,
                stretchRaysOverTime: true);

            if (clampedStep >= 1)
            {
                SpawnShockwaveRing(
                    "VFX_UltimateHitRing",
                    contactPoint,
                    clampedStep == 2 ? ringPrimary : ringSecondary,
                    startRadius: 0.18f,
                    endRadius: clampedStep == 2 ? 2.15f : 1.45f,
                    startWidth: clampedStep == 2 ? 0.075f : 0.055f,
                    duration: clampedStep == 2 ? 0.30f : 0.22f);
            }
        }

        private void HandleSuperFlashTriggered(FighterController caster, int freezeTicks)
        {
            if (caster == null) return;
            Vector2 center = caster.SimPosition + new Vector2(0f, 1.15f);
            bool isBossExecutive = caster.Data != null &&
                                   (caster.Data.isSecretBoss || caster.Data.archetype == FightingArchetype.BossExecutive);
            SpawnCustomSparkBurst(
                isBossExecutive ? "VFX_BossDecreeFlash" : "VFX_SuperFlash",
                center,
                isBossExecutive ? new Color(1.0f, 0.78f, 0.16f, 1.0f) : new Color(1.0f, 0.90f, 0.28f, 1.0f),
                isBossExecutive ? new Color(0.92f, 0.16f, 0.22f, 1.0f) : new Color(0.95f, 0.65f, 1.0f, 1.0f),
                duration: Mathf.Max(0.28f, freezeTicks * FightSimulation.TickDeltaTime * 1.4f),
                initialScale: isBossExecutive ? 0.75f : 0.68f,
                maxCoreScale: isBossExecutive ? 1.70f : 1.55f,
                rayCount: isBossExecutive ? 24 : 20,
                raySpeed: isBossExecutive ? 6.0f : 5.6f);
        }

        private void HandleProjectileClashed(Vector2 clashPoint)
        {
            SpawnCustomSparkBurst(
                "VFX_ProjectileClash",
                clashPoint,
                new Color(0.65f, 0.96f, 1.0f, 1.0f),
                new Color(0.85f, 0.55f, 1.0f, 1.0f),
                duration: 0.30f,
                initialScale: 0.45f,
                maxCoreScale: 0.92f,
                rayCount: 14,
                raySpeed: 4.4f);
        }

        private void HandleCombatHit(CombatHitEvent hit)
        {
            if (hit.Move != null &&
                hit.Move.attackType == AttackType.Ultimate &&
                hit.Outcome != HitOutcomeType.Blocked)
            {
                return;
            }

            if (hit.WasArmorAbsorbed)
            {
                SpawnCustomSparkBurst(
                    "VFX_ArmorSpark",
                    hit.ContactPoint,
                    new Color(0.86f, 0.92f, 1.0f, 1.0f),
                    new Color(1.0f, 0.88f, 0.50f, 1.0f),
                    duration: 0.24f,
                    initialScale: 0.40f,
                    maxCoreScale: 0.78f,
                    rayCount: 12,
                    raySpeed: 3.8f);
                return;
            }

            bool isSpecial = hit.IsSpecial || (hit.Move != null && hit.Move.attackType == AttackType.Special);
            if (hit.IsExMove && hit.Outcome != HitOutcomeType.Blocked)
            {
                SpawnCustomSparkBurst(
                    "VFX_ExSpark",
                    hit.ContactPoint,
                    new Color(1.0f, 0.84f, 0.16f, 1.0f),
                    new Color(1.0f, 0.95f, 0.55f, 1.0f),
                    duration: 0.34f,
                    initialScale: 0.44f,
                    maxCoreScale: 0.90f,
                    rayCount: 14,
                    raySpeed: 4.2f);
                return;
            }

            SpawnSparkBurst(hit.ContactPoint, hit.Outcome, isSpecial);
        }

        private void SpawnCustomSparkBurst(
            string objectName,
            Vector2 contactPoint,
            Color coreColor,
            Color rayColor,
            float duration,
            float initialScale,
            float maxCoreScale,
            int rayCount,
            float raySpeed,
            float rayLength = 0.44f,
            float rayThickness = 0.065f,
            bool fastCoreFade = false,
            bool stretchRaysOverTime = false)
        {
            var root = new GameObject(objectName);
            root.transform.SetParent(transform, false);
            root.transform.position = new Vector3(contactPoint.x, contactPoint.y, -0.25f);

            Material coreMat = CreateUnlitMaterial(coreColor);
            Material rayMat = CreateUnlitMaterial(rayColor);

            GameObject coreObj = new GameObject("Core");
            coreObj.transform.SetParent(root.transform, false);
            coreObj.AddComponent<MeshFilter>().sharedMesh = _sphereMesh;
            var coreRenderer = coreObj.AddComponent<MeshRenderer>();
            coreRenderer.sharedMaterial = coreMat;
            coreRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            coreRenderer.receiveShadows = false;
            coreObj.transform.localScale = Vector3.one * initialScale;

            var burst = new ActiveBurst
            {
                Root = root,
                Core = coreObj.transform,
                CoreMat = coreMat,
                BaseColor = coreColor,
                RayMat = rayMat,
                RayBaseColor = rayColor,
                Elapsed = 0f,
                Duration = duration,
                InitialCoreScale = initialScale,
                MaxCoreScale = maxCoreScale,
                RaySpeed = raySpeed,
                BaseRayLength = rayLength,
                BaseRayThickness = rayThickness,
                FastCoreFade = fastCoreFade,
                StretchRaysOverTime = stretchRaysOverTime
            };

            for (int i = 0; i < rayCount; i++)
            {
                float angle = (i / (float)rayCount) * Mathf.PI * 2f + 0.15f;
                Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);

                GameObject rayObj = new GameObject($"Ray_{i}");
                rayObj.transform.SetParent(root.transform, false);
                rayObj.transform.localPosition = dir * (fastCoreFade ? 0.16f : 0.22f);
                rayObj.transform.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
                float lengthJitter = stretchRaysOverTime ? (0.80f + (i % 3) * 0.22f) : 1.0f;
                rayObj.transform.localScale = new Vector3(rayLength * lengthJitter, rayThickness, rayThickness);

                rayObj.AddComponent<MeshFilter>().sharedMesh = _cubeMesh;
                var rr = rayObj.AddComponent<MeshRenderer>();
                rr.sharedMaterial = rayMat;
                rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rr.receiveShadows = false;

                burst.Rays.Add(rayObj.transform);
                burst.RayDirs.Add(dir);
            }

            _activeBursts.Add(burst);
        }

        public void SpawnSparkBurst(Vector2 contactPoint, HitOutcomeType outcome)
        {
            SpawnSparkBurst(contactPoint, outcome, isSpecial: false);
        }

        public void SpawnSparkBurst(Vector2 contactPoint, HitOutcomeType outcome, bool isSpecial)
        {
            bool isThrowTech = outcome == HitOutcomeType.ThrowTech;
            bool isBlock = outcome == HitOutcomeType.Blocked;
            bool isKnockDown = outcome == HitOutcomeType.KnockDown;

            Color coreColor = isThrowTech
                ? new Color(0.55f, 0.96f, 1.0f, 1.0f)
                : (isBlock
                    ? new Color(0.25f, 0.78f, 1.0f, 0.95f)
                    : (isSpecial
                        ? new Color(0.95f, 0.55f, 1.0f, 1.0f)
                        : (isKnockDown ? new Color(1.0f, 0.38f, 0.08f, 0.98f) : new Color(1.0f, 0.65f, 0.12f, 0.96f))));
            Color rayColor = isThrowTech
                ? new Color(0.95f, 0.99f, 1.0f, 1.0f)
                : (isBlock
                    ? new Color(0.65f, 0.92f, 1.0f, 1.0f)
                    : (isSpecial ? new Color(1.0f, 0.86f, 0.22f, 1.0f) : new Color(1.0f, 0.92f, 0.28f, 1.0f)));

            var root = new GameObject(isThrowTech ? "VFX_ThrowTechSpark" : (isBlock ? "VFX_BlockSpark" : (isSpecial ? "VFX_SpecialSpark" : "VFX_HitSpark")));
            root.transform.SetParent(transform, false);
            root.transform.position = new Vector3(contactPoint.x, contactPoint.y, -0.25f);

            Material coreMat = CreateUnlitMaterial(coreColor);
            Material rayMat = CreateUnlitMaterial(rayColor);

            GameObject coreObj = new GameObject("Core");
            coreObj.transform.SetParent(root.transform, false);
            coreObj.AddComponent<MeshFilter>().sharedMesh = _sphereMesh;
            var coreRenderer = coreObj.AddComponent<MeshRenderer>();
            coreRenderer.sharedMaterial = coreMat;
            coreRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            coreRenderer.receiveShadows = false;
            float initialScale = isThrowTech ? 0.48f : (isBlock ? 0.42f : (isSpecial ? 0.52f : (isKnockDown ? 0.36f : 0.26f)));
            coreObj.transform.localScale = isBlock
                ? new Vector3(initialScale * 0.55f, initialScale * 1.65f, initialScale * 0.45f)
                : Vector3.one * initialScale;

            var burst = new ActiveBurst
            {
                Root = root,
                Core = coreObj.transform,
                CoreMat = coreMat,
                BaseColor = coreColor,
                RayMat = rayMat,
                RayBaseColor = rayColor,
                Elapsed = 0f,
                Duration = isThrowTech ? 0.32f : (isSpecial && !isBlock ? 0.42f : (isKnockDown ? 0.34f : 0.26f)),
                InitialCoreScale = 0.18f,
                MaxCoreScale = isThrowTech ? 0.88f : (isBlock ? 0.68f : (isSpecial ? 1.08f : (isKnockDown ? 0.72f : 0.48f))),
                RaySpeed = isThrowTech ? 4.2f : (isBlock ? 2.4f : (isSpecial ? 4.8f : (isKnockDown ? 3.8f : 3.0f))),
                BaseRayLength = isBlock ? 0.24f : 0.42f,
                BaseRayThickness = isBlock ? 0.08f : 0.065f,
                FastCoreFade = false,
                StretchRaysOverTime = false
            };

            int rayCount = isThrowTech ? 14 : (isBlock ? 10 : (isSpecial ? 16 : (isKnockDown ? 12 : 9)));
            for (int i = 0; i < rayCount; i++)
            {
                float angle = (i / (float)rayCount) * Mathf.PI * 2f + (isBlock ? 0f : 0.2f);
                Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);

                GameObject rayObj = new GameObject($"Ray_{i}");
                rayObj.transform.SetParent(root.transform, false);
                rayObj.transform.localPosition = dir * (isBlock ? 0.26f : 0.22f);
                rayObj.transform.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
                rayObj.transform.localScale = isBlock
                    ? new Vector3(0.24f, 0.08f, 0.06f)
                    : new Vector3(0.42f, 0.065f, 0.065f);

                rayObj.AddComponent<MeshFilter>().sharedMesh = isBlock ? _sphereMesh : _cubeMesh;
                var rr = rayObj.AddComponent<MeshRenderer>();
                rr.sharedMaterial = rayMat;
                rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rr.receiveShadows = false;

                burst.Rays.Add(rayObj.transform);
                burst.RayDirs.Add(dir);
            }

            _activeBursts.Add(burst);
        }

        private void UpdateActiveBursts(float dt)
        {
            for (int i = _activeBursts.Count - 1; i >= 0; i--)
            {
                ActiveBurst burst = _activeBursts[i];
                burst.Elapsed += dt;
                float t = Mathf.Clamp01(burst.Elapsed / burst.Duration);

                if (burst.Core != null)
                {
                    float startScale = burst.InitialCoreScale > 0f ? burst.InitialCoreScale : 0.18f;
                    float coreT = burst.FastCoreFade ? Mathf.Clamp01(t * 2.0f) : t;
                    float scale = Mathf.Lerp(startScale, burst.MaxCoreScale, coreT);
                    if (burst.Root.name.Contains("Block"))
                    {
                        burst.Core.localScale = new Vector3(scale * 0.4f, scale * 1.55f, scale * 0.35f);
                    }
                    else if (burst.FastCoreFade)
                    {
                        burst.Core.localScale = Vector3.one * scale * Mathf.Max(0.15f, 1f - coreT * 0.55f);
                    }
                    else
                    {
                        burst.Core.localScale = Vector3.one * scale * (1f - t * 0.35f);
                    }
                }

                float rayAlpha = 1f - t * t;
                float coreAlpha = burst.FastCoreFade ? Mathf.Clamp01(1f - t * 2.1f) : rayAlpha;
                SetMaterialColor(burst.CoreMat, new Color(burst.BaseColor.r, burst.BaseColor.g, burst.BaseColor.b, burst.BaseColor.a * coreAlpha));
                SetMaterialColor(burst.RayMat, new Color(burst.RayBaseColor.r, burst.RayBaseColor.g, burst.RayBaseColor.b, burst.RayBaseColor.a * rayAlpha));

                float baseThickness = burst.BaseRayThickness > 0f ? burst.BaseRayThickness : 0.065f;
                for (int r = 0; r < burst.Rays.Count; r++)
                {
                    Transform ray = burst.Rays[r];
                    if (ray == null) continue;
                    float originDist = burst.FastCoreFade ? 0.16f : 0.22f;
                    ray.localPosition = burst.RayDirs[r] * (originDist + burst.RaySpeed * burst.Elapsed);
                    float rayShrink = Mathf.Lerp(1f, burst.StretchRaysOverTime ? 0.14f : 0.25f, t);
                    float thickness = Mathf.Max(0.008f, baseThickness * rayShrink);
                    Vector3 s = ray.localScale;
                    float targetLen = burst.StretchRaysOverTime
                        ? Mathf.Max(0.25f, burst.BaseRayLength * (0.85f + (r % 3) * 0.22f) * Mathf.Lerp(1.0f, 1.55f, t) * (1f - t * 0.35f))
                        : s.x;
                    ray.localScale = new Vector3(targetLen, thickness, thickness);
                }

                if (burst.Elapsed >= burst.Duration)
                {
                    DestroyBurst(burst);
                    _activeBursts.RemoveAt(i);
                }
            }
        }

        private void SpawnShockwaveRing(
            string objectName,
            Vector2 center,
            Color color,
            float startRadius,
            float endRadius,
            float startWidth,
            float duration,
            int segments = 32)
        {
            int segCount = Mathf.Max(12, segments);
            var root = new GameObject(objectName);
            root.transform.SetParent(transform, false);
            var lr = root.AddComponent<LineRenderer>();
            Material mat = CreateUnlitMaterial(color);

            lr.useWorldSpace = true;
            lr.loop = true;
            lr.positionCount = segCount;
            lr.startWidth = startWidth;
            lr.endWidth = startWidth;
            lr.sharedMaterial = mat;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;

            var ring = new ActiveShockwaveRing
            {
                Root = root,
                Line = lr,
                Mat = mat,
                BaseColor = color,
                Center = new Vector3(center.x, center.y, -0.22f),
                StartRadius = startRadius,
                EndRadius = endRadius,
                StartWidth = startWidth,
                Elapsed = 0f,
                Duration = Mathf.Max(0.05f, duration),
                Segments = segCount
            };

            ApplyRingCirclePoints(ring, startRadius);
            _activeRings.Add(ring);
        }

        private void UpdateActiveRings(float dt)
        {
            for (int i = _activeRings.Count - 1; i >= 0; i--)
            {
                ActiveShockwaveRing ring = _activeRings[i];
                ring.Elapsed += dt;
                float t = Mathf.Clamp01(ring.Elapsed / ring.Duration);
                float eased = 1f - (1f - t) * (1f - t);
                float radius = Mathf.Lerp(ring.StartRadius, ring.EndRadius, eased);
                float width = Mathf.Max(0.01f, ring.StartWidth * (1f - t * 0.80f));
                float alpha = (1f - t) * (1f - t * 0.5f);

                if (ring.Line != null)
                {
                    ring.Line.startWidth = width;
                    ring.Line.endWidth = width;
                    ApplyRingCirclePoints(ring, radius);
                }

                SetMaterialColor(ring.Mat, new Color(ring.BaseColor.r, ring.BaseColor.g, ring.BaseColor.b, ring.BaseColor.a * alpha));

                if (ring.Elapsed >= ring.Duration)
                {
                    DestroyShockwaveRing(ring);
                    _activeRings.RemoveAt(i);
                }
            }
        }

        private static void ApplyRingCirclePoints(ActiveShockwaveRing ring, float radius)
        {
            if (ring.Line == null) return;
            for (int s = 0; s < ring.Segments; s++)
            {
                float angle = (s / (float)ring.Segments) * Mathf.PI * 2f;
                Vector3 pt = ring.Center + new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
                ring.Line.SetPosition(s, pt);
            }
        }

        private static void DestroyShockwaveRing(ActiveShockwaveRing ring)
        {
            if (ring.Root != null) DestroyObjectSafe(ring.Root);
            if (ring.Mat != null) DestroyObjectSafe(ring.Mat);
        }

        private static void DestroyBurst(ActiveBurst burst)
        {
            if (burst.Root != null) DestroyObjectSafe(burst.Root);
            if (burst.CoreMat != null) DestroyObjectSafe(burst.CoreMat);
            if (burst.RayMat != null) DestroyObjectSafe(burst.RayMat);
        }

        private static void DestroyObjectSafe(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        private void CreateDebugLineRenderers()
        {
            _hurtboxLineMat = CreateUnlitMaterial(new Color(0.15f, 0.95f, 0.35f, 0.95f));
            _hitboxLineMat = CreateUnlitMaterial(new Color(1.0f, 0.18f, 0.18f, 0.95f));

            _p1HurtboxLine = CreateBoxLine("Debug_P1_Hurtbox", _hurtboxLineMat, 0.025f);
            _p2HurtboxLine = CreateBoxLine("Debug_P2_Hurtbox", _hurtboxLineMat, 0.025f);
            _p1HitboxLine = CreateBoxLine("Debug_P1_Hitbox", _hitboxLineMat, 0.032f);
            _p2HitboxLine = CreateBoxLine("Debug_P2_Hitbox", _hitboxLineMat, 0.032f);
        }

        private LineRenderer CreateBoxLine(string objectName, Material mat, float width)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = true;
            lr.positionCount = 4;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.sharedMaterial = mat;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.enabled = false;
            return lr;
        }

        private void UpdateDebugBoxes()
        {
            if (!showDebugBoxes || simulation == null)
            {
                if (_p1HurtboxLine != null) _p1HurtboxLine.enabled = false;
                if (_p2HurtboxLine != null) _p2HurtboxLine.enabled = false;
                if (_p1HitboxLine != null) _p1HitboxLine.enabled = false;
                if (_p2HitboxLine != null) _p2HitboxLine.enabled = false;
                return;
            }

            UpdateFighterDebugBoxes(simulation.Fighter1, _p1HurtboxLine, _p1HitboxLine);
            UpdateFighterDebugBoxes(simulation.Fighter2, _p2HurtboxLine, _p2HitboxLine);
        }

        private static void UpdateFighterDebugBoxes(FighterController fighter, LineRenderer hurtLine, LineRenderer hitLine)
        {
            if (fighter == null)
            {
                if (hurtLine != null) hurtLine.enabled = false;
                if (hitLine != null) hitLine.enabled = false;
                return;
            }

            if (hurtLine != null)
            {
                if (!fighter.IsInvulnerable)
                {
                    Rect hurt = fighter.GetHurtboxRect();
                    ApplyRectToLine(hurtLine, hurt, -0.05f);
                    hurtLine.enabled = true;
                }
                else
                {
                    hurtLine.enabled = false;
                }
            }

            if (hitLine != null)
            {
                if (fighter.TryGetActiveHitbox(out Rect hitRect, out _))
                {
                    ApplyRectToLine(hitLine, hitRect, -0.08f);
                    hitLine.enabled = true;
                }
                else
                {
                    hitLine.enabled = false;
                }
            }
        }

        private static void ApplyRectToLine(LineRenderer lr, Rect r, float z)
        {
            lr.SetPosition(0, new Vector3(r.xMin, r.yMin, z));
            lr.SetPosition(1, new Vector3(r.xMax, r.yMin, z));
            lr.SetPosition(2, new Vector3(r.xMax, r.yMax, z));
            lr.SetPosition(3, new Vector3(r.xMin, r.yMax, z));
        }

        private Material CreateUnlitMaterial(Color color)
        {
            var mat = new Material(_unlitShader);
            SetMaterialColor(mat, color);
            return mat;
        }

        private static void SetMaterialColor(Material mat, Color color)
        {
            if (mat == null) return;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        }

        private void CachePrimitiveMeshes()
        {
            var tempSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _sphereMesh = tempSphere.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tempSphere);

            var tempCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _cubeMesh = tempCube.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tempCube);
        }
    }
}
