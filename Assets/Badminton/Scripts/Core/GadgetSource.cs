using UnityEngine;

namespace Badminton.Battle
{
    // Source objects retain the APK type and all serialized fields, including nested triggers.
    public sealed class GadgetSource : ScriptableObject
    {
        public string sourceType;
        [TextArea(4, 18)] public string payload;
    }
}
