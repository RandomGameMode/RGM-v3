using System;
using System.IO;
using NAudio.Wave;
using NVorbis;
using SecretLabNAudio.Core.FileReading;

namespace RGM.API.Features
{
    /**
     * <summary>SecretLabNAudio 에서 ogg 파일을 읽을 수 있도록 NVorbis 디코더를 제공합니다</summary>
     */
    internal sealed class OggReaderFactory : IAudioReaderFactory
    {
        public AudioReaderFactoryResult FromPath(string path) => new VorbisWaveStream(new VorbisReader(path));

        public AudioReaderFactoryResult FromStream(Stream stream, bool closeOnDispose) =>
            new VorbisWaveStream(new VorbisReader(stream, closeOnDispose));
    }

    /**
     * <summary>NVorbis 디코더를 32비트 IEEE float 형식의 WaveStream 으로 노출합니다</summary>
     */
    internal sealed class VorbisWaveStream : WaveStream
    {
        private readonly VorbisReader _reader;
        private float[] _sampleBuffer = [];

        public VorbisWaveStream(VorbisReader reader)
        {
            _reader = reader;
            WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(reader.SampleRate, reader.Channels);
        }

        public override WaveFormat WaveFormat { get; }

        public override long Length => _reader.TotalSamples * WaveFormat.BlockAlign;

        public override long Position
        {
            get => _reader.SamplePosition * WaveFormat.BlockAlign;
            set
            {
                if (value < 0)
                    throw new ArgumentOutOfRangeException(nameof(value));

                long targetSample = value / WaveFormat.BlockAlign;
                if (targetSample == _reader.SamplePosition)
                    return;

                // NVorbis 0.10.5 는 페이지 테이블이 초기화되기 전에 0으로 시크하면
                // StreamPageReader.FindFirstDataPage() 에서 ArgumentOutOfRangeException 이 발생합니다
                if (targetSample == 0)
                    _ = _reader.TotalSamples;

                _reader.SamplePosition = targetSample;
            }
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            // NVorbis 는 채널 수의 배수 단위로만 샘플을 읽을 수 있습니다
            int sampleCount = count / sizeof(float);
            sampleCount -= sampleCount % WaveFormat.Channels;

            if (_sampleBuffer.Length < sampleCount)
                _sampleBuffer = new float[sampleCount];

            int read = _reader.ReadSamples(_sampleBuffer, 0, sampleCount);
            Buffer.BlockCopy(_sampleBuffer, 0, buffer, offset, read * sizeof(float));

            return read * sizeof(float);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _reader.Dispose();

            base.Dispose(disposing);
        }
    }
}
