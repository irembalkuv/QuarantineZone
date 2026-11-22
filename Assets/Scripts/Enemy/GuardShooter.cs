using UnityEngine;
using UnityEngine.AI;

namespace QuarantineZone
{
    /// <summary>
    /// Armed security guard (Laboratory). Uses EnemyAI for patrol, hearing, health and death; when it is
    /// chasing and has a clear line of sight it stops, aims and shoots from a distance. The first time it
    /// spots the player it radios for help and nearby guards join in.
    /// </summary>
    [RequireComponent(typeof(EnemyAI))]
    public class GuardShooter : MonoBehaviour
    {
        public float shootRange = 18f;
        public float fireInterval = 1.7f;
        public float reactionTime = 1.4f;
        public float damage = 6f;
        [Range(0f, 1f)] public float hitChanceNear = 0.6f, hitChanceFar = 0.2f;
        public float helpRadius = 10f;
        public AudioClip shotClip, radioClip;
        public Light muzzleLight;
        public Transform eye;

        EnemyAI ai;
        NavMeshAgent agent;
        Animator anim;
        Transform player;
        PlayerHealth playerHealth;
        float nextShot, flashTimer;
        bool calledHelp, hadShot;

        void Awake()
        {
            ai = GetComponent<EnemyAI>();
            agent = GetComponent<NavMeshAgent>();
            anim = GetComponentInChildren<Animator>();
        }

        void Start()
        {
            var pc = FindAnyObjectByType<PlayerController>();
            if (pc) { player = pc.transform; playerHealth = pc.GetComponent<PlayerHealth>(); }
            if (muzzleLight) muzzleLight.enabled = false;
            nextShot = Time.time + 1f;
        }

        Vector3 EyePos { get { return eye ? eye.position : transform.position + Vector3.up * 1.6f; } }

        bool ClearShot(out float dist)
        {
            dist = 999f;
            if (player == null) return false;
            Vector3 target = player.position + Vector3.up * 1.2f;
            Vector3 dir = target - EyePos;
            dist = dir.magnitude;
            if (dist > shootRange) return false;
            RaycastHit hit;
            if (Physics.Raycast(EyePos, dir.normalized, out hit, dist + 0.5f, ~0, QueryTriggerInteraction.Ignore))
                return hit.transform == player || hit.transform.IsChildOf(player);
            return false;
        }

        void LateUpdate()
        {
            if (flashTimer > 0f) { flashTimer -= Time.deltaTime; if (flashTimer <= 0f && muzzleLight) muzzleLight.enabled = false; }
            if (ai == null || ai.State == EnemyState.Dead || player == null) { if (agent && agent.enabled && agent.isOnNavMesh) agent.isStopped = false; return; }
            if (playerHealth != null && playerHealth.IsDead) return;

            bool engaged = ai.State == EnemyState.Chase || ai.State == EnemyState.Attack;
            float dist;
            bool shot = engaged && ClearShot(out dist);
            if (!shot) { hadShot = false; if (agent.isOnNavMesh) agent.isStopped = false; return; }
            if (!hadShot) { hadShot = true; nextShot = Mathf.Max(nextShot, Time.time + reactionTime); }

            if (!calledHelp) CallForHelp();

            // hold position, face the player and fire
            if (agent.isOnNavMesh) { agent.isStopped = true; agent.velocity = Vector3.zero; }
            Vector3 flat = player.position - transform.position; flat.y = 0f;
            if (flat.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), 8f * Time.deltaTime);
            if (Time.time >= nextShot) Fire(Vector3.Distance(transform.position, player.position));
        }

        void Fire(float dist)
        {
            nextShot = Time.time + fireInterval * Random.Range(0.8f, 1.25f);
            if (anim) anim.SetTrigger("Attack");
            if (shotClip) AudioSource.PlayClipAtPoint(shotClip, EyePos, 1f);
            if (muzzleLight) { muzzleLight.enabled = true; flashTimer = 0.06f; }
            NoiseSystem.Emit(transform.position, 6f);
            float chance = Mathf.Lerp(hitChanceNear, hitChanceFar, Mathf.Clamp01(dist / shootRange));
            if (Random.value < chance && playerHealth != null) playerHealth.TakeDamage(damage);
        }

        void CallForHelp()
        {
            calledHelp = true;
            if (radioClip) AudioSource.PlayClipAtPoint(radioClip, EyePos, 0.9f);
            foreach (var g in FindObjectsByType<GuardShooter>())
                if (g != this && Vector3.Distance(g.transform.position, transform.position) < helpRadius)
                {
                    var e = g.GetComponent<EnemyAI>();
                    if (e) e.Alert(player.position);
                }
        }
    }
}
