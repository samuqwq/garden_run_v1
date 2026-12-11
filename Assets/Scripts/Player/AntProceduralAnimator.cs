using UnityEngine;

namespace GardenRun.Player
{
    public enum AntAnimationState
    {
        Idle,
        Walk,
        Run,
        Jump,
        Fall,
        Land
    }

    /// <summary>Procedural gait and subtle body/antenna motion for the shared ant visual.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AntPlayerController))]
    public sealed class AntProceduralAnimator : MonoBehaviour
    {
        private static readonly string[] LegNames =
        {
            "Leg_L_Front", "Leg_R_Front",
            "Leg_L_Middle", "Leg_R_Middle",
            "Leg_L_Back", "Leg_R_Back"
        };

        [SerializeField] private AntAnimationState currentState = AntAnimationState.Idle;

        private AntPlayerController _controller;
        private Transform _visuals;
        private Transform _body;
        private Transform[] _legs;
        private Quaternion[] _legRestRotations;
        private Transform[] _antennae;
        private Quaternion[] _antennaRestRotations;
        private Vector3 _visualsRestPosition;
        private Vector3 _visualsRestScale;
        private Quaternion _bodyRestRotation;
        private float _gaitPhase;
        private float _landTimer;

        public AntAnimationState CurrentState => currentState;

        private void Awake()
        {
            _controller = GetComponent<AntPlayerController>();
            _visuals = transform.Find("Visuals");
            _body = _visuals != null ? _visuals.Find("Body") : null;
            _legs = new Transform[LegNames.Length];
            _legRestRotations = new Quaternion[LegNames.Length];

            for (int i = 0; i < LegNames.Length; i++)
            {
                _legs[i] = _visuals != null ? _visuals.Find(LegNames[i]) : null;
                if (_legs[i] != null)
                    _legRestRotations[i] = _legs[i].localRotation;
            }

            _antennae = new Transform[2];
            _antennaRestRotations = new Quaternion[2];
            if (_body != null)
            {
                _antennae[0] = _body.Find("Antenna_L");
                _antennae[1] = _body.Find("Antenna_R");
                for (int i = 0; i < _antennae.Length; i++)
                    if (_antennae[i] != null)
                        _antennaRestRotations[i] = _antennae[i].localRotation;
            }

            if (_visuals != null)
            {
                _visualsRestPosition = _visuals.localPosition;
                _visualsRestScale = _visuals.localScale;
            }

            if (_body != null)
                _bodyRestRotation = _body.localRotation;
        }

        private void Update()
        {
            if (_controller == null || _visuals == null)
                return;

            float deltaTime = Time.deltaTime;
            if (_controller.LandedThisFrame)
                _landTimer = 0.18f;

            if (_landTimer > 0f)
            {
                currentState = AntAnimationState.Land;
                _landTimer -= deltaTime;
            }
            else if (!_controller.IsGrounded)
            {
                currentState = _controller.VerticalVelocity > 0.1f
                    ? AntAnimationState.Jump
                    : AntAnimationState.Fall;
            }
            else if (_controller.CurrentHorizontalSpeed > 0.15f)
            {
                currentState = _controller.IsRunning ? AntAnimationState.Run : AntAnimationState.Walk;
            }
            else
            {
                currentState = AntAnimationState.Idle;
            }

            AnimateLegs(deltaTime);
            AnimateBody(deltaTime);
            AnimateAntennae(deltaTime);
        }

        private void AnimateLegs(float deltaTime)
        {
            float frequency = currentState == AntAnimationState.Run ? 12f : 8f;
            float amplitude = currentState == AntAnimationState.Run ? 30f : 22f;
            bool walking = currentState == AntAnimationState.Walk || currentState == AntAnimationState.Run;

            if (walking)
                _gaitPhase += frequency * deltaTime;

            for (int i = 0; i < _legs.Length; i++)
            {
                if (_legs[i] == null)
                    continue;

                // Alternating tripod gait: L front + R middle + L back, then opposite.
                float tripodOffset = (i == 0 || i == 3 || i == 4) ? 0f : Mathf.PI;
                float swing = walking
                    ? Mathf.Sin(_gaitPhase + tripodOffset) * amplitude
                    : (currentState == AntAnimationState.Jump || currentState == AntAnimationState.Fall ? -12f : 0f);
                Quaternion desired = _legRestRotations[i] * Quaternion.Euler(swing, 0f, 0f);
                _legs[i].localRotation = Quaternion.Slerp(
                    _legs[i].localRotation,
                    desired,
                    1f - Mathf.Exp(-14f * deltaTime));
            }
        }

        private void AnimateBody(float deltaTime)
        {
            float bob = 0f;
            float pitch = 0f;
            float roll = 0f;
            float verticalScale = 1f;

            if (currentState == AntAnimationState.Walk || currentState == AntAnimationState.Run)
            {
                float speedMultiplier = currentState == AntAnimationState.Run ? 1.5f : 1f;
                bob = Mathf.Abs(Mathf.Sin(_gaitPhase * 2f)) * 0.025f * speedMultiplier;
                if (currentState == AntAnimationState.Run)
                {
                    pitch = -4f;
                    roll = Mathf.Sin(_gaitPhase) * 1.5f;
                }
            }
            else if (currentState == AntAnimationState.Jump)
            {
                pitch = -8f;
            }
            else if (currentState == AntAnimationState.Fall)
            {
                pitch = 8f;
            }
            else if (currentState == AntAnimationState.Land)
            {
                float progress = 1f - Mathf.Clamp01(_landTimer / 0.18f);
                verticalScale = 1f - Mathf.Sin(progress * Mathf.PI) * 0.12f;
            }

            _visuals.localPosition = _visualsRestPosition + Vector3.up * bob;
            _visuals.localScale = new Vector3(
                _visualsRestScale.x,
                _visualsRestScale.y * verticalScale,
                _visualsRestScale.z);

            if (_body != null)
            {
                Quaternion desired = _bodyRestRotation * Quaternion.Euler(pitch, 0f, roll);
                _body.localRotation = Quaternion.Slerp(
                    _body.localRotation,
                    desired,
                    1f - Mathf.Exp(-12f * deltaTime));
            }
        }

        private void AnimateAntennae(float deltaTime)
        {
            if (_antennae == null)
                return;

            float amount = currentState == AntAnimationState.Run ? 8f
                : currentState == AntAnimationState.Walk ? 5f
                : currentState == AntAnimationState.Jump || currentState == AntAnimationState.Fall ? 3f : 2f;
            float speed = currentState == AntAnimationState.Idle ? 1.8f : 5.5f;

            for (int i = 0; i < _antennae.Length; i++)
            {
                if (_antennae[i] == null)
                    continue;

                float side = i == 0 ? -1f : 1f;
                float sway = Mathf.Sin(Time.time * speed + i * 0.7f) * amount;
                Quaternion desired = _antennaRestRotations[i] * Quaternion.Euler(sway * 0.35f, 0f, side * sway);
                _antennae[i].localRotation = Quaternion.Slerp(
                    _antennae[i].localRotation,
                    desired,
                    1f - Mathf.Exp(-8f * deltaTime));
            }
        }
    }
}
