using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace QuarantineZone
{
    public enum EnemyState { Patrol, Investigate, Chase, Attack, Search, Dead }

    /// <summary>
    /// Enemy state machine from the GDD: Patrol -> Investigate (noise) -> Chase (sees player) -> Attack -> Search.
    /// Enemy types (normal / fast / strong) only differ in the numbers below.
    /// Requires a NavMeshAgent and an Animator with: float "Speed", triggers "Attack" and "Hit", bool "Dead".
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class EnemyAI : MonoBehaviour
    {
        [Header("Stats")]
        public string enemyName = "Normal enemy";
        public float maxHealth = 50f;
        public float walkSpeed = 1.1f;
        public float chaseSpeed = 3.0f;
        public float sightRange = 14f;
        public float sightAngle = 110f;
        public float hearingMultiplier = 1f;
        public float attackRange = 1.7f;
        public float attackDamage = 15f;
        public float attackCooldown = 1.4f;
        public bool canBeTakenDown = true;
        public bool ignoresSmallNoises;

        [Header("Patrol")]
        public Transform[] waypoints;
        public float waitAtWaypoint = 2.5f;
        public bool idleIfNoWaypoints = true;

        [Header("Audio")]
        public AudioSource voice;
        public AudioClip[] idleGrowls;
        public AudioClip alertClip, attackClip, hurtClip, deathClip;

        public EnemyState State { get; private set; }
        public bool IsAlerted { get { return State == EnemyState.Chase || State == EnemyState.Attack || State == EnemyState.Search || State == EnemyState.Investigate; } }
        public float Health { get; private set; }

        NavMeshAgent agent;
        Animator anim;
        Transform player;
        PlayerHealth playerHealth;
        PlayerController playerController;
        Flashlight playerLight;
        int wpIndex;
        float waitTimer, stateTimer, lastAttack, growlTimer;
        Vector3 lastKnownPos, homePos;
        Quaternion homeRot;

        static readonly int SpeedHash = Animator.StringToHash("Speed");
        static readonly int AttackHash = Animator.StringToHash("Attack");
        static readonly int HitHash = Animator.StringToHash("Hit");
        static readonly int DeadHash = Animator.StringToHash("Dead");

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            anim = GetComponentInChildren<Animator>();
            Health = maxHealth;
            homePos = transform.position; homeRot = transform.rotation;
            growlTimer = Random.Range(3f, 10f);
        }

        void OnEnable() { NoiseSystem.OnNoise += HearNoise; }
        void OnDisable() { NoiseSystem.OnNoise -= HearNoise; }

        void Start()
        {
            var p = FindAnyObjectByType<PlayerController>();
            if (p != null)
            {
                player = p.transform; playerController = p;
                playerHealth = p.GetComponent<PlayerHealth>();
                playerLight = p.GetComponentInChildren<Flashlight>();
            }
            SetState(EnemyState.Patrol);
        }

        void SetState(EnemyState s)
        {
            if (State == EnemyState.Dead) return;
            bool becameAlert = !IsAlerted && (s == EnemyState.Chase);
            State = s; stateTimer = 0f;
            switch (s)
            {
                case EnemyState.Patrol: agent.speed = walkSpeed; GoToNextWaypoint(); break;
                case EnemyState.Investigate: agent.speed = walkSpeed * 1.3f; agent.SetDestination(lastKnownPos); break;
                case EnemyState.Chase: agent.speed = chaseSpeed; break;
                case EnemyState.Search: agent.speed = walkSpeed; break;
            }
            if (becameAlert)
            {
                PlayVoice(alertClip);
                MusicManager.ReportChase(this, true);
            }
            if (s == EnemyState.Patrol || s == EnemyState.Dead) MusicManager.ReportChase(this, false);
        }

        void Update()
        {
            if (State == EnemyState.Dead || player == null) return;
            stateTimer += Time.deltaTime;
            if (anim) anim.SetFloat(SpeedHash, agent.velocity.magnitude);

            bool sees = CanSeePlayer();
            if (sees) lastKnownPos = player.position;
            if (playerHealth != null && playerHealth.IsDead) { if (State != EnemyState.Patrol) SetState(EnemyState.Patrol); }

            switch (State)
            {
                case EnemyState.Patrol:
                    if (sees) { SetState(EnemyState.Chase); break; }
                    PatrolUpdate();
                    Growl();
                    break;

                case EnemyState.Investigate:
                    if (sees) { SetState(EnemyState.Chase); break; }
                    if (!agent.pathPending && agent.remainingDistance < 1.2f)
                    {
                        waitTimer += Time.deltaTime;
                        transform.Rotate(0f, 60f * Time.deltaTime, 0f); // look around
                        if (waitTimer > 3f) { waitTimer = 0f; SetState(EnemyState.Search); }
                    }
                    break;

                case EnemyState.Chase:
                    agent.SetDestination(lastKnownPos);
                    float d = Vector3.Distance(transform.position, player.position);
                    if (sees && d <= attackRange) { SetState(EnemyState.Attack); break; }
                    if (!sees && !agent.pathPending && agent.remainingDistance < 1f) SetState(EnemyState.Search);
                    break;

                case EnemyState.Attack:
                    agent.ResetPath();
                    FacePlayer();
                    float dist = Vector3.Distance(transform.position, player.position);
                    if (dist > attackRange + 0.4f) { SetState(EnemyState.Chase); break; }
                    if (Time.time - lastAttack > attackCooldown) StartCoroutine(DoAttack());
                    break;

                case EnemyState.Search:
                    if (sees) { SetState(EnemyState.Chase); break; }
                    if (!agent.pathPending && agent.remainingDistance < 1f)
                    {
                        Vector3 rnd = lastKnownPos + new Vector3(Random.Range(-5f, 5f), 0f, Random.Range(-5f, 5f));
                        NavMeshHit hit;
                        if (NavMesh.SamplePosition(rnd, out hit, 3f, NavMesh.AllAreas)) agent.SetDestination(hit.position);
                    }
                    if (stateTimer > 8f) SetState(EnemyState.Patrol);
                    break;
            }
        }

        void PatrolUpdate()
        {
            if (waypoints == null || waypoints.Length == 0)
            {
                if (idleIfNoWaypoints && Vector3.Distance(transform.position, homePos) > 1f) agent.SetDestination(homePos);
                else if (idleIfNoWaypoints && agent.velocity.sqrMagnitude < 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, homeRot, Time.deltaTime * 2f);
                return;
            }
            if (!agent.pathPending && agent.remainingDistance < 0.6f)
            {
                waitTimer += Time.deltaTime;
                if (waitTimer >= waitAtWaypoint) { waitTimer = 0f; GoToNextWaypoint(); }
            }
        }

        void GoToNextWaypoint()
        {
            if (waypoints == null || waypoints.Length == 0) return;
            agent.SetDestination(waypoints[wpIndex].position);
            wpIndex = (wpIndex + 1) % waypoints.Length;
        }

        bool CanSeePlayer()
        {
            Vector3 eye = transform.position + Vector3.up * 1.6f;
            Vector3 target = player.position + Vector3.up * (playerController != null && playerController.IsCrouching ? 0.8f : 1.4f);
            Vector3 dir = target - eye;
            float range = sightRange;
            if (playerController != null && playerController.IsCrouching) range *= 0.5f;   // crouching = harder to see
            if (playerLight != null && playerLight.IsOn) range *= 1.35f;                       // flashlight gives you away
            if (dir.magnitude > range) return false;
            if (IsAlerted && dir.magnitude < 3f) return true;                                   // very close + alert: always notice
            if (Vector3.Angle(transform.forward, dir) > sightAngle * 0.5f) return false;
            RaycastHit hit;
            if (Physics.Raycast(eye, dir.normalized, out hit, dir.magnitude, ~0, QueryTriggerInteraction.Ignore))
                return hit.collider.GetComponentInParent<PlayerController>() != null;
            return true;
        }

        void HearNoise(Vector3 pos, float radius)
        {
            if (State == EnemyState.Dead || State == EnemyState.Chase || State == EnemyState.Attack) return;
            if (ignoresSmallNoises && radius < 15f) return;
            if (Vector3.Distance(transform.position, pos) > radius * hearingMultiplier) return;
            lastKnownPos = pos;
            if (State != EnemyState.Investigate) PlayVoice(alertClip);
            SetState(EnemyState.Investigate);
        }

        IEnumerator DoAttack()
        {
            lastAttack = Time.time;
            if (anim) anim.SetTrigger(AttackHash);
            PlayVoice(attackClip);
            yield return new WaitForSeconds(0.45f);
            if (State == EnemyState.Dead || player == null) yield break;
            if (Vector3.Distance(transform.position, player.position) <= attackRange + 0.5f && playerHealth != null)
                playerHealth.TakeDamage(attackDamage);
        }

        void FacePlayer()
        {
            Vector3 d = player.position - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 8f);
        }

        void Growl()
        {
            growlTimer -= Time.deltaTime;
            if (growlTimer > 0f) return;
            growlTimer = Random.Range(6f, 14f);
            if (idleGrowls != null && idleGrowls.Length > 0) PlayVoice(idleGrowls[Random.Range(0, idleGrowls.Length)]);
        }

        public void TakeDamage(float amount, Vector3 from)
        {
            if (State == EnemyState.Dead) return;
            Health -= amount;
            if (Health <= 0f) { Die(); return; }
            if (anim) anim.SetTrigger(HitHash);
            PlayVoice(hurtClip);
            lastKnownPos = from;
            SetState(EnemyState.Chase);
        }

        /// <summary>Makes the enemy rush to a position (used by scripted scare moments).</summary>
        public void Alert(Vector3 pos)
        {
            if (State == EnemyState.Dead) return;
            lastKnownPos = pos;
            PlayVoice(alertClip);
            SetState(EnemyState.Chase);
        }

        public void SilentTakedown()
        {
            Health = 0f;
            Die(true);
        }

        void Die(bool silent = false)
        {
            if (State == EnemyState.Dead) return;
            MusicManager.ReportChase(this, false);
            State = EnemyState.Dead;
            agent.isStopped = true; agent.enabled = false;
            if (anim) { anim.SetBool(DeadHash, true); anim.SetFloat(SpeedHash, 0f); }
            if (!silent) PlayVoice(deathClip);
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            enabled = false;
        }

        void PlayVoice(AudioClip c)
        {
            if (voice != null && c != null) voice.PlayOneShot(c);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(transform.position, sightRange);
            Gizmos.color = Color.red; Gizmos.DrawWireSphere(transform.position, attackRange);
        }
    }
}
