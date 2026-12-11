using UnityEngine;

namespace Febucci.DialogueSounds.Samples
{
    internal static class QuickStartAnimation
    {
        const float WideScale = 1.2f;
        const float ShortScale = 0.8f;
        const float NormalScale = 1.0f;

        internal static Vector3 GetBreathingScale(
            Vector3 currentScale,
            float time,
            float speed,
            float phaseOffset = 0f)
        {
            var scaleProgress = (Mathf.Sin(time * speed + phaseOffset) + 1.0f) * 0.5f;
            currentScale.x = Mathf.Lerp(WideScale, NormalScale, scaleProgress);
            currentScale.y = Mathf.Lerp(ShortScale, NormalScale, scaleProgress);
            return currentScale;
        }
    }
}
