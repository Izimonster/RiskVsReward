using Febucci.DialogueSounds.Emitters;
using UnityEngine;

namespace Febucci.DialogueSounds.Effects
{
    /// <summary>
    /// base class for audio effects applied to pooled emitters
    /// </summary>
    /// <remarks>
    /// implement <see cref="Apply"/> to configure the target emitter and
    /// <see cref="Remove"/> to undo state before the emitter is reused
    /// </remarks>
    [Icon((DialogueSoundsToolkitMetadata.PackageAssetsRoot + "/Scripts/Editor/Icons/Effects.png"))]
    public abstract class AudioEffectBaseScriptable : ScriptableObject
    {

        /// <summary>
        /// applies this effect to the target audio emitter
        /// </summary>
        /// <param name="target">the emitter to configure</param>
        public abstract void Apply(AudioEmitterBase target);

        /// <summary>
        /// removes this effect from a pooled emitter before it is reused
        /// </summary>
        /// <param name="target">the emitter to restore</param>
        public virtual void Remove(AudioEmitterBase target)
        {
        }

        /// <summary>
        /// gets an existing component from an emitter or adds one when missing
        /// </summary>
        /// <typeparam name="T">the component type required by the effect</typeparam>
        /// <param name="target">the emitter that hosts the component</param>
        /// <returns>the existing or newly added component</returns>
        protected static T GetOrAddComponent<T>(AudioEmitterBase target) where T : Component
        {
            if (!target.TryGetComponent(out T component))
                component = target.gameObject.AddComponent<T>();

            return component;
        }

        /// <summary>
        /// disables an effect component when the emitter contains one
        /// </summary>
        /// <typeparam name="T">the behavior type used by the effect</typeparam>
        /// <param name="target">the emitter that hosts the component</param>
        protected static void DisableComponent<T>(AudioEmitterBase target) where T : Behaviour
        {
            if (target.TryGetComponent(out T component))
                component.enabled = false;
        }
    }
}
