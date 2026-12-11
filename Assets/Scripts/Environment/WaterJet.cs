using System.Collections;
using System.Collections.Generic;
using GardenRun.Player;
using GardenRun.Systems;
using UnityEngine;

namespace GardenRun.Environment
{
    /// <summary>Runs a warning/active/cooldown cycle for an irrigation leak.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
    public sealed class WaterJet : MonoBehaviour
    {
        public enum JetPhase
        {
            Idle,
            Warning,
            Active,
            Cooldown
        }

        [SerializeField, Min(0f)] private float warningDuration = 1.2f;
        [SerializeField, Min(0.05f)] private float activeDuration = 1.8f;
        [SerializeField, Min(0f)] private float cooldownDuration = 3.2f;
        [SerializeField, Min(0f)] private float phaseOffset;
        [SerializeField] private Vector3 localDirection = Vector3.up;
        [SerializeField, Min(0f)] private float pushStrength = 1.2f;
        [SerializeField] private bool damagesPlayer = true;
        [SerializeField] private GameObject warningVisual;
        [SerializeField] private GameObject activeVisual;

        private BoxCollider _influence;
        private readonly HashSet<AntPlayerController> _playersHit = new HashSet<AntPlayerController>();
        private Vector3 _warningScale;
        private Coroutine _cycle;

        public JetPhase CurrentPhase { get; private set; } = JetPhase.Idle;
        public bool IsActive => CurrentPhase == JetPhase.Active;
        public Vector3 FlowDirection => transform.TransformDirection(localDirection).normalized;
        public float WarningDuration => warningDuration;
        public float ActiveDuration => activeDuration;
        public float CooldownDuration => cooldownDuration;
        public float PhaseOffset => phaseOffset;
        public float PushStrength => pushStrength;
        public bool DamagesPlayer => damagesPlayer;

        /// <summary>Sets cycle timing, airflow and its two state indicators.</summary>
        public void Configure(float warningTime, float activeTime, float cooldownTime, float offset,
            Vector3 direction, float push, bool damageOnContact, GameObject warningIndicator,
            GameObject activeJet)
        {
            warningDuration = Mathf.Max(0f, warningTime);
            activeDuration = Mathf.Max(0.05f, activeTime);
            cooldownDuration = Mathf.Max(0f, cooldownTime);
            phaseOffset = Mathf.Max(0f, offset);
            localDirection = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.up;
            pushStrength = Mathf.Max(0f, push);
            damagesPlayer = damageOnContact;
            warningVisual = warningIndicator;
            activeVisual = activeJet;
            _influence = GetComponent<BoxCollider>();
            if (_influence != null)
                _influence.isTrigger = true;
            CacheVisualState();
            SetPhase(JetPhase.Idle);
        }

        private void Reset()
        {
            BoxCollider trigger = GetComponent<BoxCollider>();
            trigger.isTrigger = true;
            Rigidbody body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
        }

        private void Awake()
        {
            _influence = GetComponent<BoxCollider>();
            _influence.isTrigger = true;

            Rigidbody body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            CacheVisualState();
            SetPhase(JetPhase.Idle);
        }

        private void OnEnable()
        {
            _cycle = StartCoroutine(RunCycle());
        }

        private void OnDisable()
        {
            if (_cycle != null)
                StopCoroutine(_cycle);
            _cycle = null;
            _playersHit.Clear();
            SetPhase(JetPhase.Idle);
        }

        private void Update()
        {
            if (CurrentPhase != JetPhase.Warning || warningVisual == null)
                return;

            float pulse = 1f + Mathf.Sin(Time.time * 11f) * 0.1f;
            warningVisual.transform.localScale = _warningScale * pulse;
        }

        private IEnumerator RunCycle()
        {
            SetPhase(JetPhase.Idle);
            if (phaseOffset > 0f)
                yield return new WaitForSeconds(phaseOffset);

            while (enabled)
            {
                SetPhase(JetPhase.Warning);
                if (warningDuration > 0f)
                    yield return new WaitForSeconds(warningDuration);

                SetPhase(JetPhase.Active);
                yield return new WaitForSeconds(activeDuration);

                SetPhase(JetPhase.Cooldown);
                if (cooldownDuration > 0f)
                    yield return new WaitForSeconds(cooldownDuration);
            }
        }

        private void SetPhase(JetPhase phase)
        {
            CurrentPhase = phase;
            if (_influence != null)
                _influence.enabled = phase == JetPhase.Active;
            ApplyPhaseVisuals();
        }

        private void ApplyPhaseVisuals()
        {
            if (warningVisual != null)
                warningVisual.SetActive(CurrentPhase == JetPhase.Warning);
            if (activeVisual != null)
                activeVisual.SetActive(CurrentPhase == JetPhase.Active);
        }

        private void CacheVisualState()
        {
            if (warningVisual != null)
                _warningScale = warningVisual.transform.localScale;
        }

        private void OnTriggerStay(Collider other)
        {
            if (!IsActive)
                return;

            AntPlayerController player = other.GetComponentInParent<AntPlayerController>();
            if (player == null)
                return;

            if (pushStrength > 0f)
                player.AddExternalDisplacement(FlowDirection * (pushStrength * Time.fixedDeltaTime));

            if (damagesPlayer && _playersHit.Add(player) && GameSessionManager.Instance != null)
                GameSessionManager.Instance.RegisterPlayerDeath();
        }

        private void OnTriggerExit(Collider other)
        {
            AntPlayerController player = other.GetComponentInParent<AntPlayerController>();
            if (player != null)
                _playersHit.Remove(player);
        }
    }
}
