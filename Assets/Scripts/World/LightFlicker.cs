using UnityEngine;
using UnityEngine.SceneManagement;

namespace QuarantineZone
{
    /// <summary>Makes a light flicker like a broken street lamp.</summary>
    public class LightFlicker : MonoBehaviour
    {
        public Light target;
        public Renderer emissiveRenderer;
        public float minOff = 0.05f, maxOff = 0.25f, minOn = 0.5f, maxOn = 4f;

        float timer; bool on = true; float baseIntensity;

        void Start()
        {
            if (target == null) target = GetComponent<Light>();
            if (target != null) baseIntensity = target.intensity;
        }

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            on = !on;
            timer = on ? Random.Range(minOn, maxOn) : Random.Range(minOff, maxOff);
            if (target != null) target.intensity = on ? baseIntensity : baseIntensity * 0.05f;
        }
    }
}
