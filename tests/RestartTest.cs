using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;

namespace DriverLoad
{
    // Este executável de teste só roda em uma subpasta de bin. Não abre janelas nem usa a rede.
    internal static class RestartTest
    {
        public static int Main(string[] args)
        {
            if (args.Length == 0)
            {
                if (Environment.GetEnvironmentVariable("DRIVERLOAD_PROBE_FAIL") == "1") return 1;
                AppRelease.SignalReady();
                return 0;
            }
            string exe = Assembly.GetExecutingAssembly().Location;
            string stage = exe + ".tmp";
            File.Copy(exe, stage);
            var package = new AppRelease { Version = AppRelease.Current, Size = new FileInfo(stage).Length };
            using (var sha = SHA256.Create())
            using (var input = File.OpenRead(stage))
                package.Hash = BitConverter.ToString(sha.ComputeHash(input)).Replace("-", "");
            package.Verify(stage);
            Environment.SetEnvironmentVariable("DRIVERLOAD_PROBE_FAIL", "1");
            try
            {
                AppRelease.Swap(exe, stage, package.StartNewVersion);
                throw new Exception("Falha simulada não detectada.");
            }
            catch (InvalidOperationException) { package.Verify(exe); }
            Environment.SetEnvironmentVariable("DRIVERLOAD_PROBE_FAIL", null);
            File.Copy(exe, stage);
            string backup = AppRelease.Swap(exe, stage, package.StartNewVersion);
            package.Verify(exe);
            package.Verify(backup);
            Console.WriteLine("Troca, reabertura e restauração local passaram.");
            return 0;
        }
    }
}
