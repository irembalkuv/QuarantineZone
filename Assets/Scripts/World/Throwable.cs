using UnityEngine;
using UnityEngine.SceneManagement;

namespace QuarantineZone
{
    /// <summary>A thrown bottle / can. On first impact it plays a sound and emits a noise enemies will investigate.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Throwable : MonoBehaviour
    {
        public AudioClip impactClip;
        public float noiseRadius = 16f;
        public bool breaksOnImpact = true;

        bool landed;

        void OnCollisionEnter(Collision c)
        {
            if (landed || c.relativeVelocity.magnitude < 2f) return;
            landed = true;
            if (impactClip != null) AudioSource.PlayClipAtPoint(impactClip, transform.position, 1f);
            NoiseSystem.Emit(transform.position, noiseRadius);
            if (breaksOnImpact) Destroy(gameObject);
            else Destroy(gameObject, 8f);
        }
    }
}
