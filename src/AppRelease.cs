using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace DriverLoad
{
    internal sealed class AppRelease
    {
        const string Repo = "guuxtapsico/DriverLoad";
        const string Api = "https://api.github.com/repos/" + Repo;
        const string ReadyVariable = "DRIVERLOAD_UPDATE_READY";
        const long Limit = 64L * 1024 * 1024;
        internal static readonly Version Current = Assembly.GetExecutingAssembly().GetName().Version;
        internal Version Version;
        internal string Url, Hash;
        internal long Size;

        static Dictionary<string, object> Json(string json)
        {
            return new JavaScriptSerializer { MaxJsonLength = 1048576, RecursionLimit = 32 }
                .Deserialize<Dictionary<string, object>>(json);
        }

        internal static void CheckOwner(string json)
        {
            var repo = Json(json);
            var owner = (Dictionary<string, object>)repo["owner"];
            if ((bool)repo["private"] || !String.Equals((string)repo["full_name"], Repo, StringComparison.OrdinalIgnoreCase)
                || Convert.ToInt64(owner["id"]) != 225074857L)
                throw new InvalidDataException("A origem da atualização não foi confirmada.");
        }

        internal static AppRelease Parse(string json, Version installed)
        {
            var release = Json(json);
            if ((bool)release["draft"] || (bool)release["prerelease"]) return null;
            string tag = (string)release["tag_name"];
            if (!Regex.IsMatch(tag, @"\Av?[0-9]{1,5}\.[0-9]{1,5}\.[0-9]{1,5}\z"))
                throw new InvalidDataException("Use uma versão no formato v1.3.0.");
            Version version = new Version(tag.TrimStart('v') + ".0");
            if (version <= installed) return null;
            string url = "https://github.com/" + Repo + "/releases/download/" + tag + "/DriverLoad.exe";
            var files = ((System.Collections.IEnumerable)release["assets"]).Cast<Dictionary<string, object>>()
                .Where(a => (string)a["name"] == "DriverLoad.exe" && (string)a["state"] == "uploaded").ToList();
            if (files.Count != 1) throw new InvalidDataException("O executável ainda não está publicado nesta versão.");
            var asset = files[0];
            object value;
            string digest = asset.TryGetValue("digest", out value) ? value as string : null;
            long length = Convert.ToInt64(asset["size"]);
            if (length < 1 || length > Limit || (string)asset["browser_download_url"] != url ||
                !Regex.IsMatch(digest ?? "", @"\Asha256:[0-9a-fA-F]{64}\z"))
                throw new InvalidDataException("Os dados de verificação do executável estão incompletos.");
            return new AppRelease { Version = version, Url = url, Hash = digest.Substring(7).ToUpperInvariant(), Size = length };
        }

        internal static AppRelease Latest()
        {
            CheckOwner(ReadJson(Api));
            return Parse(ReadJson(Api + "/releases/latest"), Current);
        }

        static HttpWebResponse Request(Uri uri, bool json)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            var request = (HttpWebRequest)WebRequest.Create(uri);
            request.UserAgent = "DriverLoad/" + Current.ToString(3);
            request.Accept = json ? "application/vnd.github+json" : "application/octet-stream";
            request.AllowAutoRedirect = false;
            request.Timeout = request.ReadWriteTimeout = json ? 10000 : 30000;
            return (HttpWebResponse)request.GetResponse();
        }

        static string ReadJson(string url)
        {
            using (var response = Request(new Uri(url), true))
            {
                if (response.StatusCode != HttpStatusCode.OK) throw new InvalidDataException("Resposta inesperada do GitHub.");
                using (var output = new MemoryStream())
                using (var input = response.GetResponseStream())
                {
                    Copy(input, output, 1048576, null);
                    return Encoding.UTF8.GetString(output.ToArray());
                }
            }
        }

        internal static void Copy(Stream input, Stream output, long max, Action<int> progress)
        {
            byte[] buffer = new byte[65536];
            int n, last = -1;
            long count = 0;
            while ((n = input.Read(buffer, 0, buffer.Length)) > 0)
            {
                count += n;
                if (count > max) throw new InvalidDataException("O arquivo é maior que o publicado.");
                output.Write(buffer, 0, n);
                int percent = (int)(100 * count / max);
                if (progress != null && percent != last) progress(percent);
                last = percent;
            }
        }

        internal static bool AllowedRedirect(Uri uri)
        {
            return uri.IsAbsoluteUri && uri.Scheme == "https" && uri.IsDefaultPort && uri.UserInfo.Length == 0 &&
                (uri.Host == "release-assets.githubusercontent.com" || uri.Host == "objects.githubusercontent.com" ||
                 uri.Host == "github-releases.githubusercontent.com");
        }

        void Download(Stream output, Action<int> progress)
        {
            Uri uri = new Uri(Url);
            for (int i = 0; i < 4; i++)
            {
                using (var response = Request(uri, false))
                {
                    if (response.StatusCode == HttpStatusCode.OK)
                    {
                        using (var input = response.GetResponseStream()) Copy(input, output, Size, progress);
                        return;
                    }
                    Uri next;
                    if ((int)response.StatusCode < 300 || (int)response.StatusCode >= 400 ||
                        !Uri.TryCreate(response.Headers["Location"], UriKind.Absolute, out next) || !AllowedRedirect(next))
                        throw new InvalidDataException("O endereço do download não foi confirmado.");
                    uri = next;
                }
            }
            throw new InvalidDataException("O GitHub redirecionou o download muitas vezes.");
        }

        internal void Verify(string path)
        {
            using (var input = File.OpenRead(path))
                if (input.Length != Size || !GameInstaller.Matches(input, Hash))
                    throw new InvalidDataException("O download não corresponde ao arquivo publicado no GitHub.");
            var name = AssemblyName.GetAssemblyName(path);
            if (name.Name != "DriverLoad" || name.Version != Version)
                throw new InvalidDataException("O nome ou a versão do aplicativo não corresponde à publicação.");
        }

        internal void Install(Action<int> progress)
        {
            var latest = Latest();
            if (latest == null || latest.Version != Version || latest.Hash != Hash || latest.Url != Url || latest.Size != Size)
                throw new InvalidDataException("A publicação mudou. Verifique novamente a versão disponível.");
            string current = Assembly.GetExecutingAssembly().Location;
            string stage = current + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var output = new FileStream(stage, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    Download(output, progress);
                    output.Flush(true);
                }
                Verify(stage);
                progress(101);
                Swap(current, stage, StartNewVersion);
            }
            finally
            {
                try { if (File.Exists(stage)) File.Delete(stage); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        internal static string Swap(string current, string stage, Action<string> start)
        {
            string backup = current + "." + Guid.NewGuid().ToString("N") + ".bak";
            File.Replace(stage, current, backup);
            try { start(current); }
            catch
            {
                // O processo atual ainda pode estar mapeado no .bak. Restaure uma cópia.
                File.Copy(backup, stage);
                File.Replace(stage, current, null);
                try { File.Delete(backup); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                throw;
            }
            return backup;
        }

        internal void StartNewVersion(string path)
        {
            using (var file = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                Verify(path);
                string token = Guid.NewGuid().ToString("N");
                using (var ready = new EventWaitHandle(false, EventResetMode.ManualReset, "Local\\DriverLoad-" + token))
                {
                    var start = new ProcessStartInfo(path) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(path) };
                    start.EnvironmentVariables[ReadyVariable] = token;
                    using (var child = Process.Start(start))
                    {
                        for (int i = 0; i < 150; i++)
                        {
                            if (ready.WaitOne(100)) return;
                            if (child.HasExited) break;
                        }
                        throw new InvalidOperationException("A nova versão não confirmou a abertura. A anterior será restaurada.");
                    }
                }
            }
        }

        internal static void SignalReady()
        {
            string token = Environment.GetEnvironmentVariable(ReadyVariable);
            if (String.IsNullOrEmpty(token)) return;
            Environment.SetEnvironmentVariable(ReadyVariable, null);
            if (!Regex.IsMatch(token, @"\A[0-9a-f]{32}\z")) return;
            try
            {
                using (var ready = EventWaitHandle.OpenExisting("Local\\DriverLoad-" + token)) ready.Set();
            }
            catch (WaitHandleCannotBeOpenedException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
