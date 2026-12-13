using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Exiled.API.Features;
using SecretLabNAudio.Core;
using SecretLabNAudio.Core.FileReading;
using SecretLabNAudio.Core.Providers;
using SecretLabNAudio.Core.SendEngines;
using UnityEngine;

namespace RGM.API.Features
{
    /**
     * <summary>오디오 관련된 작업을 처리합니다</summary>
     */
    public static class AudioManager
    {
        private static readonly string AudioDirectory = Path.Combine(Paths.Plugins, "audio");

        private static readonly Dictionary<string, AudioPlayer> PlayersByName = new();

        static AudioManager()
        {
            AudioReaderFactoryManager.RegisterFactory("ogg", new OggReaderFactory());
        }

        /**
         * <summary>한 번이라도 로드되어 캐시된 클립 이름 목록</summary>
         */
        public static IReadOnlyCollection<string> LoadedClips => ShortClipCache.Keys;

        /**
         * <summary>이름으로 등록된 AudioPlayer 를 가져오거나, 없으면 새로 생성하여 등록합니다</summary>
         * <param name="name">AudioPlayer 이름</param>
         * <param name="settings">스피커 설정</param>
         * <param name="condition">소리를 들을 수 있는 플레이어 조건 (null 이면 모든 플레이어)</param>
         * <param name="parent">스피커를 붙일 부모 Transform</param>
         * <param name="position">부모가 있으면 로컬 좌표, 없으면 월드 좌표</param>
         */
        public static AudioPlayer CreateOrGet(string name, SpeakerSettings settings, Func<Player, bool> condition = null,
            Transform parent = null, Vector3 position = default)
        {
            if (TryGet(name, out AudioPlayer existing))
                return existing;

            AudioPlayer audioPlayer = Create(settings, condition, parent, position);
            PlayersByName[name] = audioPlayer;

            audioPlayer.Destroyed += () =>
            {
                if (PlayersByName.TryGetValue(name, out AudioPlayer registered) &&
                    ReferenceEquals(registered, audioPlayer))
                    PlayersByName.Remove(name);
            };

            return audioPlayer;
        }

        public static bool TryGet(string name, out AudioPlayer audioPlayer)
        {
            if (PlayersByName.TryGetValue(name, out audioPlayer) && audioPlayer != null)
                return true;

            PlayersByName.Remove(name);
            audioPlayer = null;
            return false;
        }

        /**
         * <summary>이름 없이 AudioPlayer 를 생성합니다. 직접 Destroy 하거나 부모와 함께 파괴되어야 합니다</summary>
         */
        public static AudioPlayer Create(SpeakerSettings settings, Func<Player, bool> condition = null,
            Transform parent = null, Vector3 position = default)
        {
            AudioPlayer audioPlayer = AudioPlayer.Create(settings, position, parent);

            if (parent != null)
                audioPlayer.transform.localPosition = position;

            audioPlayer.SampleProvider = new ClipMixer();

            if (condition != null)
                audioPlayer.SendEngine = new FilteredSendEngine(target =>
                    Player.Get(target.ReferenceHub) is { } player && condition(player));

            return audioPlayer;
        }

        /**
         * <summary>재생 중인 클립이 모두 끝나면 스스로 파괴되는 AudioPlayer 를 생성합니다</summary>
         */
        public static AudioPlayer CreateTemporary(SpeakerSettings settings, Func<Player, bool> condition = null,
            Transform parent = null, Vector3 position = default)
        {
            AudioPlayer audioPlayer = Create(settings, condition, parent, position);
            audioPlayer.Ended += audioPlayer.Destroy;

            return audioPlayer;
        }

        /**
         * <summary>AudioPlayer의 확장 메서드로서 클립을 로드하고 재생합니다</summary>
         * <param name="audioPlayer">AudioPlayer 인스턴스</param>
         * <param name="clipName">재생할 클립 이름 (plugins/audio 폴더의 ogg 파일 이름)</param>
         * <param name="volume">음량 (기본 1)</param>
         * <param name="loop">반복 재생 여부</param>
         * <returns>AudioClipPlayback 을 반환합니다. 재생할 수 없으면 null</returns>
         */
        public static AudioClipPlayback TryPlay(this AudioPlayer audioPlayer, string clipName, float volume = 1, bool loop = false)
        {
            if (audioPlayer == null || audioPlayer.SampleProvider is not ClipMixer mixer)
            {
                Log.Warn($"Cannot play audio clip '{clipName}': the audio player is unavailable.");
                return null;
            }

            if (!TryGetClip(clipName, out RawSourceSampleProvider source))
                return null;

            source.Loop = loop;

            AudioClipPlayback playback = new(clipName, source, volume);
            mixer.Add(playback);

            return playback;
        }

        public static IReadOnlyList<AudioClipPlayback> GetClips(this AudioPlayer audioPlayer)
        {
            if (audioPlayer == null || audioPlayer.SampleProvider is not ClipMixer mixer)
                return [];

            return mixer.Clips;
        }

        /**
         * <summary>일시정지된 클립을 포함하여 해당 이름의 클립이 남아있는지 확인합니다</summary>
         */
        public static bool HasClip(this AudioPlayer audioPlayer, string clipName) =>
            audioPlayer.GetClips().Any(clip => clip.Clip == clipName);

        public static void RemoveAllClips(this AudioPlayer audioPlayer)
        {
            foreach (AudioClipPlayback clip in audioPlayer.GetClips())
                clip.Stop();
        }

        private static bool TryGetClip(string clipName, out RawSourceSampleProvider source)
        {
            if (ShortClipCache.TryGet(clipName, out source, trimExtension: false))
                return true;

            string clipPath = Path.Combine(AudioDirectory, clipName + ".ogg");

            if (!File.Exists(clipPath))
                return false;

            try
            {
                if (ShortClipCache.AddFromFile(clipPath, clipName) != null &&
                    ShortClipCache.TryGet(clipName, out source, trimExtension: false))
                    return true;

                Log.Warn($"Cannot play audio clip '{clipName}': loading '{clipPath}' failed.");
            }
            catch (Exception exception)
            {
                Log.Error($"Failed to play audio clip '{clipName}' from '{clipPath}': {exception}");
            }

            source = null;
            return false;
        }
    }
}
