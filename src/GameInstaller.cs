using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;

namespace DriverLoad
{
    // Catálogo fechado. A interface de elevação aceita somente um dos três IDs.
    internal sealed class GameInstaller
    {
        internal readonly string Id, Url, Hash, FileName;
        internal const string SetupHash = "8F47D7121EF6532AD9AD9901E44E237F5C30448B752028C58A9D19521414E40D";

        GameInstaller(string id, string url, string hash)
        {
            Id = id;
            Url = url;
            Hash = hash;
            FileName = Path.GetFileName(new Uri(url).AbsolutePath);
        }

        internal static GameInstaller Package(string id)
        {
            switch (id)
            {
                case GameComponents.Legacy: return new GameInstaller(id,
                    "https://download.microsoft.com/download/8/4/a/84a35bf1-dafe-4ae8-82af-ad2ae20b6b14/directx_Jun2010_redist.exe",
                    "053F76DCBB28802E23341B6A787E3B0791C0FA5C8D4D011B1044172DBF89C73B");
                case GameComponents.Framework: return new GameInstaller(id,
                    "https://download.visualstudio.microsoft.com/download/pr/2d6bb6b2-226a-4baa-bdec-798822606ff1/9b7b8746971ed51a1770ae4293618187/ndp48-web.exe",
                    "0BBA3094588C4BFEC301939985222A20B340BF03431563DEC8B2B4478B06FFFA");
                case GameComponents.Visual: return new GameInstaller(id,
                    "https://download.visualstudio.microsoft.com/download/pr/c5d455ba-0384-409f-a5c4-c8faba4b0205/7ACA0477C32519E54D888102ECF02495C8C05F83D61858A73BF75958DDC29835/VC_redist.x64.exe",
                    "7ACA0477C32519E54D888102ECF02495C8C05F83D61858A73BF75958DDC29835");
                default: return null;
            }
        }

        internal static bool Matches(Stream stream, string expected)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "") == expected;
        }

        internal void Fetch(string destination, Action<string> progress)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            var request = (HttpWebRequest)WebRequest.Create(Url);
            request.AllowAutoRedirect = false;
            request.Timeout = 45000;
            request.ReadWriteTimeout = 45000;
            using (var response = (HttpWebResponse)request.GetResponse())
            {
                if (response.StatusCode != HttpStatusCode.OK)
                    throw new InvalidOperationException("O download da Microsoft não foi concluído.");
                using (var input = response.GetResponseStream())
                using (var output = new FileStream(destination, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
                {
                    byte[] buffer = new byte[81920];
                    int read, last = -1;
                    while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        output.Write(buffer, 0, read);
                        if (output.Length > 125829120) throw new InvalidDataException("Tamanho inesperado do instalador.");
                        if (response.ContentLength <= 0) continue;
                        int percent = (int)(100 * output.Length / response.ContentLength);
                        if (percent == last) continue;
                        last = percent;
                        progress("Baixando da Microsoft… " + percent + "%");
                    }
                    progress("Verificando o pacote da Microsoft…");
                    output.Position = 0;
                    if (!Matches(output, Hash)) throw new InvalidDataException("O instalador mudou. Atualize o DriverLoad antes de tentar novamente.");
                }
            }
        }

        static int RunVerified(string path, string hash, string args)
        {
            using (var handle = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (!Matches(handle, hash)) throw new InvalidDataException("A verificação do instalador falhou.");
                var start = new ProcessStartInfo(path, args) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(path) };
                using (var child = Process.Start(start))
                {
                    child.WaitForExit();
                    return child.ExitCode;
                }
            }
        }

        internal int Install(Action<string> progress)
        {
            var check = GameComponents.Read().SingleOrDefault(x => x.Id == Id);
            if (check == null || check.Action == null || check.Action == "Ver suporte")
                throw new InvalidOperationException("Este pacote não é necessário ou já foi substituído. Faça outra análise.");

            // Instalação elevada em pasta protegida, sem reaproveitar arquivos da pasta de downloads.
            string directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                "DriverLoad-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                string path = Path.Combine(directory, FileName);
                progress("Baixando " + check.Name + "…");
                Fetch(path, progress);
                string args = "/passive /norestart";
                string expected = Hash;
                if (Id == GameComponents.Visual) args = (check.Action == "Reparar" ? "/repair " : "/install ") + args;
                if (Id == GameComponents.Legacy)
                {
                    progress("Preparando as bibliotecas do DirectX…");
                    if (RunVerified(path, Hash, "/Q /T:\"" + directory + "\"") != 0)
                        throw new InvalidOperationException("Não foi possível extrair o DirectX.");
                    path = Path.Combine(directory, "DXSETUP.exe");
                    expected = SetupHash;
                    args = "/silent";
                }
                progress("Instalando " + check.Name + "…");
                int result = RunVerified(path, expected, args);
                if (result == 3010 || (Id == GameComponents.Legacy && result == 1)) return 3010;
                if (result == 1223 || result == 1602) return 1223;
                if (result != 0) throw new InvalidOperationException("O instalador da Microsoft retornou 0x" + result.ToString("X8") + ".");
                var after = GameComponents.Read().SingleOrDefault(x => x.Id == Id);
                if (after == null || after.Action != null)
                    throw new InvalidOperationException("O instalador terminou, mas os componentes ainda não foram confirmados. Reinicie e analise novamente.");
                return 0;
            }
            finally
            {
                try
                {
                    foreach (string file in Directory.GetFiles(directory)) File.Delete(file);
                    Directory.Delete(directory);
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }
}
