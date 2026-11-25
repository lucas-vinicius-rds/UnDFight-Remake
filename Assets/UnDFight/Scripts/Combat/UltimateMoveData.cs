using System;
using UnityEngine;

namespace UnDFight
{
    /// <summary>
    /// Single deterministic 60 Hz choreographed beat inside a fighter's Ultimate Move sequence.
    /// Reuses existing AC_Fighter animation clips without requiring new FBX exports.
    /// </summary>
    [Serializable]
    public class UltimateChoreographyStep
    {
        public AttackType animationAttack = AttackType.HeavyPunch;
        [Min(1)] public int durationTicks = 18;
        [Min(1)] public int impactTick = 9;
        [Min(0)] public int damage = 65;
        [Min(0)] public int hitstopTicks = 7;
        public float attackerAdvanceX = 0.22f;
        public float defenderPushX = 0.14f;
        public float defenderLaunchVelocityY = 0.0f;
        public float cameraDistance = 3.8f;
        public float cameraSideOffset = 0.35f;
        public float cameraHeightBias = 0.0f;
        public float cameraYawDegrees = 0.0f;
        public bool triggerStageShockwave = false;
        [Min(0f)] public float shockwaveRadius = 5.5f;
        [Min(0f)] public float shockwaveImpulse = 8.0f;
        public bool isFinisher = false;
    }

    /// <summary>
    /// Data-driven definition of a fighter's 3-bar Ultimate Move choreography executed at 60 Hz.
    /// </summary>
    [Serializable]
    public class UltimateMoveDefinition
    {
        public string ultimateName = "GOLPE DEFINITIVO";
        [Min(0)] public int flashFreezeTicks = 22;
        [Range(0.1f, 1.0f)] public float minimumComboDamageScale = 0.70f;
        [Min(0f)] public float finisherKnockback = 5.4f;
        public UltimateChoreographyStep[] steps;

        public bool HasValidSteps => steps != null && steps.Length > 0;
    }
}
