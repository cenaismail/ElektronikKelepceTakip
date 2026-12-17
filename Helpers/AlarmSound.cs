using System.IO;
using System.Media;

namespace ElektronikKelepceTakip.Helpers
{
    // Windows ses ayarlarından bağımsız, uygulamanın kendi ürettiği iki tonlu alarm sesi
    public static class AlarmSound
    {
        private static readonly SoundPlayer Player = CreatePlayer();
        private static DateTime _lastPlayed = DateTime.MinValue;

        public static void Play()
        {
            // Aynı anda birden fazla kritik alarm gelirse ses üst üste binmesin
            if ((DateTime.Now - _lastPlayed).TotalSeconds < 2)
                return;

            _lastPlayed = DateTime.Now;
            try
            {
                Player.Play();   // Arka planda çalar, uygulamayı bekletmez
            }
            catch
            {
                // Ses aygıtı yoksa sessizce devam et
            }
        }

        private static SoundPlayer CreatePlayer()
        {
            var player = new SoundPlayer(new MemoryStream(CreateWave()));
            player.Load();
            return player;
        }

        // 16 bit, tek kanal bir WAV dosyasını bellekte oluşturur: bip (880 Hz) - bip (660 Hz) - bip (880 Hz)
        private static byte[] CreateWave()
        {
            const int sampleRate = 44100;
            var tones = new (double Frequency, double Seconds)[]
            {
                (880, 0.18), (0, 0.06), (660, 0.18), (0, 0.06), (880, 0.18)
            };

            int totalSamples = tones.Sum(t => (int)(t.Seconds * sampleRate));
            int dataSize = totalSamples * 2;

            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);

            // WAV başlığı
            writer.Write("RIFF"u8.ToArray());
            writer.Write(36 + dataSize);
            writer.Write("WAVE"u8.ToArray());
            writer.Write("fmt "u8.ToArray());
            writer.Write(16);
            writer.Write((short)1);              // PCM
            writer.Write((short)1);              // Tek kanal
            writer.Write(sampleRate);
            writer.Write(sampleRate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write("data"u8.ToArray());
            writer.Write(dataSize);

            // Ses örnekleri
            foreach (var (frequency, seconds) in tones)
            {
                int count = (int)(seconds * sampleRate);
                for (int i = 0; i < count; i++)
                {
                    double fade = Math.Min(1, Math.Min(i, count - i) / (sampleRate * 0.01));   // Başta ve sonda tıklama olmasın
                    double sample = frequency == 0 ? 0 : Math.Sin(2 * Math.PI * frequency * i / sampleRate) * 0.35 * fade;
                    writer.Write((short)(sample * short.MaxValue));
                }
            }

            writer.Flush();
            return stream.ToArray();
        }
    }
}
