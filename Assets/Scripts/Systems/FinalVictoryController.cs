using GardenRun.UI;
using UnityEngine;

namespace GardenRun.Systems
{
    /// <summary>Runs the one-time end-of-adventure sequence using the existing session and HUD.</summary>
    [DisallowMultipleComponent]
    public sealed class FinalVictoryController : MonoBehaviour
    {
        [SerializeField] private GameHUD hud;
        [SerializeField] private string finalMessage = "¡Azúcar entregada a la reina!";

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
