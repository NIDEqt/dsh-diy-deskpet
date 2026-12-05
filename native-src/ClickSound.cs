using System;
using System.IO;
using System.Media;

namespace DeepSeekPet
{
    /// <summary>程序生成的轻柔“泡泡破裂”点击音，不依赖外部音频文件。</summary>
    internal static class ClickSound
    {
        private static readonly object Gate = new object();
        private static SoundPlayer _player;
        private static readonly System.Collections.Generic.Dictionary<string, SoundPlayer> Players =
            new System.Collections.Generic.Dictionary<string, SoundPlayer>();

        public static void Play()
        {
            Play(null);
        }

        /// <summary>播放自定义点击音；路径为空或文件不存在时退回内置泡泡音。</summary>
        public static void Play(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path))
                {
                    string resolved = path;
                    if (!Path.IsPathRooted(resolved))
                    {
                        resolved = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, resolved);
                    }
                    if (File.Exists(resolved))
                    {
                        lock (Gate)
                        {
                            SoundPlayer custom;
                            if (!Players.TryGetValue(resolved, out custom))
                            {
                                custom = new SoundPlayer(resolved);
                                Players[resolved] = custom;
                            }
                            custom.Play();
                        }
                        return;
                    }
                }

                lock (Gate)
                {
                    if (_player == null)
                    {
                        _player = new SoundPlayer(new MemoryStream(BuildWav()));
                    }
                    _player.Play();
                }
            }
            catch (Exception)
            {
            }
        }

        private static byte[] BuildWav()
        {
            const int rate = 44100;
            const double duration = 0.12;
            int sampleCount = (int)(rate * duration);

            using (MemoryStream stream = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(stream))
            {
                int dataSize = sampleCount * 2;
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + dataSize);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
                writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(rate);
                writer.Write(rate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                writer.Write(dataSize);

                double phase = 0;
                for (int i = 0; i < sampleCount; i++)
                {
                    double t = i / (double)rate;
                    // 快速起音 + 指数衰减，音高微微上滑，像小气泡“啵”地破开
                    double env = Math.Min(1.0, t / 0.004) * Math.Exp(-t * 26.0);
                    env *= Math.Max(0.0, 1.0 - t / duration);
                    double freq = 520.0 + 620.0 * Math.Min(1.0, t / 0.05);
                    phase += 2.0 * Math.PI * freq / rate;

                    double sample = Math.Sin(phase) * 0.55 + Math.Sin(phase * 2.02) * 0.12;
                    double value = sample * env * 0.34 * short.MaxValue;
                    if (value > short.MaxValue) value = short.MaxValue;
                    if (value < short.MinValue) value = short.MinValue;
                    writer.Write((short)value);
                }

                writer.Flush();
                return stream.ToArray();
            }
        }
    }
}
