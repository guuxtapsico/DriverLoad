using System;
using System.IO;
using System.Security.Cryptography;
using System.Web.Script.Serialization;

namespace DriverLoad
{
    internal static partial class Tests
    {
        static bool Rejected(Action call)
        {
            try { call(); return false; }
            catch (InvalidDataException) { return true; }
        }

        static AppRelease ReleaseTests()
        {
            string exe = Path.GetFullPath("bin/DriverLoad.exe");
            string hash;
            using (var sha = SHA256.Create())
            using (var data = File.OpenRead(exe))
                hash = BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
            string tag = "v" + AppRelease.Current.ToString(3);
            string json = new JavaScriptSerializer().Serialize(new {
                tag_name = tag, draft = false, prerelease = false,
                assets = new[] { new { name = "DriverLoad.exe", state = "uploaded", size = new FileInfo(exe).Length,
                    digest = "sha256:" + hash, browser_download_url = "https://github.com/guuxtapsico/DriverLoad/releases/download/" + tag + "/DriverLoad.exe" } }
            });
            string repo = "{\"private\":false,\"full_name\":\"guuxtapsico/DriverLoad\",\"owner\":{\"id\":225074857}}";
            AppRelease.CheckOwner(repo);
            Check(Rejected(() => AppRelease.CheckOwner(repo.Replace("225074857", "1"))), "Rejeitar conta diferente");
            Version before = new Version("1.2.0.0");
            var candidate = AppRelease.Parse(json, before);
            Check(candidate.Version == AppRelease.Current, "Aceitar a próxima versão");
            Check(AppRelease.Parse(json, AppRelease.Current) == null, "Não reinstalar a mesma versão");
            Check(AppRelease.Parse(json, new Version("99999.0.0.0")) == null, "Não fazer downgrade");
            Check(AppRelease.Parse(json.Replace("\"prerelease\":false", "\"prerelease\":true"), before) == null, "Ignorar prévia");
            Check(AppRelease.Parse(json.Replace("\"draft\":false", "\"draft\":true"), before) == null, "Ignorar rascunho");
            Check(Rejected(() => AppRelease.Parse(json.Replace(hash,"inválido"), before)), "Rejeitar pacote sem SHA-256");
            Check(Rejected(() => AppRelease.Parse(json.Replace("github.com","example.org"), before)), "Só permitir origem oficial");
            Check(Rejected(() => AppRelease.Parse(json.Replace("DriverLoad.exe","outro.exe"), before)), "Rejeitar outro anexo");
            Check(!AppRelease.AllowedRedirect(new Uri("https://release-assets.githubusercontent.com.example.org/a")), "Bloquear host diferente");
            Check(AppRelease.AllowedRedirect(new Uri("https://release-assets.githubusercontent.com/a")), "CDN do GitHub");
            Check(Rejected(() => AppRelease.Copy(new MemoryStream(new byte[4]), new MemoryStream(), 3, null)), "Limitar tamanho");
            candidate.Verify(exe);
            var next = AppRelease.Parse(json.Replace(tag, "v1.10.0"), new Version("1.9.0.0"));
            Check(next.Version.Minor == 10 && (next.Version == AppRelease.Current || Rejected(() => next.Verify(exe))), "Exigir versão correspondente no executável");
            var invalid = AppRelease.Parse(json.Replace(hash, new string('0', 64)), before);
            Check(Rejected(() => invalid.Verify(exe)), "Rejeitar arquivo com conteúdo diferente");
            string root = Path.Combine("bin", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            string first = Path.Combine(root, "atual.exe"), second = Path.Combine(root, "novo.tmp");
            File.WriteAllText(first, "a");
            File.WriteAllText(second, "b");
            Check(Rejected(() => AppRelease.Swap(first, second, p => { throw new InvalidDataException(); })) &&
                File.ReadAllText(first) == "a", "Restaurar versão anterior ao falhar");
            File.WriteAllText(second, "b");
            string backup = AppRelease.Swap(first, second, p => Check(File.ReadAllText(p) == "b", "Iniciar a nova versão"));
            Check(File.ReadAllText(backup) == "a", "Preservar cópia de recuperação");
            File.Delete(first);
            File.Delete(backup);
            Directory.Delete(root);
            string future = "v" + AppRelease.Current.Major + "." + (AppRelease.Current.Minor + 1) + ".0";
            return AppRelease.Parse(json.Replace(tag, future), AppRelease.Current);
        }
    }
}
