using System;
using UnityEngine;

namespace UnDFight
{
    /// <summary>
    /// Fighter simulation state machine running on the 60 Hz tick with Z = 0 locked
    /// and visual-only interpolation between simulation ticks.
    /// </summary>
    [RequireComponent(typeof(PlayerInputHandler))]
    public class FighterController : MonoBehaviour
    {
        public static event Action<FighterController, AttackType> OnAnyAttackStarted;
        public static event Action<FighterController, bool> OnAnyDashStarted;
        public static event Action<FighterController, MoveData> OnAnyProjectileFired;
        public static event Action<FighterController, string> OnComboStringCompleted;
        public const int KnockDownDurationTicks = 45;
        public const int GetUpDurationTicks = 40;
        public const int WakeupInvincibilityGraceTicks = 6;
        public const float BaseKnockbackVelocityScale = 2.0f;

        public const int MaxSuperGauge = 150;
        public const int SuperGainLightHitAttacker = 14;
        public const int SuperGainHeavyHitAttacker = 20;
        public const int SuperGainHitDefender = 7;
        public const int SuperGainBlockAttacker = 6;
        public const int SuperGainBlockDefender = 9;
        public const int SuperGainWhiff = 2;

        [Header("Data & References")]
        [SerializeField] private FighterData fighterData;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private CapsuleCollider hurtboxCollider;
        [SerializeField] private Animator fighterAnimator;
        [SerializeField] private bool squashVisualOnCrouch = false;

        private const float TurnDurationSeconds = 8f / 60f;
        public const int StageThrowReleaseTick = 4;
        public const int StageThrowTotalTicks = 16;
        public const int StageInteractCooldownTicks = 30;

        private static readonly int StateParamHash = Animator.StringToHash("State");
        private static readonly int AttackTypeParamHash = Animator.StringToHash("AttackType");
        private static readonly int AttackTriggerParamHash = Animator.StringToHash("AttackTrigger");
        private static readonly int IsGroundedParamHash = Animator.StringToHash("IsGrounded");
        private static readonly int IsTurningParamHash = Animator.StringToHash("IsTurning");
        private static readonly int AlreadyCrouchedParamHash = Animator.StringToHash("AlreadyCrouched");
        private static readonly int JumpProgressParamHash = Animator.StringToHash("JumpProgress");
        private static readonly int IsCrouchBlockingParamHash = Animator.StringToHash("IsCrouchBlocking");
        private static readonly int IsHeavyHitReactParamHash = Animator.StringToHash("IsHeavyHitReact");
        private static readonly int HitReactStateHash = Animator.StringToHash("HitReact");
        private static readonly int HitReactHeavyStateHash = Animator.StringToHash("HitReactHeavy");
        private static readonly int BlockStateHash = Animator.StringToHash("Block");
        private static readonly int BlockCrouchStateHash = Animator.StringToHash("BlockCrouch");
        private static readonly int IdleStateHash = Animator.StringToHash("Idle");
        private static readonly int Turn180StateHash = Animator.StringToHash("Turn180");

        private FightSimulation _simulation;
        private PlayerInputHandler _inputHandler;

        private Vector2 _prevSimPos;
        private Vector2 _currSimPos;
        private Vector2 _simVelocity;

        private int _facingSign = 1;
        private bool _isGrounded = true;
        private FighterState _state = FighterState.Idle;
        private AttackType _currentAttack = AttackType.None;
        private MoveData _currentMoveData;
        private int _stateTicks;
        private int _stateTotalTicks;
        private int _currentHealth;
        private bool _hasRegisteredHit;
        private bool _hasRegisteredBlock;
        private bool _hasRegisteredContactOnMove;
        private ComboStringDefinition _activeComboString;
        private int _activeComboStepIndex = -1;
        private readonly FighterInputButton[] _executedComboButtons = new FighterInputButton[4];
        private readonly bool[] _executedComboCrouch = new bool[4];
        private readonly AttackType[] _executedComboAttacks = new AttackType[4];
        private bool _blockFromCrouch;
        private bool _useHeavyHitReact;
        private bool _enteredCrouchFromCrouch;
        private bool _inputsEnabled = true;
        private int _wakeupInvincibilityTicks;
        private int _ticksSinceLastHit;
        private float _knockbackDecelPerSec;
        private int _superGauge;
        private int _receivedComboHits;
        private int _receivedComboDamage;
        private bool _grantedStartSuperOnCurrentMove;
        private bool _hasUsedAirAttackThisJump;
        private float _jumpElapsedSeconds;
        private float _jumpExpectedAirSeconds = 0.75f;
        private float _jumpProgress;
        private bool _hasAbsorbedArmorThisAttack;
        private bool _hasResetSecondActiveWindow;
        private bool _hasSpawnedProjectileThisAttack;
        private int _attackHitCount;
        private float _baseHurtboxHeight = 1.81f;
        private float _baseHurtboxCenterY = 0.905f;
        private float _visualYaw = 90f;
        private float _prevVisualYaw = 90f;
        private float _turnStartYaw = 90f;
        private float _turnTargetYaw = 90f;
        private float _turnElapsed = TurnDurationSeconds;
        private bool _isTurnAnimActive;
        private FighterState _turnStartState;
        private StageThrowableProp _pendingThrowProp;
        private int _stageInteractCooldownTicks;
        private Rigidbody _hurtboxRigidbody;
        private FighterDebrisPusher _debrisPusher;
        private int _choreoClipImpactTicks;
        private int _choreoClipTotalTicks;
        private bool _choreoAnimatorSynced;

        public FightSimulation Simulation => _simulation;
        public CapsuleCollider HurtboxCollider => hurtboxCollider != null ? hurtboxCollider : (hurtboxCollider = ResolveHurtboxCollider());
        public FighterDebrisPusher DebrisPusher => _debrisPusher != null ? _debrisPusher : (_debrisPusher = GetComponentInChildren<FighterDebrisPusher>(true));
        public FighterData Data => fighterData;
        public FighterState State => _state;
        public AttackType CurrentAttack => _currentAttack;
        public MoveData CurrentMoveData => _currentMoveData;
        public int StateTicks => _stateTicks;
        public int StateTotalTicks => _stateTotalTicks;
        public Vector2 SimPosition => _currSimPos;
        public Vector2 SimVelocity => _simVelocity;
        public int FacingSign => _facingSign;
        public float VisualYaw => _visualYaw;
        public bool IsTurnAnimActive => _isTurnAnimActive;
        public bool IsGrounded => _isGrounded;
        public float JumpProgress => _jumpProgress;
        public float JumpElapsedSeconds => _jumpElapsedSeconds;
        public float JumpExpectedAirSeconds => _jumpExpectedAirSeconds;
        public int CurrentHealth => _currentHealth;
        public int MaxHealth => fighterData != null ? fighterData.maxHealth : 1000;
        public int SuperGauge => _superGauge;
        public float SuperNormalized => Mathf.Clamp01((float)_superGauge / MaxSuperGauge);
        public bool CanUseSpecial => _superGauge >= FighterData.SpecialSuperCost;
        public bool CanUseEx => _superGauge >= FighterData.ExSuperCost;
        public bool CanUseUltimate => _superGauge >= FighterData.UltimateSuperCost;
        public int RangedSpecialCost => fighterData != null && fighterData.rangedSpecialMove != null
            ? Mathf.Max(0, fighterData.rangedSpecialMove.superCost)
            : FighterData.ExSuperCost;
        public bool CanUseRangedSpecial =>
            fighterData != null &&
            fighterData.HasRangedSpecial &&
            _superGauge >= RangedSpecialCost &&
            (_simulation == null || !_simulation.HasActiveProjectileFor(this));
        public int FullSuperBars => _superGauge / FighterData.SuperBarUnit;
        public int AttackHitCount => _attackHitCount;
        public bool HasActiveSuperArmor =>
            _state == FighterState.Attack &&
            !_hasAbsorbedArmorThisAttack &&
            _currentMoveData != null &&
            _currentMoveData.HasArmorAtTick(_stateTicks);
        public bool IsAntiAirInvulnerable =>
            _state == FighterState.Attack &&
            _currentMoveData != null &&
            _currentMoveData.HasAntiAirInvulnerabilityAtTick(_stateTicks);
        public int ReceivedComboHits => _receivedComboHits;
        public int ReceivedComboDamage => _receivedComboDamage;
        public bool HasRegisteredHit => _hasRegisteredHit;
        public bool HasRegisteredBlock => _hasRegisteredBlock;
        public bool HasRegisteredContactOnMove => _hasRegisteredContactOnMove;
        public ComboStringDefinition ActiveComboString => _activeComboString;
        public int ActiveComboStepIndex => _activeComboStepIndex;
        public string ActiveComboStringName =>
            (_state == FighterState.Attack && _activeComboString != null && _activeComboStepIndex >= 1)
                ? _activeComboString.stringName
                : string.Empty;
        public bool InputsEnabled => _inputsEnabled;
        public int WakeupInvincibilityTicks => _wakeupInvincibilityTicks;
        public int TicksSinceLastHit => _ticksSinceLastHit;
        public bool IsCrouchBlocking => _state == FighterState.Block && _blockFromCrouch;
        public bool UseHeavyHitReact => _useHeavyHitReact;
        public bool IsCrouching =>
            _state == FighterState.Crouch ||
            _state == FighterState.CrouchWalkForward ||
            _state == FighterState.CrouchWalkBackward ||
            (_state == FighterState.Block && _blockFromCrouch) ||
            (_state == FighterState.Attack && _currentAttack == AttackType.CrouchKick);
        public bool IsDashInvulnerable
        {
            get
            {
                if (_state != FighterState.DashBackward)
                {
                    return false;
                }
                int invulTicks = fighterData != null ? fighterData.backdashInvulnerableTicks : 5;
                return invulTicks > 0 && _stateTicks <= invulTicks;
            }
        }
        public bool IsInvulnerable =>
            _wakeupInvincibilityTicks > 0 ||
            IsDashInvulnerable ||
            _state == FighterState.KnockDown ||
            _state == FighterState.GetUp ||
            _state == FighterState.Victory ||
            _state == FighterState.Defeat;
        public PlayerInputHandler InputHandler => _inputHandler;

        public float PushboxRadius => fighterData != null ? fighterData.pushboxRadius : 0.36f;
        public float CurrentHurtboxHeight
        {
            get
            {
                float fullH = fighterData != null ? fighterData.heightMeters : FighterScaling.ReferenceHeightMeters;
                return IsCrouching ? fullH * (fighterData != null ? fighterData.crouchHeightRatio : 0.62f) : fullH;
            }
        }

        private void Awake()
        {
            _inputHandler = GetComponent<PlayerInputHandler>();
            ResolveVisualAndHurtboxReferences();
            if (fighterAnimator == null)
            {
                fighterAnimator = GetComponentInChildren<Animator>();
            }
            EnsureKinematicHurtboxRigidbody();
            EnsureDebrisPusher();
            SetupAnimatorForFixedTick();
            ApplyFighterDataScaling();
        }

        private void ResolveVisualAndHurtboxReferences()
        {
            if (visualRoot == null)
            {
                for (int i = 0; i < transform.childCount; i++)
                {
                    Transform child = transform.GetChild(i);
                    if (child != null &&
                        child.name != FighterDebrisPusher.DefaultChildName &&
                        child.GetComponent<FighterDebrisPusher>() == null)
                    {
                        visualRoot = child;
                        break;
                    }
                }
            }
            if (hurtboxCollider == null)
            {
                hurtboxCollider = ResolveHurtboxCollider();
            }
        }

        private CapsuleCollider ResolveHurtboxCollider()
        {
            CapsuleCollider rootCap = GetComponent<CapsuleCollider>();
            if (rootCap != null)
            {
                return rootCap;
            }

            CapsuleCollider[] all = GetComponentsInChildren<CapsuleCollider>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].GetComponent<FighterDebrisPusher>() == null)
                {
                    return all[i];
                }
            }
            return null;
        }

        public FighterDebrisPusher EnsureDebrisPusher()
        {
            if (_debrisPusher == null)
            {
                _debrisPusher = GetComponentInChildren<FighterDebrisPusher>(true);
            }

            if (_debrisPusher == null)
            {
                Transform existing = transform.Find(FighterDebrisPusher.DefaultChildName);
                GameObject pusherGo = existing != null
                    ? existing.gameObject
                    : new GameObject(FighterDebrisPusher.DefaultChildName);

                if (existing == null)
                {
                    pusherGo.transform.SetParent(transform, false);
                    pusherGo.transform.localPosition = Vector3.zero;
                    pusherGo.transform.localRotation = Quaternion.identity;
                    pusherGo.transform.localScale = Vector3.one;
                }

                _debrisPusher = pusherGo.GetComponent<FighterDebrisPusher>();
                if (_debrisPusher == null)
                {
                    _debrisPusher = pusherGo.AddComponent<FighterDebrisPusher>();
                }
            }

            _debrisPusher.BindFighter(this);
            return _debrisPusher;
        }

        private void EnsureKinematicHurtboxRigidbody()
        {
            if (_hurtboxRigidbody == null)
            {
                _hurtboxRigidbody = GetComponent<Rigidbody>();
            }
            if (_hurtboxRigidbody != null)
            {
                _hurtboxRigidbody.isKinematic = true;
                _hurtboxRigidbody.useGravity = false;
                _hurtboxRigidbody.interpolation = RigidbodyInterpolation.None;
            }
        }

        private void SetupAnimatorForFixedTick()
        {
            if (fighterAnimator == null)
            {
                return;
            }
            fighterAnimator.applyRootMotion = false;
            fighterAnimator.enabled = false;
        }

        public void SetFighterData(FighterData data)
        {
            fighterData = data;
            if (_currentHealth <= 0)
            {
                _currentHealth = MaxHealth;
            }
            ApplyFighterDataScaling();
        }

        public void InitializeSimulation(FightSimulation simulation, int playerIndex)
        {
            _simulation = simulation;
            if (StagePhysicsLayers.HasDedicatedLayers && gameObject.layer == 0)
            {
                gameObject.layer = StagePhysicsLayers.FighterHurtboxLayer;
            }
            ResolveVisualAndHurtboxReferences();
            if (_inputHandler == null)
            {
                _inputHandler = GetComponent<PlayerInputHandler>();
            }
            _inputHandler.Configure(playerIndex);

            Vector3 p = transform.position;
            _currSimPos = new Vector2(p.x, Mathf.Max(simulation != null ? simulation.GroundY : 0f, p.y));
            _prevSimPos = _currSimPos;
            _simVelocity = Vector2.zero;
            _isGrounded = _currSimPos.y <= (simulation != null ? simulation.GroundY : 0f) + 0.001f;
            _currentHealth = MaxHealth;
            _state = FighterState.Idle;
            _currentAttack = AttackType.None;
            _currentMoveData = null;
            _stateTicks = 0;
            _stateTotalTicks = 0;
            _hasRegisteredHit = false;
            _hasRegisteredBlock = false;
            _hasRegisteredContactOnMove = false;
            ClearComboStringState();
            _blockFromCrouch = false;
            _useHeavyHitReact = false;
            _enteredCrouchFromCrouch = false;
            _wakeupInvincibilityTicks = 0;
            _ticksSinceLastHit = 0;
            _knockbackDecelPerSec = 0f;
            _superGauge = 0;
            _receivedComboHits = 0;
            _receivedComboDamage = 0;
            _grantedStartSuperOnCurrentMove = false;
            _hasUsedAirAttackThisJump = false;
            _jumpElapsedSeconds = 0f;
            _jumpProgress = 0f;
            _pendingThrowProp = null;
            _stageInteractCooldownTicks = 0;
            _choreoAnimatorSynced = false;
            if (fighterAnimator != null)
            {
                fighterAnimator.speed = 1f;
            }
            EnsureKinematicHurtboxRigidbody();
            EnsureDebrisPusher();
            SetupAnimatorForFixedTick();
            ApplyFighterDataScaling();
            SnapVisualYaw();
            _debrisPusher?.SyncFromFighter(useMovePosition: false);
            StepAnimatorTick(0f);
        }

        /// <summary>
        /// Resets fighter state, health, and position cleanly at the start of a round.
        /// </summary>
        public void ResetForRound(float startX, int facingSign, float groundY = 0f)
        {
            _currSimPos = new Vector2(startX, groundY);
            _prevSimPos = _currSimPos;
            _simVelocity = Vector2.zero;
            _facingSign = facingSign >= 0 ? 1 : -1;
            _isGrounded = true;
            _currentHealth = MaxHealth;
            _state = FighterState.Idle;
            _currentAttack = AttackType.None;
            _currentMoveData = null;
            _stateTicks = 0;
            _stateTotalTicks = 0;
            _hasRegisteredHit = false;
            _hasRegisteredBlock = false;
            _hasRegisteredContactOnMove = false;
            ClearComboStringState();
            _blockFromCrouch = false;
            _useHeavyHitReact = false;
            _enteredCrouchFromCrouch = false;
            _wakeupInvincibilityTicks = 0;
            _ticksSinceLastHit = 0;
            _knockbackDecelPerSec = 0f;
            _receivedComboHits = 0;
            _receivedComboDamage = 0;
            _grantedStartSuperOnCurrentMove = false;
            _hasUsedAirAttackThisJump = false;
            _jumpElapsedSeconds = 0f;
            _jumpProgress = 0f;
            _pendingThrowProp = null;
            _stageInteractCooldownTicks = 0;
            _choreoAnimatorSynced = false;
            _inputHandler?.ClearBufferedInputs();

            transform.position = new Vector3(_currSimPos.x, _currSimPos.y, 0f);
            UpdateHurtboxDimensions();
            SnapVisualYaw();
            _debrisPusher?.SyncFromFighter(useMovePosition: false);

            if (fighterAnimator != null && fighterAnimator.runtimeAnimatorController != null)
            {
                fighterAnimator.speed = 1f;
                fighterAnimator.Play(IdleStateHash, 0, 0f);
            }
            StepAnimatorTick(0f);
        }

        public void SetInputsEnabled(bool enabled)
        {
            _inputsEnabled = enabled;
        }

        public void SetMatchResultPose(FighterState resultState)
        {
            if (resultState != FighterState.Victory &&
                resultState != FighterState.Defeat &&
                resultState != FighterState.KnockDown)
            {
                return;
            }

            _simVelocity.x = 0f;
            _knockbackDecelPerSec = 0f;
            _stateTotalTicks = int.MaxValue;
            _blockFromCrouch = false;
            EnterState(resultState);
            StepAnimatorTick(0f);
        }

        public void HoldVisualForHitstop()
        {
            _prevSimPos = _currSimPos;
            _prevVisualYaw = _visualYaw;
            _inputHandler?.ExtendBufferedWindowsForHitstop();
        }

        /// <summary>
        /// Restores health during Training mode auto-regeneration and allows getting up if knocked out at 0 HP.
        /// </summary>
        public void RegenerateHealthTick(int amount)
        {
            if (amount <= 0 || _currentHealth >= MaxHealth)
            {
                return;
            }

            bool wasZeroHp = _currentHealth <= 0;
            _currentHealth = Mathf.Min(MaxHealth, _currentHealth + amount);

            if (wasZeroHp && _currentHealth > 0 && _state == FighterState.KnockDown && _stateTicks >= _stateTotalTicks && _isGrounded)
            {
                _simVelocity.x = 0f;
                _stateTotalTicks = GetUpDurationTicks;
                _wakeupInvincibilityTicks = GetUpDurationTicks + WakeupInvincibilityGraceTicks;
                EnterState(FighterState.GetUp);
                StepAnimatorTick(0f);
            }
        }

        private void ApplyFighterDataScaling()
        {
            if (fighterData == null)
            {
                return;
            }

            float modelScale = fighterData.VisualScale;
            if (visualRoot != null)
            {
                visualRoot.localScale = new Vector3(modelScale, modelScale, modelScale);
            }

            if (hurtboxCollider != null)
            {
                float hurtboxScale = fighterData.HurtboxScale;
                _baseHurtboxHeight = FighterScaling.ReferenceHeightMeters * hurtboxScale;
                _baseHurtboxCenterY = _baseHurtboxHeight * 0.5f;
                hurtboxCollider.radius = fighterData.pushboxRadius;
                hurtboxCollider.height = _baseHurtboxHeight;
                hurtboxCollider.center = new Vector3(0f, _baseHurtboxCenterY, 0f);
            }
        }

        public void SetFacing(int sign) => SetFacing(sign, false);

        /// <summary>
        /// Flips logical facing immediately and either snaps visual yaw (round init)
        /// or triggers a smooth 8-tick 180-degree front-facing visual pivot.
        /// </summary>
        public void SetFacing(int sign, bool immediate)
        {
            int newSign = sign >= 0 ? 1 : -1;
            bool changed = newSign != _facingSign;
            _facingSign = newSign;

            if (immediate)
            {
                SnapVisualYaw();
                return;
            }

            if (!changed)
            {
                return;
            }

            _turnStartYaw = _visualYaw;
            _turnTargetYaw = GetTargetYawForFacing(_facingSign);
            _turnElapsed = 0f;

            bool canPlayTurnAnim = _isGrounded &&
                                   (_state == FighterState.Idle ||
                                    _state == FighterState.WalkForward ||
                                    _state == FighterState.WalkBackward ||
                                    _state == FighterState.Crouch ||
                                    _state == FighterState.CrouchWalkForward ||
                                    _state == FighterState.CrouchWalkBackward);
            if (canPlayTurnAnim)
            {
                _turnStartState = _state;
                _isTurnAnimActive = true;
                if (fighterAnimator != null && fighterAnimator.runtimeAnimatorController != null)
                {
                    fighterAnimator.SetBool(IsTurningParamHash, true);
                    fighterAnimator.CrossFadeInFixedTime(Turn180StateHash, 0.02f, 0, 0f);
                }
            }
            else if (ShouldSnapVisualTurnForState(_state))
            {
                SnapVisualYaw();
            }
        }

        public void SetSimPositionX(float x)
        {
            _currSimPos.x = x;
        }

        public void MarkHitRegistered()
        {
            _hasRegisteredHit = true;
            _hasRegisteredContactOnMove = true;
            _attackHitCount++;
        }

        public void MarkContactRegistered(HitOutcomeType outcome)
        {
            _hasRegisteredContactOnMove = true;
            if (outcome == HitOutcomeType.Blocked)
            {
                _hasRegisteredBlock = true;
            }
            else if (outcome != HitOutcomeType.None)
            {
                _hasRegisteredHit = true;
                _attackHitCount++;
            }

            if (_activeComboString != null &&
                _activeComboString.steps != null &&
                _activeComboStepIndex == _activeComboString.steps.Length - 1)
            {
                OnComboStringCompleted?.Invoke(this, _activeComboString.stringName);
            }
        }

        private void ClearComboStringState()
        {
            _activeComboString = null;
            _activeComboStepIndex = -1;
        }

        /// <summary>
        /// Deterministic world-space XY hurtbox rectangle for 60 Hz combat resolution.
        /// </summary>
        public Rect GetHurtboxRect()
        {
            float hurtboxScale = fighterData != null ? fighterData.HurtboxScale : 1f;
            float width = PushboxRadius * 2.1f * hurtboxScale;
            float height = CurrentHurtboxHeight;
            return new Rect(_currSimPos.x - width * 0.5f, _currSimPos.y, width, height);
        }

        /// <summary>
        /// Returns active world-space XY hitbox and move data only during active windows
        /// and only if this execution has not yet registered a hit (ignoring projectile-only moves).
        /// </summary>
        public bool TryGetActiveHitbox(out Rect worldHitbox, out MoveData moveData)
        {
            if (_state == FighterState.Attack &&
                !_hasRegisteredContactOnMove &&
                !_hasRegisteredHit &&
                _currentMoveData != null &&
                (!_currentMoveData.spawnsProjectile || _currentMoveData.specialMechanic == SpecialMechanicType.BossDecree) &&
                _currentMoveData.IsActiveTick(_stateTicks))
            {
                float scale = fighterData != null ? fighterData.HurtboxScale : 1f;
                worldHitbox = _currentMoveData.GetWorldHitboxRect(_currSimPos, _facingSign, scale);
                moveData = _currentMoveData;
                return true;
            }

            worldHitbox = default;
            moveData = null;
            return false;
        }

        /// <summary>
        /// Evaluates whether this fighter blocks an incoming attack based on state, guard input, and move height.
        /// </summary>
        public bool CanBlockMove(MoveData move, int attackerFacingSign)
        {
            if (move == null || !_isGrounded || IsInvulnerable)
            {
                return false;
            }

            bool inBlockableState =
                _state == FighterState.Idle ||
                _state == FighterState.WalkBackward ||
                _state == FighterState.Crouch ||
                _state == FighterState.CrouchWalkBackward ||
                _state == FighterState.Block;

            if (!inBlockableState)
            {
                return false;
            }

            FighterInputState input = _inputHandler != null ? _inputHandler.CurrentInput : default;
            bool holdingBack = input.MoveX * _facingSign < -0.2f;
            bool holdingGuard = input.HoldBlock || holdingBack;

            if (!holdingGuard)
            {
                return false;
            }

            // Attacker striking from directly behind cannot be blocked unless using dedicated guard
            if (attackerFacingSign == _facingSign && !input.HoldBlock && _state != FighterState.Block)
            {
                return false;
            }

            if (move.hitHeight == HitHeight.Unblockable)
            {
                return false;
            }

            bool crouchGuard = IsCrouching || input.MoveY < -0.5f;
            if (move.hitHeight == HitHeight.Overhead)
            {
                return !crouchGuard;
            }

            return crouchGuard
                ? (move.hitHeight == HitHeight.Low || move.hitHeight == HitHeight.Mid)
                : (move.hitHeight == HitHeight.High || move.hitHeight == HitHeight.Mid);
        }

        public bool CanTechIncomingThrow(int currentTick)
        {
            if (!_isGrounded || IsInvulnerable || _inputHandler == null)
            {
                return false;
            }

            bool inTechableState =
                _state == FighterState.Idle ||
                _state == FighterState.WalkForward ||
                _state == FighterState.WalkBackward ||
                _state == FighterState.Crouch ||
                (_state == FighterState.Block && _stateTotalTicks == 0) ||
                (_state == FighterState.Attack && _currentAttack == AttackType.Throw);

            return inTechableState && _inputHandler.HasRecentThrowTechInput(currentTick, 7);
        }

        public void ApplyThrowTechPushback(int opponentFacingSign)
        {
            float pushDir = opponentFacingSign >= 0 ? 1f : -1f;
            const float pushSpeed = 4.2f;
            const int techStunTicks = 10;

            _blockFromCrouch = false;
            _useHeavyHitReact = false;
            _receivedComboHits = 0;
            _receivedComboDamage = 0;
            _simVelocity.x = pushDir * pushSpeed;
            _knockbackDecelPerSec = pushSpeed / (techStunTicks * FightSimulation.TickDeltaTime);
            _stateTotalTicks = techStunTicks;

            bool wasInHit = _state == FighterState.Hit;
            EnterState(FighterState.Hit, forceResetTicks: true);
            if (wasInHit && fighterAnimator != null && fighterAnimator.runtimeAnimatorController != null)
            {
                fighterAnimator.SetBool(IsHeavyHitReactParamHash, false);
                fighterAnimator.CrossFadeInFixedTime(HitReactStateHash, 0.02f, 0, 0f);
            }
        }

        public void AddSuperGauge(int amount)
        {
            if (amount == 0)
            {
                return;
            }
            _superGauge = Mathf.Clamp(_superGauge + amount, 0, MaxSuperGauge);
        }

        public void SetSuperGauge(int value)
        {
            _superGauge = Mathf.Clamp(value, 0, MaxSuperGauge);
        }

        public void ResetSuperGauge()
        {
            _superGauge = 0;
        }

        public int ConsumeStartSuperBonus()
        {
            if (!_grantedStartSuperOnCurrentMove)
            {
                return 0;
            }
            _grantedStartSuperOnCurrentMove = false;
            return SuperGainWhiff;
        }

        public static bool IsHeavyHitMove(MoveData move)
        {
            if (move == null)
            {
                return false;
            }

            return move.damage >= 90 ||
                   move.hitstunTicks >= 19 ||
                   move.attackType == AttackType.HeavyPunch ||
                   move.attackType == AttackType.HeavyKick ||
                   move.attackType == AttackType.ComboPunchFinisher ||
                   move.attackType == AttackType.ComboKickFinisher ||
                   move.attackType == AttackType.Special ||
                   move.attackType == AttackType.ExHeavyPunch ||
                   move.attackType == AttackType.ExHeavyKick ||
                   move.attackType == AttackType.RangedSpecial ||
                   move.attackType == AttackType.Ultimate;
        }

        public static float ComputeComboScalingMultiplier(int hitIndex)
        {
            if (hitIndex <= 1) return 1.00f;
            if (hitIndex == 2) return 0.85f;
            if (hitIndex == 3) return 0.72f;
            return Mathf.Max(0.50f, 0.72f - (hitIndex - 3) * 0.12f);
        }

        /// <summary>
        /// Backwards-compatible overload for callers not inspecting combo tracking outputs.
        /// </summary>
        public void ApplyIncomingAttack(
            MoveData move,
            int attackerFacingSign,
            out HitOutcomeType outcome,
            out int damageDealt,
            out float knockbackVelocity)
        {
            ApplyIncomingAttack(
                move,
                attackerFacingSign,
                out outcome,
                out damageDealt,
                out knockbackVelocity,
                out _,
                out _);
        }

        /// <summary>
        /// Resolves damage (with combo scaling), stun, knockback (scaled by weight), block, armor absorb, or knockdown.
        /// </summary>
        public void ApplyIncomingAttack(
            MoveData move,
            int attackerFacingSign,
            out HitOutcomeType outcome,
            out int damageDealt,
            out float knockbackVelocity,
            out int comboCount,
            out int comboDamage)
        {
            ApplyIncomingAttack(
                move,
                attackerFacingSign,
                out outcome,
                out damageDealt,
                out knockbackVelocity,
                out comboCount,
                out comboDamage,
                out _,
                isSecondaryMultiHit: false);
        }

        /// <summary>
        /// Extended strike resolution supporting Super Armor absorption and multi-hit special properties.
        /// </summary>
        public void ApplyIncomingAttack(
            MoveData move,
            int attackerFacingSign,
            out HitOutcomeType outcome,
            out int damageDealt,
            out float knockbackVelocity,
            out int comboCount,
            out int comboDamage,
            out bool wasArmorAbsorbed,
            bool isSecondaryMultiHit = false)
        {
            wasArmorAbsorbed = false;
            float pushDir = attackerFacingSign >= 0 ? 1f : -1f;
            float kbMult = fighterData != null ? fighterData.KnockbackMultiplier : 1f;

            if (CanBlockMove(move, attackerFacingSign))
            {
                _receivedComboHits = 0;
                _receivedComboDamage = 0;

                int chip = Mathf.Min(move.chipDamage, Mathf.Max(0, _currentHealth - 1));
                _currentHealth -= chip;
                damageDealt = chip;

                FighterInputState input = _inputHandler != null ? _inputHandler.CurrentInput : default;
                _blockFromCrouch = IsCrouching || input.MoveY < -0.5f;

                float kbSpeed = move.knockback * BaseKnockbackVelocityScale * move.blockKnockbackFactor * kbMult;
                knockbackVelocity = pushDir * kbSpeed;
                _simVelocity.x = knockbackVelocity;

                int stunTicks = Mathf.Max(1, move.blockstunTicks);
                _knockbackDecelPerSec = Mathf.Abs(kbSpeed) / (stunTicks * FightSimulation.TickDeltaTime);
                _stateTotalTicks = stunTicks;

                bool wasBlocking = _state == FighterState.Block;
                EnterState(FighterState.Block, forceResetTicks: true);
                if (wasBlocking && fighterAnimator != null && fighterAnimator.runtimeAnimatorController != null)
                {
                    fighterAnimator.SetBool(IsCrouchBlockingParamHash, IsCrouchBlocking);
                    int targetBlockHash = _blockFromCrouch ? BlockCrouchStateHash : BlockStateHash;
                    fighterAnimator.CrossFadeInFixedTime(targetBlockHash, 0.02f, 0, 0f);
                }

                outcome = HitOutcomeType.Blocked;
                comboCount = 0;
                comboDamage = 0;
                return;
            }

            bool armorBreaks = move == null ||
                               move.isThrow ||
                               move.attackType == AttackType.Throw ||
                               move.attackType == AttackType.Special ||
                               move.attackType == AttackType.Ultimate;
            if (HasActiveSuperArmor && !armorBreaks)
            {
                _hasAbsorbedArmorThisAttack = true;
                wasArmorAbsorbed = true;
                int armorDamage = move.damage <= 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(move.damage * 0.60f));
                int prevArmorHp = _currentHealth;
                _currentHealth = Mathf.Max(0, _currentHealth - armorDamage);
                damageDealt = prevArmorHp - _currentHealth;
                knockbackVelocity = 0f;
                comboCount = 0;
                comboDamage = 0;
                _ticksSinceLastHit = 0;

                if (_currentHealth <= 0)
                {
                    _stateTotalTicks = KnockDownDurationTicks;
                    EnterState(FighterState.KnockDown, forceResetTicks: true);
                    outcome = HitOutcomeType.KnockDown;
                }
                else
                {
                    outcome = HitOutcomeType.Hit;
                }
                return;
            }

            if (_state == FighterState.Hit || _state == FighterState.KnockDown)
            {
                _receivedComboHits++;
            }
            else
            {
                _receivedComboHits = 1;
                _receivedComboDamage = 0;
            }

            int baseMoveDamage = (move.specialMechanic == SpecialMechanicType.MultiHitRush && isSecondaryMultiHit && move.secondHitDamage > 0)
                ? move.secondHitDamage
                : move.damage;
            bool moveKnockdown = move.specialMechanic == SpecialMechanicType.MultiHitRush
                ? (isSecondaryMultiHit && move.causesKnockdown)
                : move.causesKnockdown;

            float scaling = ComputeComboScalingMultiplier(_receivedComboHits);
            int scaledDamage = baseMoveDamage <= 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(baseMoveDamage * scaling));

            int prevHealth = _currentHealth;
            _currentHealth = Mathf.Max(0, _currentHealth - scaledDamage);
            damageDealt = prevHealth - _currentHealth;
            _receivedComboDamage += damageDealt;
            comboCount = _receivedComboHits;
            comboDamage = _receivedComboDamage;
            _blockFromCrouch = false;
            _ticksSinceLastHit = 0;

            float multiHitKbFactor = (move.specialMechanic == SpecialMechanicType.MultiHitRush && !isSecondaryMultiHit) ? 0.35f : 1f;
            float hitKbSpeed = move.knockback * multiHitKbFactor * BaseKnockbackVelocityScale * kbMult;
            knockbackVelocity = pushDir * hitKbSpeed;
            _simVelocity.x = knockbackVelocity;

            int hitStun = Mathf.Max(1, move.hitstunTicks);
            _knockbackDecelPerSec = Mathf.Abs(hitKbSpeed) / (hitStun * FightSimulation.TickDeltaTime);

            bool shouldKnockDown = _currentHealth <= 0 || moveKnockdown;
            if (shouldKnockDown)
            {
                _stateTotalTicks = KnockDownDurationTicks;
                EnterState(FighterState.KnockDown, forceResetTicks: true);
                outcome = HitOutcomeType.KnockDown;
            }
            else
            {
                _stateTotalTicks = hitStun;
                _useHeavyHitReact = IsHeavyHitMove(move);
                bool wasInHit = _state == FighterState.Hit;
                EnterState(FighterState.Hit, forceResetTicks: true);
                if (wasInHit && fighterAnimator != null && fighterAnimator.runtimeAnimatorController != null)
                {
                    fighterAnimator.SetBool(IsHeavyHitReactParamHash, _useHeavyHitReact);
                    fighterAnimator.CrossFadeInFixedTime(_useHeavyHitReact ? HitReactHeavyStateHash : HitReactStateHash, 0.02f, 0, 0f);
                }
                outcome = HitOutcomeType.Hit;
            }
        }

        public void PrepareForUltimateSequence(int facingSign, bool isDefender, bool resetComboCounters = false)
        {
            _simVelocity = Vector2.zero;
            _knockbackDecelPerSec = 0f;
            _isGrounded = true;
            _blockFromCrouch = false;
            _useHeavyHitReact = false;
            _hasUsedAirAttackThisJump = false;
            _jumpElapsedSeconds = 0f;
            _jumpProgress = 0f;
            _choreoAnimatorSynced = false;
            if (fighterAnimator != null)
            {
                fighterAnimator.speed = 1f;
            }
            SetFacing(facingSign, immediate: true);

            if (resetComboCounters)
            {
                _receivedComboHits = 0;
                _receivedComboDamage = 0;
            }

            if (isDefender)
            {
                _stateTotalTicks = 120;
                EnterState(FighterState.Hit, forceResetTicks: true);
                if (fighterAnimator != null && fighterAnimator.runtimeAnimatorController != null)
                {
                    fighterAnimator.SetBool(IsHeavyHitReactParamHash, false);
                    fighterAnimator.Play(HitReactStateHash, 0, 0f);
                }
            }
        }

        public void BeginChoreographedTick()
        {
            _prevSimPos = _currSimPos;
            _prevVisualYaw = _visualYaw;
            _ticksSinceLastHit++;
            _stateTicks++;
        }

        public void SetChoreographedPosition(Vector2 simPosition, int facingSign)
        {
            _currSimPos = simPosition;
            _prevSimPos = simPosition;
            _isGrounded = simPosition.y <= (_simulation != null ? _simulation.GroundY : 0f) + 0.001f;
            SetFacing(facingSign, immediate: true);
            transform.position = new Vector3(_currSimPos.x, _currSimPos.y, 0f);
            _debrisPusher?.SyncFromFighter(useMovePosition: false);
        }

        public void PlayChoreographedAttackAnim(AttackType animationAttack, int durationTicks, int impactTick = 0)
        {
            _simVelocity = Vector2.zero;
            _knockbackDecelPerSec = 0f;
            _blockFromCrouch = false;
            _hasRegisteredHit = true;
            _hasRegisteredBlock = false;
            _hasRegisteredContactOnMove = true;
            _hasAbsorbedArmorThisAttack = false;
            _hasResetSecondActiveWindow = false;
            _hasSpawnedProjectileThisAttack = false;
            _currentAttack = animationAttack;
            _currentMoveData = null;
            _stateTotalTicks = Mathf.Max(1, durationTicks);

            MoveData sourceMove = fighterData != null ? fighterData.GetMoveData(animationAttack) : null;
            int fallbackTotal = GetFallbackAttackTotalTicks(animationAttack);
            _choreoClipImpactTicks = sourceMove != null ? Mathf.Max(1, sourceMove.FirstActiveTick) : Mathf.Max(1, fallbackTotal / 2);
            _choreoClipTotalTicks = sourceMove != null ? Mathf.Max(_choreoClipImpactTicks + 1, sourceMove.TotalTicks) : Mathf.Max(_choreoClipImpactTicks + 1, fallbackTotal);
            _choreoAnimatorSynced = true;

            if (fighterAnimator != null)
            {
                fighterAnimator.speed = 1f;
            }
            EnterState(FighterState.Attack, triggerAttack: true, forceResetTicks: true);
        }

        public void ApplyUltimateSequenceHit(
            int stepDamage,
            float minimumScale,
            bool isFinisher,
            int attackerFacingSign,
            float finisherKnockback,
            out int damageDealt,
            out HitOutcomeType outcome,
            out int comboCount,
            out int comboDamage,
            float damageScaleOverride = -1f,
            float launchVelocityY = 0f)
        {
            _receivedComboHits++;
            float minFloor = Mathf.Clamp(minimumScale, 0.1f, 1.0f);
            float effectiveScale = damageScaleOverride > 0f
                ? damageScaleOverride
                : (_receivedComboHits <= 1
                    ? 1.0f
                    : Mathf.Max(minFloor, ComputeComboScalingMultiplier(_receivedComboHits)));

            int scaledDamage = stepDamage <= 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(stepDamage * effectiveScale));
            int prevHealth = _currentHealth;
            if (!isFinisher)
            {
                if (_currentHealth > 0)
                {
                    _currentHealth = Mathf.Max(1, _currentHealth - scaledDamage);
                }
            }
            else
            {
                _currentHealth = Mathf.Max(0, _currentHealth - scaledDamage);
            }

            damageDealt = prevHealth - _currentHealth;
            _receivedComboDamage += damageDealt;
            comboCount = _receivedComboHits;
            comboDamage = _receivedComboDamage;
            _blockFromCrouch = false;
            _ticksSinceLastHit = 0;

            if (isFinisher)
            {
                float pushDir = attackerFacingSign >= 0 ? 1f : -1f;
                float kbMult = fighterData != null ? fighterData.KnockbackMultiplier : 1f;
                float hitKbSpeed = Mathf.Max(0f, finisherKnockback) * BaseKnockbackVelocityScale * kbMult;
                _simVelocity.x = pushDir * hitKbSpeed;
                _simVelocity.y = _isGrounded ? 0f : Mathf.Min(_simVelocity.y, -4.5f);
                _stateTotalTicks = KnockDownDurationTicks;
                _knockbackDecelPerSec = Mathf.Abs(hitKbSpeed) / (KnockDownDurationTicks * FightSimulation.TickDeltaTime);
                EnterState(FighterState.KnockDown, forceResetTicks: true);
                outcome = HitOutcomeType.KnockDown;
            }
            else
            {
                _knockbackDecelPerSec = 0f;
                _stateTotalTicks = 60;
                if (launchVelocityY > 0.01f)
                {
                    _simVelocity = new Vector2(0f, launchVelocityY);
                    _isGrounded = false;
                }
                else
                {
                    _simVelocity = Vector2.zero;
                }
                _useHeavyHitReact = _receivedComboHits >= 2 || stepDamage >= 70 || launchVelocityY > 0.01f;
                EnterState(FighterState.Hit, forceResetTicks: true);
                if (fighterAnimator != null && fighterAnimator.runtimeAnimatorController != null)
                {
                    fighterAnimator.SetBool(IsHeavyHitReactParamHash, _useHeavyHitReact);
                    fighterAnimator.CrossFadeInFixedTime(_useHeavyHitReact ? HitReactHeavyStateHash : HitReactStateHash, 0.02f, 0, 0f);
                }
                outcome = HitOutcomeType.Hit;
            }
        }

        public void StepChoreographedAirTick(float dt, float gravityScale = 1f)
        {
            if (_isGrounded && _simVelocity.y <= 0f)
            {
                return;
            }

            float groundY = _simulation != null ? _simulation.GroundY : 0f;
            float minX = _simulation != null ? _simulation.StageMinX : -8f;
            float maxX = _simulation != null ? _simulation.StageMaxX : 8f;
            float gravity = (fighterData != null ? fighterData.EffectiveGravity : 28f) * Mathf.Clamp(gravityScale, 0.25f, 1.5f);

            _simVelocity.y -= gravity * dt;
            _currSimPos += _simVelocity * dt;
            _currSimPos.x = Mathf.Clamp(_currSimPos.x, minX, maxX);

            if (_currSimPos.y <= groundY)
            {
                _currSimPos.y = groundY;
                _simVelocity.y = 0f;
                _isGrounded = true;
            }
        }

        public void StepChoreographedKnockbackTick(float dt)
        {
            ApplyHorizontalDecel(dt);
            ApplyGravityAndIntegrate(dt);
        }

        public void StepChoreographedAnimator(float dt, int currentStepTick, int impactTick, int durationTicks, bool isSlowMoFinisher)
        {
            if (fighterAnimator != null && _choreoAnimatorSynced)
            {
                int safeImpact = Mathf.Max(1, impactTick);
                int safeDuration = Mathf.Max(safeImpact, durationTicks);
                float targetSpeed;
                if (currentStepTick <= safeImpact)
                {
                    targetSpeed = Mathf.Clamp(_choreoClipImpactTicks / (float)safeImpact, 0.35f, 2.5f);
                    if (isSlowMoFinisher)
                    {
                        targetSpeed *= 0.42f;
                    }
                }
                else
                {
                    float remainingClip = Mathf.Max(1f, _choreoClipTotalTicks - _choreoClipImpactTicks);
                    float remainingStep = Mathf.Max(1f, safeDuration - safeImpact);
                    targetSpeed = isSlowMoFinisher
                        ? 0.38f
                        : Mathf.Clamp(remainingClip / remainingStep, 0.55f, 1.6f);
                }

                fighterAnimator.speed = targetSpeed;
            }

            StepAnimatorTick(dt);
        }

        public void StepChoreographedVisualTick(float dt)
        {
            transform.position = new Vector3(_currSimPos.x, _currSimPos.y, 0f);
            UpdateHurtboxDimensions();
            StepAnimatorTick(dt);
            _debrisPusher?.SyncFromFighter(useMovePosition: false);
        }

        public void StepChoreographedVisualTick(float dt, int currentStepTick, int impactTick, int durationTicks, bool isSlowMoFinisher)
        {
            transform.position = new Vector3(_currSimPos.x, _currSimPos.y, 0f);
            UpdateHurtboxDimensions();
            StepChoreographedAnimator(dt, currentStepTick, impactTick, durationTicks, isSlowMoFinisher);
            _debrisPusher?.SyncFromFighter(useMovePosition: false);
        }

        public void FinishChoreographedAttackerToIdle()
        {
            _simVelocity = Vector2.zero;
            _knockbackDecelPerSec = 0f;
            _stateTotalTicks = 0;
            _choreoAnimatorSynced = false;
            if (fighterAnimator != null)
            {
                fighterAnimator.speed = 1f;
            }
            EnterState(FighterState.Idle, forceResetTicks: true);
            UpdateHurtboxDimensions();
            StepAnimatorTick(0f);
        }

        public void EnsureChoreographedDefenderKnockDown()
        {
            float groundY = _simulation != null ? _simulation.GroundY : 0f;
            if (_currSimPos.y > groundY || !_isGrounded)
            {
                _currSimPos.y = groundY;
                _simVelocity.y = 0f;
                _isGrounded = true;
                transform.position = new Vector3(_currSimPos.x, _currSimPos.y, 0f);
            }
            _choreoAnimatorSynced = false;
            if (fighterAnimator != null)
            {
                fighterAnimator.speed = 1f;
            }
            if (_state != FighterState.KnockDown)
            {
                _stateTotalTicks = KnockDownDurationTicks;
                EnterState(FighterState.KnockDown, forceResetTicks: true);
            }
            UpdateHurtboxDimensions();
            StepAnimatorTick(0f);
        }

        public void StepTick(int tick, float dt)
        {
            _prevSimPos = _currSimPos;
            AdvanceVisualTurn(dt);
            _inputHandler?.SyncSimulationTick(tick);
            FighterInputState input = _inputHandler != null ? _inputHandler.CurrentInput : default;

            if (_wakeupInvincibilityTicks > 0)
            {
                _wakeupInvincibilityTicks--;
            }

            if (_stageInteractCooldownTicks > 0)
            {
                _stageInteractCooldownTicks--;
            }

            _ticksSinceLastHit++;
            _stateTicks++;

            // Terminal round-end states stay posed until MatchManager resets the round
            if (_state == FighterState.Victory || _state == FighterState.Defeat)
            {
                ApplyHorizontalDecel(dt);
                ApplyGravityAndIntegrate(dt);
                UpdateHurtboxDimensions();
                StepAnimatorTick(dt);
                return;
            }

            // Locked timed states: Attack, Hit, KnockDown, GetUp, and active Blockstun
            if (_state == FighterState.Attack ||
                _state == FighterState.Hit ||
                _state == FighterState.KnockDown ||
                _state == FighterState.GetUp ||
                (_state == FighterState.Block && _stateTotalTicks > 0))
            {
                if (_state == FighterState.Attack)
                {
                    if (_pendingThrowProp != null)
                    {
                        if (_stateTicks < StageThrowReleaseTick)
                        {
                            _pendingThrowProp.UpdateGrabTransform(GetThrowHandWorldPosition());
                        }
                        else
                        {
                            StageThrowableProp toLaunch = _pendingThrowProp;
                            _pendingThrowProp = null;
                            toLaunch.LaunchProjectile(this, _facingSign);
                        }
                    }

                    if (_currentAttack == AttackType.JumpAttack)
                    {
                        // Preserve parabolic horizontal & vertical jump trajectory under gravity
                    }
                    else if (_currentMoveData != null &&
                             (_currentMoveData.lungeSpeed > 0f || _activeComboStepIndex >= 1) &&
                             _stateTicks <= _currentMoveData.LastActiveTick)
                    {
                        float effectiveLunge = _activeComboStepIndex >= 1
                            ? Mathf.Max(_currentMoveData.lungeSpeed, 2.4f)
                            : _currentMoveData.lungeSpeed;
                        _simVelocity.x = _facingSign * effectiveLunge;
                    }
                    else if (_currentMoveData != null &&
                             _currentMoveData.specialMechanic == SpecialMechanicType.MultiHitRush &&
                             _currentMoveData.lungeSpeed > 0f &&
                             _stateTicks <= _currentMoveData.secondActiveEndTick)
                    {
                        _simVelocity.x = _facingSign * _currentMoveData.lungeSpeed;
                    }
                    else
                    {
                        _simVelocity.x = 0f;
                    }

                    if (_currentMoveData != null)
                    {
                        if (_currentMoveData.specialMechanic == SpecialMechanicType.MultiHitRush &&
                            !_hasResetSecondActiveWindow &&
                            _currentMoveData.IsSecondaryActiveTick(_stateTicks))
                        {
                            _hasResetSecondActiveWindow = true;
                            _hasRegisteredHit = false;
                            _hasRegisteredContactOnMove = false;
                        }

                        if (_currentMoveData.spawnsProjectile &&
                            !_hasSpawnedProjectileThisAttack &&
                            _stateTicks >= _currentMoveData.FirstActiveTick)
                        {
                            _hasSpawnedProjectileThisAttack = true;
                            _simulation?.SpawnProjectile(this, _currentMoveData);
                            OnAnyProjectileFired?.Invoke(this, _currentMoveData);
                        }
                    }
                }
                else
                {
                    ApplyHorizontalDecel(dt);
                }

                ApplyGravityAndIntegrate(dt);
                AdvanceAirJumpProgress(dt);

                if (_state == FighterState.Attack && _currentAttack == AttackType.JumpAttack)
                {
                    if (_isGrounded)
                    {
                        _hasUsedAirAttackThisJump = false;
                        _jumpElapsedSeconds = 0f;
                        _jumpProgress = 0f;
                        _simVelocity.x = 0f;
                        _knockbackDecelPerSec = 0f;
                        EnterState(FighterState.Idle);
                        UpdateHurtboxDimensions();
                        StepAnimatorTick(dt);
                        return;
                    }

                    if (_stateTicks >= _stateTotalTicks)
                    {
                        EnterState(FighterState.Jump);
                        UpdateHurtboxDimensions();
                        StepAnimatorTick(dt);
                        return;
                    }
                }

                bool hitstopCleared = _simulation == null || _simulation.HitstopTicksRemaining <= 0;
                if (_state == FighterState.Attack &&
                    _inputsEnabled &&
                    _isGrounded &&
                    hitstopCleared &&
                    _inputHandler != null)
                {
                    bool ultimatePriorityCancel = _hasRegisteredHit && CanUseUltimate && _inputHandler.HasUltimateCombo(tick);
                    if (!ultimatePriorityCancel && _hasRegisteredContactOnMove && TryAdvanceComboString(tick))
                    {
                        UpdateHurtboxDimensions();
                        StepAnimatorTick(dt);
                        return;
                    }

                    bool allowChainCancel = _hasRegisteredHit &&
                                            (_activeComboString == null ||
                                             _activeComboString.allowSpecialOrExCancelOnEnd);
                    if (allowChainCancel &&
                        _inputHandler.ConsumeChainAttackInput(tick, _currentAttack, CanUseSpecial, CanUseEx, CanUseUltimate, CanUseRangedSpecial, out AttackType cancelAttack) &&
                        StartAttack(cancelAttack, moveOverride: null, isComboChain: true))
                    {
                        UpdateHurtboxDimensions();
                        StepAnimatorTick(dt);
                        return;
                    }
                }

                if (_stateTicks >= _stateTotalTicks && _isGrounded)
                {
                    if (_state == FighterState.KnockDown)
                    {
                        if (_currentHealth > 0)
                        {
                            _simVelocity.x = 0f;
                            _stateTotalTicks = GetUpDurationTicks;
                            _wakeupInvincibilityTicks = GetUpDurationTicks + WakeupInvincibilityGraceTicks;
                            EnterState(FighterState.GetUp);
                        }
                        // At 0 HP stay lying in KnockDown until round transition
                    }
                    else if (_state == FighterState.Block)
                    {
                        _stateTotalTicks = 0;
                        _simVelocity.x = 0f;
                        if (_inputsEnabled && input.MoveY < -0.5f)
                        {
                            _blockFromCrouch = true;
                            EnterState(FighterState.Crouch);
                            _blockFromCrouch = false;
                        }
                        else if (!_inputsEnabled || !input.HoldBlock)
                        {
                            _blockFromCrouch = false;
                            EnterState(FighterState.Idle);
                        }
                    }
                    else
                    {
                        _simVelocity.x = 0f;
                        _knockbackDecelPerSec = 0f;
                        if (_state == FighterState.Attack &&
                            _currentAttack == AttackType.CrouchKick &&
                            _inputsEnabled &&
                            input.MoveY < -0.5f)
                        {
                            EnterState(FighterState.Crouch);
                        }
                        else
                        {
                            EnterState(FighterState.Idle);
                        }
                    }
                }

                UpdateHurtboxDimensions();
                StepAnimatorTick(dt);
                return;
            }

            // Timed Dash states (DashForward cancelable into Attack or Jump from tick 8+)
            if (_state == FighterState.DashForward || _state == FighterState.DashBackward)
            {
                bool isForward = _state == FighterState.DashForward;
                if (isForward && _inputsEnabled && _stateTicks >= 8)
                {
                    if (_inputHandler != null &&
                        _inputHandler.ConsumeAttackInput(tick, CanUseSpecial, isGrounded: true, isCrouchingInput: input.MoveY < -0.5f, allowEx: CanUseEx, allowUltimate: CanUseUltimate, allowRangedSpecial: CanUseRangedSpecial, out AttackType dashCancelAttack) &&
                        StartAttack(dashCancelAttack))
                    {
                        UpdateHurtboxDimensions();
                        StepAnimatorTick(dt);
                        return;
                    }

                    if (input.MoveY > 0.5f)
                    {
                        StartJump(input.MoveX, dt);
                        return;
                    }
                }

                int decelTicks = isForward ? 4 : 5;
                int remaining = _stateTotalTicks - _stateTicks;
                float decelFactor = remaining <= decelTicks
                    ? Mathf.Clamp(remaining / (float)(decelTicks + 1), 0.25f, 1f)
                    : 1f;
                float baseDashSpeed = isForward
                    ? (fighterData != null ? fighterData.EffectiveDashForwardSpeed : 8.2f)
                    : (fighterData != null ? fighterData.EffectiveDashBackwardSpeed : 7.0f);
                int moveDir = isForward ? _facingSign : -_facingSign;
                _simVelocity.x = moveDir * baseDashSpeed * decelFactor;

                ApplyGravityAndIntegrate(dt);

                if (_stateTicks >= _stateTotalTicks && _isGrounded)
                {
                    _simVelocity.x = 0f;
                    EnterState(FighterState.Idle);
                }

                UpdateHurtboxDimensions();
                StepAnimatorTick(dt);
                return;
            }

            // Airborne state
            if (!_isGrounded)
            {
                _state = FighterState.Jump;
                if (_inputsEnabled &&
                    !_hasUsedAirAttackThisJump &&
                    _inputHandler != null &&
                    _inputHandler.ConsumeAttackInput(tick, allowSpecial: false, isGrounded: false, isCrouchingInput: false, out AttackType airAttack) &&
                    StartAirAttack(airAttack))
                {
                    ApplyGravityAndIntegrate(dt);
                    AdvanceAirJumpProgress(dt);
                    if (_isGrounded)
                    {
                        _hasUsedAirAttackThisJump = false;
                        _jumpElapsedSeconds = 0f;
                        _jumpProgress = 0f;
                        _simVelocity.x = 0f;
                        EnterState(FighterState.Idle);
                    }
                    UpdateHurtboxDimensions();
                    StepAnimatorTick(dt);
                    return;
                }

                ApplyGravityAndIntegrate(dt);
                AdvanceAirJumpProgress(dt);
                if (_isGrounded)
                {
                    _hasUsedAirAttackThisJump = false;
                    _jumpElapsedSeconds = 0f;
                    _jumpProgress = 0f;
                    _simVelocity.x = 0f;
                    EnterState(FighterState.Idle);
                }
                UpdateHurtboxDimensions();
                StepAnimatorTick(dt);
                return;
            }

            // Freeze player actions during RoundIntro / RoundOver / MatchOver
            if (!_inputsEnabled)
            {
                _simVelocity.x = 0f;
                _blockFromCrouch = false;
                EnterState(FighterState.Idle);
                ApplyGravityAndIntegrate(dt);
                UpdateHurtboxDimensions();
                StepAnimatorTick(dt);
                return;
            }

            // Grounded input consumption: Ultimate > Stage Interact > Attack > Jump > Dash > Block/Crouch > Walk > Idle
            bool ultimatePending = _inputHandler != null && CanUseUltimate && _inputHandler.HasUltimateCombo(tick);
            if (_inputHandler != null &&
                !ultimatePending &&
                CanAttemptStageInteract() &&
                _inputHandler.HasStageInteractCombo(tick) &&
                FindNearestReadyStageProp() != null &&
                _inputHandler.ConsumeStageInteractCombo(tick) &&
                TryUseNearestStageProp())
            {
                UpdateHurtboxDimensions();
                StepAnimatorTick(dt);
                return;
            }

            if (_inputHandler != null &&
                _inputHandler.ConsumeAttackInput(tick, CanUseSpecial, isGrounded: true, isCrouchingInput: input.MoveY < -0.5f, allowEx: CanUseEx, allowUltimate: CanUseUltimate, allowRangedSpecial: CanUseRangedSpecial, out AttackType attackType) &&
                StartAttack(attackType))
            {
                UpdateHurtboxDimensions();
                StepAnimatorTick(dt);
                return;
            }

            if (input.MoveY > 0.5f)
            {
                StartJump(input.MoveX, dt);
                return;
            }

            if (!input.HoldBlock &&
                _inputHandler != null &&
                _inputHandler.ConsumeBufferedDash(tick, _facingSign, out bool isForwardDash))
            {
                StartDash(isForwardDash, dt);
                return;
            }

            // Crouch & CrouchWalk (supports holding Down + Left/Right to advance/retreat crouched, or Down + Block to hold crouch guard)
            if (input.MoveY < -0.5f)
            {
                if (input.HoldBlock)
                {
                    _simVelocity.x = 0f;
                    EnterState(FighterState.Crouch);
                }
                else
                {
                    float crouchRelativeMove = input.MoveX * _facingSign;
                    if (crouchRelativeMove > 0.2f)
                    {
                        float crouchFwdSpeed = fighterData != null ? fighterData.EffectiveCrouchWalkForwardSpeed : 2.3f;
                        _simVelocity.x = _facingSign * crouchFwdSpeed;
                        EnterState(FighterState.CrouchWalkForward);
                    }
                    else if (crouchRelativeMove < -0.2f)
                    {
                        float crouchBackSpeed = fighterData != null ? fighterData.EffectiveCrouchWalkBackwardSpeed : 1.8f;
                        _simVelocity.x = -_facingSign * crouchBackSpeed;
                        EnterState(FighterState.CrouchWalkBackward);
                    }
                    else
                    {
                        _simVelocity.x = 0f;
                        EnterState(FighterState.Crouch);
                    }
                }
                _blockFromCrouch = false;

                ApplyGravityAndIntegrate(dt);
                UpdateHurtboxDimensions();
                StepAnimatorTick(dt);
                return;
            }

            // Standing dedicated Block button (holding Back alone walks backward and guards on impact)
            if (input.HoldBlock)
            {
                _simVelocity.x = 0f;
                _stateTotalTicks = 0;
                _blockFromCrouch = false;
                EnterState(FighterState.Block);
                UpdateHurtboxDimensions();
                StepAnimatorTick(dt);
                return;
            }

            _blockFromCrouch = false;
            float relativeMove = input.MoveX * _facingSign;
            if (relativeMove > 0.2f)
            {
                float fwdSpeed = fighterData != null ? fighterData.EffectiveWalkForwardSpeed : 4.2f;
                _simVelocity.x = _facingSign * fwdSpeed;
                EnterState(FighterState.WalkForward);
            }
            else if (relativeMove < -0.2f)
            {
                float backSpeed = fighterData != null ? fighterData.EffectiveWalkBackwardSpeed : 3.2f;
                _simVelocity.x = -_facingSign * backSpeed;
                EnterState(FighterState.WalkBackward);
            }
            else
            {
                _simVelocity.x = 0f;
                EnterState(FighterState.Idle);
            }

            ApplyGravityAndIntegrate(dt);
            UpdateHurtboxDimensions();
            StepAnimatorTick(dt);
        }

        private void ApplyHorizontalDecel(float dt)
        {
            if (_knockbackDecelPerSec <= 0f || Mathf.Abs(_simVelocity.x) < 1e-4f)
            {
                _simVelocity.x = 0f;
                return;
            }

            _simVelocity.x = Mathf.MoveTowards(_simVelocity.x, 0f, _knockbackDecelPerSec * dt);
        }

        private void ApplyGravityAndIntegrate(float dt)
        {
            float groundY = _simulation != null ? _simulation.GroundY : 0f;
            float minX = _simulation != null ? _simulation.StageMinX : -8f;
            float maxX = _simulation != null ? _simulation.StageMaxX : 8f;

            if (!_isGrounded)
            {
                float gravity = fighterData != null ? fighterData.EffectiveGravity : 28f;
                _simVelocity.y -= gravity * dt;
            }

            _currSimPos += _simVelocity * dt;
            _currSimPos.x = Mathf.Clamp(_currSimPos.x, minX, maxX);

            if (_currSimPos.y <= groundY)
            {
                _currSimPos.y = groundY;
                _simVelocity.y = 0f;
                _isGrounded = true;
                _hasUsedAirAttackThisJump = false;
                _jumpElapsedSeconds = 0f;
            }
        }

        public bool IsInStageInteractCooldown => _stageInteractCooldownTicks > 0;

        public bool CanAttemptStageInteract()
        {
            if (!_inputsEnabled || !_isGrounded || _currentHealth <= 0 || _stageInteractCooldownTicks > 0)
            {
                return false;
            }

            return _state == FighterState.Idle ||
                   _state == FighterState.WalkForward ||
                   _state == FighterState.WalkBackward ||
                   (_state == FighterState.Block && _stateTotalTicks == 0);
        }

        public StageThrowableProp FindNearestReadyStageProp()
        {
            return StageInteractableManager.FindNearestReadyThrowableInScene(this);
        }

        public StageThrowableProp GetInteractableStagePropInRange()
        {
            return CanAttemptStageInteract() ? FindNearestReadyStageProp() : null;
        }

        public Vector3 GetThrowHandWorldPosition(float fightPlaneZ = 0f)
        {
            float fullH = fighterData != null ? fighterData.heightMeters : FighterScaling.ReferenceHeightMeters;
            return new Vector3(_currSimPos.x + _facingSign * 0.45f, _currSimPos.y + fullH * 0.56f, fightPlaneZ);
        }

        /// <summary>
        /// Public entry point for grabbing and throwing the nearest ready StageThrowableProp
        /// (triggered by HoldBlock + LightPunch or optionally by CpuAiController).
        /// </summary>
        public bool TryUseNearestStageProp()
        {
            if (!CanAttemptStageInteract())
            {
                return false;
            }

            StageThrowableProp prop = FindNearestReadyStageProp();
            if (prop == null)
            {
                return false;
            }

            _simVelocity.x = 0f;
            _blockFromCrouch = false;
            _hasRegisteredHit = true;
            _currentAttack = AttackType.HeavyPunch;
            _currentMoveData = null;
            _stateTotalTicks = StageThrowTotalTicks;
            _stageInteractCooldownTicks = StageInteractCooldownTicks;
            _pendingThrowProp = prop;

            EnterState(FighterState.Attack, triggerAttack: true, forceResetTicks: true);
            prop.BeginGrab(this);
            return true;
        }

        private void StartJump(float moveX, float dt)
        {
            float jumpForce = fighterData != null ? fighterData.jumpForce : 10.6f;
            float gravity = fighterData != null ? fighterData.EffectiveGravity : 28.0f;
            float walkSpeed = fighterData != null ? fighterData.EffectiveWalkForwardSpeed : 3.7f;
            _blockFromCrouch = false;
            _hasUsedAirAttackThisJump = false;
            _jumpElapsedSeconds = 0f;
            _jumpExpectedAirSeconds = Mathf.Max(0.25f, (2f * jumpForce) / Mathf.Max(1f, gravity));
            _jumpProgress = 0f;
            _simVelocity.y = jumpForce;
            _simVelocity.x = moveX * walkSpeed;
            _isGrounded = false;
            EnterState(FighterState.Jump);
            ApplyGravityAndIntegrate(dt);
            AdvanceAirJumpProgress(dt);
            UpdateHurtboxDimensions();
            StepAnimatorTick(dt);
        }

        private void AdvanceAirJumpProgress(float dt)
        {
            if (_isGrounded)
            {
                _jumpElapsedSeconds = 0f;
                _jumpProgress = 0f;
                return;
            }

            _jumpElapsedSeconds += dt;
            float expected = Mathf.Max(0.25f, _jumpExpectedAirSeconds);
            _jumpProgress = Mathf.Clamp(_jumpElapsedSeconds / expected, 0f, 0.99f);
        }

        private void StartDash(bool isForward, float dt)
        {
            _blockFromCrouch = false;
            _knockbackDecelPerSec = 0f;
            int ticks = isForward
                ? (fighterData != null ? Mathf.Max(1, fighterData.dashForwardTicks) : 14)
                : (fighterData != null ? Mathf.Max(1, fighterData.dashBackwardTicks) : 16);
            float speed = isForward
                ? (fighterData != null ? fighterData.EffectiveDashForwardSpeed : 8.2f)
                : (fighterData != null ? fighterData.EffectiveDashBackwardSpeed : 7.0f);

            _stateTotalTicks = ticks;
            _simVelocity.x = (isForward ? _facingSign : -_facingSign) * speed;
            EnterState(isForward ? FighterState.DashForward : FighterState.DashBackward, forceResetTicks: true);
            OnAnyDashStarted?.Invoke(this, isForward);
            ApplyGravityAndIntegrate(dt);
            UpdateHurtboxDimensions();
            StepAnimatorTick(dt);
        }

        private bool StartAirAttack(AttackType attackType)
        {
            if (attackType != AttackType.JumpAttack || _hasUsedAirAttackThisJump)
            {
                return false;
            }

            _hasUsedAirAttackThisJump = true;
            AddSuperGauge(SuperGainWhiff);
            _grantedStartSuperOnCurrentMove = true;
            _blockFromCrouch = false;
            _hasRegisteredHit = false;
            _currentAttack = AttackType.JumpAttack;
            _currentMoveData = fighterData != null ? fighterData.GetMoveData(AttackType.JumpAttack) : null;
            _stateTotalTicks = _currentMoveData != null ? _currentMoveData.TotalTicks : GetFallbackAttackTotalTicks(AttackType.JumpAttack);
            EnterState(FighterState.Attack, triggerAttack: true, forceResetTicks: true);
            return true;
        }

        private bool StartAttack(AttackType attackType, MoveData moveOverride = null, bool isComboChain = false)
        {
            if (attackType == AttackType.None || (attackType == AttackType.JumpAttack && _isGrounded))
            {
                return false;
            }

            MoveData resolvedMove = moveOverride != null
                ? moveOverride
                : (fighterData != null ? fighterData.GetMoveData(attackType) : null);
            bool isEx = attackType == AttackType.ExHeavyPunch || attackType == AttackType.ExHeavyKick;

            if (attackType == AttackType.Ultimate)
            {
                int ultCost = resolvedMove != null && resolvedMove.superCost > 0 ? resolvedMove.superCost : FighterData.UltimateSuperCost;
                if (_superGauge < ultCost)
                {
                    return false;
                }
                _superGauge = Mathf.Max(0, _superGauge - ultCost);
                _grantedStartSuperOnCurrentMove = false;
            }
            else if (attackType == AttackType.Special)
            {
                int spCost = resolvedMove != null && resolvedMove.superCost > 0 ? resolvedMove.superCost : FighterData.SpecialSuperCost;
                if (_superGauge < spCost)
                {
                    return false;
                }
                _superGauge = Mathf.Max(0, _superGauge - spCost);
                _grantedStartSuperOnCurrentMove = false;
            }
            else if (attackType == AttackType.RangedSpecial)
            {
                if (resolvedMove == null || (_simulation != null && _simulation.HasActiveProjectileFor(this)))
                {
                    return false;
                }
                int rangedCost = Mathf.Max(0, resolvedMove.superCost);
                if (_superGauge < rangedCost)
                {
                    return false;
                }
                if (rangedCost > 0)
                {
                    _superGauge = Mathf.Max(0, _superGauge - rangedCost);
                    _grantedStartSuperOnCurrentMove = false;
                }
                else
                {
                    AddSuperGauge(SuperGainWhiff);
                    _grantedStartSuperOnCurrentMove = true;
                }
            }
            else if (isEx)
            {
                int exCost = resolvedMove != null && resolvedMove.superCost > 0 ? resolvedMove.superCost : FighterData.ExSuperCost;
                if (_superGauge < exCost)
                {
                    return false;
                }
                _superGauge = Mathf.Max(0, _superGauge - exCost);
                _grantedStartSuperOnCurrentMove = false;
            }
            else
            {
                AddSuperGauge(SuperGainWhiff);
                _grantedStartSuperOnCurrentMove = true;
            }

            if (!isComboChain)
            {
                InitializeOpenerComboStringTracking(attackType);
            }

            _simVelocity.x = 0f;
            _blockFromCrouch = false;
            _hasRegisteredHit = false;
            _hasRegisteredBlock = false;
            _hasRegisteredContactOnMove = false;
            _hasAbsorbedArmorThisAttack = false;
            _hasResetSecondActiveWindow = false;
            _hasSpawnedProjectileThisAttack = false;
            _attackHitCount = 0;
            _currentAttack = attackType;
            _currentMoveData = resolvedMove;
            _stateTotalTicks = _currentMoveData != null ? _currentMoveData.TotalTicks : GetFallbackAttackTotalTicks(attackType);

            if (_currentMoveData != null && _currentMoveData.specialMechanic == SpecialMechanicType.AntiAirSpin)
            {
                _simVelocity.y = 4.2f;
                _isGrounded = false;
            }

            EnterState(FighterState.Attack, triggerAttack: true, forceResetTicks: true);

            if (attackType == AttackType.Ultimate)
            {
                int freezeTicks = _currentMoveData != null && _currentMoveData.superFreezeTicks > 0
                    ? _currentMoveData.superFreezeTicks
                    : (fighterData != null && fighterData.ultimateMove != null ? fighterData.ultimateMove.flashFreezeTicks : 22);
                string ultName = fighterData != null && fighterData.ultimateMove != null && !string.IsNullOrWhiteSpace(fighterData.ultimateMove.ultimateName)
                    ? fighterData.ultimateMove.ultimateName
                    : (_currentMoveData != null ? _currentMoveData.moveName : "GOLPE DEFINITIVO");
                if (freezeTicks > 0)
                {
                    _simulation?.TriggerUltimateFlash(this, ultName, freezeTicks);
                }
            }
            else if (attackType == AttackType.Special && _currentMoveData != null && _currentMoveData.superFreezeTicks > 0)
            {
                _simulation?.TriggerSuperFlash(this, _currentMoveData.superFreezeTicks);
            }

            return true;
        }

        private void InitializeOpenerComboStringTracking(AttackType openerAttack)
        {
            ClearComboStringState();
            if (fighterData == null || fighterData.comboStrings == null || fighterData.comboStrings.Length == 0)
            {
                return;
            }

            if (!TryMapAttackToComboInput(openerAttack, out FighterInputButton openerButton, out bool openerCrouch))
            {
                return;
            }

            for (int i = 0; i < fighterData.comboStrings.Length; i++)
            {
                ComboStringDefinition def = fighterData.comboStrings[i];
                if (def?.steps == null || def.steps.Length == 0)
                {
                    continue;
                }

                ComboStringStep step0 = def.steps[0];
                if (step0.inputButton == openerButton &&
                    step0.attackType == openerAttack &&
                    step0.requireCrouch == openerCrouch)
                {
                    _activeComboStepIndex = 0;
                    _executedComboButtons[0] = openerButton;
                    _executedComboCrouch[0] = openerCrouch;
                    _executedComboAttacks[0] = openerAttack;
                    return;
                }
            }
        }

        private bool TryAdvanceComboString(int currentTick)
        {
            if (fighterData == null ||
                fighterData.comboStrings == null ||
                fighterData.comboStrings.Length == 0 ||
                _inputHandler == null ||
                _activeComboStepIndex < 0)
            {
                return false;
            }

            int nextStepIndex = _activeComboStepIndex + 1;
            if (nextStepIndex >= _executedComboButtons.Length)
            {
                return false;
            }

            if (!_inputHandler.TryPeekNextDialComboInput(currentTick, out PlayerInputHandler.DialComboInputEntry dialEntry))
            {
                return false;
            }

            bool effectiveCrouch = dialEntry.IsCrouching || (_inputHandler.CurrentInput.MoveY < -0.5f);
            ComboStringDefinition matchedDef = FindMatchingComboString(nextStepIndex, dialEntry.Button, effectiveCrouch, requireExactCrouch: true)
                                               ?? (effectiveCrouch ? FindMatchingComboString(nextStepIndex, dialEntry.Button, effectiveCrouch, requireExactCrouch: false) : null);

            if (matchedDef == null)
            {
                return false;
            }

            ComboStringStep nextStep = matchedDef.steps[nextStepIndex];
            _inputHandler.ConsumeFrontDialComboInput(currentTick, out _);
            _activeComboString = matchedDef;
            _activeComboStepIndex = nextStepIndex;
            _executedComboButtons[nextStepIndex] = nextStep.inputButton;
            _executedComboCrouch[nextStepIndex] = nextStep.requireCrouch;
            _executedComboAttacks[nextStepIndex] = nextStep.attackType;

            return StartAttack(nextStep.attackType, nextStep.stepMoveOverride, isComboChain: true);
        }

        private ComboStringDefinition FindMatchingComboString(
            int nextStepIndex,
            FighterInputButton button,
            bool effectiveCrouch,
            bool requireExactCrouch)
        {
            for (int i = 0; i < fighterData.comboStrings.Length; i++)
            {
                ComboStringDefinition def = fighterData.comboStrings[i];
                if (def?.steps == null || def.steps.Length <= nextStepIndex)
                {
                    continue;
                }

                bool prefixMatches = true;
                for (int s = 0; s < nextStepIndex; s++)
                {
                    if (def.steps[s].inputButton != _executedComboButtons[s] ||
                        def.steps[s].attackType != _executedComboAttacks[s] ||
                        def.steps[s].requireCrouch != _executedComboCrouch[s])
                    {
                        prefixMatches = false;
                        break;
                    }
                }

                if (!prefixMatches)
                {
                    continue;
                }

                ComboStringStep candidateStep = def.steps[nextStepIndex];
                if (candidateStep.inputButton != button)
                {
                    continue;
                }

                if (requireExactCrouch)
                {
                    if (candidateStep.requireCrouch == effectiveCrouch)
                    {
                        return def;
                    }
                }
                else if (!candidateStep.requireCrouch)
                {
                    return def;
                }
            }

            return null;
        }

        private static bool TryMapAttackToComboInput(AttackType attack, out FighterInputButton button, out bool crouch)
        {
            crouch = attack == AttackType.CrouchKick;
            switch (attack)
            {
                case AttackType.LightPunch:
                    button = FighterInputButton.LightPunch;
                    return true;
                case AttackType.HeavyPunch:
                    button = FighterInputButton.HeavyPunch;
                    return true;
                case AttackType.LightKick:
                    button = FighterInputButton.LightKick;
                    return true;
                case AttackType.HeavyKick:
                case AttackType.CrouchKick:
                    button = FighterInputButton.HeavyKick;
                    return true;
                default:
                    button = default;
                    return false;
            }
        }

        private void EnterState(FighterState newState, bool triggerAttack = false, bool forceResetTicks = false)
        {
            bool prevWasCrouching = IsCrouching;
            if (_state == newState && newState != FighterState.Attack && !forceResetTicks)
            {
                return;
            }
            if (newState == FighterState.Crouch)
            {
                _enteredCrouchFromCrouch = prevWasCrouching;
            }
            else
            {
                _enteredCrouchFromCrouch = false;
            }
            _state = newState;
            _stateTicks = 0;

            if (ShouldSnapVisualTurnForState(newState))
            {
                SnapVisualYaw();
            }
            else if (_isTurnAnimActive && newState != _turnStartState)
            {
                _isTurnAnimActive = false;
            }

            if (newState != FighterState.Hit)
            {
                _useHeavyHitReact = false;
            }

            if (newState == FighterState.Idle || newState == FighterState.Block || newState == FighterState.GetUp)
            {
                _receivedComboHits = 0;
                _receivedComboDamage = 0;
            }

            if (newState != FighterState.Attack)
            {
                if (_pendingThrowProp != null)
                {
                    _pendingThrowProp.CancelGrabAndDrop();
                    _pendingThrowProp = null;
                }
                _currentAttack = AttackType.None;
                _currentMoveData = null;
                _hasRegisteredHit = false;
                _hasRegisteredBlock = false;
                _hasRegisteredContactOnMove = false;
                ClearComboStringState();
                _hasAbsorbedArmorThisAttack = false;
                _hasResetSecondActiveWindow = false;
                _hasSpawnedProjectileThisAttack = false;
                _attackHitCount = 0;
                _grantedStartSuperOnCurrentMove = false;
            }
            else if (triggerAttack)
            {
                if (fighterAnimator != null)
                {
                    fighterAnimator.SetInteger(AttackTypeParamHash, (int)_currentAttack);
                    fighterAnimator.SetTrigger(AttackTriggerParamHash);
                }
                OnAnyAttackStarted?.Invoke(this, _currentAttack);
            }
        }

        private static bool ShouldSnapVisualTurnForState(FighterState state)
        {
            return state == FighterState.Attack ||
                   state == FighterState.Hit ||
                   state == FighterState.Block ||
                   state == FighterState.KnockDown ||
                   state == FighterState.GetUp ||
                   state == FighterState.Victory ||
                   state == FighterState.Defeat ||
                   state == FighterState.DashForward ||
                   state == FighterState.DashBackward;
        }

        private static float GetTargetYawForFacing(int facingSign)
        {
            return facingSign >= 0 ? 90f : 270f;
        }

        private void SnapVisualYaw()
        {
            float targetYaw = GetTargetYawForFacing(_facingSign);
            _visualYaw = targetYaw;
            _prevVisualYaw = targetYaw;
            _turnStartYaw = targetYaw;
            _turnTargetYaw = targetYaw;
            _turnElapsed = TurnDurationSeconds;
            _isTurnAnimActive = false;
            ApplyVisualYawToRoot(_visualYaw);
        }

        private void AdvanceVisualTurn(float dt)
        {
            _prevVisualYaw = _visualYaw;
            if (_turnElapsed < TurnDurationSeconds)
            {
                _turnElapsed = Mathf.Min(TurnDurationSeconds, _turnElapsed + dt);
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_turnElapsed / TurnDurationSeconds));
                // Interpolating linearly in [90, 270] always passes through 180 deg (chest/face toward camera), never 0 deg (back).
                _visualYaw = Mathf.Lerp(_turnStartYaw, _turnTargetYaw, t);
                if (_turnElapsed >= TurnDurationSeconds)
                {
                    _isTurnAnimActive = false;
                }
            }
            else
            {
                _visualYaw = _turnTargetYaw;
                _isTurnAnimActive = false;
            }
            ApplyVisualYawToRoot(_visualYaw);
        }

        private void ApplyVisualYawToRoot(float yaw)
        {
            if (visualRoot != null)
            {
                visualRoot.localRotation = Quaternion.Euler(0f, yaw, 0f);
            }
        }

        private void StepAnimatorTick(float dt)
        {
            if (fighterAnimator == null || fighterAnimator.runtimeAnimatorController == null)
            {
                return;
            }

            fighterAnimator.SetInteger(StateParamHash, (int)_state);
            fighterAnimator.SetInteger(AttackTypeParamHash, (int)_currentAttack);
            fighterAnimator.SetBool(IsGroundedParamHash, _isGrounded);
            fighterAnimator.SetBool(IsTurningParamHash, _isTurnAnimActive);
            fighterAnimator.SetBool(AlreadyCrouchedParamHash, _enteredCrouchFromCrouch);
            fighterAnimator.SetFloat(JumpProgressParamHash, _jumpProgress);
            fighterAnimator.SetBool(IsCrouchBlockingParamHash, IsCrouchBlocking);
            fighterAnimator.SetBool(IsHeavyHitReactParamHash, _useHeavyHitReact);
            fighterAnimator.Update(dt);
        }

        private static int GetFallbackAttackTotalTicks(AttackType attack)
        {
            return attack switch
            {
                AttackType.LightPunch => 16,
                AttackType.HeavyPunch => 27,
                AttackType.LightKick => 19,
                AttackType.HeavyKick => 33,
                AttackType.Special => 28,
                AttackType.CrouchKick => 28,
                AttackType.JumpAttack => 18,
                AttackType.Throw => 22,
                AttackType.ExHeavyPunch => 24,
                AttackType.ExHeavyKick => 30,
                AttackType.ComboPunchFinisher => 27,
                AttackType.ComboKickFinisher => 29,
                AttackType.Ultimate => 42,
                AttackType.RangedSpecial => 25,
                _ => 16
            };
        }

        private void UpdateHurtboxDimensions()
        {
            if (hurtboxCollider == null || fighterData == null)
            {
                return;
            }

            float targetHeight = IsCrouching
                ? _baseHurtboxHeight * fighterData.crouchHeightRatio
                : _baseHurtboxHeight;
            hurtboxCollider.height = targetHeight;
            hurtboxCollider.center = new Vector3(0f, targetHeight * 0.5f, 0f);

            if (visualRoot != null)
            {
                float modelScale = fighterData.VisualScale;
                float yScale = (squashVisualOnCrouch && IsCrouching)
                    ? modelScale * fighterData.crouchHeightRatio
                    : modelScale;
                visualRoot.localScale = new Vector3(modelScale, yScale, modelScale);
            }
        }

        private void LateUpdate()
        {
            float alpha = _simulation != null ? _simulation.InterpolationAlpha : 1f;
            Vector2 interp = Vector2.Lerp(_prevSimPos, _currSimPos, alpha);
            transform.position = new Vector3(interp.x, interp.y, 0f);

            if (visualRoot != null)
            {
                float yaw = Mathf.Lerp(_prevVisualYaw, _visualYaw, alpha);
                ApplyVisualYawToRoot(yaw);
            }
        }
    }
}
