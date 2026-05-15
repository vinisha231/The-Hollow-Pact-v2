using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using HollowPact.Core;
using HollowPact.Audio;
using HollowPact.Combat;

namespace HollowPact.Companion
{
    /// <summary>
    /// Main companion MonoBehaviour — handles movement, animation,
    /// combat integration, and routes to the trust + dialogue systems.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(TrustSystem))]
    public class CompanionController : MonoBehaviour
    {
        [Header("Personality")]
        public CompanionPersonality personality;

        [Header("Follow Settings")]
        public Transform followTarget;
        public float followDistance = 2.5f;
        public float runThreshold = 5f;

        [Header("Combat")]
        public float attackRange = 3f;
        public float attackDamage = 15f;
        public float attackCooldown = 1.8f;
        public LayerMask enemyLayer;

        [Header("Stats")]
        [Range(0,100)] public float health = 100f;
        [Range(0,100)] public float mana = 100f;

        // Components
        NavMeshAgent _agent;
        Animator _animator;
        TrustSystem _trust;
        BarkPlayer _barkPlayer;

        // Runtime
        Transform _currentTarget;
        float _attackTimer;
        bool _inCombat;
        bool _sandbagging;  // soft betrayal: underperforms

        static readonly int SpeedHash  = Animator.StringToHash("Speed");
        static readonly int AttackHash = Animator.StringToHash("Attack");
        static readonly int HurtHash   = Animator.StringToHash("Hurt");

        void Awake()
        {
            _agent      = GetComponent<NavMeshAgent>();
            _animator   = GetComponentInChildren<Animator>();
            _trust      = GetComponent<TrustSystem>();
            _barkPlayer = GetComponent<BarkPlayer>();

            TrustSystem.OnTrustBandChanged += OnTrustChanged;
            TrustSystem.OnBetrayalUnlocked += OnBetrayalUnlocked;
        }

        void OnDestroy()
        {
            TrustSystem.OnTrustBandChanged -= OnTrustChanged;
            TrustSystem.OnBetrayalUnlocked -= OnBetrayalUnlocked;
        }

        void Update()
        {
            _attackTimer -= Time.deltaTime;
            _sandbagging = _trust.Band == TrustBand.Hostile;

            if (_inCombat && _currentTarget != null)
                HandleCombatTick();
            else if (followTarget != null)
                FollowPlayer();

            UpdateAnimator();
        }

        // ── Movement ─────────────────────────────────────────────────────

        void FollowPlayer()
        {
            float dist = Vector3.Distance(transform.position, followTarget.position);
            if (dist > followDistance)
                _agent.SetDestination(followTarget.position);
            else
                _agent.ResetPath();
        }

        // ── Combat ───────────────────────────────────────────────────────

        public void EnterCombat(Transform target)
        {
            _inCombat      = true;
            _currentTarget = target;
        }

        public void ExitCombat()
        {
            _inCombat      = false;
            _currentTarget = null;
        }

        void HandleCombatTick()
        {
            if (_currentTarget == null) { ExitCombat(); return; }

            // Flee if critically low HP
            if (health < 15f) { _agent.SetDestination(followTarget.position); return; }

            float dist = Vector3.Distance(transform.position, _currentTarget.position);

            if (dist > attackRange)
            {
                _agent.SetDestination(_currentTarget.position);
                return;
            }

            // Hostile trust = sandbag (stand still, miss attacks)
            if (_sandbagging) return;

            if (_attackTimer <= 0f)
            {
                PerformAttack();
                _attackTimer = attackCooldown;
            }
        }

        void PerformAttack()
        {
            _animator?.SetTrigger(AttackHash);
            _barkPlayer?.PlayBark(BarkPlayer.BarkType.Attack);

            // Deal damage to enemy (EnemyBase lives in HollowPact.Combat)
            var enemy = _currentTarget.GetComponent<EnemyBase>();
            enemy?.TakeDamage(attackDamage);
        }

        // ── Trust Reactions ───────────────────────────────────────────────

        void OnTrustChanged(TrustBand newBand)
        {
            Debug.Log($"[{personality?.displayName}] Trust -> {newBand}");
        }

        void OnBetrayalUnlocked()
        {
            Debug.LogWarning($"[{personality?.displayName}] Betrayal branch unlocked!");
            StartCoroutine(DelayedBetrayalDialogue());
        }

        IEnumerator DelayedBetrayalDialogue()
        {
            yield return new WaitForSeconds(2f);
            _barkPlayer?.PlayBark(BarkPlayer.BarkType.Betrayal);
        }

        public void TakeDamage(float dmg)
        {
            health = Mathf.Max(0, health - dmg);
            _animator?.SetTrigger(HurtHash);
            _barkPlayer?.PlayBark(BarkPlayer.BarkType.Hurt);
        }

        /// <summary>Called by CompanionSpawner to inject runtime personality asset.</summary>
        public void SetPersonality(CompanionPersonality p)
        {
            personality = p;
            if (_trust != null) _trust.companionId = p.companionId;
            Debug.Log($"[CompanionController] Personality set: {p.displayName}");
        }

        // ── Animator ─────────────────────────────────────────────────────

        void UpdateAnimator()
        {
            if (_animator == null) return;
            _animator.SetFloat(SpeedHash, _agent.velocity.magnitude);
        }
    }
}
