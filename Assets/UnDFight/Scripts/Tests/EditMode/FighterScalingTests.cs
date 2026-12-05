using NUnit.Framework;
using UnityEngine;

namespace UnDFight.Tests
{
    public class FighterScalingTests
    {
        [Test]
        public void ModelAndHurtboxScale_ReferenceHeight_ReturnsOne()
        {
            float modelScale = FighterScaling.ComputeModelScale(1.81f);
            float hurtboxScale = FighterScaling.ComputeHurtboxScale(1.81f);

            Assert.AreEqual(1.0f, modelScale, 1e-5f);
            Assert.AreEqual(1.0f, hurtboxScale, 1e-5f);
        }

        [Test]
        public void ModelAndHurtboxScale_TiagoHeight_IsProportionallySmaller()
        {
            float tiagoScale = FighterScaling.ComputeModelScale(1.79f);
            float expected = 1.79f / 1.81f;

            Assert.AreEqual(expected, tiagoScale, 1e-5f);
            Assert.Less(tiagoScale, 1.0f);
        }

        [Test]
        public void WeightScaling_HeavierFighter_HasHigherGravitySlowerWalkAndLessKnockback()
        {
            float jamalWeight = 92f;
            float tiagoWeight = 87f;
            float baseGravity = 34f;
            float baseWalk = 4.2f;

            float jamalGravity = FighterScaling.ComputeEffectiveGravity(baseGravity, jamalWeight);
            float tiagoGravity = FighterScaling.ComputeEffectiveGravity(baseGravity, tiagoWeight);
            Assert.Greater(jamalGravity, tiagoGravity);
            Assert.AreEqual(baseGravity, jamalGravity, 1e-4f);

            float jamalWalk = FighterScaling.ComputeEffectiveWalkSpeed(baseWalk, jamalWeight);
            float tiagoWalk = FighterScaling.ComputeEffectiveWalkSpeed(baseWalk, tiagoWeight);
            Assert.Less(jamalWalk, tiagoWalk);
            Assert.AreEqual(baseWalk, jamalWalk, 1e-4f);

            float jamalKb = FighterScaling.ComputeKnockbackMultiplier(jamalWeight);
            float tiagoKb = FighterScaling.ComputeKnockbackMultiplier(tiagoWeight);
            Assert.Less(jamalKb, tiagoKb);
            Assert.AreEqual(1.0f, jamalKb, 1e-4f);
        }

        [Test]
        public void VisualScale_WhenFbxHeightPrebaked_AppliesBakedCorrectionOrFallbackOne()
        {
            FighterData data = ScriptableObject.CreateInstance<FighterData>();
            try
            {
                data.fbxHeightPrebaked = true;

                data.heightMeters = 1.77f;
                data.fbxBakedHeightMeters = 0f;
                Assert.AreEqual(1.0f, data.VisualScale, 1e-5f);

                data.heightMeters = 1.77f;
                data.fbxBakedHeightMeters = 1.75f;
                Assert.AreEqual(1.77f / 1.75f, data.VisualScale, 1e-5f);

                data.heightMeters = 1.70f;
                data.fbxBakedHeightMeters = 1.73f;
                Assert.AreEqual(1.70f / 1.73f, data.VisualScale, 1e-5f);
            }
            finally
            {
                Object.DestroyImmediate(data);
            }
        }
    }
}
