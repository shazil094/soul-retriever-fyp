using System;
using Unity.Behavior;
using UnityEngine;

[Serializable, Unity.Properties.GeneratePropertyBag]
[Condition(name: "LineOfSight Check", story: "Check [PlayerTarget] With LineOfSight [Detector]", category: "Conditions", id: "b61c31017d41ee740cfef6fbcc83bf05")]
public partial class LineOfSightCheckCondition : Condition
{
    [SerializeReference] public BlackboardVariable<GameObject> PlayerTarget;
    [SerializeReference] public BlackboardVariable<LineOfSightDetector> Detector;

    public override bool IsTrue()
    {
        return Detector.Value.CheckLineOfSight(PlayerTarget.Value) != null ;
    }
}
