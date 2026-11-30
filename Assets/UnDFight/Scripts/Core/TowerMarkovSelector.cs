using System;
using System.Collections.Generic;

namespace UnDFight
{
    /// <summary>
    /// Pure C# Masked Hybrid Markov Chain selector for Arcade Tower regular opponents.
    /// Computes stage-conditioned transition weights from the current fighter state to each
    /// unvisited candidate using archetype contrast, weight-class cadence, thematic rivalries,
    /// and progressive tower pacing.
    /// </summary>
    public static class TowerMarkovSelector
    {
        // 5x5 archetype transition matrix indexed by (int)FightingArchetype:
        // 0: HeavyBrawler, 1: StreetScrappy, 2: AgileStriker, 3: TechnicalStriker, 4: BossExecutive
        private static readonly float[,] ArchetypeTransitionWeights =
        {
            // To:   Heavy  Scrappy Agile  Tech   Boss
            /* 0 */ { 0.35f, 1.25f, 1.40f, 1.20f, 1.00f }, // From HeavyBrawler
            /* 1 */ { 1.25f, 0.40f, 1.35f, 1.30f, 1.00f }, // From StreetScrappy
            /* 2 */ { 1.35f, 1.30f, 0.30f, 1.25f, 1.00f }, // From AgileStriker
            /* 3 */ { 1.30f, 1.35f, 1.25f, 0.40f, 1.00f }, // From TechnicalStriker
            /* 4 */ { 0.55f, 1.35f, 1.45f, 1.15f, 0.50f }, // From BossExecutive (unlocked Boss player)
        };

        // 3x3 weight-class transition matrix indexed by (int)WeightClass:
        // 0: Light, 1: Medium, 2: Heavy
        private static readonly float[,] WeightTransitionWeights =
        {
            // To:   Light  Medium Heavy
            /* 0 */ { 0.65f, 1.25f, 1.15f }, // From Light
            /* 1 */ { 1.15f, 0.75f, 1.30f }, // From Medium
            /* 2 */ { 1.35f, 1.20f, 0.35f }, // From Heavy
        };

        private readonly struct RivalryPair
        {
            public readonly string FighterA;
            public readonly string FighterB;
            public readonly float Weight;

            public RivalryPair(string fighterA, string fighterB, float weight)
            {
                FighterA = fighterA;
                FighterB = fighterB;
                Weight = weight;
            }
        }

        // Symmetric thematic rivalries (case-insensitive by fighterName).
        // Any unlisted pair or future fighter safely falls back to 1.0f.
        private static readonly RivalryPair[] ThematicRivalries =
        {
            new RivalryPair("Lucas", "Tiago", 1.45f),
            new RivalryPair("Jompes", "Enomoto", 1.35f),
            new RivalryPair("Rochard", "Isaac", 1.35f),
            new RivalryPair("Tiago", "Gabubu", 1.35f),
            new RivalryPair("Lucas", "Enomoto", 1.25f),
        };

        /// <summary>
        /// Computes the normalized transition probability distribution over unvisited candidates
        /// for a given tower match index. Sum of returned probabilities is always 1.0f (when non-empty),
        /// with every entry >= 0.0f. Falls back to a uniform distribution if raw weights sum to <= 0.
        /// </summary>
        public static float[] ComputeTransitionDistribution(
            FighterData currentState,
            IReadOnlyList<FighterData> unvisitedCandidates,
            int matchIndex,
            int totalRegularMatches)
        {
            if (unvisitedCandidates == null || unvisitedCandidates.Count == 0)
            {
                return Array.Empty<float>();
            }

            int count = unvisitedCandidates.Count;
            var distribution = new float[count];
            float totalWeight = 0f;

            for (int i = 0; i < count; i++)
            {
                float weight = ComputeTransitionWeight(currentState, unvisitedCandidates[i], matchIndex, totalRegularMatches);
                if (float.IsNaN(weight) || float.IsInfinity(weight) || weight < 0f)
                {
                    weight = 0f;
                }

                distribution[i] = weight;
                totalWeight += weight;
            }

            if (totalWeight <= 0f || float.IsNaN(totalWeight) || float.IsInfinity(totalWeight))
            {
                float uniform = 1f / count;
                for (int i = 0; i < count; i++)
                {
                    distribution[i] = uniform;
                }
                return distribution;
            }

            float invTotal = 1f / totalWeight;
            for (int i = 0; i < count; i++)
            {
                distribution[i] *= invTotal;
            }

            return distribution;
        }

        /// <summary>
        /// Samples the next opponent from unvisited candidates using the masked hybrid Markov transition distribution.
        /// </summary>
        public static FighterData SelectNextOpponent(
            FighterData currentState,
            IReadOnlyList<FighterData> unvisitedCandidates,
            int matchIndex,
            int totalRegularMatches,
            Random rng)
        {
            if (unvisitedCandidates == null || unvisitedCandidates.Count == 0)
            {
                return null;
            }

            if (unvisitedCandidates.Count == 1)
            {
                return unvisitedCandidates[0];
            }

            Random effectiveRng = rng ?? new Random();
            float[] probabilities = ComputeTransitionDistribution(currentState, unvisitedCandidates, matchIndex, totalRegularMatches);

            double roll = effectiveRng.NextDouble();
            double cumulative = 0.0;
            int lastPositiveIndex = unvisitedCandidates.Count - 1;

            for (int i = 0; i < probabilities.Length; i++)
            {
                float p = probabilities[i];
                if (p > 0f)
                {
                    lastPositiveIndex = i;
                }

                cumulative += p;
                if (roll < cumulative)
                {
                    return unvisitedCandidates[i];
                }
            }

            return unvisitedCandidates[lastPositiveIndex];
        }

        /// <summary>
        /// Generates a sequence of regular tower opponents using the masked hybrid Markov chain.
        /// Preserves uniqueness while candidates remain in the pool; if a custom pool has fewer fighters
        /// than count, refills the pool while avoiding immediate back-to-back repeats whenever pool.Count > 1.
        /// </summary>
        public static List<FighterData> SelectRegularSequence(
            FighterData playerFighter,
            IReadOnlyList<FighterData> regularPool,
            int count,
            Random rng)
        {
            var sequence = new List<FighterData>(Math.Max(0, count));
            if (count <= 0 || regularPool == null || regularPool.Count == 0)
            {
                return sequence;
            }

            var sanitizedPool = new List<FighterData>(regularPool.Count);
            for (int i = 0; i < regularPool.Count; i++)
            {
                FighterData candidate = regularPool[i];
                if (candidate != null && !sanitizedPool.Contains(candidate))
                {
                    sanitizedPool.Add(candidate);
                }
            }

            if (sanitizedPool.Count == 0)
            {
                return sequence;
            }

            Random effectiveRng = rng ?? new Random();
            var unvisited = new List<FighterData>(sanitizedPool);
            FighterData currentState = playerFighter;

            for (int matchIndex = 0; matchIndex < count; matchIndex++)
            {
                if (unvisited.Count == 0)
                {
                    unvisited.AddRange(sanitizedPool);
                }

                IReadOnlyList<FighterData> stepCandidates = unvisited;
                if (unvisited.Count > 1 && currentState != null && unvisited.Contains(currentState))
                {
                    var filtered = new List<FighterData>(unvisited.Count - 1);
                    for (int i = 0; i < unvisited.Count; i++)
                    {
                        if (unvisited[i] != currentState)
                        {
                            filtered.Add(unvisited[i]);
                        }
                    }

                    if (filtered.Count > 0)
                    {
                        stepCandidates = filtered;
                    }
                }

                FighterData chosen = SelectNextOpponent(currentState, stepCandidates, matchIndex, count, effectiveRng);
                if (chosen == null)
                {
                    chosen = unvisited[0];
                }

                sequence.Add(chosen);
                unvisited.Remove(chosen);
                currentState = chosen;
            }

            return sequence;
        }

        /// <summary>
        /// Unnormalized hybrid transition weight:
        /// w(X_t -> c | t) = W_archetype(A(X_t), A(c)) * W_weight(K(X_t), K(c)) * W_rivalry(X_t, c) * W_stage(t, c).
        /// </summary>
        public static float ComputeTransitionWeight(
            FighterData currentState,
            FighterData candidate,
            int matchIndex,
            int totalRegularMatches)
        {
            if (candidate == null)
            {
                return 0f;
            }

            float archetypeWeight = currentState != null
                ? GetArchetypeWeight(currentState.archetype, candidate.archetype)
                : 1.0f;

            float weightClassWeight = currentState != null
                ? GetWeightClassWeight(currentState.WeightCategory, candidate.WeightCategory)
                : 1.0f;

            float rivalryWeight = currentState != null
                ? GetRivalryWeight(currentState.fighterName, candidate.fighterName)
                : 1.0f;

            float stageWeight = GetStagePacingWeight(matchIndex, totalRegularMatches, candidate);

            return archetypeWeight * weightClassWeight * rivalryWeight * stageWeight;
        }

        private static float GetArchetypeWeight(FightingArchetype from, FightingArchetype to)
        {
            int fromIdx = (int)from;
            int toIdx = (int)to;
            if (fromIdx < 0 || fromIdx >= ArchetypeTransitionWeights.GetLength(0) ||
                toIdx < 0 || toIdx >= ArchetypeTransitionWeights.GetLength(1))
            {
                return 1.0f;
            }

            return ArchetypeTransitionWeights[fromIdx, toIdx];
        }

        private static float GetWeightClassWeight(WeightClass from, WeightClass to)
        {
            int fromIdx = (int)from;
            int toIdx = (int)to;
            if (fromIdx < 0 || fromIdx >= WeightTransitionWeights.GetLength(0) ||
                toIdx < 0 || toIdx >= WeightTransitionWeights.GetLength(1))
            {
                return 1.0f;
            }

            return WeightTransitionWeights[fromIdx, toIdx];
        }

        private static float GetRivalryWeight(string fighterA, string fighterB)
        {
            if (string.IsNullOrWhiteSpace(fighterA) || string.IsNullOrWhiteSpace(fighterB))
            {
                return 1.0f;
            }

            for (int i = 0; i < ThematicRivalries.Length; i++)
            {
                RivalryPair pair = ThematicRivalries[i];
                bool directMatch =
                    string.Equals(fighterA, pair.FighterA, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(fighterB, pair.FighterB, StringComparison.OrdinalIgnoreCase);

                bool reverseMatch =
                    string.Equals(fighterA, pair.FighterB, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(fighterB, pair.FighterA, StringComparison.OrdinalIgnoreCase);

                if (directMatch || reverseMatch)
                {
                    return pair.Weight;
                }
            }

            return 1.0f;
        }

        private static float GetStagePacingWeight(int matchIndex, int totalRegularMatches, FighterData candidate)
        {
            int scaledStep;
            if (totalRegularMatches <= 1)
            {
                scaledStep = 2;
            }
            else
            {
                int clampedIndex = Math.Max(0, Math.Min(matchIndex, totalRegularMatches - 1));
                scaledStep = (int)Math.Round(clampedIndex * 5.0 / (totalRegularMatches - 1));
            }

            bool isHeavyProfile = candidate.archetype == FightingArchetype.HeavyBrawler ||
                                  candidate.WeightCategory == WeightClass.Heavy;

            if (candidate.archetype == FightingArchetype.BossExecutive)
            {
                return scaledStep switch
                {
                    0 => 0.20f,
                    1 => 0.35f,
                    2 => 0.55f,
                    3 => 0.75f,
                    4 => 1.85f,
                    _ => 2.20f
                };
            }

            if (isHeavyProfile)
            {
                return scaledStep switch
                {
                    0 => 0.20f,
                    1 => 0.35f,
                    2 => 0.55f,
                    3 => 0.75f,
                    4 => 1.95f,
                    _ => 2.35f
                };
            }

            if (candidate.archetype == FightingArchetype.TechnicalStriker)
            {
                return scaledStep switch
                {
                    0 => 0.90f,
                    1 => 1.00f,
                    2 => 1.10f,
                    3 => 1.20f,
                    4 => 1.35f,
                    _ => 1.45f
                };
            }

            // Light / AgileStriker / StreetScrappy openers that smoothly yield to heavy/technical climaxes
            if (candidate.archetype == FightingArchetype.AgileStriker ||
                candidate.archetype == FightingArchetype.StreetScrappy ||
                candidate.WeightCategory == WeightClass.Light)
            {
                return scaledStep switch
                {
                    0 => 1.35f,
                    1 => 1.25f,
                    2 => 1.10f,
                    3 => 1.00f,
                    4 => 0.75f,
                    _ => 0.65f
                };
            }

            return 1.0f;
        }
    }
}
