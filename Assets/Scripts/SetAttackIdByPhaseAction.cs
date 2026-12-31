using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: "Set AttackID By Phase Number",
    story: "Set [AttackID] Based On [Phase] Number",
    category: "Action/Boss",
    id: "b9d4f201e3a541c89d22f61a89012cde")]
public partial class SetAttackIdByPhaseAction : Action
{
    [SerializeReference] public BlackboardVariable<int> AttackID;
    [SerializeReference] public BlackboardVariable<int> Phase;

    protected override Status OnStart()
    {
        int currentPhase = Phase != null ? Phase.Value : 1;

        // Phase 1: Attacks 1-2 | Phase 2: Attacks 1-4 | Phase 3: Attacks 1-6
        int maxExclusive = currentPhase switch
        {
            1 => 3,
            2 => 5,
            _ => 7
        };

        if (AttackID != null)
        {
            AttackID.Value = UnityEngine.Random.Range(1, maxExclusive);
        }

        return Status.Success;
    }
}