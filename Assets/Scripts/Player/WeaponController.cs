using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace QuarantineZone
{
    public enum WeaponType { Knife, Pistol, Shotgun }

    /// <summary>
    /// 1 = knife, 2 = pistol, 3 = shotgun (once found). Left mouse = attack, R = reload.
    /// Knife: silent; instant kill (silent takedown) when hitting an unaware enemy from behind.
    /// Pistol: raycast shot, 12-round magazine, very loud (alerts enemies).
    /// Shotgun: 8 pellets in a cone, devastating up close, 6 shells, reloads shell by shell, the loudest weapon.
    /// </summary>
    public class WeaponController : MonoBehaviour
    {
        [Header("References")]
        public Camera cam;
        public GameObject knifeModel;
        public GameObject pistolModel;
        public GameObject shotgunModel;
        public Light muzzleFlash;
        public AudioSource sfxSource;

        [Header("Audio")]
        public AudioClip pistolShot, pistolEmpty, pistolReload, knifeSwing, knifeHit;
        public AudioClip shotgunShot, shotgunPump;

        [Header("Pistol")]
        public int magazineSize = 12;
        public int ammoInMag = 12;
        public int reserveAmmo = 12;
        public float pistolDamage = 25f;
        public float pistolRange = 60f;
        public float fireRate = 0.3f;
        public float shotNoise = 30f;

        [Header("Shotgun")]
        public bool hasShotgun;
        public int shellCapacity = 6;
        public int shellsInGun;
        public int reserveShells;
        public int pellets = 8;
        public float pelletDamage = 14f;
        public float spreadAngle = 6f;
        public float shotgunRange = 25f;
        public float shotgunRate = 1.0f;
        public float shotgunNoise = 38f;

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
        Vector3 knifeRest, pistolRest, shotgunRest;
        GameHUD hud;

        void Start()
        {
            hud = FindAnyObjectByType<GameHUD>();
            if (knifeModel) knifeRest = knifeModel.transform.localPosition;
            if (pistolModel) pistolRest = pistolModel.transform.localPosition;
            if (shotgunModel) shotgunRest = shotgunModel.transform.localPosition;
            if (muzzleFlash) muzzleFlash.enabled = false;
            Select(WeaponType.Knife);   // stealth game: start with the silent knife
        }

        public void Select(WeaponType w)
        {
            if (IsReloading) return;
            if (w == WeaponType.Shotgun && !hasShotgun) return;
            Current = w;
            if (knifeModel) knifeModel.SetActive(w == WeaponType.Knife);
            if (pistolModel) pistolModel.SetActive(w == WeaponType.Pistol);
            if (shotgunModel) shotgunModel.SetActive(w == WeaponType.Shotgun);
        }

        void Update()
        {
            var kb = Keyboard.current; var mouse = Mouse.current;
            if (kb == null || mouse == null || Time.timeScale == 0f) return;
            var pc = GetComponent<PlayerController>();
            if (pc != null && pc.InputLocked) return;

            if (kb.digit1Key.wasPressedThisFrame) Select(WeaponType.Knife);
            if (kb.digit2Key.wasPressedThisFrame) Select(WeaponType.Pistol);
            if (kb.digit3Key.wasPressedThisFrame) Select(WeaponType.Shotgun);
            if (kb.rKey.wasPressedThisFrame && Current == WeaponType.Pistol) StartCoroutine(Reload());
            if (kb.rKey.wasPressedThisFrame && Current == WeaponType.Shotgun) StartCoroutine(ReloadShotgun());

            if (mouse.leftButton.wasPressedThisFrame && Time.time >= nextAttack && !IsReloading && Time.unscaledTime >= blockUntil)
            {
                if (Current == WeaponType.Pistol) FirePistol();
                else if (Current == WeaponType.Shotgun) FireShotgun();
                else SwingKnife();
            }

            // simple weapon sway / recoil recovery
            if (pistolModel) pistolModel.transform.localPosition = Vector3.Lerp(pistolModel.transform.localPosition, pistolRest, Time.deltaTime * 12f);
            if (knifeModel) knifeModel.transform.localPosition = Vector3.Lerp(knifeModel.transform.localPosition, knifeRest, Time.deltaTime * 10f);
            if (shotgunModel) shotgunModel.transform.localPosition = Vector3.Lerp(shotgunModel.transform.localPosition, shotgunRest, Time.deltaTime * 8f);
        }

        void FireShotgun()
        {
            nextAttack = Time.time + shotgunRate;
            if (shellsInGun <= 0)
            {
                Play(pistolEmpty);
                if (reserveShells > 0) StartCoroutine(ReloadShotgun());
                return;
            }
            shellsInGun--;
            Play(shotgunShot);
            NoiseSystem.Emit(transform.position, shotgunNoise);
            if (shotgunModel) shotgunModel.transform.localPosition = shotgunRest + new Vector3(0f, 0.04f, -0.14f);
            if (muzzleFlash) StartCoroutine(Flash());

            // every pellet is its own ray; damage is added up per enemy so each enemy reacts once
            var hits = new System.Collections.Generic.Dictionary<EnemyAI, float>();
            for (int i = 0; i < pellets; i++)
            {
                Vector2 r = Random.insideUnitCircle * Mathf.Tan(spreadAngle * Mathf.Deg2Rad);
                Vector3 dir = (cam.transform.forward + cam.transform.right * r.x + cam.transform.up * r.y).normalized;
                RaycastHit hit;
                if (!Physics.Raycast(cam.transform.position, dir, out hit, shotgunRange, ~0, QueryTriggerInteraction.Ignore)) continue;
                var enemy = hit.collider.GetComponentInParent<EnemyAI>();
                if (enemy == null) continue;
                float falloff = Mathf.Lerp(1f, 0.35f, hit.distance / shotgunRange);
                hits[enemy] = (hits.ContainsKey(enemy) ? hits[enemy] : 0f) + pelletDamage * falloff;
            }
            foreach (var kv in hits) kv.Key.TakeDamage(kv.Value, transform.position);
            StartCoroutine(Pump());
        }

        IEnumerator Pump()
        {
            yield return new WaitForSeconds(0.4f);
            Play(shotgunPump);
        }

        IEnumerator ReloadShotgun()
        {
            if (IsReloading || shellsInGun >= shellCapacity || reserveShells <= 0) yield break;
            IsReloading = true;
            while (shellsInGun < shellCapacity && reserveShells > 0)
            {
                yield return new WaitForSeconds(0.45f);
                shellsInGun++; reserveShells--;
                if (shotgunModel) shotgunModel.transform.localPosition = shotgunRest + new Vector3(0f, -0.03f, 0f);
                var mouse = Mouse.current;
                if (mouse != null && mouse.leftButton.isPressed && shellsInGun > 0) break;   // fire interrupts the reload
            }
            Play(shotgunPump);
            yield return new WaitForSeconds(0.3f);
            IsReloading = false;
        }

        /// <summary>Picking up the shotgun: equips it with some shells loaded.</summary>
        public void GiveShotgun(int shells)
        {
            bool first = !hasShotgun;
            hasShotgun = true;
            int load = Mathf.Min(shells, shellCapacity - shellsInGun);
            shellsInGun += load; reserveShells += shells - load;
            if (first) { IsReloading = false; Select(WeaponType.Shotgun); }
            Play(shotgunPump);
        }

        public void AddShells(int amount) { reserveShells += amount; }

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
