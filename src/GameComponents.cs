using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Win32;

namespace DriverLoad
{
    internal sealed class GameComponent
    {
        internal string Id, Name, Detail, Status, Action, Hint;
        internal bool NeedsAttention;
    }

    internal sealed partial class Inventory
    {
        internal List<GameComponent> Games = new List<GameComponent>();
    }

    internal static class GameComponents
    {
        internal const string Windows = "system", Legacy = "directx", Visual = "vc64", Framework = "net48";
        internal static readonly Version Redist = new Version(14, 52, 37025, 0);
        static readonly string[] Native = { "d3d11.dll", "d3d12.dll", "dxgi.dll", "d3dcompiler_47.dll" };
        static readonly string[] Older = { "d3dx9_43.dll", "d3dx10_43.dll", "d3dx11_43.dll", "d3dcompiler_43.dll", "xinput1_3.dll", "xaudio2_7.dll" };
        static readonly string[] Runtime = { "vcruntime140.dll", "vcruntime140_1.dll", "msvcp140.dll" };

        static string RegistryValue(string key, string field)
        {
            foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                try
                {
                    using (var registry = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
                    using (var sub = registry.OpenSubKey(key))
                    {
                        string value = sub == null ? "" : Convert.ToString(sub.GetValue(field));
                        if (value.Length > 0) return value;
                    }
                }
                catch (System.Security.SecurityException) { }
                catch (UnauthorizedAccessException) { }
                catch (IOException) { }
            }
            return "";
        }

        internal static List<GameComponent> Read()
        {
            string system = Environment.SystemDirectory;
            if (Environment.Is64BitOperatingSystem && !Environment.Is64BitProcess)
                system = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Sysnative");
            const string vc = @"SOFTWARE\Microsoft\VisualStudio\14.0\VC\Runtimes\x64";
            const string fx = @"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full";
            int release;
            Int32.TryParse(RegistryValue(fx, "Release"), out release);
            return Inspect(file => File.Exists(Path.Combine(system, file)), Environment.Is64BitOperatingSystem,
                release, RegistryValue(vc, "Version"), RegistryValue(vc, "Installed") == "1");
        }

        internal static List<GameComponent> Inspect(Func<string, bool> exists, bool x64, int release, string vcVersion, bool registered)
        {
            var list = new List<GameComponent>();
            string[] systemMissing = Native.Where(f => !exists(f)).ToArray();
            string[] dxMissing = Older.Where(f => !exists(f)).ToArray();
            bool net = release >= 528040;
            bool vc = Runtime.All(exists);
            Version version;
            bool known = Version.TryParse((vcVersion ?? "").TrimStart('v', 'V'), out version);
            bool newer = known && version > Redist;
            bool canUpdate = known && registered && version < Redist && version.Major == 14;
            bool repair = known && registered && version == Redist && !vc;
            list.Add(new GameComponent {
                Id = Windows, Name = "DirectX 11 e 12", NeedsAttention = systemMissing.Length != 0,
                Detail = "Bibliotecas gráficas do Windows. O suporte da GPU pode variar.",
                Hint = "Arquivos verificados no Windows\n" + String.Join(", ", Native) +
                    "\n\nO Windows Update distribui as atualizações desses componentes. O pacote de junho de 2010 não os substitui.",
                Status = systemMissing.Length == 0 ? "Detectado" : "Verificar",
                Action = systemMissing.Length == 0 ? null : "Windows Update"
            });
            list.Add(new GameComponent {
                Id = Framework, Name = ".NET Framework " + (release >= 533320 ? "4.8.1" : "4.8"),
                Detail = "Requisito do instalador do ReShade.", NeedsAttention = !net,
                Status = net ? "Instalado" : release == 0 ? "Não detectado" : "Atualizar",
                Action = net ? null : "Baixar e instalar",
                Hint = "O ReShade requer o .NET Framework 4.8 ou superior. A verificação consulta o valor Release no Registro."
            });
            if (!x64) return list;
            string shownVersion = known ? "  •  " + version.ToString() : "";
            string vcAction = newer && !vc ? "Ver suporte" : repair ? "Reparar" : !vc ? "Baixar e instalar" : canUpdate ? "Atualizar" : null;
            list.Add(new GameComponent {
                Id = Visual, Name = "Visual C++ v14 (x64)",
                Detail = "Usado por alguns jogos e complementos." + shownVersion,
                NeedsAttention = !vc || canUpdate, Action = vcAction,
                Status = !vc ? (registered ? "Incompleto" : "Não detectado") : canUpdate ? "Atualizar" : "Detectado",
                Hint = "Bibliotecas x64\n" + String.Join(", ", Runtime) +
                    "\n\nO DriverLoad compara a versão com o pacote verificado " + Redist + ". Uma versão mais recente é preservada."
            });
            list.Add(new GameComponent {
                Id = Legacy, Name = "DirectX legado (junho de 2010)",
                Detail = "Opcional para jogos e mods antigos que pedem D3DX, XInput ou XAudio.",
                Status = dxMissing.Length == 0 ? "Detectado" : "Opcional",
                Action = dxMissing.Length == 0 ? null : "Baixar e instalar",
                Hint = (dxMissing.Length > 0 ? "Arquivos não encontrados\n" + String.Join(", ", dxMissing) : "Bibliotecas x64\n" + String.Join(", ", Older)) +
                    "\n\nPacote opcional de 96 MB. Instale se o jogo pedir uma dessas bibliotecas. Ele não atualiza o DirectX 11 ou 12 e não pode ser desinstalado separadamente."
            });
            return list;
        }
    }
}
