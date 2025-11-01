using System;
using System.IO;
using System.Diagnostics;
using System.Threading.Tasks;
using Whisper.net;
using Whisper.net.Ggml;

class Program
{
    static async Task Main()
    {
        // 1) Ensure model exists (English base)
        Directory.CreateDirectory("models");
        var modelPath = Path.Combine("models", "ggml-base.en.bin");
        if (!File.Exists(modelPath))
        {
            Console.WriteLine("Downloading Whisper model (~140MB)...");
            using var http = new System.Net.Http.HttpClient();
            var bytes = await http.GetByteArrayAsync("https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-base.en.bin");
            await File.WriteAllBytesAsync(modelPath, bytes);
        }

        // 2) Record exactly 5s with SoX and WAIT for it to finish
        Console.WriteLine("Recording 5 seconds...");
        var wavPath = "test.wav";
        if (File.Exists(wavPath)) File.Delete(wavPath);

        using (var sox = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "sox",
                Arguments = "-q -d -c 1 -r 16000 -b 16 test.wav trim 0 5",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            }
        })
        {
            sox.Start();
            sox.WaitForExit();
        }

        var len = new FileInfo(wavPath).Length;
        if (len < 100_000) // ~100 KB minimum sanity check
        {
            Console.WriteLine("Recording failed or was too short/silent. Try again speaking closer to mic.");
            return;
        }

        // 3) Transcribe
        Console.WriteLine("Processing audio...");
        using var factory = WhisperFactory.FromPath(modelPath);
        using var processor = factory.CreateBuilder()
                                    .WithLanguage("en")     // change to "tr" for Turkish
                                    .Build();

        using var wave = File.OpenRead(wavPath);

        Console.WriteLine("\n===== TRANSCRIPT =====");
        await foreach (var seg in processor.ProcessAsync(wave))
        {
            if (!string.IsNullOrWhiteSpace(seg.Text))
                Console.Write(seg.Text);
        }
        Console.WriteLine("\n======================");
    }
}
