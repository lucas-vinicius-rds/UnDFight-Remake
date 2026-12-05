using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace UnDFight.Tests
{
    public class ArcadeTowerAndProgressionTests
    {
        private readonly List<Object> _createdObjects = new List<Object>();
        private string _tempDir;
        private string _tempProgressPath;

        [SetUp]
        public void SetUp()
        {
            GameSessionState.Reset();
            _tempDir = Path.Combine(Path.GetTempPath(), "UnDFight_TowerTests_" + Path.GetRandomFileName());
            Directory.CreateDirectory(_tempDir);
            _tempProgressPath = Path.Combine(_tempDir, "undfight_progress.json");
            ProgressionManager.SetCustomFilePathForTesting(_tempProgressPath);
            ProgressionManager.ResetProgress(_tempProgressPath, save: true);
        }

        [TearDown]
        public void TearDown()
        {
            GameSessionState.Reset();
            ProgressionManager.SetCustomFilePathForTesting(null);

            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();

            if (!string.IsNullOrEmpty(_tempDir) && Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }

        private T Track<T>(T obj) where T : Object
        {
            _createdObjects.Add(obj);
            return obj;
        }

        private Sprite CreateTestSprite()
        {
            var tex = Track(new Texture2D(2, 2, TextureFormat.RGBA32, false));
            return Track(Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f)));
        }

        [Test]
        public void ProgressionManager_SaveLoadResetAndUnlockInganeis_PersistsCleanlyToJson()
        {
            var jamal = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Jamal.asset");
            var inganeis = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Inganeis.asset");
            Assert.IsNotNull(jamal);
            Assert.IsNotNull(inganeis);

            // Inganeis is locked by default; regular fighters are unlocked by default
            Assert.IsTrue(inganeis.isSecretBoss);
            Assert.IsFalse(inganeis.unlockedByDefault);
            Assert.IsTrue(ProgressionManager.IsFighterUnlocked(jamal));
            Assert.IsFalse(ProgressionManager.IsFighterUnlocked(inganeis));

            // First unlock returns true and persists to disk
            Assert.IsTrue(ProgressionManager.UnlockFighter(inganeis, _tempProgressPath));
            Assert.IsTrue(File.Exists(_tempProgressPath));
            Assert.IsTrue(ProgressionManager.IsFighterUnlocked(inganeis));

            // Subsequent unlock returns false (already unlocked)
            Assert.IsFalse(ProgressionManager.UnlockFighter(inganeis, _tempProgressPath));

            // Reload from disk into a fresh instance confirms persistence
            GameProgressionData reloaded = ProgressionManager.Load(_tempProgressPath);
            Assert.IsTrue(ProgressionManager.IsFighterUnlocked(inganeis, reloaded));
            Assert.AreEqual(1, reloaded.unlockedFighterNames.Count);
            Assert.AreEqual("Inganeis", reloaded.unlockedFighterNames[0]);

            // Reset restores default locked state
            ProgressionManager.ResetProgress(_tempProgressPath, save: true);
            Assert.IsFalse(ProgressionManager.IsFighterUnlocked(inganeis));
            GameProgressionData afterReset = ProgressionManager.Load(_tempProgressPath);
            Assert.AreEqual(0, afterReset.unlockedFighterNames.Count);
            Assert.AreEqual(0, afterReset.towerCompletionsCount);
            Assert.AreEqual(-1, afterReset.highestTowerDifficultyCleared);
        }

        [Test]
        public void ProgressionManager_RecordTowerVictory_TracksCompletionsDifficultyAndFirstBossUnlock()
        {
            var jamal = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Jamal.asset");
            var tiago = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Tiago.asset");
            var inganeis = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Inganeis.asset");

            // First Tower completion on Medium unlocks Inganeis
            bool unlockedFirst = ProgressionManager.RecordTowerVictory(jamal, CpuDifficulty.Medium, inganeis, _tempProgressPath);
            Assert.IsTrue(unlockedFirst);
            Assert.IsTrue(ProgressionManager.IsFighterUnlocked(inganeis));

            GameProgressionData p1 = ProgressionManager.Load(_tempProgressPath);
            Assert.AreEqual(1, p1.towerCompletionsCount);
            Assert.AreEqual((int)CpuDifficulty.Medium, p1.highestTowerDifficultyCleared);
            Assert.IsTrue(p1.ContainsTowerWinnerName("Jamal"));

            // Second completion on Hard with Tiago returns false (already unlocked) and updates stats
            bool unlockedSecond = ProgressionManager.RecordTowerVictory(tiago, CpuDifficulty.Hard, inganeis, _tempProgressPath);
            Assert.IsFalse(unlockedSecond);

            GameProgressionData p2 = ProgressionManager.Load(_tempProgressPath);
            Assert.AreEqual(2, p2.towerCompletionsCount);
            Assert.AreEqual((int)CpuDifficulty.Hard, p2.highestTowerDifficultyCleared);
            Assert.AreEqual(2, p2.towerCompletedByFighters.Count);
            Assert.IsTrue(p2.ContainsTowerWinnerName("Tiago"));
        }

        [Test]
        public void ProgressionManager_Load_MigratesLegacyFighterNamesWithoutDuplicates()
        {
            string legacyJson = @"{
                ""unlockedFighterNames"": [""Ibaneis"", ""Lucas"", ""Jompes"", ""Inganeis"", ""lucas""],
                ""towerCompletedByFighters"": [""Lucas"", ""Jompes"", ""Ibaneis"", ""Jomps""],
                ""towerCompletionsCount"": 3,
                ""highestTowerDifficultyCleared"": 2
            }";
            System.IO.File.WriteAllText(_tempProgressPath, legacyJson);

            GameProgressionData loaded = ProgressionManager.Load(_tempProgressPath);
            Assert.IsNotNull(loaded);
            CollectionAssert.AreEqual(
                new[] { "Inganeis", "Jamal", "Jomps" },
                loaded.unlockedFighterNames);
            CollectionAssert.AreEqual(
                new[] { "Jamal", "Jomps", "Inganeis" },
                loaded.towerCompletedByFighters);
            Assert.IsTrue(loaded.ContainsUnlockedFighterName("Inganeis"));
            Assert.IsTrue(loaded.ContainsTowerWinnerName("Jamal"));
            Assert.IsTrue(loaded.ContainsTowerWinnerName("Jomps"));
        }

        [Test]
        public void ArcadeTowerRun_BuildRun_Produces7Matches6UniqueRegularsAndBossInganeisAtArenaCadeia()
        {
            var fighterRoster = AssetDatabase.LoadAssetAtPath<FighterRoster>("Assets/UnDFight/Data/FighterRoster.asset");
            var stageRoster = AssetDatabase.LoadAssetAtPath<StageRoster>("Assets/UnDFight/Data/StageRoster.asset");
            var jamal = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Jamal.asset");
            var inganeis = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Inganeis.asset");
            Assert.IsNotNull(fighterRoster);
            Assert.IsNotNull(stageRoster);

            ArcadeTowerRun run = ArcadeTowerRun.BuildRun(jamal, fighterRoster, stageRoster, CpuDifficulty.Medium, randomSeed: 12345);

            Assert.AreEqual(7, run.TotalMatches);
            Assert.AreSame(jamal, run.PlayerFighter);
            Assert.AreEqual(0, run.CurrentMatchIndex);
            Assert.AreEqual(0, run.ContinuesUsed);
            Assert.IsFalse(run.IsCompleted);

            // First 6 opponents must be unique regular fighters, never repeating the player or the boss
            var seenRegulars = new HashSet<FighterData>();
            for (int i = 0; i < 6; i++)
            {
                ArcadeTowerStageEntry entry = run.Matches[i];
                Assert.IsNotNull(entry.opponent, $"Match {i + 1} missing opponent");
                Assert.IsFalse(entry.isBossMatch, $"Match {i + 1} must not be marked boss");
                Assert.IsFalse(entry.opponent.isSecretBoss, $"Match {i + 1} opponent must not be secret boss");
                Assert.AreNotSame(jamal, entry.opponent, $"Match {i + 1} must not repeat player fighter");
                Assert.IsTrue(seenRegulars.Add(entry.opponent), $"Match {i + 1} repeated opponent {entry.opponent.fighterName}");
                Assert.IsNotNull(stageRoster.FindBySceneName(entry.stageSceneName), $"Invalid stage scene {entry.stageSceneName}");
            }
            Assert.AreEqual(6, seenRegulars.Count);

            // Atmospheric progression across the 6 regular matches
            Assert.AreEqual("Arena_Favela", run.Matches[0].stageSceneName);
            Assert.AreEqual(StageWeatherVariant.Day, run.Matches[0].weather);
            Assert.AreEqual("Arena_UnDF", run.Matches[1].stageSceneName);
            Assert.AreEqual(StageWeatherVariant.Day, run.Matches[1].weather);
            Assert.AreEqual("Arena_UnDF", run.Matches[2].stageSceneName);
            Assert.AreEqual(StageWeatherVariant.Night, run.Matches[2].weather);
            Assert.AreEqual("Arena_Favela", run.Matches[3].stageSceneName);
            Assert.AreEqual(StageWeatherVariant.Night, run.Matches[3].weather);
            Assert.AreEqual("Arena_Favela", run.Matches[4].stageSceneName);
            Assert.AreEqual(StageWeatherVariant.RainyNight, run.Matches[4].weather);
            Assert.AreEqual("Arena_UnDF", run.Matches[5].stageSceneName);
            Assert.AreEqual(StageWeatherVariant.RainyNight, run.Matches[5].weather);

            // 7th match is always Secret Final Boss Inganeis at Arena_Cadeia (fixed Day/Indoor) on Hard for Medium base
            ArcadeTowerStageEntry bossMatch = run.Matches[6];
            Assert.IsTrue(bossMatch.isBossMatch);
            Assert.AreSame(inganeis, bossMatch.opponent);
            Assert.AreEqual("Arena_Cadeia", bossMatch.stageSceneName);
            Assert.AreEqual(StageWeatherVariant.Day, bossMatch.weather);
            Assert.AreEqual(CpuDifficulty.Hard, bossMatch.cpuDifficulty);
            Assert.IsNotNull(stageRoster.FindBySceneName(bossMatch.stageSceneName));

            // Easy base scales Boss to Medium
            ArcadeTowerRun easyRun = ArcadeTowerRun.BuildRun(jamal, fighterRoster, stageRoster, CpuDifficulty.Easy, randomSeed: 7);
            Assert.AreEqual(CpuDifficulty.Easy, easyRun.Matches[0].cpuDifficulty);
            Assert.AreEqual(CpuDifficulty.Medium, easyRun.Matches[6].cpuDifficulty);

            // Playing as unlocked Inganeis still produces 6 distinct regular opponents + Boss Inganeis at match 7
            ArcadeTowerRun bossPlayerRun = ArcadeTowerRun.BuildRun(inganeis, fighterRoster, stageRoster, CpuDifficulty.Hard, randomSeed: 99);
            Assert.AreEqual(7, bossPlayerRun.TotalMatches);
            var seenForBossRun = new HashSet<FighterData>();
            for (int i = 0; i < 6; i++)
            {
                Assert.IsFalse(bossPlayerRun.Matches[i].opponent.isSecretBoss);
                Assert.IsTrue(seenForBossRun.Add(bossPlayerRun.Matches[i].opponent));
            }
            Assert.AreSame(inganeis, bossPlayerRun.Matches[6].opponent);
        }

        [Test]
        public void CharacterSelectController_BlocksLockedInganeisAndAllowsSelectionImmediatelyAfterUnlock()
        {
            var fighterRoster = AssetDatabase.LoadAssetAtPath<FighterRoster>("Assets/UnDFight/Data/FighterRoster.asset");
            var stageRoster = AssetDatabase.LoadAssetAtPath<StageRoster>("Assets/UnDFight/Data/StageRoster.asset");
            var inganeis = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Inganeis.asset");
            Assert.IsNotNull(fighterRoster);
            Assert.IsNotNull(inganeis);

            int inganeisIdx = fighterRoster.IndexOf(inganeis);
            Assert.AreEqual(7, inganeisIdx);

            var canvasGo = Track(new GameObject("TestTowerSelectCanvas", typeof(RectTransform), typeof(Canvas)));
            var p1Anchor = Track(new GameObject("P1Anchor")).transform;
            var p2Anchor = Track(new GameObject("P2Anchor")).transform;
            var ctrl = canvasGo.AddComponent<CharacterSelectController>();
            Sprite sprite = CreateTestSprite();

            GameSessionState.SelectMode(GameMode.ArcadeTower);
            ctrl.ConfigureReferences(fighterRoster, stageRoster, sprite, p1Anchor, p2Anchor);
            ctrl.BuildUI(canvasGo.transform, sprite);

            Transform grid = canvasGo.transform.Find("RosterGridPanel/Grid");
            Assert.IsNotNull(grid);
            var inganeisCardName = grid.GetChild(inganeisIdx).Find("Name")?.GetComponent<TextMeshProUGUI>();
            var inganeisCardBadge = grid.GetChild(inganeisIdx).Find("Badge")?.GetComponent<TextMeshProUGUI>();

            // While locked: card shows "???" + "BLOQUEADO", preview is hidden, confirmation is blocked
            ctrl.SetP1Index(inganeisIdx);
            Assert.AreEqual("???", inganeisCardName.text);
            Assert.AreEqual("BLOQUEADO", inganeisCardBadge.text);
            Assert.AreEqual("???", ctrl.P1NameText.text);
            StringAssert.Contains("MODO TORRE", ctrl.P1StatusText.text);
            Assert.IsFalse(ctrl.HasP1PreviewInstance, "Locked fighter must not instantiate 3D preview");
            Assert.IsFalse(ctrl.TryConfirmP1(), "Locked Inganeis must not be confirmable");
            Assert.IsFalse(ctrl.P1Confirmed);
            Assert.AreEqual(CharacterSelectController.SelectStep.FighterPick, ctrl.CurrentStep);

            // Unlock Inganeis -> immediately displays name/badge, instantiates preview, and confirms into TowerLadder
            Assert.IsTrue(ProgressionManager.UnlockFighter(inganeis, _tempProgressPath));
            ctrl.RefreshAll();

            Assert.AreEqual("INGANEIS", inganeisCardName.text);
            Assert.AreEqual("INGANEIS", ctrl.P1NameText.text);
            Assert.IsTrue(ctrl.HasP1PreviewInstance, "Unlocked Inganeis must restore 3D preview");
            Assert.IsTrue(ctrl.TryConfirmP1(), "Unlocked Inganeis must be selectable");
            Assert.IsTrue(ctrl.P1Confirmed);
            Assert.AreEqual(CharacterSelectController.SelectStep.TowerLadder, ctrl.CurrentStep);
            Assert.IsTrue(ctrl.IsTowerLadderOpen);
            Assert.IsNotNull(GameSessionState.ActiveTowerRun);
            Assert.AreEqual(7, GameSessionState.ActiveTowerRun.TotalMatches);
        }

        [Test]
        public void MatchManager_InArcadeTower_AutoEnablesCpuAndUnlocksInganeisOnBossDefeat()
        {
            var fighterRoster = AssetDatabase.LoadAssetAtPath<FighterRoster>("Assets/UnDFight/Data/FighterRoster.asset");
            var stageRoster = AssetDatabase.LoadAssetAtPath<StageRoster>("Assets/UnDFight/Data/StageRoster.asset");
            var jamal = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Jamal.asset");
            var inganeis = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Inganeis.asset");
            Assert.IsFalse(ProgressionManager.IsFighterUnlocked(inganeis));

            ArcadeTowerRun run = ArcadeTowerRun.BuildRun(jamal, fighterRoster, stageRoster, CpuDifficulty.Medium, randomSeed: 42);
            while (run.HasNextMatch)
            {
                run.AdvanceToNextMatch();
            }
            Assert.IsTrue(run.IsCurrentMatchBoss);
            run.ApplyCurrentMatchToSession();

            // Clone moves/fighters in memory so we can deliver an instant lethal hit cleanly
            var oneShotMove = Track(ScriptableObject.CreateInstance<MoveData>());
            oneShotMove.Configure("OneShot", AttackType.HeavyPunch, 4, 4, 10, 2000, 18, 12, 6, 2.0f, HitHeight.Mid, true, new Vector2(0.75f, 1.15f), new Vector2(1.0f, 0.55f));

            var testP1Data = Track(Object.Instantiate(jamal));
            testP1Data.heavyPunch = oneShotMove;
            var testBossData = Track(Object.Instantiate(inganeis));

            var simGo = Track(new GameObject("Test_TowerMatchSim"));
            var sim = simGo.AddComponent<FightSimulation>();
            var match = simGo.AddComponent<MatchManager>();

            var p1Go = Track(new GameObject("P1_Jamal"));
            p1Go.transform.position = new Vector3(-0.55f, 0f, 0f);
            p1Go.AddComponent<PlayerInputHandler>();
            var p1 = p1Go.AddComponent<FighterController>();
            p1.SetFighterData(testP1Data);

            var p2Go = Track(new GameObject("P2_Inganeis"));
            p2Go.transform.position = new Vector3(0.55f, 0f, 0f);
            p2Go.AddComponent<PlayerInputHandler>();
            var p2 = p2Go.AddComponent<FighterController>();
            p2.SetFighterData(testBossData);

            sim.SetParticipants(p1, p2);
            match.InitializeMatch(sim, trainingModeOverride: false);

            // Verify CPU AI was automatically enabled and configured for ArcadeTower Boss difficulty (Hard)
            Assert.IsNotNull(sim.CpuAi, "MatchManager must attach/wire CpuAiController in ArcadeTower");
            Assert.IsTrue(sim.CpuAi.IsEnabled, "CpuAiController must be enabled automatically in GameMode.ArcadeTower");
            Assert.AreEqual(CpuDifficulty.Hard, sim.CpuAi.Difficulty);

            // Disable guard probability so P1 wins 2 rounds cleanly and triggers MatchOver
            sim.CpuAi.SetGuardProbabilityOverride(0f);

            for (int round = 0; round < match.RoundsToWin; round++)
            {
                match.SkipIntroToFighting();
                p1.SetSimPositionX(-0.52f);
                p2.SetSimPositionX(0.52f);
                sim.ForceUpdateFacing();
                p1.InputHandler.SetSimulatedInput(default, true);
                p1.InputHandler.BufferButton(FighterInputButton.HeavyPunch);

                for (int t = 0; t < 25 && match.Phase == MatchPhase.Fighting; t++)
                {
                    sim.StepSimulationTicks(1);
                }
                Assert.AreEqual(MatchPhase.RoundOver, match.Phase, $"Expected RoundOver after KO in round {round + 1}");

                // Step through RoundOver until next RoundIntro or MatchOver
                for (int t = 0; t < 200 && match.Phase == MatchPhase.RoundOver; t++)
                {
                    sim.StepSimulationTicks(1);
                }
            }

            Assert.AreEqual(MatchPhase.MatchOver, match.Phase);
            Assert.AreEqual(0, match.WinnerPlayerIndex);
            Assert.IsTrue(run.IsCompleted);
            Assert.IsTrue(run.UnlockedBossThisRun);
            Assert.IsTrue(ProgressionManager.IsFighterUnlocked(inganeis), "Defeating Boss Inganeis on Match 7 must unlock Inganeis permanently");

            GameProgressionData saved = ProgressionManager.Load(_tempProgressPath);
            Assert.AreEqual(1, saved.towerCompletionsCount);
            Assert.IsTrue(saved.ContainsUnlockedFighterName("Inganeis"));
            Assert.IsTrue(saved.ContainsTowerWinnerName("Jamal"));

            // Also verify FightMenuController renders Champion panel with Boss Unlock banner
            var menuCanvasGo = Track(new GameObject("Test_TowerMenuCanvas", typeof(RectTransform), typeof(Canvas)));
            var fightMenu = menuCanvasGo.AddComponent<FightMenuController>();
            fightMenu.Configure(sim, match, null, CreateTestSprite());
            fightMenu.BuildUI(menuCanvasGo.transform, CreateTestSprite());
            fightMenu.HandleMatchStateChanged(match);

            Assert.IsTrue(fightMenu.IsTowerMatchOverOpen);
            StringAssert.Contains("CAMPEÃO", fightMenu.TowerMatchOverTitle);
            Assert.IsTrue(fightMenu.IsBossUnlockBannerVisible);
            StringAssert.Contains("INGANEIS", fightMenu.TowerUnlockBannerText);
        }

        [Test]
        public void TowerMarkovSelector_ComputeTransitionDistribution_NormalizesToOneAndHandlesFallbacks()
        {
            var fighterRoster = AssetDatabase.LoadAssetAtPath<FighterRoster>("Assets/UnDFight/Data/FighterRoster.asset");
            var tiago = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Tiago.asset");
            Assert.IsNotNull(fighterRoster);
            Assert.IsNotNull(tiago);

            var candidates = new List<FighterData>();
            for (int i = 0; i < fighterRoster.Count; i++)
            {
                FighterData f = fighterRoster.GetFighter(i);
                if (f != null && !f.isSecretBoss && f != tiago)
                {
                    candidates.Add(f);
                }
            }
            Assert.AreEqual(6, candidates.Count);

            // Standard transition distribution sums to 1.0f with non-negative probabilities
            float[] probs = TowerMarkovSelector.ComputeTransitionDistribution(tiago, candidates, matchIndex: 0, totalRegularMatches: 6);
            Assert.AreEqual(candidates.Count, probs.Length);
            float sum = 0f;
            for (int i = 0; i < probs.Length; i++)
            {
                Assert.GreaterOrEqual(probs[i], 0f);
                sum += probs[i];
            }
            Assert.AreEqual(1.0f, sum, 1e-4f);

            // Null currentState still produces a valid normalized distribution using stage pacing
            float[] nullStateProbs = TowerMarkovSelector.ComputeTransitionDistribution(null, candidates, matchIndex: 2, totalRegularMatches: 6);
            Assert.AreEqual(candidates.Count, nullStateProbs.Length);
            float nullStateSum = 0f;
            for (int i = 0; i < nullStateProbs.Length; i++)
            {
                Assert.GreaterOrEqual(nullStateProbs[i], 0f);
                nullStateSum += nullStateProbs[i];
            }
            Assert.AreEqual(1.0f, nullStateSum, 1e-4f);

            // Unknown future fighter falls back safely to neutral rivalry (1.0f) and valid normalized distribution
            var unknownFighter = Track(ScriptableObject.CreateInstance<FighterData>());
            unknownFighter.fighterName = "LutadorDesconhecido";
            unknownFighter.archetype = FightingArchetype.StreetScrappy;
            unknownFighter.weightKg = 80f;

            var withUnknown = new List<FighterData>(candidates) { unknownFighter };
            float[] unknownProbs = TowerMarkovSelector.ComputeTransitionDistribution(unknownFighter, withUnknown, matchIndex: 3, totalRegularMatches: 6);
            Assert.AreEqual(withUnknown.Count, unknownProbs.Length);
            float unknownSum = 0f;
            for (int i = 0; i < unknownProbs.Length; i++)
            {
                Assert.GreaterOrEqual(unknownProbs[i], 0f);
                unknownSum += unknownProbs[i];
            }
            Assert.AreEqual(1.0f, unknownSum, 1e-4f);

            // Zero total weight (all-null candidates) falls back cleanly to uniform 1 / N
            var allNullCandidates = new List<FighterData> { null, null, null };
            float[] uniformFallback = TowerMarkovSelector.ComputeTransitionDistribution(tiago, allNullCandidates, matchIndex: 0, totalRegularMatches: 6);
            Assert.AreEqual(3, uniformFallback.Length);
            for (int i = 0; i < uniformFallback.Length; i++)
            {
                Assert.AreEqual(1f / 3f, uniformFallback[i], 1e-4f);
            }

            // Empty candidates returns empty array
            Assert.AreEqual(0, TowerMarkovSelector.ComputeTransitionDistribution(tiago, new List<FighterData>(), 0, 6).Length);
        }

        [Test]
        public void ArcadeTowerRun_BuildRun_WithHybridMarkov_IsDeterministicBySeedAndPreservesUniqueness()
        {
            var fighterRoster = AssetDatabase.LoadAssetAtPath<FighterRoster>("Assets/UnDFight/Data/FighterRoster.asset");
            var stageRoster = AssetDatabase.LoadAssetAtPath<StageRoster>("Assets/UnDFight/Data/StageRoster.asset");
            var tiago = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Tiago.asset");
            var inganeis = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Inganeis.asset");
            Assert.IsNotNull(fighterRoster);
            Assert.IsNotNull(stageRoster);
            Assert.IsNotNull(tiago);
            Assert.IsNotNull(inganeis);

            ArcadeTowerRun runA = ArcadeTowerRun.BuildRun(tiago, fighterRoster, stageRoster, CpuDifficulty.Medium, randomSeed: 202605);
            ArcadeTowerRun runB = ArcadeTowerRun.BuildRun(tiago, fighterRoster, stageRoster, CpuDifficulty.Medium, randomSeed: 202605);

            Assert.AreEqual(7, runA.TotalMatches);
            Assert.AreEqual(7, runB.TotalMatches);
            for (int i = 0; i < 7; i++)
            {
                Assert.AreSame(runA.Matches[i].opponent, runB.Matches[i].opponent, $"Seed determinism mismatch at match {i + 1}");
                Assert.AreEqual(runA.Matches[i].stageSceneName, runB.Matches[i].stageSceneName);
                Assert.AreEqual(runA.Matches[i].weather, runB.Matches[i].weather);
                Assert.AreEqual(runA.Matches[i].cpuDifficulty, runB.Matches[i].cpuDifficulty);
                Assert.AreEqual(runA.Matches[i].isBossMatch, runB.Matches[i].isBossMatch);
            }

            // Different seeds produce varied ladders while always preserving 6 unique regulars + Boss Inganeis
            var distinctOrders = new HashSet<string>();
            for (int seed = 1; seed <= 25; seed++)
            {
                ArcadeTowerRun run = ArcadeTowerRun.BuildRun(tiago, fighterRoster, stageRoster, CpuDifficulty.Medium, randomSeed: seed);
                Assert.AreEqual(7, run.TotalMatches);

                var seen = new HashSet<FighterData>();
                var orderNames = new List<string>(6);
                for (int i = 0; i < 6; i++)
                {
                    FighterData opp = run.Matches[i].opponent;
                    Assert.IsNotNull(opp);
                    Assert.AreNotSame(tiago, opp);
                    Assert.IsFalse(opp.isSecretBoss);
                    Assert.IsTrue(seen.Add(opp), $"Duplicate regular opponent '{opp.fighterName}' for seed {seed}");
                    orderNames.Add(opp.fighterName);
                }

                Assert.AreEqual(6, seen.Count);
                Assert.IsTrue(run.Matches[6].isBossMatch);
                Assert.AreSame(inganeis, run.Matches[6].opponent);
                distinctOrders.Add(string.Join(">", orderNames));
            }

            Assert.GreaterOrEqual(distinctOrders.Count, 5, "Different seeds must produce varied tower opponent orders.");
        }

        [Test]
        public void ArcadeTowerRun_BuildRun_HybridMarkovStatisticallyShapesPacingAndStyleContrast()
        {
            var fighterRoster = AssetDatabase.LoadAssetAtPath<FighterRoster>("Assets/UnDFight/Data/FighterRoster.asset");
            var stageRoster = AssetDatabase.LoadAssetAtPath<StageRoster>("Assets/UnDFight/Data/StageRoster.asset");
            var tiago = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Tiago.asset");
            var jamal = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Jamal.asset");
            var rochard = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Rochard.asset");
            var isaac = AssetDatabase.LoadAssetAtPath<FighterData>("Assets/UnDFight/Data/FighterData_Isaac.asset");

            Assert.IsNotNull(fighterRoster);
            Assert.IsNotNull(stageRoster);
            Assert.IsNotNull(tiago);
            Assert.IsNotNull(jamal);
            Assert.IsNotNull(rochard);
            Assert.IsNotNull(isaac);

            const int sampleCount = 600;
            int jamalOpeningCount = 0;
            int jamalLateCount = 0;
            int consecutiveAgilePairRuns = 0;

            for (int seed = 1000; seed < 1000 + sampleCount; seed++)
            {
                ArcadeTowerRun run = ArcadeTowerRun.BuildRun(tiago, fighterRoster, stageRoster, CpuDifficulty.Medium, randomSeed: seed);

                if (run.Matches[0].opponent == jamal)
                {
                    jamalOpeningCount++;
                }

                if (run.Matches[4].opponent == jamal || run.Matches[5].opponent == jamal)
                {
                    jamalLateCount++;
                }

                bool hadConsecutiveAgilePair = false;
                for (int i = 0; i < 5; i++)
                {
                    FighterData a = run.Matches[i].opponent;
                    FighterData b = run.Matches[i + 1].opponent;
                    if ((a == rochard && b == isaac) || (a == isaac && b == rochard))
                    {
                        hadConsecutiveAgilePair = true;
                        break;
                    }
                }

                if (hadConsecutiveAgilePair)
                {
                    consecutiveAgilePairRuns++;
                }
            }

            float jamalOpeningRate = (float)jamalOpeningCount / sampleCount;
            float jamalLateRate = (float)jamalLateCount / sampleCount;
            float consecutiveAgileRate = (float)consecutiveAgilePairRuns / sampleCount;

            Assert.Greater(jamalLateCount, jamalOpeningCount * 2,
                $"Expected Jamal (HeavyBrawler/Heavy) to appear significantly more in Matches[4..5] ({jamalLateRate:P1}) than in Match[0] ({jamalOpeningRate:P1}).");
            Assert.Greater(jamalLateRate, 0.35f,
                $"Expected Jamal late-tower presence > 35%, got {jamalLateRate:P1}.");
            Assert.Less(jamalOpeningRate, 0.14f,
                $"Expected Jamal opening-match rate < 14%, got {jamalOpeningRate:P1}.");
            Assert.Less(consecutiveAgileRate, 0.20f,
                $"Expected consecutive Rochard <-> Isaac agile matches < 20% (vs 33.3% uniform), got {consecutiveAgileRate:P1}.");
        }
    }
}
