using UnityEngine;

namespace HollowExchange.Lighting
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Light))]
    public sealed class CandlelightFlicker : MonoBehaviour
    {
        [SerializeField, Range(0f, 0.5f)] private float strength = 0.20f;
        [SerializeField, Min(0.1f)] private float speed = 3.2f;

        private Light source;
        private float steadyIntensity;
        private float phase;

        private void OnEnable()
        {
            source = GetComponent<Light>();
            steadyIntensity = source.intensity;
            unchecked
            {
                uint instanceHash = (uint)GetInstanceID() * 2654435761u;
                phase = (instanceHash & 0xffffu) / 1024f;
            }
        }

        private void LateUpdate()
        {
            if (source == null || !source.enabled)
                return;

            float time = Time.time * speed;
            float slow = Mathf.PerlinNoise(phase, time * 0.62f) * 2f - 1f;
            float fast = Mathf.PerlinNoise(phase + 17f, time * 2.75f) * 2f - 1f;
            source.intensity = steadyIntensity * (1f + strength * (slow * 0.72f + fast * 0.28f));
        }

        private void OnDisable()
        {
            if (source != null)
                source.intensity = steadyIntensity;
        }
    }
}
