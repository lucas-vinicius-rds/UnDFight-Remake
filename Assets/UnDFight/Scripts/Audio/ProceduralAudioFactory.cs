using System;
using UnityEngine;

namespace UnDFight
{
    public enum BgmTheme
    {
        Menu = 0,
        ArenaFavela = 1,
        ArenaUnDF = 2,
        ArenaCadeiaBoss = 3,
        Training = 4,
    }

    /// <summary>
    /// Generates clean, click-free 44.1 kHz mono procedural AudioClips in memory
    /// for UI navigation, combat whooshes/impacts, announcer cues, and 5 seamless 8s BGM loops.
    /// </summary>
    public static class ProceduralAudioFactory
    {
        public const int SampleRate = 44100;

        private readonly struct BgmProfile
        {
            public readonly string ClipName;
            public readonly int BeatsIn8s;
            public readonly float BassRootHz;
            public readonly float BassSecondHz;
            public readonly float BassThirdHz;
            public readonly float PadRootHz;
            public readonly float PadThirdHz;
            public readonly float PadFifthHz;
            public readonly float AccentHz;
            public readonly float BassGain;
            public readonly float PadGain;
            public readonly float PercGain;
            public readonly float AccentGain;
            public readonly float OverallGain;
            public readonly bool OctavePump;
            public readonly bool SyncopatedGroove;
            public readonly bool ArpeggioHeroic;
            public readonly bool MinimalSoft;

            public BgmProfile(
                string clipName,
                int beatsIn8s,
                float bassRootHz,
                float bassSecondHz,
                float bassThirdHz,
                float padRootHz,
                float padThirdHz,
                float padFifthHz,
                float accentHz,
                float bassGain,
                float padGain,
                float percGain,
                float accentGain,
                float overallGain,
                bool octavePump = false,
                bool syncopatedGroove = false,
                bool arpeggioHeroic = false,
                bool minimalSoft = false)
            {
                ClipName = clipName;
                BeatsIn8s = beatsIn8s;
                BassRootHz = bassRootHz;
                BassSecondHz = bassSecondHz;
                BassThirdHz = bassThirdHz;
                PadRootHz = padRootHz;
                PadThirdHz = padThirdHz;
                PadFifthHz = padFifthHz;
                AccentHz = accentHz;
                BassGain = bassGain;
                PadGain = padGain;
                PercGain = percGain;
                AccentGain = accentGain;
                OverallGain = overallGain;
                OctavePump = octavePump;
                SyncopatedGroove = syncopatedGroove;
                ArpeggioHeroic = arpeggioHeroic;
                MinimalSoft = minimalSoft;
            }
        }

        public static AudioClip CreateUiMoveClip()
        {
            return BuildClip("SFX_UI_Move", 0.055f, (t, dur, rng) =>
            {
                float norm = t / dur;
                float env = FastAttackDecay(t, 0.003f, dur, 7.5f);
                float freq = Mathf.Lerp(680f, 940f, norm);
                return Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.22f;
            });
        }

        public static AudioClip CreateUiConfirmClip()
        {
            return BuildClip("SFX_UI_Confirm", 0.24f, (t, dur, rng) =>
            {
                float bassEnv = FastAttackDecay(t, 0.003f, dur, 10f);
                float bellEnv = FastAttackDecay(t, 0.002f, dur, 14f);
                float bassFreq = Mathf.Lerp(118f, 46f, Mathf.Min(1f, t / 0.14f));
                float thud = Mathf.Sin(2f * Mathf.PI * bassFreq * t) * bassEnv * 0.45f;
                float metal = (Mathf.Sin(2f * Mathf.PI * 740f * t) * 0.55f + Mathf.Sin(2f * Mathf.PI * 1110f * t) * 0.35f) * bellEnv * 0.30f;
                return thud + metal;
            });
        }

        public static AudioClip CreateUiBackClip()
        {
            return BuildClip("SFX_UI_Back", 0.14f, (t, dur, rng) =>
            {
                float norm = t / dur;
                float env = FastAttackDecay(t, 0.003f, dur, 8.5f);
                float freq = Mathf.Lerp(460f, 270f, norm);
                return Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.26f;
            });
        }

        public static AudioClip CreateWhooshLightClip()
        {
            return BuildFilteredNoiseSweepClip("SFX_Whoosh_Light", 0.13f, startCutoffHz: 950f, endCutoffHz: 320f, gain: 0.30f);
        }

        public static AudioClip CreateWhooshHeavyClip()
        {
            return BuildFilteredNoiseSweepClip("SFX_Whoosh_Heavy", 0.22f, startCutoffHz: 680f, endCutoffHz: 150f, gain: 0.42f);
        }

        public static AudioClip CreateDashClip()
        {
            return BuildClip("SFX_Dash", 0.14f, (t, dur, rng) =>
            {
                float norm = t / dur;
                float env = FastAttackDecay(t, 0.005f, dur, 7.5f);
                float lowFreq = Mathf.Lerp(175f, 70f, norm);
                float body = Mathf.Sin(2f * Mathf.PI * lowFreq * t) * 0.42f;
                float rush = ((float)rng.NextDouble() * 2f - 1f) * 0.36f * (1f - norm * 0.4f);
                return (body + rush) * env;
            });
        }

        public static AudioClip CreateThrowTechClip()
        {
            return BuildClip("SFX_Throw_Tech", 0.24f, (t, dur, rng) =>
            {
                float hit1Env = FastAttackDecay(t, 0.002f, 0.14f, 12f);
                float hit2Env = t >= 0.045f ? FastAttackDecay(t - 0.045f, 0.002f, dur - 0.045f, 10f) : 0f;
                float clang1 = (Mathf.Sin(2f * Mathf.PI * 520f * t) * 0.55f +
                                Mathf.Sin(2f * Mathf.PI * 980f * t) * 0.45f) * hit1Env;
                float clang2 = (Mathf.Sin(2f * Mathf.PI * 660f * t) * 0.50f +
                                Mathf.Sin(2f * Mathf.PI * 1320f * t) * 0.40f +
                                Mathf.Sin(2f * Mathf.PI * 140f * t) * 0.35f) * hit2Env;
                float snap = ((float)rng.NextDouble() * 2f - 1f) * FastAttackDecay(t, 0.001f, 0.07f, 18f) * 0.32f;
                return (clang1 + clang2) * 0.55f + snap;
            });
        }

        public static AudioClip CreateWhooshSpecialClip()
        {
            return BuildClip("SFX_Whoosh_Special", 0.34f, (t, dur, rng) =>
            {
                float norm = t / dur;
                float env = FastAttackDecay(t, 0.008f, dur, 5.2f);
                float sweepHz = Mathf.Lerp(260f, 1240f, norm);
                float tone = (Mathf.Sin(2f * Mathf.PI * sweepHz * t) * 0.45f +
                              Mathf.Sin(2f * Mathf.PI * sweepHz * 1.5f * t) * 0.25f) * 0.42f;
                float air = ((float)rng.NextDouble() * 2f - 1f) * 0.28f;
                return (tone + air) * env;
            });
        }

        public static AudioClip CreateSuperFlashClip()
        {
            return BuildClip("SFX_Super_Flash", 0.44f, (t, dur, rng) =>
            {
                float norm = t / dur;
                float env = FastAttackDecay(t, 0.004f, dur, 4.8f);
                float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(92f, 44f, norm) * t) * 0.55f;
                float chime = (Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.38f +
                               Mathf.Sin(2f * Mathf.PI * 1320f * t) * 0.30f +
                               Mathf.Sin(2f * Mathf.PI * 1760f * t) * 0.22f) * FastAttackDecay(t, 0.003f, 0.36f, 7.5f);
                return (sub + chime) * env;
            });
        }

        public static AudioClip CreateUltimateFlashClip()
        {
            return BuildClip("SFX_UltimateFlash", 0.45f, (t, dur, rng) =>
            {
                float norm = t / dur;
                float subEnv = FastAttackDecay(t, 0.003f, dur, 4.2f);
                float subFreq = Mathf.Lerp(118f, 32f, Mathf.Pow(norm, 0.72f));
                float subDrop = Mathf.Sin(2f * Mathf.PI * subFreq * t) * subEnv * 0.68f;

                float riserEnv = Mathf.Clamp01(norm * 2.2f) * FastAttackDecay(t, 0.012f, dur, 3.2f);
                float riserFreq = Mathf.Lerp(260f, 1460f, norm * norm);
                float metalRiser = (Mathf.Sin(2f * Mathf.PI * riserFreq * t) * 0.42f +
                                    Mathf.Sin(2f * Mathf.PI * riserFreq * 1.498f * t) * 0.28f +
                                    Mathf.Sin(2f * Mathf.PI * 740f * t) * 0.16f) * riserEnv * 0.44f;

                float crack = ((float)rng.NextDouble() * 2f - 1f) * FastAttackDecay(t, 0.001f, 0.08f, 16f) * 0.30f;
                return subDrop + metalRiser + crack;
            });
        }

        public static AudioClip CreateUltimateHitClip()
        {
            return BuildClip("SFX_UltimateHit", 0.20f, (t, dur, rng) =>
            {
                float bodyEnv = FastAttackDecay(t, 0.002f, dur, 11.5f);
                float bodyFreq = Mathf.Lerp(185f, 40f, Mathf.Min(1f, t / 0.10f));
                float punch = Mathf.Sin(2f * Mathf.PI * bodyFreq * t) * bodyEnv * 0.72f;
                float mid = Mathf.Sin(2f * Mathf.PI * 118f * t) * FastAttackDecay(t, 0.002f, 0.09f, 17f) * 0.26f;
                float snap = ((float)rng.NextDouble() * 2f - 1f) * FastAttackDecay(t, 0.001f, 0.065f, 21f) * 0.46f;
                return punch + mid + snap;
            });
        }

        public static AudioClip CreateUltimateFinisherClip()
        {
            return BuildClip("SFX_UltimateFinisher", 0.42f, (t, dur, rng) =>
            {
                float subEnv = FastAttackDecay(t, 0.002f, dur, 5.4f);
                float subFreq = Mathf.Lerp(148f, 24f, Mathf.Min(1f, t / 0.20f));
                float subBoom = Mathf.Sin(2f * Mathf.PI * subFreq * t) * subEnv * 0.80f;

                float snap = ((float)rng.NextDouble() * 2f - 1f) * FastAttackDecay(t, 0.001f, 0.11f, 15f) * 0.52f;
                float tailEnv = FastAttackDecay(t, 0.004f, dur, 7.6f);
                float resonant = (Mathf.Sin(2f * Mathf.PI * 165f * t) * 0.45f +
                                  Mathf.Sin(2f * Mathf.PI * 330f * t) * 0.28f) * tailEnv * 0.30f;
                return subBoom + snap + resonant;
            });
        }

        public static AudioClip CreateExActivationClip()
        {
            return BuildClip("SFX_Ex_Activation", 0.20f, (t, dur, rng) =>
            {
                float norm = t / dur;
                float env = FastAttackDecay(t, 0.002f, dur, 9.5f);
                float rise = Mathf.Lerp(420f, 1180f, norm);
                return (Mathf.Sin(2f * Mathf.PI * rise * t) * 0.48f +
                        Mathf.Sin(2f * Mathf.PI * rise * 1.5f * t) * 0.28f) * env;
            });
        }

        public static AudioClip CreateProjectileFireClip()
        {
            return BuildClip("SFX_Projectile_Fire", 0.25f, (t, dur, rng) =>
            {
                float norm = t / dur;
                float env = FastAttackDecay(t, 0.004f, dur, 7.2f);
                float sweep = Mathf.Lerp(620f, 190f, norm);
                float tone = Mathf.Sin(2f * Mathf.PI * sweep * t) * 0.50f;
                float hiss = ((float)rng.NextDouble() * 2f - 1f) * 0.32f;
                return (tone + hiss) * env;
            });
        }

        public static AudioClip CreateArmorAbsorbClip()
        {
            return BuildClip("SFX_Armor_Absorb", 0.18f, (t, dur, rng) =>
            {
                float env = FastAttackDecay(t, 0.002f, dur, 11f);
                float clang = Mathf.Sin(2f * Mathf.PI * 310f * t) * 0.48f +
                              Mathf.Sin(2f * Mathf.PI * 465f * t) * 0.38f +
                              Mathf.Sin(2f * Mathf.PI * 930f * t) * 0.22f;
                float thud = Mathf.Sin(2f * Mathf.PI * 96f * t) * 0.45f;
                return (clang + thud) * env;
            });
        }

        public static AudioClip CreateHitLightClip()
        {
            return BuildClip("SFX_Hit_Light", 0.15f, (t, dur, rng) =>
            {
                float snapEnv = FastAttackDecay(t, 0.002f, dur, 14f);
                float bodyEnv = FastAttackDecay(t, 0.002f, dur, 18f);
                float freq = Mathf.Lerp(210f, 62f, Mathf.Min(1f, t / 0.08f));
                float punch = Mathf.Sin(2f * Mathf.PI * freq * t) * bodyEnv * 0.55f;
                float crack = ((float)rng.NextDouble() * 2f - 1f) * FastAttackDecay(t, 0.001f, 0.045f, 22f) * 0.38f;
                return (punch + crack) * (0.85f + 0.15f * snapEnv);
            });
        }

        public static AudioClip CreateHitHeavyClip()
        {
            return BuildClip("SFX_Hit_Heavy", 0.27f, (t, dur, rng) =>
            {
                float subEnv = FastAttackDecay(t, 0.002f, dur, 9.5f);
                float subFreq = Mathf.Lerp(145f, 36f, Mathf.Min(1f, t / 0.13f));
                float sub = Mathf.Sin(2f * Mathf.PI * subFreq * t) * subEnv * 0.68f;
                float mid = Mathf.Sin(2f * Mathf.PI * 96f * t) * FastAttackDecay(t, 0.002f, 0.12f, 16f) * 0.22f;
                float noise = ((float)rng.NextDouble() * 2f - 1f) * FastAttackDecay(t, 0.001f, 0.08f, 19f) * 0.42f;
                return sub + mid + noise;
            });
        }

        public static AudioClip CreateHitSpecialClip()
        {
            return BuildClip("SFX_Hit_Special", 0.42f, (t, dur, rng) =>
            {
                float subEnv = FastAttackDecay(t, 0.002f, dur, 6.2f);
                float subFreq = Mathf.Lerp(160f, 30f, Mathf.Min(1f, t / 0.18f));
                float sub = Mathf.Sin(2f * Mathf.PI * subFreq * t) * subEnv * 0.72f;
                float ringEnv = FastAttackDecay(t, 0.003f, 0.34f, 8.5f);
                float ring = (Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.4f +
                              Mathf.Sin(2f * Mathf.PI * 330f * t) * 0.3f +
                              Mathf.Sin(2f * Mathf.PI * 660f * t) * 0.2f) * ringEnv * 0.32f;
                float crack = ((float)rng.NextDouble() * 2f - 1f) * FastAttackDecay(t, 0.001f, 0.11f, 14f) * 0.45f;
                return sub + ring + crack;
            });
        }

        public static AudioClip CreateBlockImpactClip()
        {
            return BuildClip("SFX_Block_Impact", 0.16f, (t, dur, rng) =>
            {
                float thudEnv = FastAttackDecay(t, 0.002f, dur, 15f);
                float guardEnv = FastAttackDecay(t, 0.002f, 0.09f, 20f);
                float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(170f, 78f, t / dur) * t) * thudEnv * 0.42f;
                float guard = (Mathf.Sin(2f * Mathf.PI * 360f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 540f * t) * 0.4f) * guardEnv * 0.28f;
                return thud + guard;
            });
        }

        public static AudioClip CreateKnockdownClip()
        {
            return BuildClip("SFX_Knockdown", 0.36f, (t, dur, rng) =>
            {
                float subEnv = FastAttackDecay(t, 0.004f, dur, 7.2f);
                float freq = Mathf.Lerp(98f, 28f, Mathf.Min(1f, t / 0.22f));
                float drop = Mathf.Sin(2f * Mathf.PI * freq * t) * subEnv * 0.72f;
                float grit = ((float)rng.NextDouble() * 2f - 1f) * FastAttackDecay(t, 0.003f, 0.16f, 12f) * 0.28f;
                return drop + grit;
            });
        }

        public static AudioClip CreatePropImpactClip()
        {
            return BuildClip("SFX_Prop_Impact", 0.16f, (t, dur, rng) =>
            {
                float bodyEnv = FastAttackDecay(t, 0.002f, dur, 14f);
                float body = (Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(240f, 115f, t / dur) * t) * 0.55f +
                              Mathf.Sin(2f * Mathf.PI * 390f * t) * 0.30f) * bodyEnv;
                float knock = ((float)rng.NextDouble() * 2f - 1f) * FastAttackDecay(t, 0.001f, 0.045f, 22f) * 0.32f;
                return body * 0.65f + knock;
            });
        }

        public static AudioClip CreatePropBreakWoodPlasticClip()
        {
            return BuildClip("SFX_Prop_Break_Crate", 0.38f, (t, dur, rng) =>
            {
                float crack1 = ((float)rng.NextDouble() * 2f - 1f) * FastAttackDecay(t, 0.001f, 0.09f, 16f) * 0.55f;
                float crack2 = t >= 0.055f
                    ? ((float)rng.NextDouble() * 2f - 1f) * FastAttackDecay(t - 0.055f, 0.002f, 0.14f, 11f) * 0.42f
                    : 0f;
                float clatter = t >= 0.11f
                    ? (Mathf.Sin(2f * Mathf.PI * 310f * t) * 0.35f + Mathf.Sin(2f * Mathf.PI * 520f * t) * 0.25f) *
                      FastAttackDecay(t - 0.11f, 0.003f, 0.24f, 9f) * 0.35f
                    : 0f;
                float thump = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(155f, 52f, Mathf.Min(1f, t / 0.16f)) * t) *
                              FastAttackDecay(t, 0.002f, 0.18f, 12f) * 0.48f;
                return crack1 + crack2 + clatter + thump;
            });
        }

        public static AudioClip CreatePropBreakGlassClip()
        {
            return BuildClip("SFX_Prop_Break_Glass", 0.34f, (t, dur, rng) =>
            {
                float env = FastAttackDecay(t, 0.001f, dur, 9.5f);
                float shimmer = (Mathf.Sin(2f * Mathf.PI * 1920f * t) * 0.32f +
                                 Mathf.Sin(2f * Mathf.PI * 2840f * t) * 0.28f +
                                 Mathf.Sin(2f * Mathf.PI * 4110f * t) * 0.20f) * env;
                float burst = ((float)rng.NextDouble() * 2f - 1f) * FastAttackDecay(t, 0.001f, 0.16f, 13f) * 0.40f;
                return shimmer * 0.65f + burst;
            });
        }

        public static AudioClip CreateRoundGongClip()
        {
            return BuildClip("SFX_Round_Gong", 0.95f, (t, dur, rng) =>
            {
                float env = FastAttackDecay(t, 0.008f, dur, 3.6f);
                float swell = Mathf.Sin(2f * Mathf.PI * 2.5f * t) * 0.08f + 0.92f;
                float f1 = Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.48f;
                float f2 = Mathf.Sin(2f * Mathf.PI * 165.4f * t) * 0.28f;
                float f3 = Mathf.Sin(2f * Mathf.PI * 275.8f * t) * 0.16f;
                float f4 = Mathf.Sin(2f * Mathf.PI * 419f * t) * FastAttackDecay(t, 0.005f, 0.40f, 9f) * 0.12f;
                return (f1 + f2 + f3 + f4) * env * swell * 0.65f;
            });
        }

        public static AudioClip CreateFightCueClip()
        {
            return BuildClip("SFX_Announce_Fight", 0.45f, (t, dur, rng) =>
            {
                float norm = t / dur;
                float punchEnv = FastAttackDecay(t, 0.002f, 0.18f, 12f);
                float punch = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(160f, 48f, Mathf.Min(1f, t / 0.11f)) * t) * punchEnv * 0.62f;

                float chimeEnv = FastAttackDecay(t, 0.006f, dur, 4.6f);
                float root = Mathf.Lerp(440f, 660f, Mathf.SmoothStep(0f, 1f, norm));
                float brass = (Mathf.Sin(2f * Mathf.PI * root * t) * 0.46f +
                               Mathf.Sin(2f * Mathf.PI * (root * 1.25f) * t) * 0.30f +
                               Mathf.Sin(2f * Mathf.PI * (root * 1.50f) * t) * 0.24f) * chimeEnv * 0.48f;

                float snap = ((float)rng.NextDouble() * 2f - 1f) * FastAttackDecay(t, 0.001f, 0.06f, 20f) * 0.26f;
                return punch + brass + snap;
            });
        }

        public static AudioClip CreateKoCueClip()
        {
            return BuildClip("SFX_Announce_KO", 0.95f, (t, dur, rng) =>
            {
                float subEnv = FastAttackDecay(t, 0.003f, dur, 3.2f);
                float subFreq = Mathf.Lerp(122f, 28f, Mathf.Min(1f, t / 0.26f));
                float subBoom = Mathf.Sin(2f * Mathf.PI * subFreq * t) * subEnv * 0.78f;

                float crack = ((float)rng.NextDouble() * 2f - 1f) * FastAttackDecay(t, 0.001f, 0.12f, 14f) * 0.44f;

                float metalEnv = FastAttackDecay(t, 0.006f, dur, 2.8f);
                float metal = (Mathf.Sin(2f * Mathf.PI * 130f * t) * 0.44f +
                               Mathf.Sin(2f * Mathf.PI * 195.5f * t) * 0.30f +
                               Mathf.Sin(2f * Mathf.PI * 311.2f * t) * 0.22f +
                               Mathf.Sin(2f * Mathf.PI * 466f * t) * FastAttackDecay(t, 0.004f, 0.45f, 8f) * 0.14f) * metalEnv * 0.45f;
                return subBoom + crack + metal;
            });
        }

        public static AudioClip CreateVictoryStingClip(bool isBossOrFinal = false)
        {
            string clipName = isBossOrFinal ? "SFX_Announce_Victory_Final" : "SFX_Announce_Victory";
            return BuildClip(clipName, 0.75f, (t, dur, rng) =>
            {
                float norm = t / dur;
                float env = FastAttackDecay(t, 0.008f, dur, 3.4f);
                float attackPunch = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(130f, 55f, Mathf.Min(1f, t / 0.16f)) * t) *
                                    FastAttackDecay(t, 0.003f, 0.24f, 9f) * (isBossOrFinal ? 0.56f : 0.42f);

                // Triumphant major chord swell (root + major 3rd + 5th + octave; Boss adds bright 9th fanfare)
                float fRoot = isBossOrFinal ? 293.66f : 261.63f;
                float fThird = fRoot * 1.25f;
                float fFifth = fRoot * 1.50f;
                float fOctave = fRoot * 2.0f;
                float fanfare = Mathf.Sin(2f * Mathf.PI * fRoot * t) * 0.36f +
                                Mathf.Sin(2f * Mathf.PI * fThird * t) * 0.28f +
                                Mathf.Sin(2f * Mathf.PI * fFifth * t) * 0.24f +
                                Mathf.Sin(2f * Mathf.PI * fOctave * t) * Mathf.Clamp01(norm * 2.5f) * (isBossOrFinal ? 0.24f : 0.14f);
                if (isBossOrFinal)
                {
                    fanfare += Mathf.Sin(2f * Mathf.PI * (fRoot * 2.25f) * t) * Mathf.Clamp01((norm - 0.18f) * 3.0f) * 0.16f;
                }

                return attackPunch + fanfare * env * 0.52f;
            });
        }

        public static AudioClip CreateProjectileClashClip()
        {
            return BuildClip("SFX_Projectile_Clash", 0.24f, (t, dur, rng) =>
            {
                float norm = t / dur;
                float env = FastAttackDecay(t, 0.001f, dur, 10.5f);
                float zapFreq = Mathf.Lerp(1480f, 460f, norm);
                float zap = (Mathf.Sin(2f * Mathf.PI * zapFreq * t) * 0.46f +
                             Mathf.Sin(2f * Mathf.PI * 2220f * t) * FastAttackDecay(t, 0.001f, 0.11f, 16f) * 0.34f) * env;
                float spark = ((float)rng.NextDouble() * 2f - 1f) * FastAttackDecay(t, 0.001f, 0.075f, 20f) * 0.44f;
                return zap + spark;
            });
        }

        public static AudioClip CreateAmbientMusicLoopClip()
        {
            return CreateBgmLoopClip(BgmTheme.ArenaFavela);
        }

        public static AudioClip CreateBgmLoopClip(BgmTheme theme)
        {
            BgmProfile profile = GetBgmProfile(theme);
            const float durationSec = 8.0f;
            int samples = Mathf.RoundToInt(durationSec * SampleRate);
            float[] data = new float[samples];

            // 8.0s loop duration guarantees zero seam discontinuity for any frequency multiple of 0.125 Hz.
            float beatPeriod = durationSec / profile.BeatsIn8s;
            float fourOverDur = 4.0f / durationSec;
            var rng = new System.Random(profile.ClipName.GetHashCode());

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float barPhase = t * fourOverDur;
                int beatIdx = Mathf.FloorToInt(t / beatPeriod);
                float localBeat = t - beatIdx * beatPeriod;
                float beatNorm = localBeat / beatPeriod;

                // Harmonic progression across the 4 phrases of the 8s loop
                int phrase = Mathf.FloorToInt(barPhase) % 4;
                float bassFreq = phrase == 3 ? profile.BassThirdHz : (phrase == 2 ? profile.BassSecondHz : profile.BassRootHz);
                if (profile.OctavePump && ((Mathf.FloorToInt(beatNorm * 2f) & 1) == 1))
                {
                    bassFreq *= 2.0f;
                }

                float pulseRate = profile.MinimalSoft ? 3.2f : (profile.OctavePump ? 6.2f : 4.8f);
                float pulseEnv = Mathf.Exp(-beatNorm * pulseRate) * Mathf.Clamp01(localBeat / 0.012f);
                float bassWave = Mathf.Sin(2f * Mathf.PI * bassFreq * t);
                if (!profile.MinimalSoft)
                {
                    bassWave = bassWave * 0.82f + Mathf.Sin(2f * Mathf.PI * (bassFreq * 2f) * t) * 0.18f;
                }
                float bass = bassWave * (profile.MinimalSoft ? 0.10f : 0.14f + 0.18f * pulseEnv) * profile.BassGain;

                // Atmospheric pad / chord layer breathing smoothly across integer cycles (0.25 Hz -> 2 cycles / 8s)
                float lfo = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 0.25f * t);
                float chordWeight = profile.MinimalSoft ? 0.11f : (0.12f + 0.06f * lfo);
                float pad = (Mathf.Sin(2f * Mathf.PI * profile.PadRootHz * t) * 0.45f +
                             Mathf.Sin(2f * Mathf.PI * profile.PadThirdHz * t) * 0.30f +
                             Mathf.Sin(2f * Mathf.PI * profile.PadFifthHz * t) * 0.25f) * chordWeight * profile.PadGain;

                // Percussive rhythm layer
                float perc = 0f;
                if (profile.PercGain > 0f)
                {
                    if (profile.SyncopatedGroove)
                    {
                        if ((beatIdx % 2) == 0)
                        {
                            // Punchy urban kick on downbeats
                            perc += Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(96f, 44f, Mathf.Min(1f, localBeat / 0.09f)) * t) *
                                    Mathf.Exp(-beatNorm * 14f) * Mathf.Clamp01(localBeat / 0.003f) * 0.22f;
                        }
                        else
                        {
                            // Crisp rim hit on beats 2 & 4
                            perc += Mathf.Sin(2f * Mathf.PI * 330f * t) *
                                    Mathf.Exp(-beatNorm * 22f) * Mathf.Clamp01(localBeat / 0.003f) * 0.14f;
                        }
                        // Syncopated 8th-note ghost perc
                        float subPhase = (beatNorm * 2f) % 1f;
                        if (beatNorm > 0.48f)
                        {
                            perc += ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-subPhase * 28f) * 0.04f;
                        }
                    }
                    else if (profile.OctavePump)
                    {
                        // Heavy driving Boss kick + industrial metallic snare every beat pair
                        perc += Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(110f, 38f, Mathf.Min(1f, localBeat / 0.08f)) * t) *
                                Mathf.Exp(-beatNorm * 16f) * Mathf.Clamp01(localBeat / 0.002f) * 0.24f;
                        if ((beatIdx % 2) == 1)
                        {
                            float snareNoise = ((float)rng.NextDouble() * 2f - 1f) * 0.14f;
                            float anvil = Mathf.Sin(2f * Mathf.PI * 440f * t) * 0.12f;
                            perc += (snareNoise + anvil) * Mathf.Exp(-beatNorm * 18f) * Mathf.Clamp01(localBeat / 0.002f);
                        }
                    }
                    else
                    {
                        // Spaced MKX solemn impact / training soft pulse / heroic arena four-on-the-floor
                        bool hitThisBeat = profile.ArpeggioHeroic || (beatIdx % 2 == 0) || (theme == BgmTheme.Menu && (beatIdx % 4 == 0));
                        if (hitThisBeat)
                        {
                            float kickSweep = profile.MinimalSoft ? 72f : 90f;
                            perc += Mathf.Sin(2f * Mathf.PI * kickSweep * t) *
                                    Mathf.Exp(-beatNorm * (profile.MinimalSoft ? 12f : 15f)) *
                                    Mathf.Clamp01(localBeat / 0.004f) * (profile.MinimalSoft ? 0.10f : 0.18f);
                        }
                        if (profile.ArpeggioHeroic && beatNorm > 0.45f)
                        {
                            float sub = (beatNorm - 0.5f) * 2f;
                            if (sub >= 0f)
                            {
                                perc += Mathf.Sin(2f * Mathf.PI * 392f * t) * Mathf.Exp(-sub * 24f) * 0.08f;
                            }
                        }
                    }
                    perc *= profile.PercGain;
                }

                // Accent / arpeggio / metallic chime layer (integer cycle Hz)
                float accent = 0f;
                if (profile.AccentGain > 0f)
                {
                    if (profile.ArpeggioHeroic)
                    {
                        int step = Mathf.FloorToInt(beatNorm * 2f) + beatIdx * 2;
                        float stepLocal = ((beatNorm * 2f) % 1f);
                        float arpHz = (step % 4) switch
                        {
                            0 => profile.AccentHz,
                            1 => profile.AccentHz * 1.25f,
                            2 => profile.AccentHz * 1.50f,
                            _ => profile.AccentHz * 2.0f,
                        };
                        accent = Mathf.Sin(2f * Mathf.PI * arpHz * t) * Mathf.Exp(-stepLocal * 9.5f) * Mathf.Clamp01(stepLocal / 0.015f) * 0.11f;
                    }
                    else
                    {
                        float chimePulse = Mathf.Exp(-beatNorm * 7.5f) * Mathf.Clamp01(localBeat / 0.006f);
                        float gate = theme == BgmTheme.Menu
                            ? ((beatIdx % 4 == 0 || beatIdx % 4 == 3) ? 1f : 0.25f)
                            : ((beatIdx % 2 == 0) ? 0.7f : 0.35f);
                        accent = (Mathf.Sin(2f * Mathf.PI * profile.AccentHz * t) * 0.65f +
                                  Mathf.Sin(2f * Mathf.PI * (profile.AccentHz * 1.5f) * t) * 0.35f) * chimePulse * gate * 0.09f;
                    }
                    accent *= profile.AccentGain;
                }

                // Smooth 4ms edge fade on both ends for zero click at the 8.0s seam
                float edgeFade = Mathf.Clamp01(t / 0.004f) * Mathf.Clamp01((durationSec - t) / 0.004f);
                data[i] = Mathf.Clamp((bass + pad + perc + accent) * profile.OverallGain * edgeFade, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create(profile.ClipName, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static BgmProfile GetBgmProfile(BgmTheme theme)
        {
            return theme switch
            {
                BgmTheme.Menu => new BgmProfile(
                    clipName: "UnDFight_BGM_Menu",
                    beatsIn8s: 12,
                    bassRootHz: 55.0f,
                    bassSecondHz: 49.0f,
                    bassThirdHz: 65.5f,
                    padRootHz: 110.0f,
                    padThirdHz: 131.0f,
                    padFifthHz: 165.0f,
                    accentHz: 440.0f,
                    bassGain: 1.05f,
                    padGain: 1.15f,
                    percGain: 0.85f,
                    accentGain: 0.95f,
                    overallGain: 0.44f),

                BgmTheme.ArenaUnDF => new BgmProfile(
                    clipName: "UnDFight_BGM_UnDF",
                    beatsIn8s: 17,
                    bassRootHz: 65.5f,
                    bassSecondHz: 73.5f,
                    bassThirdHz: 82.5f,
                    padRootHz: 131.0f,
                    padThirdHz: 165.0f,
                    padFifthHz: 196.0f,
                    accentHz: 262.0f,
                    bassGain: 1.0f,
                    padGain: 0.95f,
                    percGain: 1.0f,
                    accentGain: 1.1f,
                    overallGain: 0.46f,
                    arpeggioHeroic: true),

                BgmTheme.ArenaCadeiaBoss => new BgmProfile(
                    clipName: "UnDFight_BGM_Boss",
                    beatsIn8s: 18,
                    bassRootHz: 55.0f,
                    bassSecondHz: 62.0f,
                    bassThirdHz: 49.0f,
                    padRootHz: 110.0f,
                    padThirdHz: 155.5f,
                    padFifthHz: 165.0f,
                    accentHz: 311.0f,
                    bassGain: 1.15f,
                    padGain: 1.0f,
                    percGain: 1.25f,
                    accentGain: 0.85f,
                    overallGain: 0.48f,
                    octavePump: true),

                BgmTheme.Training => new BgmProfile(
                    clipName: "UnDFight_BGM_Training",
                    beatsIn8s: 15,
                    bassRootHz: 55.0f,
                    bassSecondHz: 65.5f,
                    bassThirdHz: 73.5f,
                    padRootHz: 110.0f,
                    padThirdHz: 165.0f,
                    padFifthHz: 220.0f,
                    accentHz: 330.0f,
                    bassGain: 0.80f,
                    padGain: 0.90f,
                    percGain: 0.65f,
                    accentGain: 0.45f,
                    overallGain: 0.38f,
                    minimalSoft: true),

                _ => new BgmProfile(
                    clipName: "UnDFight_BGM_Favela",
                    beatsIn8s: 16,
                    bassRootHz: 55.0f,
                    bassSecondHz: 65.5f,
                    bassThirdHz: 73.5f,
                    padRootHz: 110.0f,
                    padThirdHz: 130.75f,
                    padFifthHz: 165.0f,
                    accentHz: 330.0f,
                    bassGain: 1.05f,
                    padGain: 1.0f,
                    percGain: 1.10f,
                    accentGain: 0.65f,
                    overallGain: 0.45f,
                    syncopatedGroove: true),
            };
        }

        public static AudioClip CreateRainLoopClip()
        {
            const float durationSec = 4.0f;
            int samples = Mathf.RoundToInt(durationSec * SampleRate);
            float[] data = new float[samples];
            var rng = new System.Random("Weather_Rain_Loop".GetHashCode());

            // Pink-ish rain noise with soft high-frequency droplet patter and smooth loop crossfade
            float b0 = 0f, b1 = 0f, b2 = 0f;
            float lp = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)rng.NextDouble() * 2f - 1f;
                b0 = 0.997f * b0 + white * 0.029f;
                b1 = 0.985f * b1 + white * 0.032f;
                b2 = 0.950f * b2 + white * 0.048f;
                float pink = (b0 + b1 + b2 + white * 0.08f) * 0.55f;

                lp += 0.22f * (pink - lp);
                float droplet = (rng.NextDouble() < 0.0025) ? (((float)rng.NextDouble() * 2f - 1f) * 0.28f) : 0f;
                float swell = 0.88f + 0.12f * Mathf.Sin(2f * Mathf.PI * 0.5f * t);

                float edgeFade = Mathf.Clamp01(t / 0.06f) * Mathf.Clamp01((durationSec - t) / 0.06f);
                data[i] = Mathf.Clamp((lp + droplet) * swell * 0.42f * edgeFade, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("AMB_Weather_Rain_Loop", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip CreateNightWindLoopClip()
        {
            const float durationSec = 6.0f;
            int samples = Mathf.RoundToInt(durationSec * SampleRate);
            float[] data = new float[samples];
            var rng = new System.Random("Weather_NightWind_Loop".GetHashCode());

            float lp = 0f;
            float hp = 0f;
            float prev = 0f;
            float dt = 1f / SampleRate;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)rng.NextDouble() * 2f - 1f;

                // Gentle slow gusting cutoff (integer cycles over 6s for seamless loop)
                float gustLfo = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * (1f / 6f) * t);
                float cutoff = Mathf.Lerp(180f, 520f, gustLfo);
                float rc = 1f / (2f * Mathf.PI * cutoff);
                float alpha = dt / (rc + dt);
                lp += alpha * (white - lp);
                hp = 0.985f * (hp + lp - prev);
                prev = lp;

                float edgeFade = Mathf.Clamp01(t / 0.08f) * Mathf.Clamp01((durationSec - t) / 0.08f);
                data[i] = Mathf.Clamp(hp * (0.28f + 0.22f * gustLfo) * edgeFade, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("AMB_Weather_NightWind_Loop", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip CreateSnowWindAmbientClip()
        {
            const float durationSec = 6.0f;
            int samples = Mathf.RoundToInt(durationSec * SampleRate);
            float[] data = new float[samples];
            var rng = new System.Random("Weather_SnowWind_Loop".GetHashCode());

            float lp = 0f;
            float hp = 0f;
            float prev = 0f;
            float dt = 1f / SampleRate;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)rng.NextDouble() * 2f - 1f;

                // Soft crystalline winter breeze with integer gust cycles over 6s for seamless looping
                float gustLfo = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * (2f / 6f) * t);
                float cutoff = Mathf.Lerp(320f, 760f, gustLfo);
                float rc = 1f / (2f * Mathf.PI * cutoff);
                float alpha = dt / (rc + dt);
                lp += alpha * (white - lp);
                hp = 0.990f * (hp + lp - prev);
                prev = lp;

                float shimmer = 0.86f + 0.14f * Mathf.Sin(2f * Mathf.PI * (5f / 6f) * t);
                float edgeFade = Mathf.Clamp01(t / 0.08f) * Mathf.Clamp01((durationSec - t) / 0.08f);
                data[i] = Mathf.Clamp(hp * shimmer * (0.20f + 0.14f * gustLfo) * edgeFade, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("AMB_Weather_SnowWind_Loop", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private delegate float SampleFormula(float timeSec, float durationSec, System.Random rng);

        private static AudioClip BuildClip(string clipName, float durationSec, SampleFormula formula)
        {
            int samples = Mathf.Max(1, Mathf.RoundToInt(durationSec * SampleRate));
            float[] buffer = new float[samples];
            var rng = new System.Random(clipName.GetHashCode());

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                buffer[i] = Mathf.Clamp(formula(t, durationSec, rng), -0.98f, 0.98f);
            }

            AudioClip clip = AudioClip.Create(clipName, samples, 1, SampleRate, false);
            clip.SetData(buffer, 0);
            return clip;
        }

        private static AudioClip BuildFilteredNoiseSweepClip(
            string clipName,
            float durationSec,
            float startCutoffHz,
            float endCutoffHz,
            float gain)
        {
            int samples = Mathf.Max(1, Mathf.RoundToInt(durationSec * SampleRate));
            float[] buffer = new float[samples];
            var rng = new System.Random(clipName.GetHashCode());

            float lp = 0f;
            float hp = 0f;
            float prev = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float norm = t / durationSec;
                float white = (float)rng.NextDouble() * 2f - 1f;

                float cutoff = Mathf.Lerp(startCutoffHz, endCutoffHz, norm);
                float rc = 1f / (2f * Mathf.PI * cutoff);
                float dt = 1f / SampleRate;
                float alphaLp = dt / (rc + dt);
                lp += alphaLp * (white - lp);

                hp = 0.96f * (hp + lp - prev);
                prev = lp;

                float env = Mathf.Sin(Mathf.PI * norm) * FastAttackDecay(t, 0.006f, durationSec, 4.5f);
                buffer[i] = Mathf.Clamp(hp * env * gain * 2.2f, -0.98f, 0.98f);
            }

            AudioClip clip = AudioClip.Create(clipName, samples, 1, SampleRate, false);
            clip.SetData(buffer, 0);
            return clip;
        }

        private static float FastAttackDecay(float t, float attackSec, float totalSec, float decayRate)
        {
            if (t >= totalSec)
            {
                return 0f;
            }
            float attack = attackSec > 0f ? Mathf.Clamp01(t / attackSec) : 1f;
            float tailFade = Mathf.Clamp01((totalSec - t) / 0.008f);
            return attack * tailFade * Mathf.Exp(-decayRate * (t / totalSec));
        }
    }
}
