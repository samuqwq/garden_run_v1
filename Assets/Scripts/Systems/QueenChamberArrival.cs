using GardenRun.Player;
using UnityEngine;

namespace GardenRun.Systems
{
    /// <summary>Updates the objective when the player enters the queen's main chamber.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class QueenChamberArrival : MonoBehaviour
    {
        [SerializeField] private AnthillLevelGuide guide;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<AntPlayerController>() != null && guide != null)
                guide.NotifyQueenChamberReached();
        }
    }
}
