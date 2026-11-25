using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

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

            UltimateRig rig = CreateAssetRig("Lucas", "Tiago");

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
            UltimateRig rigBlock = CreateAssetRig("Lucas", "Tiago");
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
            UltimateRig rigWhiff = CreateAssetRig("Lucas", "Tiago");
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
            AssertCleanUltimateExecution("Lucas", "Tiago", expectedName: "COLAPSO DO ASFALTO", expectedTotalDamage: 355);
            AssertCleanUltimateExecution("Ibaneis", "Lucas", expectedName: "DECRETO SUPREMO", expectedTotalDamage: 370);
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
            Assert.AreEqual(22, flashFreezeTicks);
            Assert.AreEqual(0, rig.P1.SuperGauge);

            bool observedActive = false;
            for (int i = 0; i < 240; i++)
            {
                rig.Sim.StepSimulationTicks(1);
                if (rig.Sim.IsUltimateSequenceActive)
                {
                    observedActive = true;
                    Assert.AreEqual(0, rig.P1.SuperGauge, "Attacker must gain 0 meter during Ultimate sequence.");
                    Assert.AreEqual(0, rig.P2.SuperGauge, "Defender must gain 0 meter during Ultimate sequence.");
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
            UltimateRig rig = CreateAssetRig("Lucas", "Tiago", withMatchManager: true);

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

            for (int i = 0; i < 240; i++)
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
            UltimateRig rig = CreateAssetRig("Lucas", "Tiago");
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
            for (int i = 0; i < 240 && !sequenceEnded; i++)
            {
                rig.Sim.StepSimulationTicks(1);
            }

            Assert.IsTrue(sequenceStarted, "Combo-canceled Ultimate starter must connect and start choreography.");
            Assert.IsTrue(sequenceEnded);

            const int rawLucasDamage = 355;
            int minExpected70Pct = Mathf.FloorToInt(rawLucasDamage * 0.70f);
            Assert.GreaterOrEqual(ultTotalDamage, minExpected70Pct, $"Combo-canceled Ultimate must respect >= 70% scaling floor (got {ultTotalDamage}/{rawLucasDamage}).");
            Assert.Less(ultTotalDamage, rawLucasDamage, "Combo-canceled Ultimate should still be slightly scaled compared to raw 100%.");
            Assert.AreEqual(lpDamage + ultTotalDamage, hpBefore - rig.P2.CurrentHealth);
        }

        [Test]
        public void AllEightFighterDataAssets_HaveValidUniqueUltimatesWithFourStepsAndFinisher()
        {
            string[] names = { "Lucas", "Tiago", "Jompes", "Rochard", "Isaac", "Enomoto", "Gabubu", "Ibaneis" };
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
                Assert.AreEqual(22, data.ultimateStarter.superFreezeTicks);
                Assert.AreEqual(25, data.ultimateStarter.chipDamage);
                Assert.AreEqual(2, data.ultimateStarter.armorStartTick);
                Assert.AreEqual(12, data.ultimateStarter.armorEndTick);
                Assert.AreEqual(data.ultimateStarter, data.GetMoveData(AttackType.Ultimate));

                Assert.IsNotNull(data.ultimateMove, $"{fighterName} missing ultimateMove.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(data.ultimateMove.ultimateName), $"{fighterName} ultimateName must not be empty.");
                Assert.IsTrue(uniqueNames.Add(data.ultimateMove.ultimateName), $"Duplicate ultimateName '{data.ultimateMove.ultimateName}' on {fighterName}.");
                Assert.IsNotNull(data.ultimateMove.steps);
                Assert.AreEqual(4, data.ultimateMove.steps.Length, $"{fighterName} ultimateMove must have exactly 4 steps.");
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
    }
}
