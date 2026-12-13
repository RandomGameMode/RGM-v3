using System;
using System.Collections.Generic;
using System.Linq;
using NAudio.Wave;
using SecretLabNAudio.Core;

namespace RGM.API.Features
{
    /**
     * <summary>여러 클립을 클립별 음량/일시정지 상태를 반영하여 하나의 출력으로 섞습니다</summary>
     */
    internal sealed class ClipMixer : ISampleProvider
    {
        private readonly List<AudioClipPlayback> _clips = [];
        private float[] _readBuffer = [];

        public WaveFormat WaveFormat => AudioPlayer.SupportedFormat;

        public IReadOnlyList<AudioClipPlayback> Clips => _clips.Where(clip => !clip.IsStopped).ToList();

        public void Add(AudioClipPlayback clip) => _clips.Add(clip);

        public int Read(float[] buffer, int offset, int count)
        {
            Array.Clear(buffer, offset, count);

            if (_readBuffer.Length < count)
                _readBuffer = new float[count];

            int mixed = 0;

            for (int i = _clips.Count - 1; i >= 0; i--)
            {
                AudioClipPlayback clip = _clips[i];

                if (clip.IsStopped)
                {
                    _clips.RemoveAt(i);
                    continue;
                }

                if (clip.IsPaused)
                    continue;

                int read = clip.Source.Read(_readBuffer, 0, count);

                for (int j = 0; j < read; j++)
                    buffer[offset + j] += _readBuffer[j] * clip.Volume;

                if (read < count)
                    clip.Stop();

                mixed = Math.Max(mixed, read);
            }

            // 0 을 반환하면 AudioPlayer 가 패킷 전송을 멈추고 Ended 이벤트를 발생시킵니다
            return mixed;
        }
    }
}
