using UnityEngine;
using UnityEngine.InputSystem;

namespace QuarantineZone
{
    /// <summary>F toggles the flashlight. It runs on a battery that drains while on and is refilled by battery pickups.</summary>
    public class Flashlight : MonoBehaviour
    {
        public Light spot;
        public AudioSource sfxSource;
        public AudioClip clickClip;
        public float maxBattery = 100f;
        public float drainPerSecond = 0.8f;
        public float baseIntensity = 18f;

        public float Battery { get; private set; }
        public bool IsOn { get { return spot != null && spot.enabled; } }

        float flickerTimer;

        void Awake()
        {
            Battery = maxBattery;
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.fKey.wasPressedThisFrame && Time.timeScale > 0f)
            {
                if (spot.enabled || Battery > 0f)
                {
                    spot.enabled = !spot.enabled;
                    if (sfxSource != null && clickClip != null) sfxSource.PlayOneShot(clickClip);
                }
            }
            if (!spot.enabled) return;

            Battery = Mathf.Max(0f, Battery - drainPerSecond * Time.deltaTime);
            if (Battery <= 0f) { spot.enabled = false; return; }

            // weak battery: dim and flicker
            float k = Mathf.Clamp01(Battery / 25f);
            float intensity = baseIntensity * Mathf.Lerp(0.35f, 1f, k);
            if (Battery < 15f)
            {
                flickerTimer -= Time.deltaTime;
                if (flickerTimer <= 0f)
                {
                    flickerTimer = Random.Range(0.05f, 0.6f);
                    intensity *= Random.value < 0.3f ? 0.1f : 1f;
                }
            }
            spot.intensity = intensity;
        }

        public bool Recharge(float amount)
        {
            if (Battery >= maxBattery) return false;
            Battery = Mathf.Min(maxBattery, Battery + amount);
            return true;
        }
    }
}
