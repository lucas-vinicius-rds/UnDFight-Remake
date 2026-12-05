using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnDFight.Tests.EditMode
{
    public class UltimateSystemTests
    {
        private readonly List<Object> _createdObjects = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            GameSessionState.CurrentMode = GameMode.LocalVersus;
        }

        [TearDown]
        public void TearDown()
        {
            GameSessionState.CurrentMode = GameMode.LocalVersus;
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();
        }

        private T Track<T>(T obj) where T : Object
        {
            _createdObjects.Add(obj);
            return obj;
        }

        private sealed class UltimateRig
        {
            public FightSimulation Sim;
            public MatchManager Match;
            public FighterController P1;
            public FighterController P2;
        }

        private UltimateRig CreateAssetRig(string p1Name, string p2Name, bool withMatchManager = false)
        {
            FighterData p1Data = AssetDatabase.LoadAssetAtPath<FighterData>($"Assets/UnDFight/Data/FighterData_{p1Name}.asset");
            FighterData p2Data = AssetDatabase.LoadAssetAtPath<FighterData>($"Assets/UnDFight/Data/FighterData_{p2Name}.asset");
            Assert.IsNotNull(p1Data, $"FighterData_{p1Name}.asset missing");
            Assert.IsNotNull(p2Data, $"FighterData_{p2Name}.asset missing");

            GameObject simGo = Track(new GameObject($"Test_UltSim_{p1Name}_vs_{p2Name}"));
            FightSimulation sim = simGo.AddComponent<FightSimulation>();
            MatchManager match = withMatchManager ? simGo.AddComponent<MatchManager>() : null;

            GameObject p1Go = Track(new GameObject($"Test_P1_{p1Name}"));
            p1Go.transform.position = new Vector3(-0.75f, 0f, 0f);
            p1Go.AddComponent<PlayerInputHandler>();
            FighterController p1 = p1Go.AddComponent<FighterController>();
            p1.SetFighterData(p1Data);

            GameObject p2Go = Track(new GameObject($"Test_P2_{p2Name}"));
            p2Go.transform.position = new Vector3(0.75f, 0f, 0f);
            p2Go.AddComponent<PlayerInputHandler>();
            FighterController p2 = p2Go.AddComponent<FighterController>();
            p2.SetFighterData(p2Data);

            sim.SetParticipants(p1, p2);
            if (match != null)
            {
                match.InitializeMatch(sim, trainingModeOverride: false);
                match.SkipIntroToFighting();
                p1.SetSimPositionX(-0.75f);
                p2.SetSimPositionX(0.75f);
                sim.ForceUpdateFacing();
            }

            p1.InputHandler.SetSimulatedInput(default, true);
            p2.InputHandler.SetSimulatedInput(default, true);

            return new UltimateRig
            {
                Sim = sim,
                Match = match,
                P1 = p1,
                P2 = p2
            };
        }

        [Test]
        public void ThreeBarEconomy_SpecialLeaves50_UltimateRequires150AndConsumesAll()
        {
            Assert.AreEqual(50, FighterData.ExSuperCost);
            Assert.AreEqual(100, FighterData.SpecialSuperCost);
            Assert.AreEqual(150, FighterData.UltimateSuperCost);
            Assert.AreEqual(50, FighterData.SuperBarUnit);
            Assert.AreEqual(150, FighterController.MaxSuperGauge);

            UltimateRig rig = CreateAssetRig("Jamal", "Tiago");

            // At 150 (3 full bars), casting Special (cost 100) leaves 50 (1 full bar)
            rig.P1.SetSuperGauge(150);
            Assert.AreEqual(3, rig.P1.FullSuperBars);
            Assert.IsTrue(rig.P1.CanUseUltimate);
            Assert.IsTrue(rig.P1.CanUseSpecial);
            Assert.IsTrue(rig.P1.CanUseEx);

            rig.P1.InputHandler.BufferButton(FighterInputButton.Special);
            rig.Sim.StepSimulationTicks(1);
            Assert.AreEqual(AttackType.Special, rig.P1.CurrentAttack);
            Assert.AreEqual(50, rig.P1.SuperGauge);
            Assert.AreEqual(1, rig.P1.FullSuperBars);

            // Recover back to Idle
            rig.Sim.StepSimulationTicks(70);
            Assert.AreEqual(FighterState.Idle, rig.P1.State);

            // At 149 gauge, attempting Ultimate (Block + Special) must NOT trigger Ultimate
            rig.P1.SetSuperGauge(149);
            Assert.IsFalse(rig.P1.CanUseUltimate);
            Assert.AreEqual(2, rig.P1.FullSuperBars);
            rig.P1.InputHandler.BufferUltimateInput(rig.Sim.CurrentTick + 1);
            rig.Sim.StepSimulationTicks(1);
            Assert.AreNotEqual(AttackType.Ultimate, rig.P1.CurrentAttack, "Ultimate must not trigger below 150 gauge.");

            // Recover and set to 150 -> Ultimate triggers and consumes all 150 gauge (0 remaining)
            rig.Sim.StepSimulationTicks(70);
            rig.P1.SetSuperGauge(150);
            Assert.IsTrue(rig.P1.CanUseUltimate);
            rig.P1.InputHandler.BufferUltimateInput(rig.Sim.CurrentTick + 1);
            rig.Sim.StepSimulationTicks(1);
            Assert.AreEqual(AttackType.Ultimate, rig.P1.CurrentAttack);
            Assert.AreEqual(0, rig.P1.SuperGauge);
            Assert.AreEqual(0, rig.P1.FullSuperBars);
        }

        [Test]
        public void UltimateStarter_BlockedOrWhiffed_DoesNotStartSequence_Consumes3Bars_AndRecoversNormally()
        {
            // 1. Blocked starter -> deals only chip (25), does not enter sequence, spends 150, recovers cleanly
            UltimateRig rigBlock = CreateAssetRig("Jamal", "Tiago");
            rigBlock.P1.SetSimPositionX(-0.70f);
            rigBlock.P2.SetSimPositionX(0.70f);
            rigBlock.Sim.ForceUpdateFacing();

            bool sequenceStartedOnBlock = false;
            rigBlock.Sim.OnUltimateSequenceStarted += (_, _, _) => sequenceStartedOnBlock = true;

            rigBlock.P1.SetSuperGauge(150);
            rigBlock.P2.InputHandler.SetSimulatedInput(new FighterInputState { HoldBlock = true }, true);
            rigBlock.P1.InputHandler.BufferUltimateInput(rigBlock.Sim.CurrentTick + 1);

            // 1 launch tick + 22 flash freeze + 13 startup + active + recovery + hitstop
            for (int i = 0; i < 95; i++)
            {
                rigBlock.Sim.StepSimulationTicks(1);
                Assert.IsFalse(rigBlock.Sim.IsUltimateSequenceActive, "Blocked Ultimate starter must never start choreography sequence.");
            }

            Assert.IsFalse(sequenceStartedOnBlock);
            Assert.AreEqual(0, rigBlock.P1.SuperGauge);
            Assert.AreEqual(rigBlock.P2.MaxHealth - 25, rigBlock.P2.CurrentHealth, "Blocked Ultimate starter should deal exact chipDamage (25).");
            Assert.AreEqual(FighterState.Idle, rigBlock.P1.State, "Attacker must recover cleanly to Idle after blocked starter.");

            // 2. Whiffed starter at far range -> 0 damage, does not enter sequence, spends 150, recovers cleanly
            UltimateRig rigWhiff = CreateAssetRig("Jamal", "Tiago");
            rigWhiff.P1.SetSimPositionX(-5.0f);
            rigWhiff.P2.SetSimPositionX(5.0f);
            rigWhiff.Sim.ForceUpdateFacing();

            bool sequenceStartedOnWhiff = false;
            rigWhiff.Sim.OnUltimateSequenceStarted += (_, _, _) => sequenceStartedOnWhiff = true;

            rigWhiff.P1.SetSuperGauge(150);
            rigWhiff.P1.InputHandler.BufferUltimateInput(rigWhiff.Sim.CurrentTick + 1);

            for (int i = 0; i < 95; i++)
            {
                rigWhiff.Sim.StepSimulationTicks(1);
                Assert.IsFalse(rigWhiff.Sim.IsUltimateSequenceActive, "Whiffed Ultimate starter must never start choreography sequence.");
            }

            Assert.IsFalse(sequenceStartedOnWhiff);
            Assert.AreEqual(0, rigWhiff.P1.SuperGauge);
            Assert.AreEqual(rigWhiff.P2.MaxHealth, rigWhiff.P2.CurrentHealth);
            Assert.AreEqual(FighterState.Idle, rigWhiff.P1.State);
        }

        [Test]
        public void UltimateStarter_CleanHit_TriggersFlashAnd4HitChoreography_ExactDamage_ZeroMeterGain_AndZLocked()
        {
            AssertCleanUltimateExecution("Jamal", "Tiago", expectedName: "COLAPSO DO ASFALTO", expectedTotalDamage: 355);
            AssertCleanUltimateExecution("Inganeis", "Jamal", expectedName: "DECRETO SUPREMO", expectedTotalDamage: 370);
        }

        private void AssertCleanUltimateExecution(string attackerName, string defenderName, string expectedName, int expectedTotalDamage)
        {
            UltimateRig rig = CreateAssetRig(attackerName, defenderName);
            rig.P1.SetSimPositionX(-0.75f);
            rig.P2.SetSimPositionX(0.75f);
            rig.Sim.ForceUpdateFacing();

            bool flashTriggered = false;
            string flashMoveName = string.Empty;
            int flashFreezeTicks = 0;
            bool sequenceStarted = false;
            bool sequenceEnded = false;
            int impactCount = 0;
            int totalDealtFromEvents = 0;
            bool finisherSeen = false;

            rig.Sim.OnUltimateFlashTriggered += (caster, moveName, freeze) =>
            {
                flashTriggered = caster == rig.P1;
                flashMoveName = moveName;
                flashFreezeTicks = freeze;
            };
            rig.Sim.OnUltimateSequenceStarted += (_, _, _) => sequenceStarted = true;
            rig.Sim.OnUltimateSequenceStepImpact += (_, _, stepIndex, totalSteps, _, dealt, isFinisher, _) =>
            {
                Assert.AreEqual(impactCount, stepIndex);
                Assert.AreEqual(4, totalSteps);
                impactCount++;
                totalDealtFromEvents += dealt;
                if (isFinisher) finisherSeen = true;
            };
            rig.Sim.OnUltimateSequenceEnded += (_, _) => sequenceEnded = true;

            int p2StartHp = rig.P2.CurrentHealth;
            rig.P1.SetSuperGauge(150);
            rig.P2.SetSuperGauge(0);

            rig.P1.InputHandler.BufferUltimateInput(rig.Sim.CurrentTick + 1);
            rig.Sim.StepSimulationTicks(1);

            Assert.IsTrue(flashTriggered, $"{attackerName} should trigger OnUltimateFlashTriggered.");
            Assert.AreEqual(expectedName, flashMoveName);
            Assert.AreEqual(20, flashFreezeTicks);
            Assert.AreEqual(0, rig.P1.SuperGauge);

            bool observedActive = false;
            float maxDefenderAirY = 0f;
            for (int i = 0; i < 260; i++)
            {
                rig.Sim.StepSimulationTicks(1);
                if (rig.Sim.IsUltimateSequenceActive)
                {
                    observedActive = true;
                    Assert.AreEqual(0, rig.P1.SuperGauge, "Attacker must gain 0 meter during Ultimate sequence.");
                    Assert.AreEqual(0, rig.P2.SuperGauge, "Defender must gain 0 meter during Ultimate sequence.");
                    if (rig.P2.SimPosition.y > maxDefenderAirY)
                    {
                        maxDefenderAirY = rig.P2.SimPosition.y;
                    }
                }
                Assert.AreEqual(0f, rig.P1.transform.position.z, 0.0001f, "Attacker Z must remain locked at 0.");
                Assert.AreEqual(0f, rig.P2.transform.position.z, 0.0001f, "Defender Z must remain locked at 0.");
                if (sequenceEnded)
                {
                    break;
                }
            }

            Assert.IsTrue(sequenceStarted, $"{attackerName} clean starter must start Ultimate sequence.");
            Assert.IsTrue(observedActive);
            Assert.IsTrue(sequenceEnded, $"{attackerName} Ultimate sequence must finish cleanly.");
            Assert.IsFalse(rig.Sim.IsUltimateSequenceActive);
            Assert.AreEqual(4, impactCount, "Ultimate sequence must execute exactly 4 choreographed hits.");
            Assert.IsTrue(finisherSeen, "Final step must be marked as finisher.");
            Assert.Greater(maxDefenderAirY, rig.Sim.GroundY + 0.15f, $"{attackerName} Step 3 must launch defender vertically above groundY.");
            Assert.AreEqual(rig.Sim.GroundY, rig.P2.SimPosition.y, 0.01f, $"{attackerName} defender must land cleanly on groundY at sequence end.");
            Assert.AreEqual(expectedTotalDamage, p2StartHp - rig.P2.CurrentHealth, $"{attackerName} raw Ultimate must deal exact total damage.");
            Assert.AreEqual(expectedTotalDamage, totalDealtFromEvents);
            Assert.AreEqual(FighterState.Idle, rig.P1.State, "Attacker must return to Idle at sequence end.");
            Assert.AreEqual(FighterState.KnockDown, rig.P2.State, "Defender must end sequence in KnockDown.");
            Assert.AreEqual(0, rig.P1.SuperGauge, "Attacker must gain zero bar during Ultimate.");
            Assert.AreEqual(0, rig.P2.SuperGauge, "Defender must gain zero bar during Ultimate.");
        }

        [Test]
        public void UltimateSequence_ProtectsAgainstPrematureDeath_AndFreezesRoundTimerUntilFinisherEnds()
        {
            UltimateRig rig = CreateAssetRig("Jamal", "Tiago", withMatchManager: true);

            // Reduce defender HP to exactly 100 cleanly using a temporary MoveData
            MoveData setupMove = Track(ScriptableObject.CreateInstance<MoveData>());
            setupMove.Configure("Setup900", AttackType.HeavyPunch, 4, 3, 8, rig.P2.MaxHealth - 100, 1, 1, 0, 0f, HitHeight.Mid, false, Vector2.zero, Vector2.one);
            rig.P2.ApplyIncomingAttack(setupMove, 1, out _, out _, out _);
            rig.Sim.StepSimulationTicks(5);
            Assert.AreEqual(100, rig.P2.CurrentHealth);
            Assert.AreEqual(FighterState.Idle, rig.P2.State);

            rig.P1.SetSimPositionX(-0.75f);
            rig.P2.SetSimPositionX(0.75f);
            rig.Sim.ForceUpdateFacing();
            rig.P1.SetSuperGauge(150);

            int impactsRecorded = 0;
            int[] hpAfterHit = new int[4];
            int timerAtSequenceStart = -1;
            int timerDuringSequenceMin = int.MaxValue;
            int timerDuringSequenceMax = int.MinValue;
            bool sequenceEnded = false;

            rig.Sim.OnUltimateSequenceStarted += (_, _, _) =>
            {
                timerAtSequenceStart = rig.Match.RoundTimerTicks;
            };
            rig.Sim.OnUltimateSequenceStepImpact += (_, def, stepIndex, _, _, _, _, _) =>
            {
                if (stepIndex < hpAfterHit.Length)
                {
                    hpAfterHit[stepIndex] = def.CurrentHealth;
                }
                impactsRecorded++;
            };
            rig.Sim.OnUltimateSequenceEnded += (_, _) => sequenceEnded = true;

            rig.P1.InputHandler.BufferUltimateInput(rig.Sim.CurrentTick + 1);

            for (int i = 0; i < 260; i++)
            {
                rig.Sim.StepSimulationTicks(1);
                if (rig.Sim.IsUltimateSequenceActive)
                {
                    Assert.AreEqual(MatchPhase.Fighting, rig.Match.Phase, "Round must not end before Ultimate sequence completes.");
                    int t = rig.Match.RoundTimerTicks;
                    if (t < timerDuringSequenceMin) timerDuringSequenceMin = t;
                    if (t > timerDuringSequenceMax) timerDuringSequenceMax = t;
                }
                if (sequenceEnded)
                {
                    break;
                }
            }

            Assert.IsTrue(sequenceEnded);
            Assert.AreEqual(4, impactsRecorded, "Defender at 100 HP must still receive all 4 hits.");
            Assert.GreaterOrEqual(hpAfterHit[0], 1, "Hit 1 must keep defender >= 1 HP.");
            Assert.GreaterOrEqual(hpAfterHit[1], 1, "Hit 2 must keep defender >= 1 HP.");
            Assert.GreaterOrEqual(hpAfterHit[2], 1, "Hit 3 must keep defender >= 1 HP.");
            Assert.AreEqual(0, hpAfterHit[3], "Hit 4 finisher must drop defender to 0 HP.");
            Assert.AreEqual(0, rig.P2.CurrentHealth);
            Assert.AreEqual(timerAtSequenceStart, timerDuringSequenceMin, "RoundTimerTicks must stay frozen throughout Ultimate sequence.");
            Assert.AreEqual(timerAtSequenceStart, timerDuringSequenceMax, "RoundTimerTicks must stay frozen throughout Ultimate sequence.");
            Assert.AreEqual(MatchPhase.RoundOver, rig.Match.Phase, "K.O. must trigger cleanly immediately after sequence finishes.");
            Assert.AreEqual("K.O.!", rig.Match.BannerText);
        }

        [Test]
        public void UltimateCancelFromNormal_WorksOnHit_AndAppliesMinimum70PercentScalingFloor()
        {
            UltimateRig rig = CreateAssetRig("Jamal", "Tiago");
            rig.P1.SetSimPositionX(-0.55f);
            rig.P2.SetSimPositionX(0.55f);
            rig.Sim.ForceUpdateFacing();
            rig.P1.SetSuperGauge(150);

            int hpBefore = rig.P2.CurrentHealth;
            int lpDamage = 0;
            int ultTotalDamage = 0;
            bool sequenceStarted = false;
            bool sequenceEnded = false;

            rig.Sim.OnUltimateSequenceStarted += (_, _, _) => sequenceStarted = true;
            rig.Sim.OnUltimateSequenceStepImpact += (_, _, _, _, _, dealt, _, _) => ultTotalDamage += dealt;
            rig.Sim.OnUltimateSequenceEnded += (_, _) => sequenceEnded = true;

            // 1. Land LightPunch first
            rig.P1.InputHandler.BufferButton(FighterInputButton.LightPunch);
            for (int i = 0; i < 30; i++)
            {
                rig.Sim.StepSimulationTicks(1);
                if (rig.P1.HasRegisteredHit && rig.Sim.HitstopTicksRemaining == 0)
                {
                    lpDamage = hpBefore - rig.P2.CurrentHealth;
                    break;
                }
            }

            Assert.Greater(lpDamage, 0, "LightPunch must connect first.");
            Assert.AreEqual(FighterState.Attack, rig.P1.State);
            Assert.AreEqual(AttackType.LightPunch, rig.P1.CurrentAttack);

            // 2. Cancel LightPunch on hit into Ultimate (Block + Special)
            rig.P1.InputHandler.BufferUltimateInput(rig.Sim.CurrentTick + 1);
            rig.Sim.StepSimulationTicks(1);
            Assert.AreEqual(AttackType.Ultimate, rig.P1.CurrentAttack, "LightPunch must cancel into Ultimate on hit.");

            // 3. Step through flash + starter + 4-hit choreography
            for (int i = 0; i < 260 && !sequenceEnded; i++)
            {
                rig.Sim.StepSimulationTicks(1);
            }

            Assert.IsTrue(sequenceStarted, "Combo-canceled Ultimate starter must connect and start choreography.");
            Assert.IsTrue(sequenceEnded);

            const int rawJamalDamage = 355;
            int minExpected70Pct = Mathf.FloorToInt(rawJamalDamage * 0.70f);
            Assert.GreaterOrEqual(ultTotalDamage, minExpected70Pct, $"Combo-canceled Ultimate must respect >= 70% scaling floor (got {ultTotalDamage}/{rawJamalDamage}).");
            Assert.Less(ultTotalDamage, rawJamalDamage, "Combo-canceled Ultimate should still be slightly scaled compared to raw 100%.");
            Assert.AreEqual(lpDamage + ultTotalDamage, hpBefore - rig.P2.CurrentHealth);
        }

        [Test]
        public void AllEightFighterDataAssets_HaveValidUniqueUltimatesWithFourStepsAndFinisher()
        {
            string[] names = { "Jamal", "Tiago", "Jomps", "Rochard", "Isaac", "Enomoto", "Gabubu", "Inganeis" };
            int[] expectedTotals = { 355, 335, 330, 325, 330, 340, 330, 370 };
            var uniqueNames = new HashSet<string>();

            for (int i = 0; i < names.Length; i++)
            {
                string fighterName = names[i];
                string dataPath = $"Assets/UnDFight/Data/FighterData_{fighterName}.asset";
                FighterData data = AssetDatabase.LoadAssetAtPath<FighterData>(dataPath);
                Assert.IsNotNull(data, $"Missing {dataPath}");

                Assert.IsNotNull(data.ultimateStarter, $"{fighterName} missing ultimateStarter.");
                Assert.AreEqual(AttackType.Ultimate, data.ultimateStarter.attackType);
                Assert.AreEqual(FighterData.UltimateSuperCost, data.ultimateStarter.superCost);
                Assert.AreEqual(20, data.ultimateStarter.superFreezeTicks);
                Assert.AreEqual(25, data.ultimateStarter.chipDamage);
                Assert.AreEqual(6, data.ultimateStarter.activeTicks);
                Assert.AreEqual(6.4f, data.ultimateStarter.lungeSpeed, 0.01f);
                Assert.AreEqual(1, data.ultimateStarter.armorStartTick);
                Assert.AreEqual(data.ultimateStarter.startupTicks + data.ultimateStarter.activeTicks, data.ultimateStarter.armorEndTick);
                Assert.AreEqual(data.ultimateStarter, data.GetMoveData(AttackType.Ultimate));

                Assert.IsNotNull(data.ultimateMove, $"{fighterName} missing ultimateMove.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(data.ultimateMove.ultimateName), $"{fighterName} ultimateName must not be empty.");
                Assert.IsTrue(uniqueNames.Add(data.ultimateMove.ultimateName), $"Duplicate ultimateName '{data.ultimateMove.ultimateName}' on {fighterName}.");
                Assert.IsNotNull(data.ultimateMove.steps);
                Assert.AreEqual(4, data.ultimateMove.steps.Length, $"{fighterName} ultimateMove must have exactly 4 steps.");
                Assert.Greater(data.ultimateMove.steps[2].defenderLaunchVelocityY, 0f, $"{fighterName} Step 3 must define mini-launch velocity.");
                Assert.IsTrue(data.ultimateMove.steps[2].triggerStageShockwave, $"{fighterName} Step 3 must trigger medium stage shockwave.");
                Assert.IsTrue(data.ultimateMove.steps[3].isFinisher, $"{fighterName} last ultimate step must have isFinisher == true.");
                Assert.IsTrue(data.ultimateMove.steps[3].triggerStageShockwave, $"{fighterName} finisher step must trigger stage shockwave.");

                int sum = 0;
                for (int s = 0; s < data.ultimateMove.steps.Length; s++)
                {
                    UltimateChoreographyStep step = data.ultimateMove.steps[s];
                    Assert.Greater(step.durationTicks, 0);
                    Assert.GreaterOrEqual(step.impactTick, 1);
                    Assert.LessOrEqual(step.impactTick, step.durationTicks);
                    Assert.Greater(step.damage, 0);
                    if (s < 3)
                    {
                        Assert.IsFalse(step.isFinisher, $"{fighterName} intermediate step {s} must not be marked isFinisher.");
                    }
                    sum += step.damage;
                }

                Assert.AreEqual(expectedTotals[i], sum, $"{fighterName} Ultimate 4-step damage sum mismatch.");
            }
        }

        [Test]
        public void FightCameraController_UltimateFocusAndStepShots_ZoomCloserRespectBoundsAndResetOnEnd()
        {
            UltimateRig rig = CreateAssetRig("Jamal", "Tiago");

            GameObject camGo = Track(new GameObject("Test_UltimateCamera"));
            FightCameraController cam = camGo.AddComponent<FightCameraController>();
            GameObject midpointGo = Track(new GameObject("Test_FocusMidpoint"));
            cam.ConfigureTargets(rig.P1.transform, rig.P2.transform, midpointGo.transform);

            // Bind camera to simulation
            rig.Sim.SetParticipants(rig.P1, rig.P2, cam);
            rig.P1.InputHandler.SetSimulatedInput(default, true);
            rig.P2.InputHandler.SetSimulatedInput(default, true);

            // Place near right arena edge to verify camera bounds clamping
            rig.P1.SetSimPositionX(6.1f);
            rig.P2.SetSimPositionX(7.1f);
            rig.Sim.ForceUpdateFacing();
            rig.P1.SetSuperGauge(150);

            Assert.IsFalse(cam.IsUltimateCameraActive);

            bool sequenceEnded = false;
            rig.Sim.OnUltimateSequenceEnded += (_, _) => sequenceEnded = true;

            rig.P1.InputHandler.BufferUltimateInput(rig.Sim.CurrentTick + 1);
            rig.Sim.StepSimulationTicks(1);

            Assert.IsTrue(cam.IsUltimateCameraActive, "Camera must activate Ultimate cinematic mode during Ultimate flash.");

            float minObservedDistance = float.MaxValue;
            float maxObservedYaw = float.MinValue;
            float minObservedYaw = float.MaxValue;
            bool observedDuringSequence = false;
            float minAllowedMidX = cam.StageMinX + 1.5f;
            float maxAllowedMidX = cam.StageMaxX - 1.5f;

            for (int i = 0; i < 260; i++)
            {
                rig.Sim.StepSimulationTicks(1);
                if (cam.CurrentDistance < minObservedDistance)
                {
                    minObservedDistance = cam.CurrentDistance;
                }
                if (cam.CurrentUltimateYawOffset > maxObservedYaw)
                {
                    maxObservedYaw = cam.CurrentUltimateYawOffset;
                }
                if (cam.CurrentUltimateYawOffset < minObservedYaw)
                {
                    minObservedYaw = cam.CurrentUltimateYawOffset;
                }
                if (rig.Sim.IsUltimateSequenceActive && cam.IsUltimateCameraActive)
                {
                    observedDuringSequence = true;
                    // Focus midpoint must respect arena bounds (allowing max shake offset margin)
                    Assert.GreaterOrEqual(midpointGo.transform.position.x, minAllowedMidX - 0.30f);
                    Assert.LessOrEqual(midpointGo.transform.position.x, maxAllowedMidX + 0.30f);
                    Assert.GreaterOrEqual(midpointGo.transform.position.y, cam.HeightOffset * 0.70f);
                }
                if (sequenceEnded)
                {
                    break;
                }
            }

            Assert.IsTrue(observedDuringSequence, "Camera must remain active during Ultimate choreography steps.");
            Assert.IsTrue(sequenceEnded);
            Assert.Less(minObservedDistance, cam.MinDistance, "Ultimate camera must zoom closer than standard MinDistance.");
            Assert.Greater(maxObservedYaw, 2.0f, "Ultimate camera must dynamically swing to positive yaw angles.");
            Assert.Less(minObservedYaw, -2.0f, "Ultimate camera must dynamically swing to negative yaw angles.");
            Assert.IsFalse(cam.IsUltimateCameraActive, "Camera must cleanly exit Ultimate mode when sequence ends.");

            // Step post-sequence ticks to confirm camera yaw returns smoothly back to 0 deg
            rig.Sim.StepSimulationTicks(40);
            Assert.AreEqual(0f, cam.CurrentUltimateYawOffset, 0.05f, "Camera yaw must smoothly return to 0f after Ultimate ends.");
        }

        [Test]
        public void FightHUD_ThreeBarMetersAndUltimateBanner_UpdateAcrossTiersAndClearAfterSequence()
        {
            Sprite white = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UnDFight/Art/Textures/UI_White.png");
            Sprite bladeLeft = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UnDFight/Art/UI/UI_BladeBarLeft.png");
            Sprite bladeRight = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UnDFight/Art/UI/UI_BladeBarRight.png");
            Sprite diamond = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UnDFight/Art/UI/UI_Diamond.png");
            Sprite circle = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UnDFight/Art/UI/UI_CircleBadge.png");
            Sprite emblem = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UnDFight/Art/UI/Logo_UnDF_Emblem.png");
            Sprite softSweep = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UnDFight/Art/UI/UI_SoftSweep.png");

            UltimateRig rig = CreateAssetRig("Jamal", "Tiago", withMatchManager: true);
            GameObject canvasGo = Track(new GameObject("Test_UltimateHUDCanvas", typeof(RectTransform), typeof(Canvas)));
            FightHUD hud = canvasGo.AddComponent<FightHUD>();
            hud.ConfigureThemeSprites(white, bladeLeft, bladeRight, diamond, circle, emblem, softSweep);
            hud.BuildMkxUI(canvasGo.transform);
            hud.Configure(rig.Sim, rig.Match);

            Assert.AreEqual(3, hud.MeterSegmentCount);

            // 0 gauge -> ENERGIA 0/3
            rig.P1.SetSuperGauge(0);
            hud.RefreshImmediate();
            StringAssert.Contains("0/3", hud.P1SuperStatusText);

            // 50 gauge -> EX PRONTO
            rig.P1.SetSuperGauge(50);
            hud.RefreshImmediate();
            StringAssert.Contains("EX", hud.P1SuperStatusText);

            // 100 gauge -> ESPECIAL PRONTO
            rig.P1.SetSuperGauge(100);
            hud.RefreshImmediate();
            StringAssert.Contains("ESPECIAL", hud.P1SuperStatusText);

            // 150 gauge -> DEFINITIVO PRONTO
            rig.P1.SetSuperGauge(150);
            hud.RefreshImmediate();
            StringAssert.Contains("DEFINITIVO", hud.P1SuperStatusText);

            // Trigger Ultimate flash -> center BannerPanel stays OFF; Ultimate name appears in attacker's side combo widget
            bool sequenceEnded = false;
            string hit1LabelObserved = string.Empty;
            string hit4NumberObserved = string.Empty;
            string hit4LabelObserved = string.Empty;
            string hit4DetailObserved = string.Empty;
            bool letterboxActivated = false;

            rig.Sim.OnUltimateSequenceStarted += (_, _, _) =>
            {
                letterboxActivated = hud.IsUltimateLetterboxTargetVisible;
            };
            rig.Sim.OnUltimateSequenceStepImpact += (_, _, stepIndex, _, _, _, _, _) =>
            {
                Assert.IsFalse(hud.IsBannerVisible, "Center BannerPanel must remain hidden throughout Ultimate sequence.");
                if (stepIndex == 0)
                {
                    hit1LabelObserved = hud.P1ComboHitsLabel;
                }
                else if (stepIndex == 3)
                {
                    hit4NumberObserved = hud.P1ComboNumberText;
                    hit4LabelObserved = hud.P1ComboHitsLabel;
                    hit4DetailObserved = hud.P1ComboDetailText;
                }
            };
            rig.Sim.OnUltimateSequenceEnded += (_, _) => sequenceEnded = true;

            rig.P1.SetSimPositionX(-0.75f);
            rig.P2.SetSimPositionX(0.75f);
            rig.Sim.ForceUpdateFacing();
            rig.P1.InputHandler.BufferUltimateInput(rig.Sim.CurrentTick + 1);
            rig.Sim.StepSimulationTicks(1);

            Assert.IsFalse(hud.IsBannerVisible, "Center BannerPanel must NOT display Ultimate name.");
            Assert.IsTrue(hud.IsP1ComboVisible, "Attacker side combo widget must display immediately on Ultimate flash.");
            Assert.AreEqual("ULT", hud.P1ComboNumberText);
            Assert.AreEqual("DEFINITIVO", hud.P1ComboHitsLabel);
            StringAssert.Contains("COLAPSO DO ASFALTO", hud.P1ComboDetailText);

            // Step to sequence completion
            for (int i = 0; i < 260 && !sequenceEnded; i++)
            {
                rig.Sim.StepSimulationTicks(1);
                Assert.IsFalse(hud.IsBannerVisible, "Center BannerPanel must stay hidden during Ultimate choreography.");
            }

            Assert.IsTrue(sequenceEnded);
            Assert.IsTrue(letterboxActivated, "Cinematic letterbox must activate when Ultimate sequence starts.");
            Assert.IsFalse(hud.IsUltimateLetterboxTargetVisible, "Cinematic letterbox must close when Ultimate sequence ends.");
            Assert.AreEqual("HIT", hit1LabelObserved, "1-hit combo label must use singular 'HIT'.");
            Assert.AreEqual("4", hit4NumberObserved);
            Assert.AreEqual("HITS", hit4LabelObserved, "Multi-hit combo label must use plural 'HITS'.");
            StringAssert.Contains("COLAPSO DO ASFALTO", hit4DetailObserved);
            StringAssert.Contains("355 DANO", hit4DetailObserved);
            Assert.IsTrue(hud.IsP1ComboVisible, "Combo widget remains visible briefly after finisher.");
            Assert.IsFalse(hud.IsBannerVisible, "Center BannerPanel remains clear when defender survives.");
        }

        [Test]
        public void AllFourCombatArenaScenes_HaveThreeBarFightHudSerialized()
        {
            string[] arenaScenePaths =
            {
                "Assets/UnDFight/Scenes/Arena_Favela.unity",
                "Assets/UnDFight/Scenes/Arena_UnDF.unity",
                "Assets/UnDFight/Scenes/Arena_Cadeia.unity",
                "Assets/UnDFight/Scenes/Training.unity"
            };

            foreach (string scenePath in arenaScenePaths)
            {
                Scene loaded = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
                try
                {
                    FightHUD foundHud = null;
                    foreach (GameObject root in loaded.GetRootGameObjects())
                    {
                        foundHud = root.GetComponentInChildren<FightHUD>(true);
                        if (foundHud != null) break;
                    }

                    Assert.IsNotNull(foundHud, $"FightHUD missing in {scenePath}");
                    Assert.AreEqual(3, foundHud.MeterSegmentCount, $"FightHUD.MeterSegmentCount must be 3 in {scenePath}");
                    Assert.AreEqual(2, foundHud.GetMeterDividerCount(0), $"P1 energy meter must have 2 dividers in {scenePath}");
                    Assert.AreEqual(2, foundHud.GetMeterDividerCount(1), $"P2 energy meter must have 2 dividers in {scenePath}");
                    Assert.AreEqual(3, foundHud.GetMeterMedallionCount(0), $"P1 energy meter must have 3 medallions (EX/S/ULT) in {scenePath}");
                    Assert.AreEqual(3, foundHud.GetMeterMedallionCount(1), $"P2 energy meter must have 3 medallions (EX/S/ULT) in {scenePath}");
                    Assert.IsNotNull(foundHud.UltimateLetterboxTop, $"UltimateLetterboxTop must be serialized in {scenePath}");
                    Assert.IsNotNull(foundHud.UltimateLetterboxBottom, $"UltimateLetterboxBottom must be serialized in {scenePath}");
                }
                finally
                {
                    EditorSceneManager.CloseScene(loaded, removeScene: true);
                }
            }
        }
    }
}
