using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace UnDFight.Tests
{
    /// <summary>
    /// Phase 18.4 Edit Mode tests verifying 3D projectile prop prefabs (Doritos, StackOfMoney, Mango, SushiRoll),
    /// URP/Lit materials without physics colliders/rigidbodies, special move bindings for Jompes/Enomoto/Ibaneis,
    /// and deterministic 60 Hz execution of Tiago's extensible RangedSpecial ("Arremesso de Doritos").
    /// </summary>
    public class ProjectilePropsAndRangedSpecialTests
    {
        private const string DoritosPrefabPath = "Assets/UnDFight/Prefabs/Projectiles/Prefab_Projectile_Doritos.prefab";
        private const string MoneyPrefabPath = "Assets/UnDFight/Prefabs/Projectiles/Prefab_Projectile_StackOfMoney.prefab";
        private const string MangoPrefabPath = "Assets/UnDFight/Prefabs/Projectiles/Prefab_Projectile_Mango.prefab";
        private const string SushiPrefabPath = "Assets/UnDFight/Prefabs/Projectiles/Prefab_Projectile_SushiRoll.prefab";

        private GameMode _prevMode;

        [SetUp]
        public void SetUp()
        {
            _prevMode = GameSessionState.CurrentMode;
            GameSessionState.CurrentMode = GameMode.LocalVersus;
        }

        [TearDown]
        public void TearDown()
        {
            GameSessionState.CurrentMode = _prevMode;
        }

        [Test]
        public void ProjectilePrefabs_ExistWithValidUrpLitMaterial_AndZeroPhysicsComponents()
        {
            string[] prefabPaths =
            {
                DoritosPrefabPath,
                MoneyPrefabPath,
                MangoPrefabPath,
                SushiPrefabPath
            };

            foreach (string path in prefabPaths)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab, $"Missing projectile prefab at {path}");

                MeshFilter[] filters = prefab.GetComponentsInChildren<MeshFilter>(true);
                MeshRenderer[] renderers = prefab.GetComponentsInChildren<MeshRenderer>(true);
                Assert.GreaterOrEqual(filters.Length, 1, $"Expected at least one MeshFilter in {path}");
                Assert.GreaterOrEqual(renderers.Length, 1, $"Expected at least one MeshRenderer in {path}");

                int totalTris = 0;
                foreach (MeshFilter mf in filters)
                {
                    Assert.IsNotNull(mf.sharedMesh, $"MeshFilter.sharedMesh is null in {path}");
                    Assert.Greater(mf.sharedMesh.vertexCount, 0, $"Mesh has 0 vertices in {path}");
                    totalTris += mf.sharedMesh.triangles.Length / 3;
                }
                Assert.LessOrEqual(totalTris, 6000, $"Expected <= 6000 triangles in {path}, got {totalTris}");

                foreach (MeshRenderer mr in renderers)
                {
                    Assert.IsNotNull(mr.sharedMaterial, $"MeshRenderer.sharedMaterial is null in {path}");
                    Assert.IsNotNull(mr.sharedMaterial.shader, $"Material shader is null in {path}");
                    Assert.AreEqual("Universal Render Pipeline/Lit", mr.sharedMaterial.shader.name,
                        $"Expected URP/Lit shader on {path}, got {mr.sharedMaterial.shader.name}");
                    Assert.IsNotNull(mr.sharedMaterial.GetTexture("_BaseMap"),
                        $"Expected _BaseMap texture assigned on {path}");
                }

                Assert.AreEqual(0, prefab.GetComponentsInChildren<Collider>(true).Length,
                    $"Projectile visual prefab {path} must have ZERO Colliders");
                Assert.AreEqual(0, prefab.GetComponentsInChildren<Rigidbody>(true).Length,
                    $"Projectile visual prefab {path} must have ZERO Rigidbodies");
            }
        }

        [Test]
        public void SpecialMoves_JompesEnomotoIbaneis_HaveAssigned3DPrefabsAndSmoothSpin()
        {
            GameObject mangoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MangoPrefabPath);
            GameObject sushiPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SushiPrefabPath);
            GameObject moneyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MoneyPrefabPath);

            FighterData jompes = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Jompes.asset");
            FighterData enomoto = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Enomoto.asset");
            FighterData ibaneis = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Ibaneis.asset");

            Assert.IsNotNull(jompes?.specialMove);
            Assert.IsNotNull(enomoto?.specialMove);
            Assert.IsNotNull(ibaneis?.specialMove);

            Assert.AreSame(mangoPrefab, jompes.specialMove.projectileVisualPrefab, "Jompes Golpe Sombrio should throw Mango");
            Assert.AreSame(sushiPrefab, enomoto.specialMove.projectileVisualPrefab, "Enomoto Estocada do Cavalheiro should throw SushiRoll");
            Assert.AreSame(moneyPrefab, ibaneis.specialMove.projectileVisualPrefab, "Ibaneis Decreto de Ferro should throw StackOfMoney");

            MoveData[] projectileSpecials = { jompes.specialMove, enomoto.specialMove, ibaneis.specialMove };
            foreach (MoveData m in projectileSpecials)
            {
                Vector3 spin = m.projectileSpinDegreesPerSec;
                Assert.Greater(spin.sqrMagnitude, 1f, $"Expected non-zero smooth spin on {m.moveName}");
                Assert.LessOrEqual(Mathf.Abs(spin.x), 300f, $"X spin too fast on {m.moveName}");
                Assert.LessOrEqual(Mathf.Abs(spin.y), 300f, $"Y spin too fast on {m.moveName}");
                Assert.LessOrEqual(Mathf.Abs(spin.z), 300f, $"Z spin too fast on {m.moveName}");
                Assert.GreaterOrEqual(m.projectileVisualScale, 0.1f);
            }
        }

        [Test]
        public void Tiago_HasRangedSpecial_ArremessoDeDoritos_AndPreservesCloseSpecial()
        {
            GameObject doritosPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DoritosPrefabPath);
            FighterData tiago = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Tiago.asset");

            Assert.IsNotNull(tiago);
            Assert.IsTrue(tiago.HasRangedSpecial);
            Assert.IsNotNull(tiago.rangedSpecialMove);
            Assert.AreSame(tiago.rangedSpecialMove, tiago.GetMoveData(AttackType.RangedSpecial));

            MoveData ranged = tiago.rangedSpecialMove;
            Assert.AreEqual("Arremesso de Doritos", ranged.moveName);
            Assert.AreEqual(AttackType.RangedSpecial, ranged.attackType);
            Assert.AreEqual(25, ranged.TotalTicks, "Tiago RangedSpecial must match 25-frame Throw clip at 60 fps");
            Assert.AreEqual(50, ranged.superCost);
            Assert.IsTrue(ranged.isExMove);
            Assert.IsTrue(ranged.spawnsProjectile);
            Assert.AreEqual(105, ranged.damage);
            Assert.AreEqual(16, ranged.chipDamage);
            Assert.AreSame(doritosPrefab, ranged.projectileVisualPrefab);
            Assert.LessOrEqual(Mathf.Abs(ranged.projectileSpinDegreesPerSec.x), 300f);
            Assert.LessOrEqual(Mathf.Abs(ranged.projectileSpinDegreesPerSec.y), 300f);
            Assert.LessOrEqual(Mathf.Abs(ranged.projectileSpinDegreesPerSec.z), 300f);

            // Original close Special ("Sequência de Rua") must stay untouched
            Assert.IsNotNull(tiago.specialMove);
            Assert.AreEqual("Sequência de Rua", tiago.specialMove.moveName);
            Assert.AreEqual(SpecialMechanicType.MultiHitRush, tiago.specialMove.specialMechanic);
            Assert.IsFalse(tiago.specialMove.spawnsProjectile);
            Assert.AreEqual(100, tiago.specialMove.superCost);

            // AC_Fighter.controller must map AttackType.RangedSpecial -> RangedThrow state (Phase 18.6)
            AnimatorController ac = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/UnDFight/Art/Animations/AC_Fighter.controller");
            Assert.IsNotNull(ac);
            bool foundRangedTransition = false;
            bool foundLegacyThrowRangedTransition = false;
            foreach (AnimatorStateTransition tr in ac.layers[0].stateMachine.anyStateTransitions)
            {
                if (tr.destinationState == null) continue;
                bool matchesRangedSpecial = false;
                foreach (AnimatorCondition cond in tr.conditions)
                {
                    if (cond.parameter == "AttackType" &&
                        cond.mode == AnimatorConditionMode.Equals &&
                        Mathf.RoundToInt(cond.threshold) == (int)AttackType.RangedSpecial)
                    {
                        matchesRangedSpecial = true;
                        break;
                    }
                }
                if (!matchesRangedSpecial) continue;

                if (tr.destinationState.name == "RangedThrow")
                {
                    foundRangedTransition = true;
                }
                else if (tr.destinationState.name == "Throw")
                {
                    foundLegacyThrowRangedTransition = true;
                }
            }
            Assert.IsTrue(foundRangedTransition, "Expected AnyState -> RangedThrow transition for AttackType.RangedSpecial in AC_Fighter.controller");
            Assert.IsFalse(foundLegacyThrowRangedTransition, "Legacy AnyState -> Throw transition for AttackType.RangedSpecial must be removed");
        }

        [Test]
        public void Tiago_DownPlusSpecial_FiresDeterministicDoritos_HitsBlocksLimitsSingleActive_AndClashes()
        {
            FighterData tiagoData = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Tiago.asset");
            FighterData jompesData = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Jompes.asset");
            Assert.IsNotNull(tiagoData);
            Assert.IsNotNull(jompesData);

            GameObject simGo = new GameObject("Sim_RangedSpecialTest");
            GameObject p1Go = new GameObject("P1_Tiago");
            GameObject p2Go = new GameObject("P2_Jompes");

            try
            {
                FightSimulation sim = simGo.AddComponent<FightSimulation>();
                FighterController p1 = p1Go.AddComponent<FighterController>();
                FighterController p2 = p2Go.AddComponent<FighterController>();
                p1.SetFighterData(tiagoData);
                p2.SetFighterData(jompesData);

                p1Go.transform.position = new Vector3(-2.5f, 0f, 0f);
                p2Go.transform.position = new Vector3(2.5f, 0f, 0f);
                sim.SetParticipants(p1, p2);

                // --- 1. Clean Hit at Range + Single Active Projectile Limit + Z = 0 ---
                p1.ResetForRound(-2.5f, 1, 0f);
                p2.ResetForRound(2.5f, -1, 0f);
                p1.SetSuperGauge(50);
                p2.SetSuperGauge(0);

                p1.InputHandler.SetSimulatedInput(new FighterInputState { MoveY = -1f }, true);
                p2.InputHandler.SetSimulatedInput(default, true);
                p1.InputHandler.SyncSimulationTick(sim.CurrentTick + 1);
                p1.InputHandler.BufferButton(FighterInputButton.Special);

                sim.StepSimulationTicks(1);
                Assert.AreEqual(FighterState.Attack, p1.State);
                Assert.AreEqual(AttackType.RangedSpecial, p1.CurrentAttack);
                Assert.AreEqual(0, p1.SuperGauge, "RangedSpecial should consume exactly 50 gauge");

                // Release crouch after startup triggers
                p1.InputHandler.SetSimulatedInput(default, true);

                // Advance to projectile spawn (FirstActiveTick = startup 9 + 1 = 10)
                sim.StepSimulationTicks(10);
                Assert.AreEqual(1, sim.ActiveProjectiles.Count, "Expected Doritos projectile active after FirstActiveTick");
                Assert.IsTrue(sim.HasActiveProjectileFor(p1));
                Assert.AreEqual(0f, p1.transform.position.z, 0.0001f);
                Assert.AreEqual(0f, p2.transform.position.z, 0.0001f);

                // Even if given extra gauge while projectile is still in flight, cannot fire a second simultaneous projectile
                p1.SetSuperGauge(100);
                Assert.IsFalse(p1.CanUseRangedSpecial, "Cannot use RangedSpecial while an active projectile already exists for this fighter");
                p1.SetSuperGauge(0);

                // Advance until Doritos hits P2
                int p2InitialHp = p2.CurrentHealth;
                sim.StepSimulationTicks(45);
                Assert.AreEqual(p2InitialHp - 105, p2.CurrentHealth, "Clean Doritos hit should deal exactly 105 damage");
                Assert.AreEqual(0, p1.SuperGauge, "RangedSpecial with superCost > 0 must not grant meter to attacker on hit");
                Assert.AreEqual(0, sim.ActiveProjectiles.Count);

                // --- 2. Blocked Doritos deals exact chip damage (16) ---
                sim.ClearHitstop();
                p1.ResetForRound(-2.5f, 1, 0f);
                p2.ResetForRound(2.5f, -1, 0f);
                p1.SetSuperGauge(50);
                p2.SetSuperGauge(0);

                p2.InputHandler.SetSimulatedInput(new FighterInputState { HoldBlock = true }, true);
                p1.InputHandler.SetSimulatedInput(new FighterInputState { MoveY = -1f }, true);
                p1.InputHandler.SyncSimulationTick(sim.CurrentTick + 1);
                p1.InputHandler.BufferButton(FighterInputButton.Special);

                sim.StepSimulationTicks(1);
                p1.InputHandler.SetSimulatedInput(default, true);
                int p2PreBlockHp = p2.CurrentHealth;
                sim.StepSimulationTicks(55);
                Assert.AreEqual(p2PreBlockHp - 16, p2.CurrentHealth, "Blocked Doritos should deal exactly 16 chip damage");

                // --- 3. Projectile Clash: Tiago Doritos vs Jompes Mango ---
                sim.ClearHitstop();
                p1.ResetForRound(-3.2f, 1, 0f);
                p2.ResetForRound(3.2f, -1, 0f);
                p1.SetSuperGauge(50);
                p2.SetSuperGauge(100);

                bool clashed = false;
                sim.OnProjectileClashed += _ => clashed = true;

                p1.InputHandler.SetSimulatedInput(new FighterInputState { MoveY = -1f }, true);
                p2.InputHandler.SetSimulatedInput(default, true);
                p1.InputHandler.SyncSimulationTick(sim.CurrentTick + 1);
                p2.InputHandler.SyncSimulationTick(sim.CurrentTick + 1);
                p1.InputHandler.BufferButton(FighterInputButton.Special);
                p2.InputHandler.BufferButton(FighterInputButton.Special);

                int p1ClashHp = p1.CurrentHealth;
                int p2ClashHp = p2.CurrentHealth;
                sim.StepSimulationTicks(1);
                p1.InputHandler.SetSimulatedInput(default, true);

                // Step past Jompes superFreezeTicks (14) + startup (9) + travel time
                sim.StepSimulationTicks(70);

                Assert.IsTrue(clashed, "Tiago Doritos and Jompes Mango must trigger Projectile Clash");
                Assert.AreEqual(0, sim.ActiveProjectiles.Count, "Both clashing projectiles must be destroyed");
                Assert.AreEqual(p1ClashHp, p1.CurrentHealth, "P1 should take 0 damage after projectile clash");
                Assert.AreEqual(p2ClashHp, p2.CurrentHealth, "P2 should take 0 damage after projectile clash");
            }
            finally
            {
                Object.DestroyImmediate(p1Go);
                Object.DestroyImmediate(p2Go);
                Object.DestroyImmediate(simGo);
            }
        }

        [Test]
        public void FighterWithoutRangedSpecial_DownPlusSpecialWith100Gauge_TriggersNormalSpecial()
        {
            FighterData lucasData = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Lucas.asset");
            FighterData tiagoData = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Tiago.asset");
            Assert.IsNotNull(lucasData);
            Assert.IsFalse(lucasData.HasRangedSpecial, "Lucas should not have a separate RangedSpecial");

            GameObject simGo = new GameObject("Sim_FallbackSpecialTest");
            GameObject p1Go = new GameObject("P1_Lucas");
            GameObject p2Go = new GameObject("P2_Tiago");

            try
            {
                FightSimulation sim = simGo.AddComponent<FightSimulation>();
                FighterController p1 = p1Go.AddComponent<FighterController>();
                FighterController p2 = p2Go.AddComponent<FighterController>();
                p1.SetFighterData(lucasData);
                p2.SetFighterData(tiagoData);

                p1Go.transform.position = new Vector3(-2.0f, 0f, 0f);
                p2Go.transform.position = new Vector3(2.0f, 0f, 0f);
                sim.SetParticipants(p1, p2);

                p1.SetSuperGauge(100);
                p1.InputHandler.SetSimulatedInput(new FighterInputState { MoveY = -1f }, true);
                p2.InputHandler.SetSimulatedInput(default, true);
                p1.InputHandler.SyncSimulationTick(sim.CurrentTick + 1);
                p1.InputHandler.BufferButton(FighterInputButton.Special);

                sim.StepSimulationTicks(1);
                Assert.AreEqual(FighterState.Attack, p1.State);
                Assert.AreEqual(AttackType.Special, p1.CurrentAttack,
                    "Fighters without rangedSpecialMove pressing Down+Special with 100 gauge must still trigger normal Special");
                Assert.AreEqual(0, p1.SuperGauge);
            }
            finally
            {
                Object.DestroyImmediate(p1Go);
                Object.DestroyImmediate(p2Go);
                Object.DestroyImmediate(simGo);
            }
        }
    }
}
