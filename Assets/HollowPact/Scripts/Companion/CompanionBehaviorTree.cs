using UnityEngine;
using HollowPact.Core;

namespace HollowPact.Companion
{
    /// <summary>
    /// Lightweight behaviour tree that runs at 10Hz during combat.
    /// The LLM is NOT in this hot path — it only injects override nodes.
    /// </summary>
    public enum BTStatus { Success, Failure, Running }

    public abstract class BTNode
    {
        public abstract BTStatus Tick(CompanionCombatContext ctx);
    }

    public class BTSequence : BTNode
    {
        readonly BTNode[] _children;
        public BTSequence(params BTNode[] children) => _children = children;
        public override BTStatus Tick(CompanionCombatContext ctx)
        {
            foreach (var c in _children)
            {
                var r = c.Tick(ctx);
                if (r != BTStatus.Success) return r;
            }
            return BTStatus.Success;
        }
    }

    public class BTSelector : BTNode
    {
        readonly BTNode[] _children;
        public BTSelector(params BTNode[] children) => _children = children;
        public override BTStatus Tick(CompanionCombatContext ctx)
        {
            foreach (var c in _children)
            {
                var r = c.Tick(ctx);
                if (r == BTStatus.Success) return BTStatus.Success;
            }
            return BTStatus.Failure;
        }
    }

    public class BTCondition : BTNode
    {
        readonly System.Func<CompanionCombatContext, bool> _pred;
        public BTCondition(System.Func<CompanionCombatContext, bool> pred) => _pred = pred;
        public override BTStatus Tick(CompanionCombatContext ctx) =>
            _pred(ctx) ? BTStatus.Success : BTStatus.Failure;
    }

    public class BTAction : BTNode
    {
        readonly System.Action<CompanionCombatContext> _action;
        public BTAction(System.Action<CompanionCombatContext> action) => _action = action;
        public override BTStatus Tick(CompanionCombatContext ctx)
        {
            _action(ctx);
            return BTStatus.Success;
        }
    }

    public class CompanionCombatContext
    {
        public float companionHp;
        public float companionMana;
        public float nearestEnemyDist;
        public float nearestAllyHp;
        public TrustBand trustBand;
        public string llmOverride;  // set by orchestration service
    }

    public class CompanionBehaviorTreeRunner : MonoBehaviour
    {
        BTNode _root;
        float _tickTimer;
        const float TickRate = 0.1f;

        CompanionController _companion;
        TrustSystem _trust;

        void Awake()
        {
            _companion = GetComponent<CompanionController>();
            _trust     = GetComponent<TrustSystem>();
            _root      = BuildTree();
        }

        void Update()
        {
            _tickTimer -= Time.deltaTime;
            if (_tickTimer > 0f) return;
            _tickTimer = TickRate;

            var ctx = BuildContext();
            _root.Tick(ctx);
        }

        BTNode BuildTree() => new BTSelector(
            // 1. LLM hard override
            new BTSequence(
                new BTCondition(c => c.llmOverride != null),
                new BTAction(c => Debug.Log($"[BT] LLM override: {c.llmOverride}"))
            ),
            // 2. Self-preservation
            new BTSequence(
                new BTCondition(c => c.companionHp < 15f),
                new BTAction(c => Debug.Log("[BT] Fleeing — critical HP"))
            ),
            // 3. Sandbag if hostile
            new BTSequence(
                new BTCondition(c => c.trustBand == TrustBand.Hostile),
                new BTAction(c => Debug.Log("[BT] Sandbagging (hostile trust)"))
            ),
            // 4. Heal ally
            new BTSequence(
                new BTCondition(c => c.nearestAllyHp < 25f),
                new BTCondition(c => c.companionMana >= 20f),
                new BTAction(c => Debug.Log("[BT] Healing ally"))
            ),
            // 5. Attack
            new BTAction(c => Debug.Log("[BT] Attacking nearest enemy"))
        );

        CompanionCombatContext BuildContext() => new()
        {
            companionHp       = _companion.health,
            companionMana     = _companion.mana,
            nearestEnemyDist  = 10f, // populated by CombatManager
            nearestAllyHp     = 100f,
            trustBand         = _trust.Band,
            llmOverride       = null,
        };
    }
}
