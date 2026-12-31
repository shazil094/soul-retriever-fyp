using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: "Set AttackID Based On Phase",
    story: "Set [AttackID] Based On [HasEnraged] Phase",
    category: "Action/Boss",
    id: "a7c4e891d2f340b59c12e45f67890abc")]
public partial class SetAttackIdBasedOnPhaseAction : Action
{
    [SerializeReference] public BlackboardVariable<int> AttackID;
    [SerializeReference] public BlackboardVariable<bool> HasEnraged;

    protected override Status OnStart()
    {
        // Phase 1: Attacks 1–2 | Phase 2 (Enraged): Attacks 1–4
        int maxAttackExclusive = (HasEnraged != null && HasEnraged.Value) ? 5 : 3;
        if (AttackID != null)
        {
            AttackID.Value = UnityEngine.Random.Range(1, maxAttackExclusive);
        }

        return Status.Success;
    }
}
