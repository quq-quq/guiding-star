using System;
using UnityEngine;

namespace ShadowTan.Core.Save
{
    [Serializable]
    public sealed class CheckpointData
    {
        public string sceneId;
        public bool hasTransform;
        public Vector3 position;
        public Quaternion rotation = Quaternion.identity;
    }
}
