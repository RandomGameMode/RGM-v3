using System;
using SecretLabNAudio.Core.Providers;

namespace RGM.API.Features
{
    /**
     * <summary>AudioPlayer 에서 재생 중인 단일 클립을 제어합니다</summary>
     */
    public sealed class AudioClipPlayback
    {
        internal AudioClipPlayback(string clip, RawSourceSampleProvider source, float volume)
        {
            Clip = clip;
            Source = source;
            Volume = volume;
        }

        internal RawSourceSampleProvider Source { get; }

        /**
         * <summary>클립 이름</summary>
         */
        public string Clip { get; }

        /**
         * <summary>클립 음량 (스피커 음량과 별개로 샘플에 곱해집니다)</summary>
         */
        public float Volume { get; set; }

        public bool Loop
        {
            get => Source.Loop;
            set => Source.Loop = value;
        }

        /**
         * <summary>일시정지된 클립은 제거되지 않고 재개될 때까지 대기합니다</summary>
         */
        public bool IsPaused { get; set; }

        /**
         * <summary>재생이 끝났거나 중지되어 믹서에서 제거될 클립인지 여부</summary>
         */
        public bool IsStopped { get; private set; }

        public TimeSpan Duration => Source.TotalTime;

        public TimeSpan CurrentTime => Source.CurrentTime;

        public void Stop() => IsStopped = true;
    }
}
