using GardenRun.Radar;
using UnityEngine;

namespace GardenRun.UI
{
    /// <summary>Introduces pheromone signals and cover progressively during Level_02.</summary>
    [DisallowMultipleComponent]
    public sealed class Level02Tutorial : MonoBehaviour
    {
        [SerializeField] private GameHUD hud;
        [SerializeField] private PheromoneRadar radar;
        private int _step;

        private void Start()
        {
            if (hud == null)
                hud = FindAnyObjectByType<GameHUD>();
            if (radar == null)
                radar = FindAnyObjectByType<PheromoneRadar>();

            if (hud != null)
            {
                hud.SetObjective("Alcanza la salida del territorio enemigo.");
                hud.SetTutorialMessage("El radar muestra la dirección de las hormigas cercanas.");
            }
        }

        private void Update()
        {
            if (_step == 0 && radar != null && radar.VisibleSignalCount > 0)
            {
                _step = 1;
                if (hud != null)
                    hud.SetTutorialMessage("Acércate con cuidado: las señales más intensas indican proximidad.");
            }
            else if (_step == 1 && radar != null && radar.HasCloseSignal)
            {
                _step = 2;
                if (hud != null)
                    hud.SetTutorialMessage("Usa piedras y raíces para bloquear la visión enemiga.");
            }
        }
    }
}
