using System;
using UnityEngine;

namespace UnDFight
{
    /// <summary>
    /// Animates grouped emissive Christmas string-light bulbs cleanly via MaterialPropertyBlock
    /// (zero per-frame heap allocations, zero runtime Material instantiation, 60 FPS safe).
    /// </summary>
    public class ChristmasLightsController : MonoBehaviour
    {
        [Header("Emissive Bulb Channels")]
        [SerializeField] private Renderer[] redBulbs = Array.Empty<Renderer>();
        [SerializeField] private Renderer[] greenBulbs = Array.Empty<Renderer>();
        [SerializeField] private Renderer[] goldBulbs = Array.Empty<Renderer>();
        [SerializeField] private Renderer[] blueBulbs = Array.Empty<Renderer>();

        [Header("Emission Tuning")]
        [SerializeField] private Color redEmissionColor = new Color(1.00f, 0.14f, 0.14f, 1f);
        [SerializeField] private Color greenEmissionColor = new Color(0.14f, 0.90f, 0.34f, 1f);
        [SerializeField] private Color goldEmissionColor = new Color(1.00f, 0.75f, 0.18f, 1f);
        [SerializeField] private Color blueEmissionColor = new Color(0.24f, 0.56f, 0.92f, 1f);
        [SerializeField, Min(0.1f)] private float pulseSpeed = 2.1f;
        [SerializeField, Range(0f, 1.5f)] private float minIntensity = 0.55f;
        [SerializeField, Range(0.5f, 5.0f)] private float maxIntensity = 2.85f;

        private static readonly int EmissionColorPropId = Shader.PropertyToID("_EmissionColor");

        private MaterialPropertyBlock _redBlock;
        private MaterialPropertyBlock _greenBlock;
        private MaterialPropertyBlock _goldBlock;
        private MaterialPropertyBlock _blueBlock;

        public Renderer[] RedBulbs => redBulbs;
        public Renderer[] GreenBulbs => greenBulbs;
        public Renderer[] GoldBulbs => goldBulbs;
        public Renderer[] BlueBulbs => blueBulbs;

        private void Awake()
        {
            EnsureBlocks();
        }

        private void OnEnable()
        {
            EnsureBlocks();
            ApplyPatternAtTime(Time.unscaledTime);
        }

        private void Update()
        {
            ApplyPatternAtTime(Time.unscaledTime);
        }

        public void ConfigureChannels(
            Renderer[] red,
            Renderer[] green,
            Renderer[] gold,
            Renderer[] blue)
        {
            redBulbs = red ?? Array.Empty<Renderer>();
            greenBulbs = green ?? Array.Empty<Renderer>();
            goldBulbs = gold ?? Array.Empty<Renderer>();
            blueBulbs = blue ?? Array.Empty<Renderer>();
            EnsureBlocks();
            ApplyPatternAtTime(0f);
        }

        public void ApplyPatternAtTime(float timeSeconds)
        {
            EnsureBlocks();
            float phase = timeSeconds * pulseSpeed;

            // Smooth alternating festive waves across 4 channels (A: Red/Gold, B: Green/Blue + soft stagger)
            float redMult = Mathf.Lerp(minIntensity, maxIntensity, 0.5f + 0.5f * Mathf.Sin(phase));
            float greenMult = Mathf.Lerp(minIntensity, maxIntensity, 0.5f + 0.5f * Mathf.Sin(phase + Mathf.PI * 0.5f));
            float goldMult = Mathf.Lerp(minIntensity, maxIntensity, 0.5f + 0.5f * Mathf.Sin(phase + Mathf.PI));
            float blueMult = Mathf.Lerp(minIntensity, maxIntensity, 0.5f + 0.5f * Mathf.Sin(phase + Mathf.PI * 1.5f));

            ApplyChannelBlock(redBulbs, _redBlock, redEmissionColor * redMult);
            ApplyChannelBlock(greenBulbs, _greenBlock, greenEmissionColor * greenMult);
            ApplyChannelBlock(goldBulbs, _goldBlock, goldEmissionColor * goldMult);
            ApplyChannelBlock(blueBulbs, _blueBlock, blueEmissionColor * blueMult);
        }

        private void EnsureBlocks()
        {
            _redBlock ??= new MaterialPropertyBlock();
            _greenBlock ??= new MaterialPropertyBlock();
            _goldBlock ??= new MaterialPropertyBlock();
            _blueBlock ??= new MaterialPropertyBlock();
        }

        private static void ApplyChannelBlock(Renderer[] renderers, MaterialPropertyBlock block, Color emission)
        {
            if (renderers == null || renderers.Length == 0 || block == null)
            {
                return;
            }

            block.SetColor(EmissionColorPropId, emission);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r != null)
                {
                    r.SetPropertyBlock(block);
                }
            }
        }
    }
}
