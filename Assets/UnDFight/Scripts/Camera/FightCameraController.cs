using Unity.Cinemachine;
using UnityEngine;

namespace UnDFight
{
    /// <summary>
    /// 2.5D side-scrolling fighting camera using Cinemachine.
    /// Focuses on the midpoint of both fighters, zooms dynamically with distance,
    /// and clamps horizontal travel to configured stage bounds.
    /// </summary>
    public class FightCameraController : MonoBehaviour
    {
        [Header("Targets")]
        [SerializeField] private Transform fighter1Transform;
        [SerializeField] private Transform fighter2Transform;
        [SerializeField] private Transform focusMidpoint;

        [Header("Cinemachine")]
        [SerializeField] private CinemachineCamera cinemachineCamera;
        [SerializeField] private CinemachinePositionComposer positionComposer;

        [Header("Framing & Dynamic Zoom")]
        [SerializeField] private float minDistance = 6.5f;
        [SerializeField] private float maxDistance = 12.0f;
        [SerializeField] private float distancePadding = 2.6f;
        [SerializeField] private float heightOffset = 1.35f;
        [SerializeField] private float stageMinX = -8.0f;
        [SerializeField] private float stageMaxX = 8.0f;
        [SerializeField] private float zoomSmoothSpeed = 10f;

        [Header("Impact Camera Shake")]
        [SerializeField] private float maxShakeOffset = 0.25f;

        private float _currentDistance;
        private float _shakeIntensity;
        private float _shakeDuration;
        private float _shakeElapsed;
        private float _shakePhase;
        private Transform _superFocusTarget;
        private float _superFocusRemaining;

        private bool _ultimateCameraActive;
        private bool _ultimateIntroMode;
        private Transform _ultimateCaster;
        private Transform _ultimateAttacker;
        private Transform _ultimateDefender;
        private float _ultimateTargetDistance = 3.5f;
        private float _ultimateSideOffsetX;
        private float _ultimateHeightBias;
        private float _ultimateRemaining;

        private float _basePitch;
        private float _baseYaw;
        private bool _hasCachedBaseRotation;
        private float _currentUltimateYawOffset;
        private float _currentUltimatePitchOffset;
        private float _targetUltimateYawOffset;
        private float _targetUltimatePitchOffset;

        public float CurrentShakeOffsetMagnitude { get; private set; }
        public float CurrentDistance => _currentDistance;
        public float MinDistance => minDistance;
        public float MaxDistance => maxDistance;
        public float HeightOffset => heightOffset;
        public float StageMinX => stageMinX;
        public float StageMaxX => stageMaxX;
        public bool IsSuperCameraActive => _superFocusRemaining > 0f && _superFocusTarget != null;
        public bool IsUltimateCameraActive => _ultimateCameraActive && _ultimateRemaining > 0f;
        public float CurrentUltimateYawOffset => _currentUltimateYawOffset;
        public float CurrentUltimatePitchOffset => _currentUltimatePitchOffset;

        public void TriggerUltimateIntroFocus(Transform caster, float durationSeconds, int casterFacingSign = 1)
        {
            if (caster == null || durationSeconds <= 0f)
            {
                return;
            }

            CacheBaseCameraRotationIfNeeded();
            _superFocusTarget = null;
            _superFocusRemaining = 0f;

            _ultimateCameraActive = true;
            _ultimateIntroMode = true;
            _ultimateCaster = caster;
            _ultimateAttacker = caster;
            _ultimateDefender = null;
            _ultimateTargetDistance = Mathf.Clamp(2.85f, 2.65f, minDistance);
            _ultimateSideOffsetX = 0f;
            _ultimateHeightBias = 0.04f;
            _targetUltimateYawOffset = (casterFacingSign >= 0 ? 1f : -1f) * 14f;
            _targetUltimatePitchOffset = 2.5f;
            _ultimateRemaining = Mathf.Max(0.05f, durationSeconds);
        }

        public void TriggerUltimateStepShot(
            Transform attacker,
            Transform defender,
            float distance,
            float sideOffsetX,
            float heightBias,
            float durationSeconds,
            float yawDegrees = 0f,
            float pitchDegrees = 2.5f)
        {
            if (attacker == null || defender == null || durationSeconds <= 0f)
            {
                return;
            }

            CacheBaseCameraRotationIfNeeded();
            _superFocusTarget = null;
            _superFocusRemaining = 0f;

            _ultimateCameraActive = true;
            _ultimateIntroMode = false;
            _ultimateCaster = null;
            _ultimateAttacker = attacker;
            _ultimateDefender = defender;
            _ultimateTargetDistance = Mathf.Clamp(distance, 2.65f, minDistance);
            _ultimateSideOffsetX = sideOffsetX;
            _ultimateHeightBias = Mathf.Clamp(heightBias, -0.05f, 0.35f);
            _targetUltimateYawOffset = Mathf.Clamp(yawDegrees, -18f, 18f);
            _targetUltimatePitchOffset = Mathf.Clamp(pitchDegrees, -2f, 6f);
            _ultimateRemaining = Mathf.Max(0.05f, durationSeconds);
        }

        public void EndUltimateCamera()
        {
            _ultimateCameraActive = false;
            _ultimateIntroMode = false;
            _ultimateCaster = null;
            _ultimateAttacker = null;
            _ultimateDefender = null;
            _ultimateSideOffsetX = 0f;
            _ultimateHeightBias = 0f;
            _ultimateRemaining = 0f;
            _targetUltimateYawOffset = 0f;
            _targetUltimatePitchOffset = 0f;
        }

        public void ResetUltimateCameraRotationImmediate()
        {
            EndUltimateCamera();
            _currentUltimateYawOffset = 0f;
            _currentUltimatePitchOffset = 0f;
            ApplyCameraAngles();
        }

        public void TriggerSuperCameraFocus(Transform target, float durationSeconds)
        {
            if (target == null || durationSeconds <= 0f)
            {
                return;
            }

            _superFocusTarget = target;
            _superFocusRemaining = Mathf.Max(_superFocusRemaining, durationSeconds);
        }

        public void TriggerImpactShake(float intensity, float duration)
        {
            if (intensity <= 0f || duration <= 0f)
            {
                return;
            }

            float clamped = Mathf.Min(intensity, maxShakeOffset);
            if (clamped >= _shakeIntensity * (1f - (_shakeDuration > 0f ? _shakeElapsed / _shakeDuration : 1f)))
            {
                _shakeIntensity = clamped;
                _shakeDuration = duration;
                _shakeElapsed = 0f;
            }
        }

        public void Configure(Transform p1, Transform p2, Transform midpoint, CinemachineCamera vcam, CinemachinePositionComposer composer)
        {
            fighter1Transform = p1;
            fighter2Transform = p2;
            focusMidpoint = midpoint;
            cinemachineCamera = vcam;
            positionComposer = composer;
            _currentDistance = minDistance;
            _hasCachedBaseRotation = false;
            CacheBaseCameraRotationIfNeeded();
            ResetUltimateCameraRotationImmediate();
        }

        public void ConfigureTargets(Transform p1, Transform p2, Transform midpoint)
        {
            fighter1Transform = p1;
            fighter2Transform = p2;
            focusMidpoint = midpoint;
            _currentDistance = minDistance;
            ResetUltimateCameraRotationImmediate();
        }

        public void SetTargets(Transform p1, Transform p2)
        {
            fighter1Transform = p1;
            fighter2Transform = p2;
        }

        private void Awake()
        {
            _currentDistance = minDistance;
            if (cinemachineCamera != null && positionComposer == null)
            {
                positionComposer = cinemachineCamera.GetComponent<CinemachinePositionComposer>();
            }
            CacheBaseCameraRotationIfNeeded();
        }

        private void CacheBaseCameraRotationIfNeeded()
        {
            if (_hasCachedBaseRotation || cinemachineCamera == null)
            {
                return;
            }

            Vector3 euler = cinemachineCamera.transform.localEulerAngles;
            _basePitch = NormalizeSignedAngle(euler.x);
            _baseYaw = NormalizeSignedAngle(euler.y);
            _hasCachedBaseRotation = true;
        }

        private static float NormalizeSignedAngle(float angle)
        {
            angle %= 360f;
            if (angle > 180f) angle -= 360f;
            if (angle < -180f) angle += 360f;
            return angle;
        }

        private void ApplyCameraAngles()
        {
            if (cinemachineCamera == null)
            {
                return;
            }

            CacheBaseCameraRotationIfNeeded();
            cinemachineCamera.transform.localRotation = Quaternion.Euler(
                _basePitch + _currentUltimatePitchOffset,
                _baseYaw + _currentUltimateYawOffset,
                0f);
        }

        public void StepTick(float dt)
        {
            if (fighter1Transform == null || fighter2Transform == null || focusMidpoint == null)
            {
                return;
            }

            Vector3 p1 = fighter1Transform.position;
            Vector3 p2 = fighter2Transform.position;

            float desiredDistance;
            float targetMidX;
            float targetMidY;
            float smoothRate = zoomSmoothSpeed;

            if (_ultimateCameraActive && _ultimateRemaining > 0f)
            {
                _ultimateRemaining = Mathf.Max(0f, _ultimateRemaining - dt);
                float minSafeX = Mathf.Min(stageMinX + 1.6f, 0f);
                float maxSafeX = Mathf.Max(stageMaxX - 1.6f, 0f);

                if (_ultimateIntroMode && _ultimateCaster != null)
                {
                    desiredDistance = _ultimateTargetDistance;
                    targetMidX = Mathf.Clamp(_ultimateCaster.position.x, minSafeX, maxSafeX);
                    targetMidY = Mathf.Max(0f, _ultimateCaster.position.y) + heightOffset * 0.96f + Mathf.Max(-0.05f, _ultimateHeightBias);
                    smoothRate = zoomSmoothSpeed * 3.0f;
                }
                else if (_ultimateAttacker != null && _ultimateDefender != null)
                {
                    desiredDistance = _ultimateTargetDistance;
                    float midX = (_ultimateAttacker.position.x + _ultimateDefender.position.x) * 0.5f + _ultimateSideOffsetX;
                    float midY = Mathf.Max(0f, (_ultimateAttacker.position.y + _ultimateDefender.position.y) * 0.5f);
                    targetMidX = Mathf.Clamp(midX, minSafeX, maxSafeX);
                    targetMidY = midY + heightOffset * 0.94f + Mathf.Max(-0.05f, _ultimateHeightBias);
                    smoothRate = zoomSmoothSpeed * 2.6f;
                }
                else
                {
                    EndUltimateCamera();
                    float separationX = Mathf.Abs(p1.x - p2.x);
                    float separationY = Mathf.Abs(p1.y - p2.y);
                    desiredDistance = Mathf.Clamp(minDistance + (separationX + separationY * 0.5f) * 0.48f + distancePadding * 0.25f, minDistance, maxDistance);
                    float halfViewWidth = Mathf.Max(desiredDistance, _currentDistance) * 0.45f;
                    targetMidX = Mathf.Clamp((p1.x + p2.x) * 0.5f, Mathf.Min(stageMinX + halfViewWidth, 0f), Mathf.Max(stageMaxX - halfViewWidth, 0f));
                    targetMidY = Mathf.Max(0f, (p1.y + p2.y) * 0.5f) + heightOffset;
                }

                if (_ultimateRemaining <= 0f)
                {
                    EndUltimateCamera();
                }
            }
            else if (_superFocusRemaining > 0f && _superFocusTarget != null)
            {
                _superFocusRemaining = Mathf.Max(0f, _superFocusRemaining - dt);
                desiredDistance = Mathf.Max(3.6f, minDistance * 0.62f);
                targetMidX = Mathf.Clamp(_superFocusTarget.position.x, stageMinX + 1.8f, stageMaxX - 1.8f);
                targetMidY = Mathf.Max(0f, _superFocusTarget.position.y) + heightOffset * 0.92f;
                smoothRate = zoomSmoothSpeed * 2.4f;
                if (_superFocusRemaining <= 0f)
                {
                    _superFocusTarget = null;
                }
            }
            else
            {
                float separationX = Mathf.Abs(p1.x - p2.x);
                float separationY = Mathf.Abs(p1.y - p2.y);
                desiredDistance = Mathf.Clamp(minDistance + (separationX + separationY * 0.5f) * 0.48f + distancePadding * 0.25f, minDistance, maxDistance);

                float halfViewWidth = Mathf.Max(desiredDistance, _currentDistance) * 0.45f;
                float clampedMin = Mathf.Min(stageMinX + halfViewWidth, 0f);
                float clampedMax = Mathf.Max(stageMaxX - halfViewWidth, 0f);

                targetMidX = Mathf.Clamp((p1.x + p2.x) * 0.5f, clampedMin, clampedMax);
                targetMidY = Mathf.Max(0f, (p1.y + p2.y) * 0.5f) + heightOffset;
            }

            _currentDistance = Mathf.Lerp(_currentDistance, desiredDistance, 1f - Mathf.Exp(-smoothRate * dt));

            Vector2 shakeOffset = EvaluateShakeOffset(dt);
            Vector3 currentPos = focusMidpoint.position;
            float nextX = Mathf.Lerp(currentPos.x, targetMidX, 1f - Mathf.Exp(-smoothRate * dt)) + shakeOffset.x;
            float nextY = Mathf.Lerp(currentPos.y, targetMidY, 1f - Mathf.Exp(-smoothRate * dt)) + shakeOffset.y;
            focusMidpoint.position = new Vector3(nextX, nextY, 0f);

            if (positionComposer != null)
            {
                positionComposer.CameraDistance = _currentDistance;
            }

            float angleTargetYaw = _ultimateCameraActive ? _targetUltimateYawOffset : 0f;
            float angleTargetPitch = _ultimateCameraActive ? _targetUltimatePitchOffset : 0f;
            float angleRate = _ultimateCameraActive ? zoomSmoothSpeed * 2.2f : zoomSmoothSpeed * 1.6f;
            float angleLerp = 1f - Mathf.Exp(-angleRate * dt);

            _currentUltimateYawOffset = Mathf.Lerp(_currentUltimateYawOffset, angleTargetYaw, angleLerp);
            _currentUltimatePitchOffset = Mathf.Lerp(_currentUltimatePitchOffset, angleTargetPitch, angleLerp);

            if (!_ultimateCameraActive)
            {
                if (Mathf.Abs(_currentUltimateYawOffset) < 0.05f) _currentUltimateYawOffset = 0f;
                if (Mathf.Abs(_currentUltimatePitchOffset) < 0.05f) _currentUltimatePitchOffset = 0f;
            }

            ApplyCameraAngles();
        }

        private Vector2 EvaluateShakeOffset(float dt)
        {
            if (_shakeDuration <= 0f || _shakeElapsed >= _shakeDuration)
            {
                CurrentShakeOffsetMagnitude = 0f;
                return Vector2.zero;
            }

            _shakeElapsed += dt;
            float progress = Mathf.Clamp01(_shakeElapsed / _shakeDuration);
            float envelope = 1f - progress;
            _shakePhase += dt * 95f;

            float sx = Mathf.Sin(_shakePhase) * _shakeIntensity * envelope;
            float sy = Mathf.Cos(_shakePhase * 1.37f) * (_shakeIntensity * 0.65f) * envelope;
            var offset = new Vector2(sx, sy);
            CurrentShakeOffsetMagnitude = offset.magnitude;
            return offset;
        }
    }
}
