using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Pick Random Attack", story: "Set [AttackID] Based On [HasEnraged] Phase", category: "Action", id: "068b90e82eda7fb9618cfb24fb672469")]
public partial class PickRandomAttackAction : Action
{
    [SerializeReference] public BlackboardVariable<int> AttackID;
    [SerializeReference] public BlackboardVariable<bool> HasEnraged;

    protected override Status OnStart()
    {
        if (HasEnraged.Value == false)
        {
            // Phase 1: Rolls either 0, 1, or 2
            AttackID.Value = UnityEngine.Random.Range(0, 3);
        }
        else
        {
            // Phase 2: Rolls 0, 1, 2, 3, or 4
            AttackID.Value = UnityEngine.Random.Range(0, 5);
        }

        // Tells the graph this custom action is successfully finished!
        return Status.Success;
    }

    protected override Status OnUpdate()
    {
        return Status.Success;
    }

    protected override void OnEnd()
    {
    }
}

