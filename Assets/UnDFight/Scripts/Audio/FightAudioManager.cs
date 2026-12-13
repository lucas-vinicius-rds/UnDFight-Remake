using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnDFight
{
    /// <summary>
    /// Synthesized audio manager driving dynamic scene/arena BGM with smooth crossfades,
    /// critical-HP pitch/gain climax, UI SFX, combat whooshes/impacts, projectile clash,
    /// and distinct announcer cues, synced live with SettingsManager volumes.
    /// </summary>
    public class FightAudioManager : MonoBehaviour
    {
        public static FightAudioManager Instance { get; private set; }

        private const float BaseMusicVolumeScale = 0.45f;
        private const float CrossfadeDurationSeconds = 0.55f;
        private const float CriticalHpThresholdRatio = 0.28f;
        private const float CriticalDecisiveRoundHpRatio = 0.35f;
        private const float CriticalMusicPitch = 1.045f;
        private const float CriticalMusicGainMultiplier = 1.12f;

        [Header("Audio Sources")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource weatherAmbientSource;

        private AudioSource _crossfadeMusicSource;
        private AudioSource _activeMusicSource;
        private AudioSource _outgoingMusicSource;

        private AudioClip _uiMoveClip;
        private AudioClip _uiConfirmClip;
        private AudioClip _uiBackClip;
        private AudioClip _whooshLightClip;
        private AudioClip _whooshHeavyClip;
        private AudioClip _whooshSpecialClip;
        private AudioClip _superFlashClip;
        private AudioClip _ultimateFlashClip;
        private AudioClip _ultimateHitClip;
        private AudioClip _ultimateFinisherClip;
        private AudioClip _exActivationClip;
        private AudioClip _projectileFireClip;
        private AudioClip _projectileClashClip;
        private AudioClip _armorAbsorbClip;
        private AudioClip _dashClip;
        private AudioClip _throwTechClip;
        private AudioClip _hitLightClip;
        private AudioClip _hitHeavyClip;
        private AudioClip _hitSpecialClip;
        private AudioClip _blockImpactClip;
        private AudioClip _knockdownClip;
        private AudioClip _propImpactClip;
        private AudioClip _propBreakWoodPlasticClip;
        private AudioClip _propBreakGlassClip;
        private AudioClip _roundGongClip;
        private AudioClip _fightCueClip;
        private AudioClip _koCueClip;
        private AudioClip _victoryStingClip;
        private AudioClip _victoryBossStingClip;
        private AudioClip _ambientMusicClip;
        private AudioClip[] _bgmThemeClips;
        private bool[] _bgmThemeIsCustom;
        private BgmMusicCatalog _bgmMusicCatalog;
        private AudioClip _rainAmbientClip;
        private AudioClip _nightWindAmbientClip;
        private AudioClip _snowWindAmbientClip;

        private FightSimulation _boundSimulation;
        private MatchManager _boundMatchManager;
        private float _sfxVolume = 0.85f;
        private float _weatherAmbientGain = 0f;
        private string _lastGongBanner = string.Empty;
        private bool _clipsGenerated;

        private BgmTheme _currentTheme = BgmTheme.ArenaFavela;
        private bool _hasStartedMusic;
        private bool _isCrossfading;
        private float _crossfadeElapsed;
        private float _outgoingStartVolume;
        private bool _isCriticalMusicActive;
        private float _currentMusicPitch = 1f;
        private float _climaxGainMultiplier = 1f;

        public AudioSource MusicSource => _activeMusicSource != null ? _activeMusicSource : musicSource;
        public AudioSource SfxSource => sfxSource;
        public AudioSource WeatherAmbientSource => weatherAmbientSource;
        public float SfxVolume => _sfxVolume;
        public BgmTheme CurrentBgmTheme => _currentTheme;
        public bool IsCriticalMusicActive => _isCriticalMusicActive;
        public bool IsCrossfading => _isCrossfading;
        public bool IsCurrentTrackCustom =>
            _bgmThemeIsCustom != null &&
            (int)_currentTheme >= 0 &&
            (int)_currentTheme < _bgmThemeIsCustom.Length &&
            _bgmThemeIsCustom[(int)_currentTheme];

        private bool ShouldRestartOnMatchAndReturnToMenu =>
            _bgmMusicCatalog == null || _bgmMusicCatalog.restartOnMatchAndReturnToMenu;

        public static bool ShouldRestartBgmOnSceneTransition(BgmTheme previousTheme, BgmTheme nextTheme, bool hasStarted)
        {
            if (nextTheme != BgmTheme.Menu)
            {
                return true;
            }
            return hasStarted && previousTheme != BgmTheme.Menu && nextTheme == BgmTheme.Menu;
        }

        public AudioClip GetBgmClipForTheme(BgmTheme theme)
        {
            GenerateClipsIfNeeded();
            if (_bgmThemeClips == null || _bgmThemeClips.Length == 0)
            {
                return _ambientMusicClip;
            }
            int idx = Mathf.Clamp((int)theme, 0, _bgmThemeClips.Length - 1);
            return _bgmThemeClips[idx] ?? _ambientMusicClip;
        }

        private float TargetMusicVolume => Mathf.Clamp01(
            Mathf.Clamp01(SettingsManager.Current != null ? SettingsManager.Current.musicVolume : 0.7f) *
            BaseMusicVolumeScale *
            _climaxGainMultiplier);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            EnsureInstance();
        }

        public static FightAudioManager EnsureInstance()
        {
            if (Instance != null)
            {
                Instance.EnsureAudioReady();
                return Instance;
            }

            FightAudioManager existing = FindAnyObjectByType<FightAudioManager>();
            if (existing != null)
            {
                Instance = existing;
                existing.EnsureAudioReady();
                return existing;
            }

            var go = new GameObject("FightAudioManager");
            Instance = go.AddComponent<FightAudioManager>();
            Instance.EnsureAudioReady();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }

            Instance = this;
            if (Application.isPlaying)
            {
                DontDestroyOnLoad(gameObject);
            }

            EnsureAudioReady();
        }

        private void OnEnable()
        {
            SettingsManager.OnSettingsApplied += HandleSettingsApplied;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            FighterController.OnAnyAttackStarted += HandleAnyAttackStarted;
            FighterController.OnAnyDashStarted += HandleAnyDashStarted;
            FighterController.OnAnyProjectileFired += HandleAnyProjectileFired;
            MenuNavigationGroup.OnAnySelectionMoved += HandleUiMove;
            MenuNavigationGroup.OnAnySubmitted += HandleUiConfirm;
            MenuNavigationGroup.OnAnyCancelled += HandleUiBack;

            EnsureAudioReady();
            BindSceneGameplaySources();
        }

        private void OnDisable()
        {
            SettingsManager.OnSettingsApplied -= HandleSettingsApplied;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            FighterController.OnAnyAttackStarted -= HandleAnyAttackStarted;
            FighterController.OnAnyDashStarted -= HandleAnyDashStarted;
            FighterController.OnAnyProjectileFired -= HandleAnyProjectileFired;
            MenuNavigationGroup.OnAnySelectionMoved -= HandleUiMove;
            MenuNavigationGroup.OnAnySubmitted -= HandleUiConfirm;
            MenuNavigationGroup.OnAnyCancelled -= HandleUiBack;
            UnbindGameplaySources();
        }

        private void OnDestroy()
        {
            SettingsManager.OnSettingsApplied -= HandleSettingsApplied;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            FighterController.OnAnyAttackStarted -= HandleAnyAttackStarted;
            FighterController.OnAnyDashStarted -= HandleAnyDashStarted;
            FighterController.OnAnyProjectileFired -= HandleAnyProjectileFired;
            MenuNavigationGroup.OnAnySelectionMoved -= HandleUiMove;
            MenuNavigationGroup.OnAnySubmitted -= HandleUiConfirm;
            MenuNavigationGroup.OnAnyCancelled -= HandleUiBack;
            UnbindGameplaySources();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void EnsureAudioReady()
        {
            SettingsManager.OnSettingsApplied -= HandleSettingsApplied;
            SettingsManager.OnSettingsApplied += HandleSettingsApplied;

            EnsureSources();
            GenerateClipsIfNeeded();
            ApplyVolumes(SettingsManager.Current);

            if (Application.isPlaying)
            {
                SwitchBgmThemeIfNeeded(immediate: !_hasStartedMusic);
            }
        }

        public static BgmTheme ResolveBgmThemeForContext(string sceneName, FightSimulation sim = null)
        {
            if (sim != null)
            {
                FighterController p1 = sim.Fighter1;
                FighterController p2 = sim.Fighter2;
                if ((p1 != null && p1.Data != null && p1.Data.isSecretBoss) ||
                    (p2 != null && p2.Data != null && p2.Data.isSecretBoss))
                {
                    return BgmTheme.ArenaCadeiaBoss;
                }
            }

            if (string.Equals(sceneName, "MainMenu", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(sceneName, "CharacterSelect", StringComparison.OrdinalIgnoreCase))
            {
                return BgmTheme.Menu;
            }
            if (string.Equals(sceneName, "Arena_Favela", StringComparison.OrdinalIgnoreCase))
            {
                return BgmTheme.ArenaFavela;
            }
            if (string.Equals(sceneName, "Arena_UnDF", StringComparison.OrdinalIgnoreCase))
            {
                return BgmTheme.ArenaUnDF;
            }
            if (string.Equals(sceneName, "Arena_Cadeia", StringComparison.OrdinalIgnoreCase))
            {
                return BgmTheme.ArenaCadeiaBoss;
            }
            if (string.Equals(sceneName, "Training", StringComparison.OrdinalIgnoreCase))
            {
                return BgmTheme.Training;
            }

            return BgmTheme.ArenaFavela;
        }

        private void Update()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            UpdateCriticalMusicLayer(dt);
            UpdateMusicCrossfadeAndPitch(dt);
        }

        public void ApplyVolumes(GameSettingsData settings)
        {
            if (settings == null)
            {
                return;
            }

            AudioListener.volume = Mathf.Clamp01(settings.masterVolume);
            _sfxVolume = Mathf.Clamp01(settings.sfxVolume);

            if (!_isCrossfading)
            {
                float targetVol = Mathf.Clamp01(Mathf.Clamp01(settings.musicVolume) * BaseMusicVolumeScale * _climaxGainMultiplier);
                AudioSource active = MusicSource;
                if (active != null)
                {
                    active.volume = targetVol;
                }
            }
            if (sfxSource != null)
            {
                sfxSource.volume = 1f;
            }
            if (weatherAmbientSource != null)
            {
                weatherAmbientSource.volume = Mathf.Clamp01(_sfxVolume * _weatherAmbientGain);
            }
        }

        public void SetWeatherAmbience(StageWeatherVariant variant, bool enabled = true)
        {
            EnsureSources();
            GenerateClipsIfNeeded();

            if (!enabled || weatherAmbientSource == null)
            {
                StopWeatherAmbience();
                return;
            }

            AudioClip targetClip;
            float targetGain;
            switch (variant)
            {
                case StageWeatherVariant.RainyNight:
                    targetClip = _rainAmbientClip;
                    targetGain = 0.42f;
                    break;
                case StageWeatherVariant.SnowyNight:
                    targetClip = _snowWindAmbientClip;
                    targetGain = 0.24f;
                    break;
                default:
                    // Clean Day and Night stay 100% silent to preserve ambient audio contracts.
                    StopWeatherAmbience();
                    return;
            }

            _weatherAmbientGain = targetGain;
            weatherAmbientSource.volume = Mathf.Clamp01(_sfxVolume * _weatherAmbientGain);

            if (weatherAmbientSource.clip != targetClip)
            {
                weatherAmbientSource.clip = targetClip;
                weatherAmbientSource.loop = true;
                if (Application.isPlaying && targetClip != null)
                {
                    weatherAmbientSource.Play();
                }
            }
            else if (Application.isPlaying && !weatherAmbientSource.isPlaying && targetClip != null)
            {
                weatherAmbientSource.loop = true;
                weatherAmbientSource.Play();
            }
        }

        public void StopWeatherAmbience()
        {
            _weatherAmbientGain = 0f;
            if (weatherAmbientSource != null)
            {
                if (weatherAmbientSource.isPlaying)
                {
                    weatherAmbientSource.Stop();
                }
                weatherAmbientSource.clip = null;
            }
        }

        public void PlayUiMove() => PlaySfx(_uiMoveClip, 0.75f);
        public void PlayUiConfirm() => PlaySfx(_uiConfirmClip, 0.90f);
        public void PlayUiBack() => PlaySfx(_uiBackClip, 0.85f);
        public void PlayRoundGong() => PlaySfx(_roundGongClip, 0.85f);
        public void PlayFightCue() => PlaySfx(_fightCueClip, 0.92f);
        public void PlayKoCue() => PlaySfx(_koCueClip, 0.98f);
        public void PlayVictorySting(bool isBossOrFinal = false)
        {
            AudioClip clip = isBossOrFinal && _victoryBossStingClip != null ? _victoryBossStingClip : _victoryStingClip;
            PlaySfx(clip, 0.92f);
        }
        public void PlayProjectileClash() => PlaySfx(_projectileClashClip, 0.95f);

        public void PlayPropImpact(StagePropMaterialType materialType = StagePropMaterialType.WoodOrCrate)
        {
            PlaySfx(_propImpactClip, materialType == StagePropMaterialType.Glass ? 0.72f : 0.80f);
        }

        public void PlayPropBreak(StagePropMaterialType materialType = StagePropMaterialType.WoodOrCrate)
        {
            AudioClip clip = materialType == StagePropMaterialType.Glass
                ? _propBreakGlassClip
                : _propBreakWoodPlasticClip;
            PlaySfx(clip, 0.92f);
        }

        public void PlayDash(bool isForward)
        {
            PlaySfx(_dashClip, isForward ? 0.72f : 0.65f);
        }

        public void PlaySuperFlash() => PlaySfx(_superFlashClip, 0.96f);
        public void PlayUltimateFlash() => PlaySfx(_ultimateFlashClip, 1.0f);
        public void PlayUltimateHit(int stepIndex = 0) => PlaySfx(_ultimateHitClip, Mathf.Clamp(0.84f + stepIndex * 0.07f, 0.80f, 1.0f));
        public void PlayUltimateFinisher()
        {
            PlaySfx(_ultimateFinisherClip, 1.0f);
            PlaySfx(_knockdownClip, 0.85f);
        }
        public void PlayExActivation() => PlaySfx(_exActivationClip, 0.85f);
        public void PlayProjectileFire() => PlaySfx(_projectileFireClip, 0.88f);
        public void PlayArmorAbsorb() => PlaySfx(_armorAbsorbClip, 0.95f);

        public void PlayAttackWhoosh(AttackType attack)
        {
            if (attack == AttackType.Special || attack == AttackType.Ultimate)
            {
                PlaySfx(_whooshSpecialClip, 0.95f);
                return;
            }
            if (attack == AttackType.ExHeavyPunch || attack == AttackType.ExHeavyKick || attack == AttackType.RangedSpecial)
            {
                PlayExActivation();
                PlaySfx(_whooshHeavyClip, 0.85f);
                return;
            }
            bool heavy = attack == AttackType.HeavyPunch ||
                         attack == AttackType.HeavyKick ||
                         attack == AttackType.CrouchKick ||
                         attack == AttackType.JumpAttack;
            PlaySfx(heavy ? _whooshHeavyClip : _whooshLightClip, 0.75f);
        }

        public void PlayCombatHit(CombatHitEvent hit)
        {
            if (hit.Move != null &&
                hit.Move.attackType == AttackType.Ultimate &&
                hit.Outcome != HitOutcomeType.Blocked)
            {
                return;
            }

            if (hit.WasArmorAbsorbed)
            {
                PlayArmorAbsorb();
                return;
            }

            if (hit.Outcome == HitOutcomeType.ThrowTech)
            {
                PlaySfx(_throwTechClip, 0.95f);
                return;
            }

            if (hit.Outcome == HitOutcomeType.Blocked)
            {
                PlaySfx(_blockImpactClip, hit.IsSpecial ? 0.98f : 0.90f);
                return;
            }

            if (hit.IsSpecial || (hit.Move != null && hit.Move.attackType == AttackType.Special))
            {
                PlaySfx(_hitSpecialClip, 1.0f);
                if (hit.Outcome == HitOutcomeType.KnockDown)
                {
                    PlaySfx(_knockdownClip, 0.85f);
                }
                return;
            }

            if (hit.Outcome == HitOutcomeType.KnockDown)
            {
                PlaySfx(_hitHeavyClip, 0.95f);
                PlaySfx(_knockdownClip, 0.90f);
                return;
            }

            bool isHeavyMove = hit.Move != null &&
                               (hit.Move.attackType == AttackType.HeavyPunch ||
                                hit.Move.attackType == AttackType.HeavyKick ||
                                hit.Move.damage >= 90);
            PlaySfx(isHeavyMove ? _hitHeavyClip : _hitLightClip, 0.92f);
        }

        private void PlaySfx(AudioClip clip, float gain)
        {
            if (clip == null || sfxSource == null || !Application.isPlaying)
            {
                return;
            }

            float finalScale = Mathf.Clamp01(_sfxVolume * gain);
            if (finalScale > 0.001f)
            {
                sfxSource.PlayOneShot(clip, finalScale);
            }
        }

        private void EnsureSources()
        {
            if (musicSource == null)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.playOnAwake = false;
                musicSource.loop = true;
                musicSource.spatialBlend = 0f;
            }

            if (_crossfadeMusicSource == null)
            {
                _crossfadeMusicSource = gameObject.AddComponent<AudioSource>();
                _crossfadeMusicSource.playOnAwake = false;
                _crossfadeMusicSource.loop = true;
                _crossfadeMusicSource.spatialBlend = 0f;
            }

            if (_activeMusicSource == null)
            {
                _activeMusicSource = musicSource;
                _outgoingMusicSource = _crossfadeMusicSource;
            }

            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
                sfxSource.loop = false;
                sfxSource.spatialBlend = 0f;
            }

            if (weatherAmbientSource == null)
            {
                weatherAmbientSource = gameObject.AddComponent<AudioSource>();
                weatherAmbientSource.playOnAwake = false;
                weatherAmbientSource.loop = true;
                weatherAmbientSource.spatialBlend = 0f;
            }
        }

        private void GenerateClipsIfNeeded()
        {
            if (_clipsGenerated)
            {
                return;
            }

            _uiMoveClip = ProceduralAudioFactory.CreateUiMoveClip();
            _uiConfirmClip = ProceduralAudioFactory.CreateUiConfirmClip();
            _uiBackClip = ProceduralAudioFactory.CreateUiBackClip();
            _whooshLightClip = ProceduralAudioFactory.CreateWhooshLightClip();
            _whooshHeavyClip = ProceduralAudioFactory.CreateWhooshHeavyClip();
            _whooshSpecialClip = ProceduralAudioFactory.CreateWhooshSpecialClip();
            _superFlashClip = ProceduralAudioFactory.CreateSuperFlashClip();
            _ultimateFlashClip = ProceduralAudioFactory.CreateUltimateFlashClip();
            _ultimateHitClip = ProceduralAudioFactory.CreateUltimateHitClip();
            _ultimateFinisherClip = ProceduralAudioFactory.CreateUltimateFinisherClip();
            _exActivationClip = ProceduralAudioFactory.CreateExActivationClip();
            _projectileFireClip = ProceduralAudioFactory.CreateProjectileFireClip();
            _projectileClashClip = ProceduralAudioFactory.CreateProjectileClashClip();
            _armorAbsorbClip = ProceduralAudioFactory.CreateArmorAbsorbClip();
            _dashClip = ProceduralAudioFactory.CreateDashClip();
            _throwTechClip = ProceduralAudioFactory.CreateThrowTechClip();
            _hitLightClip = ProceduralAudioFactory.CreateHitLightClip();
            _hitHeavyClip = ProceduralAudioFactory.CreateHitHeavyClip();
            _hitSpecialClip = ProceduralAudioFactory.CreateHitSpecialClip();
            _blockImpactClip = ProceduralAudioFactory.CreateBlockImpactClip();
            _knockdownClip = ProceduralAudioFactory.CreateKnockdownClip();
            _propImpactClip = ProceduralAudioFactory.CreatePropImpactClip();
            _propBreakWoodPlasticClip = ProceduralAudioFactory.CreatePropBreakWoodPlasticClip();
            _propBreakGlassClip = ProceduralAudioFactory.CreatePropBreakGlassClip();
            _roundGongClip = ProceduralAudioFactory.CreateRoundGongClip();
            _fightCueClip = ProceduralAudioFactory.CreateFightCueClip();
            _koCueClip = ProceduralAudioFactory.CreateKoCueClip();
            _victoryStingClip = ProceduralAudioFactory.CreateVictoryStingClip(isBossOrFinal: false);
            _victoryBossStingClip = ProceduralAudioFactory.CreateVictoryStingClip(isBossOrFinal: true);

            _bgmMusicCatalog = Resources.Load<BgmMusicCatalog>(BgmMusicCatalog.ResourcesLoadPath);
            _bgmThemeClips = new AudioClip[5];
            _bgmThemeIsCustom = new bool[5];
            BgmTheme[] allThemes =
            {
                BgmTheme.Menu,
                BgmTheme.ArenaFavela,
                BgmTheme.ArenaUnDF,
                BgmTheme.ArenaCadeiaBoss,
                BgmTheme.Training
            };
            for (int i = 0; i < allThemes.Length; i++)
            {
                BgmTheme theme = allThemes[i];
                AudioClip customClip = _bgmMusicCatalog != null ? _bgmMusicCatalog.GetClipForTheme(theme) : null;
                if (customClip != null)
                {
                    _bgmThemeClips[(int)theme] = customClip;
                    _bgmThemeIsCustom[(int)theme] = true;
                }
                else
                {
                    _bgmThemeClips[(int)theme] = ProceduralAudioFactory.CreateBgmLoopClip(theme);
                    _bgmThemeIsCustom[(int)theme] = false;
                }
            }
            _ambientMusicClip = _bgmThemeClips[(int)BgmTheme.ArenaFavela];

            _rainAmbientClip = ProceduralAudioFactory.CreateRainLoopClip();
            _nightWindAmbientClip = ProceduralAudioFactory.CreateNightWindLoopClip();
            _snowWindAmbientClip = ProceduralAudioFactory.CreateSnowWindAmbientClip();
            _clipsGenerated = true;
        }

        private void HandleSettingsApplied(GameSettingsData settings)
        {
            ApplyVolumes(settings);
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            BgmTheme previousTheme = _currentTheme;
            bool hadStarted = _hasStartedMusic;

            _lastGongBanner = string.Empty;
            _isCriticalMusicActive = false;
            StopWeatherAmbience();
            BindSceneGameplaySources(switchBgm: false);

            if (Application.isPlaying)
            {
                BgmTheme targetTheme = ResolveBgmThemeForContext(scene.name, _boundSimulation);
                bool shouldRestart = ShouldRestartBgmOnSceneTransition(previousTheme, targetTheme, hadStarted);
                if (shouldRestart && ShouldRestartOnMatchAndReturnToMenu)
                {
                    ResetCriticalMusicState();
                }
                SwitchBgmToTheme(targetTheme, immediate: false, restartIfSameClip: shouldRestart);
            }
        }

        private void BindSceneGameplaySources(bool switchBgm = true)
        {
            UnbindGameplaySources();

            _boundSimulation = FindAnyObjectByType<FightSimulation>();
            if (_boundSimulation != null)
            {
                _boundSimulation.OnCombatHit += HandleCombatHit;
                _boundSimulation.OnSuperFlashTriggered += HandleSuperFlashTriggered;
                _boundSimulation.OnUltimateFlashTriggered += HandleUltimateFlashTriggered;
                _boundSimulation.OnUltimateSequenceStepImpact += HandleUltimateSequenceStepImpact;
                _boundSimulation.OnProjectileClashed += HandleProjectileClashed;
                _boundSimulation.OnParticipantsChanged += HandleParticipantsChanged;
            }

            _boundMatchManager = FindAnyObjectByType<MatchManager>();
            if (_boundMatchManager != null)
            {
                _boundMatchManager.OnMatchStateChanged += HandleMatchStateChanged;
                _boundMatchManager.OnMatchRestarted += HandleMatchRestarted;
            }

            if (switchBgm && Application.isPlaying && _clipsGenerated)
            {
                SwitchBgmThemeIfNeeded(immediate: !_hasStartedMusic);
            }
        }

        private void UnbindGameplaySources()
        {
            if (_boundSimulation != null)
            {
                _boundSimulation.OnCombatHit -= HandleCombatHit;
                _boundSimulation.OnSuperFlashTriggered -= HandleSuperFlashTriggered;
                _boundSimulation.OnUltimateFlashTriggered -= HandleUltimateFlashTriggered;
                _boundSimulation.OnUltimateSequenceStepImpact -= HandleUltimateSequenceStepImpact;
                _boundSimulation.OnProjectileClashed -= HandleProjectileClashed;
                _boundSimulation.OnParticipantsChanged -= HandleParticipantsChanged;
                _boundSimulation = null;
            }

            if (_boundMatchManager != null)
            {
                _boundMatchManager.OnMatchStateChanged -= HandleMatchStateChanged;
                _boundMatchManager.OnMatchRestarted -= HandleMatchRestarted;
                _boundMatchManager = null;
            }
        }

        private void HandleMatchRestarted(MatchManager match)
        {
            if (Application.isPlaying && ShouldRestartOnMatchAndReturnToMenu)
            {
                RestartCurrentBgmFromBeginning(resetClimax: true);
            }
        }

        private void ResetCriticalMusicState()
        {
            _isCriticalMusicActive = false;
            _currentMusicPitch = 1f;
            _climaxGainMultiplier = 1f;
        }

        public void RestartCurrentBgmFromBeginning(bool resetClimax = true)
        {
            EnsureSources();

            if (_outgoingMusicSource != null)
            {
                if (_outgoingMusicSource.isPlaying)
                {
                    _outgoingMusicSource.Stop();
                }
                _outgoingMusicSource.volume = 0f;
                _outgoingMusicSource.clip = null;
            }
            _isCrossfading = false;
            _crossfadeElapsed = 0f;

            if (resetClimax)
            {
                ResetCriticalMusicState();
            }

            if (_activeMusicSource != null && _activeMusicSource.clip != null)
            {
                _activeMusicSource.Stop();
                _activeMusicSource.time = 0f;
                _activeMusicSource.loop = true;
                _activeMusicSource.pitch = _currentMusicPitch;
                _activeMusicSource.volume = TargetMusicVolume;
                _activeMusicSource.Play();
                _hasStartedMusic = true;
            }
        }

        private void HandleParticipantsChanged(FighterController p1, FighterController p2)
        {
            if (Application.isPlaying)
            {
                SwitchBgmThemeIfNeeded(immediate: false);
            }
        }

        private void HandleProjectileClashed(Vector2 contactPoint) => PlayProjectileClash();

        private void SwitchBgmThemeIfNeeded(bool immediate)
        {
            string sceneName = SceneManager.GetActiveScene().name;
            BgmTheme targetTheme = ResolveBgmThemeForContext(sceneName, _boundSimulation);
            SwitchBgmToTheme(targetTheme, immediate, restartIfSameClip: false);
        }

        public void SwitchBgmToTheme(BgmTheme targetTheme, bool immediate, bool restartIfSameClip = false)
        {
            EnsureSources();
            GenerateClipsIfNeeded();

            int idx = Mathf.Clamp((int)targetTheme, 0, _bgmThemeClips.Length - 1);
            AudioClip targetClip = _bgmThemeClips[idx] ?? _ambientMusicClip;
            if (targetClip == null || _activeMusicSource == null)
            {
                return;
            }

            // Avoid self-crossfading when transitioning across scenes/themes that share the same track.
            // Optionally restart cleanly from 0:00 when entering a match or returning from a match to the menu.
            if (_hasStartedMusic && _activeMusicSource.clip == targetClip && _activeMusicSource.isPlaying)
            {
                _currentTheme = targetTheme;
                if (restartIfSameClip && ShouldRestartOnMatchAndReturnToMenu)
                {
                    RestartCurrentBgmFromBeginning(resetClimax: true);
                }
                return;
            }

            _currentTheme = targetTheme;

            if (restartIfSameClip && ShouldRestartOnMatchAndReturnToMenu)
            {
                ResetCriticalMusicState();
            }

            if (immediate || !_hasStartedMusic || !_activeMusicSource.isPlaying || _activeMusicSource.clip == null)
            {
                if (_outgoingMusicSource != null && _outgoingMusicSource.isPlaying)
                {
                    _outgoingMusicSource.Stop();
                    _outgoingMusicSource.clip = null;
                    _outgoingMusicSource.volume = 0f;
                }
                _isCrossfading = false;
                _activeMusicSource.clip = targetClip;
                _activeMusicSource.loop = true;
                _activeMusicSource.pitch = _currentMusicPitch;
                _activeMusicSource.volume = TargetMusicVolume;
                _activeMusicSource.Play();
                _hasStartedMusic = true;
                return;
            }

            // Smooth crossfade using dual AudioSource: keep outgoing playing uninterrupted while new source fades in
            AudioSource prevActive = _activeMusicSource;
            AudioSource nextActive = _outgoingMusicSource != null ? _outgoingMusicSource : musicSource;

            if (nextActive == prevActive)
            {
                prevActive.clip = targetClip;
                prevActive.loop = true;
                prevActive.pitch = _currentMusicPitch;
                prevActive.volume = TargetMusicVolume;
                prevActive.Play();
                return;
            }

            _outgoingStartVolume = prevActive.volume;
            _outgoingMusicSource = prevActive;
            _activeMusicSource = nextActive;

            _activeMusicSource.Stop();
            _activeMusicSource.clip = targetClip;
            _activeMusicSource.loop = true;
            _activeMusicSource.pitch = _currentMusicPitch;
            _activeMusicSource.volume = 0f;
            _activeMusicSource.Play();

            _isCrossfading = true;
            _crossfadeElapsed = 0f;
        }

        private void UpdateCriticalMusicLayer(float dt)
        {
            bool shouldBeCritical = false;
            if (_boundMatchManager != null &&
                !_boundMatchManager.IsTrainingMode &&
                _boundMatchManager.Phase == MatchPhase.Fighting &&
                _boundSimulation != null)
            {
                int roundsToWin = Mathf.Max(1, _boundMatchManager.RoundsToWin);
                bool isDecisiveRound = _boundMatchManager.P1RoundsWon >= roundsToWin - 1 &&
                                       _boundMatchManager.P2RoundsWon >= roundsToWin - 1;
                float threshold = isDecisiveRound ? CriticalDecisiveRoundHpRatio : CriticalHpThresholdRatio;

                shouldBeCritical = IsFighterInCriticalHp(_boundSimulation.Fighter1, threshold) ||
                                   IsFighterInCriticalHp(_boundSimulation.Fighter2, threshold);
            }

            _isCriticalMusicActive = shouldBeCritical;
            bool preserveCustomPitch = IsCurrentTrackCustom &&
                                       (_bgmMusicCatalog == null || _bgmMusicCatalog.preserveOriginalPitchOnCustomTracks);
            float targetPitch = (shouldBeCritical && !preserveCustomPitch) ? CriticalMusicPitch : 1.0f;
            float targetGain = shouldBeCritical ? CriticalMusicGainMultiplier : 1.0f;
            float lerpFactor = 1f - Mathf.Exp(-4.5f * Mathf.Max(0f, dt));
            _currentMusicPitch = Mathf.Lerp(_currentMusicPitch, targetPitch, lerpFactor);
            _climaxGainMultiplier = Mathf.Lerp(_climaxGainMultiplier, targetGain, lerpFactor);
        }

        private static bool IsFighterInCriticalHp(FighterController fighter, float ratioThreshold)
        {
            if (fighter == null || fighter.MaxHealth <= 0)
            {
                return false;
            }
            return fighter.CurrentHealth > 0 && fighter.CurrentHealth <= fighter.MaxHealth * ratioThreshold;
        }

        private void UpdateMusicCrossfadeAndPitch(float dt)
        {
            if (_activeMusicSource != null)
            {
                _activeMusicSource.pitch = _currentMusicPitch;
            }

            if (_isCrossfading)
            {
                _crossfadeElapsed += Mathf.Max(0f, dt);
                float t = Mathf.Clamp01(_crossfadeElapsed / CrossfadeDurationSeconds);
                float targetVol = TargetMusicVolume;

                if (_activeMusicSource != null)
                {
                    _activeMusicSource.volume = Mathf.Lerp(0f, targetVol, t);
                }
                if (_outgoingMusicSource != null)
                {
                    _outgoingMusicSource.volume = Mathf.Lerp(_outgoingStartVolume, 0f, t);
                    _outgoingMusicSource.pitch = _currentMusicPitch;
                }

                if (t >= 1f)
                {
                    _isCrossfading = false;
                    if (_outgoingMusicSource != null)
                    {
                        _outgoingMusicSource.Stop();
                        _outgoingMusicSource.volume = 0f;
                        _outgoingMusicSource.clip = null;
                    }

                    // Keep serialized musicSource synced as primary active source after crossfade ends
                    if (musicSource != null && _activeMusicSource != musicSource)
                    {
                        float timeSamples = _activeMusicSource.time;
                        AudioClip activeClip = _activeMusicSource.clip;
                        musicSource.clip = activeClip;
                        musicSource.loop = true;
                        musicSource.pitch = _currentMusicPitch;
                        musicSource.volume = targetVol;
                        musicSource.time = Mathf.Clamp(timeSamples, 0f, activeClip != null ? Mathf.Max(0f, activeClip.length - 0.01f) : 0f);
                        musicSource.Play();

                        _activeMusicSource.Stop();
                        _activeMusicSource.volume = 0f;
                        _activeMusicSource.clip = null;
                        _outgoingMusicSource = _activeMusicSource;
                        _activeMusicSource = musicSource;
                    }
                }
            }
            else if (_activeMusicSource != null)
            {
                _activeMusicSource.volume = TargetMusicVolume;
            }
        }

        private void HandleCombatHit(CombatHitEvent hit) => PlayCombatHit(hit);
        private void HandleAnyAttackStarted(FighterController fighter, AttackType attack) => PlayAttackWhoosh(attack);
        private void HandleAnyDashStarted(FighterController fighter, bool isForward) => PlayDash(isForward);
        private void HandleAnyProjectileFired(FighterController fighter, MoveData move) => PlayProjectileFire();
        private void HandleSuperFlashTriggered(FighterController caster, int freezeTicks) => PlaySuperFlash();
        private void HandleUltimateFlashTriggered(FighterController caster, string moveName, int freezeTicks) => PlayUltimateFlash();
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
            if (isFinisher) PlayUltimateFinisher();
            else PlayUltimateHit(stepIndex);
        }
        private void HandleUiMove() => PlayUiMove();
        private void HandleUiConfirm() => PlayUiConfirm();
        private void HandleUiBack() => PlayUiBack();

        private void HandleMatchStateChanged(MatchManager match)
        {
            if (match == null)
            {
                return;
            }

            string banner = match.BannerText ?? string.Empty;
            if (string.IsNullOrEmpty(banner) || banner == _lastGongBanner)
            {
                if (string.IsNullOrEmpty(banner)) _lastGongBanner = string.Empty;
                return;
            }

            if (banner.StartsWith("ROUND", StringComparison.Ordinal))
            {
                _lastGongBanner = banner;
                PlayRoundGong();
            }
            else if (banner == "FIGHT!")
            {
                _lastGongBanner = banner;
                PlayFightCue();
            }
            else if (banner == "K.O.!" || banner == "DOUBLE K.O.!" || banner == "TIME OVER!" || banner == "DRAW GAME!")
            {
                _lastGongBanner = banner;
                PlayKoCue();
            }
            else if (banner.EndsWith("WINS!", StringComparison.Ordinal))
            {
                _lastGongBanner = banner;
                bool isBossOrFinal = _currentTheme == BgmTheme.ArenaCadeiaBoss ||
                                     GameSessionState.CurrentMode == GameMode.ArcadeTower;
                PlayVictorySting(isBossOrFinal);
            }
        }
    }
}
