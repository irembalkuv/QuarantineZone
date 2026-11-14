using UnityEngine;
using UnityEngine.InputSystem;

namespace QuarantineZone
{
    /// <summary>G throws a bottle or can. Where it lands it makes a noise that pulls enemies away (distraction).</summary>
    public class ThrowController : MonoBehaviour
    {
        public Camera cam;
        public GameObject bottlePrefab;
        public GameObject canPrefab;
        public float throwForce = 14f;
        public AudioSource sfxSource;
        public AudioClip throwClip;

        PlayerInventory inventory;
        GameHUD hud;

        void Start()
        {
            inventory = GetComponent<PlayerInventory>();
            hud = FindAnyObjectByType<GameHUD>();
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || Time.timeScale == 0f) return;
            if (!kb.gKey.wasPressedThisFrame) return;

            bool isBottle;
            if (!inventory.TakeThrowable(out isBottle)) { if (hud) hud.ShowMessage("Nothing to throw"); return; }
            GameObject prefab = isBottle ? bottlePrefab : canPrefab;
            if (prefab == null) return;

            Vector3 pos = cam.transform.position + cam.transform.forward * 0.6f;
            GameObject go = Instantiate(prefab, pos, Random.rotation);
            var rb = go.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = (cam.transform.forward + Vector3.up * 0.25f).normalized * throwForce;
                rb.angularVelocity = Random.insideUnitSphere * 8f;
            }
            if (sfxSource && throwClip) sfxSource.PlayOneShot(throwClip);
        }
    }
}
