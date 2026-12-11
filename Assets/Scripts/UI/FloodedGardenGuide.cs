using System.Collections;
using GardenRun.UI;
using UnityEngine;

namespace GardenRun.UI
{
    /// <summary>Sets the flooded garden level's HUD and one brief opening instruction.</summary>
    [DisallowMultipleComponent]
    public sealed class FloodedGardenGuide : MonoBehaviour
    {
        [SerializeField] private GameHUD hud;
        [SerializeField, Min(0f)] private float openingMessageDuration = 6f;

        private void Start()
        {
            if (hud == null)
                hud = FindAnyObjectByType<GameHUD>();
            if (hud == null)
                return;

            hud.SetLevelName("El jardín inundado");
            hud.SetObjective("Encuentra un camino seguro hasta la salida.");
            hud.SetTutorialMessage("El sistema de riego está inundando el jardín. Busca un camino seguro.");
            StartCoroutine(ClearOpeningMessage());
        }

        private IEnumerator ClearOpeningMessage()
        {
            yield return new WaitForSecondsRealtime(openingMessageDuration);
            if (hud != null)
                hud.SetTutorialMessage(string.Empty);
        }
    }
}
