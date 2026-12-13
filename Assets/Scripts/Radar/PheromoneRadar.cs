using System.Collections.Generic;
using GardenRun.Enemies;
using GardenRun.Player;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GardenRun.Radar
{
    /// <summary>Small, Level_02-only radar showing direction and relative distance to enemies.</summary>
    [DisallowMultipleComponent]
    public sealed class PheromoneRadar : MonoBehaviour
    {
        [SerializeField] private RectTransform radarArea;
        [SerializeField] private Image signalTemplate;
        [SerializeField] private float detectionRadius = 22f;
        [SerializeField, Min(0.05f)] private float refreshInterval = 0.12f;

        private readonly Dictionary<PheromoneEmitter, Image> _markers =
            new Dictionary<PheromoneEmitter, Image>();
        private readonly List<PheromoneEmitter> _emitters = new List<PheromoneEmitter>();
        private AntPlayerController _player;
        private float _nextRefresh;

        public int VisibleSignalCount { get; private set; }
        public bool HasCloseSignal { get; private set; }
        public float DetectionRadius => detectionRadius;

        public void Configure(RectTransform area, Image template, float radius)
        {
            radarArea = area;
            signalTemplate = template;
            detectionRadius = Mathf.Max(1f, radius);
        }

        private void Start()
        {
            if (SceneManager.GetActiveScene().name != "Level_02")
            {
                gameObject.SetActive(false);
                return;
            }

            _player = FindAnyObjectByType<AntPlayerController>();
            if (signalTemplate != null)
                signalTemplate.gameObject.SetActive(false);
            RefreshSignals();
        }

        private void Update()
        {
            if (_player == null)
            {
                _player = FindAnyObjectByType<AntPlayerController>();
                if (_player == null)
                    return;
            }

            if (Time.unscaledTime >= _nextRefresh)
            {
                _nextRefresh = Time.unscaledTime + refreshInterval;
                RefreshSignals();
            }

            UpdateMarkers();
        }

        private void RefreshSignals()
        {
            _emitters.Clear();
            _emitters.AddRange(FindObjectsByType<PheromoneEmitter>());

            if (signalTemplate == null || radarArea == null)
                return;

            for (int i = 0; i < _emitters.Count; i++)
            {
                PheromoneEmitter emitter = _emitters[i];
                if (emitter == null)
                    continue;

                if (_markers.ContainsKey(emitter))
                    continue;

                Image marker = Instantiate(signalTemplate, radarArea, false);
                marker.name = $"Signal_{emitter.Type}_{emitter.name}";
                marker.gameObject.SetActive(true);
                marker.color = emitter.SignalColor;
                marker.rectTransform.sizeDelta = new Vector2(12f, 12f);
                _markers.Add(emitter, marker);
            }

            List<PheromoneEmitter> stale = null;
            foreach (KeyValuePair<PheromoneEmitter, Image> pair in _markers)
            {
                if (pair.Key != null && _emitters.Contains(pair.Key))
                    continue;

                if (stale == null)
                    stale = new List<PheromoneEmitter>();
                stale.Add(pair.Key);
            }

            if (stale == null)
                return;

            for (int i = 0; i < stale.Count; i++)
            {
                Image marker = _markers[stale[i]];
                if (marker != null)
                    Destroy(marker.gameObject);
                _markers.Remove(stale[i]);
            }
        }

        private void UpdateMarkers()
        {
            VisibleSignalCount = 0;
            HasCloseSignal = false;
            if (_player == null || radarArea == null)
                return;

            // Reserve the bottom two lines for the legend, including the marker radius.
            float maxRadius = Mathf.Max(1f, Mathf.Min(radarArea.rect.width, radarArea.rect.height) * .5f - 56f);
            for (int i = 0; i < _emitters.Count; i++)
            {
                PheromoneEmitter emitter = _emitters[i];
                if (emitter == null || !_markers.TryGetValue(emitter, out Image marker) || marker == null)
                    continue;

                Vector3 offset = emitter.transform.position - _player.transform.position;
                float distance = offset.magnitude;
                bool inRange = distance <= detectionRadius;
                marker.gameObject.SetActive(inRange);
                if (!inRange)
                    continue;

                VisibleSignalCount++;
                float proximity = 1f - Mathf.Clamp01(distance / detectionRadius);
                if (proximity >= 0.68f)
                    HasCloseSignal = true;

                Vector3 local = _player.transform.InverseTransformDirection(offset);
                Vector2 direction = new Vector2(local.x, local.z).normalized;
                RectTransform markerTransform = marker.rectTransform;
                markerTransform.anchoredPosition = direction * (maxRadius * (1f - proximity));
                float size = Mathf.Lerp(9f, 16f, proximity) * emitter.Strength;
                markerTransform.sizeDelta = new Vector2(size, size);
                Color color = emitter.SignalColor;
                color.a = Mathf.Lerp(0.35f, 1f, proximity) * emitter.Strength;
                marker.color = color;
            }
        }
    }
}
