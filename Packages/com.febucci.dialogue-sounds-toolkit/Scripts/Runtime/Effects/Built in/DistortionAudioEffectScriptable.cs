using System;
using Febucci.DialogueSounds.Emitters;
using UnityEngine;

namespace Febucci.DialogueSounds.Effects
{
    /// <summary>
    /// applies Unity's distortion filter to an audio emitter
    /// </summary>
    [CreateAssetMenu(
        fileName = DistortionAudioEffectScriptable.AssetFileName,
        menuName = DistortionAudioEffectScriptable.AssetMenuPath)]
    public class DistortionAudioEffectScriptable : AudioEffectBaseScriptable
    {
        internal const string AssetFileName = "DistortionEffect";
        internal const string AssetMenuPath = "Dialogue Sounds/Effects/Built In/DistortionEffect";

        /// <summary>stores the distortion filter parameters</summary>
        [Serializable]
        public struct EffectData
        {

            /// <summary>amount of distortion, from clean at <c>0</c> to maximum at <c>1</c></summary>
            [Range(0f, 1f), Tooltip("Amount of distortion, from clean at 0 to maximum at 1")] public float distortionLevel;

            /// <summary>gets the standard distortion parameters</summary>
            public static EffectData Default => new()
            {
                distortionLevel = 0.5f
            };
        }

        [SerializeField, Tooltip("Parameters applied by this distortion effect")]
        EffectData data = EffectData.Default;

        /// <summary>gets the parameters applied by this effect</summary>
        public EffectData Data => data;

        /// <inheritdoc />
        public override void Apply(AudioEmitterBase target)
        {
            var filter = GetOrAddComponent<AudioDistortionFilter>(target);
            filter.distortionLevel = data.distortionLevel;
            filter.enabled = true;
        }

        /// <inheritdoc />
        public override void Remove(AudioEmitterBase target)
        {
            DisableComponent<AudioDistortionFilter>(target);
        }
    }
}
