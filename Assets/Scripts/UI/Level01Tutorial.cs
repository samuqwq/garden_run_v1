using GardenRun.Player;
using GardenRun.Systems;
using UnityEngine;

namespace GardenRun.UI
{
    /// <summary>Progressively reveals the movement controls used in the first level.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AntInputReader))]
    public sealed class Level01Tutorial : MonoBehaviour
    {
        private AntInputReader _input;
        private SugarCarrier _carrier;
        private GameHUD _hud;
        private int _step;
        private bool _wasCarryingSugar;

        private void Start()
        {
            _input = GetComponent<AntInputReader>();
            _carrier = GetComponent<SugarCarrier>();
            _hud = FindAnyObjectByType<GameHUD>();
            if (_hud != null)
            {
                _hud.SetObjective("Sigue la senda, cruza las plataformas y busca el cubo de azúcar.");
                _hud.SetTutorialMessage("WASD: moverse  ·  Ratón: controlar la cámara");
            }
        }

        private void Update()
        {
            if (_input == null || _hud == null ||
                (GameSessionManager.Instance != null && GameSessionManager.Instance.IsLevelCompleted))
                return;

            if (_step == 0 && _input.MoveValue.sqrMagnitude > 0.02f)
            {
                _step = 1;
                _hud.SetTutorialMessage("Mayús izquierda: correr");
            }
            else if (_step == 1 && _input.SprintHeld && _input.MoveValue.sqrMagnitude > 0.02f)
            {
                _step = 2;
                _hud.SetTutorialMessage("Espacio: saltar");
            }
            else if (_step == 2 && _input.JumpPressedThisFrame)
            {
                _step = 3;
                _hud.SetTutorialMessage(string.Empty);
            }

            bool carrying = _carrier != null && _carrier.IsCarryingSugar;
            if (carrying != _wasCarryingSugar)
            {
                _wasCarryingSugar = carrying;
                _hud.SetObjective(carrying
                    ? "Regresa con el azúcar hasta la entrada del hormiguero."
                    : "Sigue la senda, cruza las plataformas y busca el cubo de azúcar.");
            }
        }
    }
}
