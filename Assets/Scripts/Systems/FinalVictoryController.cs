using GardenRun.UI;
using UnityEngine;

namespace GardenRun.Systems
{
    /// <summary>Runs the one-time end-of-adventure sequence using the existing session and HUD.</summary>
    [DisallowMultipleComponent]
    public sealed class FinalVictoryController : MonoBehaviour
    {
        [SerializeField] private GameHUD hud;
        [SerializeField] private string finalMessage =
            "¡MISIÓN COMPLETADA!\n\nHas conseguido recuperar el cubo de azúcar y llevarlo de regreso al hormiguero.\n\nGracias a tu esfuerzo, la colonia podrá disfrutar de su recompensa.\n\nFIN DE LA AVENTURA";

        private bool _started;

        public bool HasStarted => _started;

        public void Begin()
        {
            if (_started)
                return;

            GameSessionManager session = GameSessionManager.Instance;
            if (session == null)
                return;

            _started = true;
            session.CompleteLevel(string.Empty);
            if (hud == null)
                hud = FindAnyObjectByType<GameHUD>();
            if (hud != null)
                hud.ShowFinalVictory(finalMessage);
        }
    }
}
