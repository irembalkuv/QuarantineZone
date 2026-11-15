using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace QuarantineZone
{
    public enum WeaponType { Knife, Pistol }

    /// <summary>
    /// 1 = knife, 2 = pistol. Left mouse = attack, R = reload.
    /// Knife: silent; instant kill (silent takedown) when hitting an unaware enemy from behind.
    /// Pistol: raycast shot, 12-round magazine, very loud (alerts enemies).
    /// </summary>
    public class WeaponController : MonoBehaviour
    {
        [Header("References")]
        public Camera cam;
        public GameObject knifeModel;
        public GameObject pistolModel;
        public Light muzzleFlash;
        public AudioSource sfxSource;

        [Header("Audio")]
        public AudioClip pistolShot, pistolEmpty, pistolReload, knifeSwing, knifeHit;

        [Header("Pistol")]
        public int magazineSize = 12;
        public int ammoInMag = 12;
        public int reserveAmmo = 12;
        public float pistolDamage = 25f;
        public float pistolRange = 60f;
        public float fireRate = 0.3f;
        public float shotNoise = 30f;

        [Header("Knife")]
        public float knifeDamage = 25f;
        public float knifeRange = 1.9f;
        public float knifeRate = 0.6f;

        public WeaponType Current { get; private set; }
        public bool IsReloading { get; private set; }

        float nextAttack;
        static float blockUntil;
        /// <summary>Ignore attack clicks briefly (used after clicking a UI button such as Resume).</summary>
        public static void BlockInput(float seconds = 0.3f) { blockUntil = Time.unscaledTime + seconds; }
        Vector3 knifeRest, pistolRest;
        GameHUD hud;

        void Start()
        {
            hud = FindAnyObjectByType<GameHUD>();
            if (knifeModel) knifeRest = knifeModel.transform.localPosition;
            if (pistolModel) pistolRest = pistolModel.transform.localPosition;
            if (muzzleFlash) muzzleFlash.enabled = false;
            Select(WeaponType.Knife);   // stealth game: start with the silent knife
        }

        public void Select(WeaponType w)
        {
            if (IsReloading) return;
            Current = w;
            if (knifeModel) knifeModel.SetActive(w == WeaponType.Knife);
            if (pistolModel) pistolModel.SetActive(w == WeaponType.Pistol);
        }

        void Update()
        {
            var kb = Keyboard.current; var mouse = Mouse.current;
            if (kb == null || mouse == null || Time.timeScale == 0f) return;
            var pc = GetComponent<PlayerController>();
            if (pc != null && pc.InputLocked) return;

            if (kb.digit1Key.wasPressedThisFrame) Select(WeaponType.Knife);
            if (kb.digit2Key.wasPressedThisFrame) Select(WeaponType.Pistol);
            if (kb.rKey.wasPressedThisFrame && Current == WeaponType.Pistol) StartCoroutine(Reload());

            if (mouse.leftButton.wasPressedThisFrame && Time.time >= nextAttack && !IsReloading && Time.unscaledTime >= blockUntil)
            {
                if (Current == WeaponType.Pistol) FirePistol();
                else SwingKnife();
            }

            // simple weapon sway / recoil recovery
            if (pistolModel) pistolModel.transform.localPosition = Vector3.Lerp(pistolModel.transform.localPosition, pistolRest, Time.deltaTime * 12f);
            if (knifeModel) knifeModel.transform.localPosition = Vector3.Lerp(knifeModel.transform.localPosition, knifeRest, Time.deltaTime * 10f);
        }

        void FirePistol()
        {
            nextAttack = Time.time + fireRate;
            if (ammoInMag <= 0)
            {
                Play(pistolEmpty);
                if (reserveAmmo > 0) StartCoroutine(Reload());
                return;
            }
            ammoInMag--;
            Play(pistolShot);
            NoiseSystem.Emit(transform.position, shotNoise);
            if (pistolModel) pistolModel.transform.localPosition = pistolRest + new Vector3(0f, 0.02f, -0.06f);
            if (muzzleFlash) StartCoroutine(Flash());

            RaycastHit hit;
            if (Physics.Raycast(cam.transform.position, cam.transform.forward, out hit, pistolRange, ~0, QueryTriggerInteraction.Ignore))
            {
                var enemy = hit.collider.GetComponentInParent<EnemyAI>();
                if (enemy != null) enemy.TakeDamage(pistolDamage, transform.position);
            }
        }

        void SwingKnife()
        {
            nextAttack = Time.time + knifeRate;
            Play(knifeSwing);
            if (knifeModel) knifeModel.transform.localPosition = knifeRest + new Vector3(-0.08f, 0.02f, 0.18f);

            RaycastHit hit;
            if (Physics.SphereCast(cam.transform.position, 0.25f, cam.transform.forward, out hit, knifeRange, ~0, QueryTriggerInteraction.Ignore))
            {
                var enemy = hit.collider.GetComponentInParent<EnemyAI>();
                if (enemy == null) return;
                Play(knifeHit);
                bool fromBehind = Vector3.Dot(enemy.transform.forward, (enemy.transform.position - transform.position).normalized) > 0.3f;
                if (fromBehind && !enemy.IsAlerted && enemy.canBeTakenDown)
                {
                    enemy.SilentTakedown();
                    if (hud) hud.ShowMessage("Silent takedown");
                }
                else enemy.TakeDamage(knifeDamage, transform.position);
            }
        }

        IEnumerator Reload()
        {
            if (IsReloading || ammoInMag >= magazineSize || reserveAmmo <= 0) yield break;
            IsReloading = true;
            Play(pistolReload);
            yield return new WaitForSeconds(1.3f);
            int need = magazineSize - ammoInMag;
            int take = Mathf.Min(need, reserveAmmo);
            ammoInMag += take; reserveAmmo -= take;
            IsReloading = false;
        }

        IEnumerator Flash()
        {
            muzzleFlash.enabled = true;
            yield return new WaitForSeconds(0.05f);
            muzzleFlash.enabled = false;
        }

        void Play(AudioClip c)
        {
            if (sfxSource != null && c != null) sfxSource.PlayOneShot(c);
        }

        public void AddAmmo(int amount) { reserveAmmo += amount; }
    }
}
