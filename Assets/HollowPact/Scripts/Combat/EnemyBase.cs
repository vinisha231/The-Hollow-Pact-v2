using UnityEngine;
using UnityEngine.AI;

namespace HollowPact.Combat
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class EnemyBase : MonoBehaviour
    {
        [Header("Stats")]
        public float maxHealth = 60f;
        public float damage = 12f;
        public float attackRange = 2f;
        public float attackCooldown = 1.5f;
        public string faction = "thornwood_bandits";

        [Header("Runtime")]
        [SerializeField] float _health;
        float _attackTimer;
        NavMeshAgent _agent;
        Transform _target;
        Animator _animator;

        static readonly int SpeedHash = Animator.StringToHash("Speed");
        static readonly int AttackHash = Animator.StringToHash("Attack");
        static readonly int DeathHash = Animator.StringToHash("Death");

        public event System.Action OnDied;
        public event System.Action OnEnemyDied;   // alias used by EnemySpawner

        void Awake()
        {
            _health   = maxHealth;
            _agent    = GetComponent<NavMeshAgent>();
            _animator = GetComponentInChildren<Animator>();
        }

        void Start()
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player) _target = player.transform;
        }

        void Update()
        {
            if (_health <= 0 || _target == null) return;
            _attackTimer -= Time.deltaTime;

            float dist = Vector3.Distance(transform.position, _target.position);
            if (dist > attackRange)
                _agent.SetDestination(_target.position);
            else if (_attackTimer <= 0f)
            {
                _animator?.SetTrigger(AttackHash);
                _attackTimer = attackCooldown;
                // Deal damage to player health component
                _target.GetComponent<Player.PlayerCharacter>()?.TakeDamage(damage);
            }

            _animator?.SetFloat(SpeedHash, _agent.velocity.magnitude);
        }

        public void TakeDamage(float dmg)
        {
            _health -= dmg;
            if (_health <= 0) Die();
        }

        void Die()
        {
            _agent.enabled = false;
            _animator?.SetTrigger(DeathHash);
            OnDied?.Invoke();
            OnEnemyDied?.Invoke();
            Destroy(gameObject, 2f);
        }
    }
}
