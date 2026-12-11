using System.Collections;
using GardenRun.UI;
using UnityEngine;

namespace GardenRun.UI
{
    /// <summary>Sets the creek level's HUD labels and briefly introduces the stone crossing.</summary>
    [DisallowMultipleComponent]
    public sealed class RiverLevelGuide : MonoBehaviour
    {
        [SerializeField] private GameHUD hud;
        [SerializeField, Min(0f)] private float introDuration = 5f;

        private void Start()
        {
            if (hud == null)
                hud = FindAnyObjectByType<GameHUD>();
            if (hud == null)
                return;

            hud.SetLevelName("El cruce del arroyo");
            hud.SetObjective("Alcanza la otra orilla del arroyo.");
            hud.SetTutorialMessage("Salta sobre las piedras para cruzar.");
            StartCoroutine(ClearIntroMessage());
        }

        private IEnumerator ClearIntroMessage()
        {
            yield return new WaitForSecondsRealtime(introDuration);
            if (hud != null)
                hud.SetTutorialMessage(string.Empty);
        }
    }
}
