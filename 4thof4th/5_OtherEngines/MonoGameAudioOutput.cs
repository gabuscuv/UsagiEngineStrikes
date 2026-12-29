using System;
using Microsoft.Xna.Framework.Audio;

namespace _4thof4th
{
    /// <summary>
    /// Host adapter from the shared mixer to MonoGame's streaming
    /// DynamicSoundEffectInstance. BufferNeeded pulls one fixed preallocated
    /// block; device errors stop output and fail subsequent submits so the
    /// shared service can degrade to silence without crashing the game.
    /// </summary>
    internal sealed class MonoGameAudioOutput : IAudioOutput
    {
        private readonly DynamicSoundEffectInstance instance;
        private readonly Action bufferNeeded;
        private readonly byte[] pcmBuffer;
        private readonly int blockFrames;
        private bool disposed;
        private bool failed;

        public int SampleRate { get { return SharedAudioMixer.SampleRate; } }

        public MonoGameAudioOutput(int blockFrames, Action bufferNeeded)
        {
            if (blockFrames <= 0) throw new ArgumentOutOfRangeException("blockFrames");
            if (bufferNeeded == null) throw new ArgumentNullException("bufferNeeded");
            this.blockFrames = blockFrames;
            this.bufferNeeded = bufferNeeded;
            pcmBuffer = new byte[blockFrames * PcmAudioConverter.BytesPerStereoFrame16];
            instance = new DynamicSoundEffectInstance(SampleRate, AudioChannels.Stereo);
            instance.BufferNeeded += OnBufferNeeded;
        }

        public void Start()
        {
            if (disposed) throw new ObjectDisposedException("MonoGameAudioOutput");
            if (failed) throw new InvalidOperationException("Audio output is not available.");
            try
            {
                if (instance.State != SoundState.Playing)
                {
                    instance.Play();
                }
            }
            catch (Exception)
            {
                failed = true;
                TryStop();
                throw;
            }
        }

        public void Submit(float[] left, float[] right, int offset, int count)
        {
            if (disposed) return;
            if (failed) throw new InvalidOperationException("Audio output is not available.");
            if (count != blockFrames)
            {
                throw new ArgumentOutOfRangeException("count", "Audio blocks must match the configured block size.");
            }
            PcmAudioConverter.WriteStereo16BitLittleEndian(
                left, right, offset, count, pcmBuffer, 0);
            try
            {
                instance.SubmitBuffer(pcmBuffer, 0, count * PcmAudioConverter.BytesPerStereoFrame16);
            }
            catch (Exception)
            {
                failed = true;
                TryStop();
                throw;
            }
        }

        public void Stop()
        {
            if (disposed) return;
            try
            {
                instance.Stop();
            }
            catch (Exception)
            {
                failed = true;
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            try
            {
                instance.BufferNeeded -= OnBufferNeeded;
                instance.Stop();
            }
            catch (Exception)
            {
                // Disposal must continue to release the underlying instance.
            }
            try
            {
                instance.Dispose();
            }
            catch (Exception)
            {
                // Audio device teardown failures must not terminate the game.
            }
        }

        private void OnBufferNeeded(object sender, EventArgs e)
        {
            if (disposed || failed) return;
            try
            {
                bufferNeeded();
            }
            catch (Exception)
            {
                failed = true;
                TryStop();
            }
        }

        private void TryStop()
        {
            try
            {
                if (!disposed) instance.Stop();
            }
            catch (Exception)
            {
                // Failure containment only; the service will degrade to silence.
            }
        }
    }
}
