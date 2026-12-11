using GardenRun.Enemies;
using UnityEngine;
using UnityEngine.UI;

namespace GardenRun.UI
{
    /// <summary>Shows a short warning when an enemy has line-of-sight to the player.</summary>
    [DisallowMultipleComponent]
    public sealed class EnemyAlertHUD : MonoBehaviour
    {
        [SerializeField] private Text alertText;
        [SerializeField, Min(0.05f)] private float refreshInterval = 0.12f;
        private float _nextRefresh;

        public void Configure(Text text) => alertText = text;

        private void Update()
        {
            if (alertText == null || Time.unscaledTime < _nextRefresh)
                return;

            _nextRefresh = Time.unscaledTime + refreshInterval;
            EnemyPerception[] enemies = FindObjectsByType<EnemyPerception>();
            bool visible = false;
            bool alerted = false;
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i] == null)
                    continue;

                visible |= enemies[i].IsPlayerVisible;
                alerted |= enemies[i].IsAlerted;
            }

            alertText.text = visible
                ? "¡TE HAN DETECTADO! Busca cobertura."
                : alerted ? "Alerta cercana: rompe la línea de visión." : string.Empty;
            alertText.color = visible
                ? new Color(1f, 0.28f, 0.2f, 1f)
                : new Color(1f, 0.72f, 0.25f, 1f);
        }
    }
}
