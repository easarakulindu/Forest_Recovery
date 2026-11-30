using UnityEngine;
using UnityEngine.Serialization;

namespace ForestRecovery
{
    public sealed class ClimbableTree : MonoBehaviour
    {
        public Transform foot;
        [FormerlySerializedAs("railTop")] public Transform trunkTop;
        public Transform perch;

        public bool HasClimbRoute => foot != null && trunkTop != null && perch != null
            && trunkTop.position.y > foot.position.y;
    }
}
