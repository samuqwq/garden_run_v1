using UnityEngine;

namespace GardenRun.Enemies
{
    /// <summary>Alternate support tripods from distance travelled, independently of AI state.</summary>
    public sealed class PatrolGait : MonoBehaviour
    {
        private readonly Transform[] legs = new Transform[6];
        private readonly Quaternion[] rest = new Quaternion[6];
        private Vector3 previous;
        private float phase;
        private float amplitude;

        private void Awake()
        {
            previous = transform.position;
            for (int i = 0; i < legs.Length; i++)
            {
                string side = i % 2 == 0 ? "L" : "R";
                legs[i] = transform.Find($"Visuals/Leg_{side}_{i / 2 + 1}");
                if (legs[i]) rest[i] = legs[i].localRotation;
            }
        }

        private void LateUpdate()
        {
            Vector3 delta = transform.position - previous;
            previous = transform.position;
            delta.y = 0;
            float step = delta.magnitude;
            phase = Mathf.Repeat(phase + step * 6.4f, 2 * Mathf.PI);
            amplitude = Mathf.MoveTowards(amplitude, step > 0.0001f ? 1f : 0f, 12f * Time.deltaTime);
            for (int i = 0; i < legs.Length; i++)
            {
                if (!legs[i]) continue;
                float stride = phase + ((i + i / 2) % 2) * Mathf.PI;
                float side = i % 2 == 0 ? -1 : 1;
                legs[i].localRotation = Quaternion.Euler(
                    0, side * Mathf.Sin(stride) * 16f * amplitude,
                    side * Mathf.Max(0, Mathf.Cos(stride)) * 9f * amplitude) * rest[i];
            }
        }
    }
}
