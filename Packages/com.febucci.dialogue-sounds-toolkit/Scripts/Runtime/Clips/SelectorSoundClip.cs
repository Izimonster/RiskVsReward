using Febucci.DialogueSounds.Players;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Febucci.DialogueSounds.SoundClips
{
    /// <summary>
    /// specifies how a selector selects its next child sound clip
    /// </summary>
    public enum SelectionMode
    {
        /// <summary>selects each child in order and wraps after the last child</summary>
        IN_ORDER = 0,

        /// <summary>selects any playable child with equal probability</summary>
        RANDOM = 1,

        /// <summary>selects any playable child except the previously selected child when possible</summary>
        RANDOM_NO_REPEAT = 2,

        /// <summary>selects a playable child using its configured relative weight</summary>
        RANDOM_WEIGHTED = 3
    }

    /// <summary>
    /// selects and plays one child sound clip at a time
    /// </summary>
    [Serializable]
    public sealed class SelectorSoundClip : MultiSoundClip
    {

        [SerializeField, Tooltip("How the next child Sound Clip is selected")]
        internal SelectionMode mode;

        [SerializeField, Tooltip("Relative selection weight for each child clip")]
        internal List<float> clipWeights = new();

        /// <summary>
        /// gets the selection mode used by this selector
        /// </summary>
        public SelectionMode Mode => mode;

        /// <summary>
        /// gets the relative weights used by <see cref="SelectionMode.RANDOM_WEIGHTED"/>
        /// </summary>
        /// <remarks>missing weights default to <c>1</c> and non-positive weights are ignored</remarks>
        public IReadOnlyList<float> ClipWeights => clipWeights;

        /// <inheritdoc />
        protected override void PlayImmediate(PlayerContext context)
        {
            var index = GetNextPlayableClipIndex(context);
            if (index < 0)
                return;

            context.ClipState.SetSelectionIndex(this, index);
            clips[index]?.Play(context);
        }

        /// <inheritdoc />
        public override bool CanPlay(PlayerContext context)
        {
            if (!HasPlayableChildren(context))
                return false;

            foreach (var clipData in clips)
            {
                if (clipData != null && clipData.CanPlay(context))
                    return true;
            }

            return false;
        }

        int GetNextPlayableClipIndex(PlayerContext context)
        {
            var currentIndex = context.ClipState.GetSelectionIndex(this);

            switch (mode)
            {
                case SelectionMode.IN_ORDER:
                    return GetNextSelectionIndex(context, currentIndex);
                case SelectionMode.RANDOM:
                    return GetUniformRandomIndex(context, currentIndex, false);
                case SelectionMode.RANDOM_NO_REPEAT:
                    return GetUniformRandomIndex(context, currentIndex, true);
                case SelectionMode.RANDOM_WEIGHTED:
                    return GetWeightedRandomClipIndex(context);
                default:
                    return GetNextSelectionIndex(context, currentIndex);
            }
        }

        int GetNextSelectionIndex(PlayerContext context, int currentIndex)
        {
            for (var offset = 1; offset <= clips.Count; offset++)
            {
                var index = (currentIndex + offset) % clips.Count;
                if (IsPlayable(index, context))
                    return index;
            }

            return -1;
        }

        int GetUniformRandomIndex(
            PlayerContext context,
            int currentIndex,
            bool avoidRepeat)
        {
            var candidates = new List<int>();

            for (var i = 0; i < clips.Count; i++)
            {
                if (IsPlayable(i, context) &&
                    (!avoidRepeat || i != currentIndex))
                {
                    candidates.Add(i);
                }
            }

            if (candidates.Count == 0 &&
                currentIndex >= 0 &&
                IsPlayable(currentIndex, context))
            {
                return currentIndex;
            }

            return candidates.Count == 0
                ? -1
                : candidates[UnityEngine.Random.Range(0, candidates.Count)];
        }

        int GetWeightedRandomClipIndex(PlayerContext context)
        {
            double totalWeight = 0d;

            for (var i = 0; i < clips.Count; i++)
            {
                if (IsPlayable(i, context))
                    totalWeight += GetValidWeight(i);
            }

            if (totalWeight <= 0d)
                return GetUniformRandomIndex(context, -1, false);

            var randomValue = UnityEngine.Random.value * totalWeight;
            double cumulativeWeight = 0d;
            var lastPositiveIndex = 0;

            for (var i = 0; i < clips.Count; i++)
            {
                if (!IsPlayable(i, context))
                    continue;

                var weight = GetValidWeight(i);
                if (weight <= 0f)
                    continue;

                lastPositiveIndex = i;
                cumulativeWeight += weight;

                if (randomValue < cumulativeWeight)
                    return i;
            }

            return lastPositiveIndex;
        }

        bool IsPlayable(int index, PlayerContext context)
        {
            return clips[index] != null && clips[index].CanPlay(context);
        }

        float GetValidWeight(int index)
        {
            if (index < 0 || index >= clipWeights.Count)
                return 1f;

            var weight = clipWeights[index];
            return float.IsNaN(weight) || float.IsInfinity(weight)
                ? 0f
                : Mathf.Max(0f, weight);
        }
    }
}
