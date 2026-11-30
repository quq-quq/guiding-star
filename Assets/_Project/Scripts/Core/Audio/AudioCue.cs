using ShadowTan.Core.Data;
using UnityEngine;

namespace ShadowTan.Core.Audio
{
    [CreateAssetMenu(menuName = "ShadowTan/Audio/Cue", fileName = "Cue")]
    public sealed class AudioCue : ScriptableObject
    {
        public AudioClip clip;
        [Tbd, Range(0, 1)] public float volume = 1f;
    }
}
