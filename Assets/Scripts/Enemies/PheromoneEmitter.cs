using UnityEngine;

namespace GardenRun.Enemies
{
    /// <summary>Publishes the location and identity of one enemy to the pheromone radar.</summary>
    [DisallowMultipleComponent]
    public sealed class PheromoneEmitter : MonoBehaviour
    {
        [SerializeField] private PheromoneType type;
        [SerializeField, Range(0.1f, 1f)] private float strength = 1f;
        [SerializeField] private Color signalColor = Color.yellow;

        public PheromoneType Type => type;
        public float Strength => strength;
        public Color SignalColor => signalColor;

        public void Configure(PheromoneType signalType, Color color, float signalStrength = 1f)
        {
            type = signalType;
            signalColor = color;
            strength = Mathf.Clamp(signalStrength, 0.1f, 1f);
        }
    }
}
