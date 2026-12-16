using System;
using UnityEngine;

namespace Febucci.DialogueSounds.Effects
{
    /// <summary>
    /// processes audio with a modulated delay-line flange effect
    /// </summary>
    public sealed class FlangeAudioProcessor : MonoBehaviour
    {
        const float MaxDelayMilliseconds = 25f;

        float delayMilliseconds;
        float depthMilliseconds;
        float rate;
        float feedback;
        float dryMix;
        float wetMix;
        float phase;
        float[] delayBuffer;
        int writeFrame;
        int bufferChannels;
        int sampleRate;

        /// <summary>
        /// configures the flange processor
        /// </summary>
        /// <param name="delayMilliseconds">the base delay in milliseconds</param>
        /// <param name="depthMilliseconds">the maximum delay modulation in milliseconds</param>
        /// <param name="rate">the modulation speed in hertz</param>
        /// <param name="feedback">the amount of delayed signal fed back into the effect</param>
        /// <param name="dryMix">the level of the unprocessed signal</param>
        /// <param name="wetMix">the level of the delayed signal</param>
        public void Configure(float delayMilliseconds, float depthMilliseconds, float rate, float feedback, float dryMix, float wetMix)
        {
            this.delayMilliseconds = Mathf.Clamp(delayMilliseconds, 0.1f, 20f);
            this.depthMilliseconds = Mathf.Clamp(depthMilliseconds, 0f, 5f);
            this.rate = Mathf.Clamp(rate, 0.01f, 10f);
            this.feedback = Mathf.Clamp(feedback, -0.95f, 0.95f);
            this.dryMix = Mathf.Clamp01(dryMix);
            this.wetMix = Mathf.Clamp01(wetMix);
        }

        void OnEnable()
        {
            phase = 0f;
            writeFrame = 0;
            if (delayBuffer != null)
                Array.Clear(delayBuffer, 0, delayBuffer.Length);
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            EnsureBuffer(channels);
            int bufferFrames = delayBuffer.Length / channels;
            float phaseStep = rate / sampleRate;

            for (int frameOffset = 0; frameOffset < data.Length; frameOffset += channels)
            {
                float modulation = 0.5f + 0.5f * Mathf.Sin(phase * Mathf.PI * 2f);
                float currentDelayMs = Mathf.Clamp(delayMilliseconds + depthMilliseconds * (modulation * 2f - 1f), 0.1f, MaxDelayMilliseconds);
                int delayFrames = Mathf.Clamp(Mathf.RoundToInt(currentDelayMs * sampleRate * 0.001f), 1, bufferFrames - 1);
                int readFrame = writeFrame - delayFrames;
                if (readFrame < 0)
                    readFrame += bufferFrames;

                for (int channel = 0; channel < channels; channel++)
                {
                    int dataIndex = frameOffset + channel;
                    int writeIndex = writeFrame * channels + channel;
                    float input = data[dataIndex];
                    float delayed = delayBuffer[readFrame * channels + channel];
                    delayBuffer[writeIndex] = input + delayed * feedback;
                    data[dataIndex] = input * dryMix + delayed * wetMix;
                }

                writeFrame = (writeFrame + 1) % bufferFrames;
                phase += phaseStep;
                if (phase >= 1f)
                    phase -= 1f;
            }
        }

        void EnsureBuffer(int channels)
        {
            int currentSampleRate = AudioSettings.outputSampleRate;
            int frames = Mathf.CeilToInt(currentSampleRate * MaxDelayMilliseconds * 0.001f) + 2;
            if (delayBuffer != null && bufferChannels == channels && sampleRate == currentSampleRate)
                return;

            sampleRate = currentSampleRate;
            bufferChannels = channels;
            delayBuffer = new float[frames * channels];
            writeFrame = 0;
        }
    }

    /// <summary>
    /// processes audio with peak normalization
    /// </summary>
    public sealed class NormalizeAudioProcessor : MonoBehaviour
    {
        float targetLinear = 0.891f;
        float maxGain = 4f;
        float attackMilliseconds = 10f;
        float releaseMilliseconds = 250f;
        float envelope;
        float gain = 1f;

        /// <summary>
        /// configures the normalizer
        /// </summary>
        /// <param name="targetPeakDb">the target peak level in decibels</param>
        /// <param name="maxGainDb">the maximum gain in decibels</param>
        /// <param name="attackMilliseconds">the gain reduction time in milliseconds</param>
        /// <param name="releaseMilliseconds">the gain recovery time in milliseconds</param>
        public void Configure(float targetPeakDb, float maxGainDb, float attackMilliseconds, float releaseMilliseconds)
        {
            targetLinear = Mathf.Pow(10f, Mathf.Clamp(targetPeakDb, -24f, 0f) / 20f);
            maxGain = Mathf.Pow(10f, Mathf.Clamp(maxGainDb, 0f, 24f) / 20f);
            this.attackMilliseconds = Mathf.Max(0.1f, attackMilliseconds);
            this.releaseMilliseconds = Mathf.Max(1f, releaseMilliseconds);
        }

        void OnEnable()
        {
            envelope = 0f;
            gain = 1f;
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            float sampleRate = AudioSettings.outputSampleRate;
            float attack = Mathf.Exp(-1f / (attackMilliseconds * 0.001f * sampleRate));
            float release = Mathf.Exp(-1f / (releaseMilliseconds * 0.001f * sampleRate));

            for (int frameOffset = 0; frameOffset < data.Length; frameOffset += channels)
            {
                float peak = 0f;
                for (int channel = 0; channel < channels; channel++)
                    peak = Mathf.Max(peak, Mathf.Abs(data[frameOffset + channel]));

                float envelopeCoefficient = peak > envelope ? attack : release;
                envelope = envelopeCoefficient * envelope + (1f - envelopeCoefficient) * peak;
                float desiredGain = envelope > 0.0001f ? Mathf.Min(maxGain, targetLinear / envelope) : 1f;
                float gainCoefficient = desiredGain < gain ? attack : release;
                gain = gainCoefficient * gain + (1f - gainCoefficient) * desiredGain;

                for (int channel = 0; channel < channels; channel++)
                    data[frameOffset + channel] *= gain;
            }
        }
    }

    /// <summary>
    /// processes audio with a single-band parametric equalizer
    /// </summary>
    public sealed class ParametricEqAudioProcessor : MonoBehaviour
    {
        float frequency = 1000f;
        float gainDb;
        float quality = 1f;
        bool coefficientsDirty = true;
        int configuredSampleRate;
        float b0;
        float b1;
        float b2;
        float a1;
        float a2;
        float[] x1;
        float[] x2;
        float[] y1;
        float[] y2;

        /// <summary>
        /// configures the equalizer band
        /// </summary>
        /// <param name="frequency">the center frequency in hertz</param>
        /// <param name="gainDb">the gain in decibels</param>
        /// <param name="quality">the Q factor controlling the band's width</param>
        public void Configure(float frequency, float gainDb, float quality)
        {
            this.frequency = frequency;
            this.gainDb = gainDb;
            this.quality = quality;
            coefficientsDirty = true;
        }

        void OnEnable()
        {
            ClearState();
            coefficientsDirty = true;
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            EnsureState(channels);
            UpdateCoefficients();

            for (int index = 0; index < data.Length; index++)
            {
                int channel = index % channels;
                float input = data[index];
                float output = b0 * input + b1 * x1[channel] + b2 * x2[channel]
                    - a1 * y1[channel] - a2 * y2[channel];
                x2[channel] = x1[channel];
                x1[channel] = input;
                y2[channel] = y1[channel];
                y1[channel] = output;
                data[index] = output;
            }
        }

        void UpdateCoefficients()
        {
            int sampleRate = AudioSettings.outputSampleRate;
            if (!coefficientsDirty && configuredSampleRate == sampleRate)
                return;

            configuredSampleRate = sampleRate;
            float safeFrequency = Mathf.Clamp(frequency, 20f, sampleRate * 0.49f);
            float safeQuality = Mathf.Clamp(quality, 0.1f, 10f);
            float amplitude = Mathf.Pow(10f, Mathf.Clamp(gainDb, -24f, 24f) / 40f);
            float omega = 2f * Mathf.PI * safeFrequency / sampleRate;
            float alpha = Mathf.Sin(omega) / (2f * safeQuality);
            float cosine = Mathf.Cos(omega);
            float denominator = 1f + alpha / amplitude;

            b0 = (1f + alpha * amplitude) / denominator;
            b1 = (-2f * cosine) / denominator;
            b2 = (1f - alpha * amplitude) / denominator;
            a1 = (-2f * cosine) / denominator;
            a2 = (1f - alpha / amplitude) / denominator;
            coefficientsDirty = false;
        }

        void EnsureState(int channels)
        {
            if (x1 != null && x1.Length == channels)
                return;

            x1 = new float[channels];
            x2 = new float[channels];
            y1 = new float[channels];
            y2 = new float[channels];
        }

        void ClearState()
        {
            if (x1 == null)
                return;

            Array.Clear(x1, 0, x1.Length);
            Array.Clear(x2, 0, x2.Length);
            Array.Clear(y1, 0, y1.Length);
            Array.Clear(y2, 0, y2.Length);
        }
    }

    /// <summary>
    /// processes audio with dynamic range compression
    /// </summary>
    public sealed class CompressorAudioProcessor : MonoBehaviour
    {
        float thresholdDb = -18f;
        float ratio = 4f;
        float attackMilliseconds = 10f;
        float releaseMilliseconds = 100f;
        float makeupGainLinear = 1f;
        float envelope;

        /// <summary>
        /// configures the compressor
        /// </summary>
        /// <param name="thresholdDb">the input level in decibels where compression begins</param>
        /// <param name="ratio">the compression ratio above the threshold</param>
        /// <param name="attackMilliseconds">the compression attack time in milliseconds</param>
        /// <param name="releaseMilliseconds">the compression release time in milliseconds</param>
        /// <param name="makeupGainDb">the output gain in decibels</param>
        public void Configure(float thresholdDb, float ratio, float attackMilliseconds, float releaseMilliseconds, float makeupGainDb)
        {
            this.thresholdDb = Mathf.Clamp(thresholdDb, -80f, 0f);
            this.ratio = Mathf.Clamp(ratio, 1f, 20f);
            this.attackMilliseconds = Mathf.Max(0.1f, attackMilliseconds);
            this.releaseMilliseconds = Mathf.Max(1f, releaseMilliseconds);
            makeupGainLinear = Mathf.Pow(10f, Mathf.Clamp(makeupGainDb, 0f, 24f) / 20f);
        }

        void OnEnable()
        {
            envelope = 0f;
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            float sampleRate = AudioSettings.outputSampleRate;
            float attack = Mathf.Exp(-1f / (attackMilliseconds * 0.001f * sampleRate));
            float release = Mathf.Exp(-1f / (releaseMilliseconds * 0.001f * sampleRate));

            for (int frameOffset = 0; frameOffset < data.Length; frameOffset += channels)
            {
                float peak = 0f;
                for (int channel = 0; channel < channels; channel++)
                    peak = Mathf.Max(peak, Mathf.Abs(data[frameOffset + channel]));

                float coefficient = peak > envelope ? attack : release;
                envelope = coefficient * envelope + (1f - coefficient) * peak;
                float inputDb = 20f * Mathf.Log10(Mathf.Max(envelope, 0.000001f));
                float gainReductionDb = inputDb > thresholdDb
                    ? thresholdDb + (inputDb - thresholdDb) / ratio - inputDb
                    : 0f;
                float outputGain = Mathf.Pow(10f, gainReductionDb / 20f) * makeupGainLinear;

                for (int channel = 0; channel < channels; channel++)
                    data[frameOffset + channel] *= outputGain;
            }
        }
    }

    /// <summary>
    /// base component for lightweight single-pole audio filters
    /// </summary>
    public abstract class SimpleFilterAudioProcessor : MonoBehaviour
    {
        /// <summary>cutoff frequency in hertz</summary>
        protected float cutoffFrequency = 5000f;

        /// <summary>per-channel output state used by the filter</summary>
        protected float[] state;

        /// <summary>per-channel input state used by filters that require it</summary>
        protected float[] previousInput;

        /// <summary>
        /// sets the filter cutoff frequency
        /// </summary>
        /// <param name="cutoffFrequency">the cutoff frequency in hertz</param>
        public void Configure(float cutoffFrequency)
        {
            this.cutoffFrequency = Mathf.Max(10f, cutoffFrequency);
        }

        /// <summary>
        /// creates per-channel state arrays for the current audio layout
        /// </summary>
        /// <param name="channels">the number of interleaved audio channels</param>
        protected void EnsureState(int channels)
        {
            if (state != null && state.Length == channels)
                return;

            state = new float[channels];
            previousInput = new float[channels];
        }

        /// <summary>
        /// clears filter state when the processor is enabled
        /// </summary>
        protected virtual void OnEnable()
        {
            if (state != null)
            {
                Array.Clear(state, 0, state.Length);
                Array.Clear(previousInput, 0, previousInput.Length);
            }
        }
    }

    /// <summary>
    /// attenuates frequencies above its cutoff frequency
    /// </summary>
    public sealed class SimpleLowPassAudioProcessor : SimpleFilterAudioProcessor
    {
        void OnAudioFilterRead(float[] data, int channels)
        {
            EnsureState(channels);
            float sampleRate = AudioSettings.outputSampleRate;
            float safeCutoff = Mathf.Clamp(cutoffFrequency, 10f, sampleRate * 0.49f);
            float alpha = 1f - Mathf.Exp(-2f * Mathf.PI * safeCutoff / sampleRate);

            for (int index = 0; index < data.Length; index++)
            {
                int channel = index % channels;
                state[channel] += alpha * (data[index] - state[channel]);
                data[index] = state[channel];
            }
        }
    }

    /// <summary>
    /// attenuates frequencies below its cutoff frequency
    /// </summary>
    public sealed class SimpleHighPassAudioProcessor : SimpleFilterAudioProcessor
    {
        void OnAudioFilterRead(float[] data, int channels)
        {
            EnsureState(channels);
            float sampleRate = AudioSettings.outputSampleRate;
            float safeCutoff = Mathf.Clamp(cutoffFrequency, 10f, sampleRate * 0.49f);
            float rc = 1f / (2f * Mathf.PI * safeCutoff);
            float alpha = rc / (rc + 1f / sampleRate);

            for (int index = 0; index < data.Length; index++)
            {
                int channel = index % channels;
                float input = data[index];
                float output = alpha * (state[channel] + input - previousInput[channel]);
                previousInput[channel] = input;
                state[channel] = output;
                data[index] = output;
            }
        }
    }
}
