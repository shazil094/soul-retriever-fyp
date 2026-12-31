using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "RangeDetector", story: "Update Range [Detector] And Assign [PlayerTarget]", category: "Action", id: "c6d0f279777578d4e08e0026ab085e54")]
public partial class RangeDetectorAction : Action
{
    [SerializeReference] public BlackboardVariable<RangeDetector> Detector;
    [SerializeReference] public BlackboardVariable<GameObject> PlayerTarget;

    protected override Status OnUpdate()
    {
        PlayerTarget.Value = Detector.Value.UpdateDetector();
        return Detector.Value.UpdateDetector() == null ? Status.Failure : Status.Success;
    }

}

