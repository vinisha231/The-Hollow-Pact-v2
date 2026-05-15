using System;
using UnityEngine;
using UnityEngine.InputSystem;
using HollowPact.Core;

namespace HollowPact.Player
{
    /// <summary>
    /// Central player character controller – movement, health, stamina, input.
    /// Attach to the Player root GameObject alongside a CharacterController.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerCharacter : MonoBehaviour
    {
        // ── Singleton ───────────────────────────────────────────────────────
        public static PlayerCharacter Instance { get; private set; }

        // ── Inspector ────────────────────────────────────────────────────────
        [Header("Health")]
        [SerializeField] float maxHealth = 100f;
        [SerializeField] float currentHealth;

        [Header("Stamina")]
        [SerializeField] float maxStamina = 100f;
        [SerializeField] float staminaRegen = 15f;   // per second
        [SerializeField] float rollCost    = 25f;
        [SerializeField] float sprintCost  = 10f;    // per second

        [Header("Movement")]
        [SerializeField] float walkSpeed   = 5f;
        [SerializeField] float sprintSpeed = 9f;
        [SerializeField] float rollSpeed   = 14f;
        [SerializeField] float rollDuration = 0.35f;
        [SerializeField] float gravity      = -18f;
        [SerializeField] float turnSmoothTime = 0.12f;

        [Header("Combat")]
        [SerializeField] float lightAttackDamage = 18f;
        [SerializeField] float heavyAttackDamage = 35f;
        [SerializeField] float attackRange       = 2.2f;
        [SerializeField] LayerMask enemyLayers;

        [Header("References")]
        [SerializeField] Animator animator;
        [SerializeField] Transform cameraTarget;          // Cinemachine follow target

        // ── Events ───────────────────────────────────────────────────────────
        public static event Action<float, float> OnHealthChanged;   // current, max
        public static event Action<float, float> OnStaminaChanged;
        public static event Action               OnPlayerDied;

        // ── State ────────────────────────────────────────────────────────────
        public float  CurrentHealth  => currentHealth;
        public float  MaxHealth      => maxHealth;
        public float  CurrentStamina => currentStamina;
        public bool   IsAlive        => currentHealth > 0f;
        public bool   IsRolling      => rollingTimer > 0f;
        public bool   IsSprinting    => sprinting;

        float currentStamina;
        float verticalVelocity;
        float turnSmoothVel;
        float rollingTimer;
        Vector3 rollDirection;
        bool sprinting;
        bool isDead;
        bool isAttacking;
        float attackCooldown;

        CharacterController cc;
        Camera mainCam;

        // animator hashes
        static readonly int AH_Speed       = Animator.StringToHash("Speed");
        static readonly int AH_Roll        = Animator.StringToHash("Roll");
        static readonly int AH_LightAttack = Animator.StringToHash("LightAttack");
        static readonly int AH_HeavyAttack = Animator.StringToHash("HeavyAttack");
        static readonly int AH_Die         = Animator.StringToHash("Die");
        static readonly int AH_Hurt        = Animator.StringToHash("Hurt");

        // ── Unity lifecycle ──────────────────────────────────────────────────
        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance   = this;
            cc         = GetComponent<CharacterController>();
            mainCam    = Camera.main;

            currentHealth  = maxHealth;
            currentStamina = maxStamina;
        }

        void Update()
        {
            if (isDead) return;

            HandleMovement();
            HandleStamina();
            HandleAttackCooldown();
        }

        // ── Movement ─────────────────────────────────────────────────────────
        void HandleMovement()
        {
            if (IsRolling)
            {
                rollingTimer -= Time.deltaTime;
                cc.Move(rollDirection * rollSpeed * Time.deltaTime + Vector3.up * gravity * Time.deltaTime);
                return;
            }

            Vector2 input = GetMoveInput();
            bool hasInput  = input.sqrMagnitude > 0.01f;

            // Sprint gate
            bool wantSprint = Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
            sprinting = wantSprint && hasInput && currentStamina > 0.1f;

            float speed = sprinting ? sprintSpeed : walkSpeed;
            Vector3 moveDir = Vector3.zero;

            if (hasInput)
            {
                float targetAngle = Mathf.Atan2(input.x, input.y) * Mathf.Rad2Deg
                                  + (mainCam != null ? mainCam.transform.eulerAngles.y : 0f);
                float smoothAngle = Mathf.SmoothDampAngle(
                    transform.eulerAngles.y, targetAngle, ref turnSmoothVel, turnSmoothTime);
                transform.rotation = Quaternion.Euler(0f, smoothAngle, 0f);
                moveDir = Quaternion.Euler(0f, targetAngle, 0f) * Vector3.forward;
            }

            // Gravity
            verticalVelocity = cc.isGrounded ? -2f : verticalVelocity + gravity * Time.deltaTime;
            cc.Move((moveDir * speed + Vector3.up * verticalVelocity) * Time.deltaTime);

            if (animator)
                animator.SetFloat(AH_Speed, hasInput ? (sprinting ? 2f : 1f) : 0f, 0.08f, Time.deltaTime);
        }

        Vector2 GetMoveInput()
        {
            if (Keyboard.current == null) return Vector2.zero;
            float x = (Keyboard.current.dKey.isPressed ? 1f : 0f) - (Keyboard.current.aKey.isPressed ? 1f : 0f);
            float y = (Keyboard.current.wKey.isPressed ? 1f : 0f) - (Keyboard.current.sKey.isPressed ? 1f : 0f);
            return new Vector2(x, y).normalized;
        }

        // ── Stamina ──────────────────────────────────────────────────────────
        void HandleStamina()
        {
            if (sprinting)
                currentStamina = Mathf.Max(0f, currentStamina - sprintCost * Time.deltaTime);
            else if (!IsRolling)
                currentStamina = Mathf.Min(maxStamina, currentStamina + staminaRegen * Time.deltaTime);

            OnStaminaChanged?.Invoke(currentStamina, maxStamina);
        }

        // ── Roll ─────────────────────────────────────────────────────────────
        public void TryRoll()
        {
            if (IsRolling || isDead || currentStamina < rollCost) return;
            currentStamina -= rollCost;
            rollingTimer   = rollDuration;
            rollDirection  = transform.forward;
            animator?.SetTrigger(AH_Roll);
        }

        // ── Attack ───────────────────────────────────────────────────────────
        void HandleAttackCooldown()
        {
            if (attackCooldown > 0f) attackCooldown -= Time.deltaTime;
        }

        public void TryLightAttack()
        {
            if (isAttacking || attackCooldown > 0f || isDead) return;
            attackCooldown = 0.6f;
            animator?.SetTrigger(AH_LightAttack);
            DealDamageInSphere(lightAttackDamage);
        }

        public void TryHeavyAttack()
        {
            if (isAttacking || attackCooldown > 0f || isDead) return;
            attackCooldown = 1.1f;
            animator?.SetTrigger(AH_HeavyAttack);
            DealDamageInSphere(heavyAttackDamage);
        }

        void DealDamageInSphere(float dmg)
        {
            Collider[] hits = Physics.OverlapSphere(
                transform.position + transform.forward * 1.2f,
                attackRange, enemyLayers);
            foreach (var c in hits)
            {
                var enemy = c.GetComponent<Combat.EnemyBase>();
                enemy?.TakeDamage(dmg);
            }
        }

        // ── Damage reception ─────────────────────────────────────────────────
        public void TakeDamage(float amount)
        {
            if (isDead) return;
            currentHealth = Mathf.Max(0f, currentHealth - amount);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            animator?.SetTrigger(AH_Hurt);

            if (currentHealth <= 0f) Die();
        }

        public void Heal(float amount)
        {
            if (isDead) return;
            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        void Die()
        {
            isDead = true;
            animator?.SetTrigger(AH_Die);
            OnPlayerDied?.Invoke();
            GameManager.Instance?.SetPhase(GamePhase.GameOver);
        }

        // ── Gizmos ───────────────────────────────────────────────────────────
        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position + transform.forward * 1.2f, attackRange);
        }
    }
}
