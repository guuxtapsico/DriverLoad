using System;
using System.Runtime.InteropServices;

namespace DriverLoad
{
    internal static class GraphicsCheck
    {
        const int Feature11 = 0xB000;
        const int Hardware = 1, Sdk11 = 7;
        [DllImport("d3d11.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern int D3D11CreateDevice(IntPtr adapter, int driverType, IntPtr software, uint flags,
            IntPtr levels, uint count, int sdk, IntPtr device, out int level, IntPtr context);

        [DllImport("d3d12.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern int D3D12CreateDevice(IntPtr adapter, int level, ref Guid iid, IntPtr device);

        // Sem janela, contexto ou dispositivo persistente. Só consulta a GPU padrão.
        internal static void Probe(GameComponent system)
        {
            if (system.NeedsAttention) return;
            int level;
            try
            {
                bool dx11 = D3D11CreateDevice(IntPtr.Zero, Hardware, IntPtr.Zero, 0, IntPtr.Zero, 0, Sdk11,
                    IntPtr.Zero, out level, IntPtr.Zero) >= 0 && level >= Feature11;
                Guid iid = new Guid("189819f1-1db6-4b57-be54-1821339b85f7");
                bool dx12 = D3D12CreateDevice(IntPtr.Zero, Feature11, ref iid, IntPtr.Zero) >= 0;
                Describe(system, dx11, dx12);
            }
            catch (DllNotFoundException) { Unavailable(system); }
            catch (EntryPointNotFoundException) { Unavailable(system); }
            catch (BadImageFormatException) { Unavailable(system); }
        }

        internal static void Describe(GameComponent system, bool dx11, bool dx12)
        {
            system.Detail = "GPU padrão  •  Direct3D 11 " + (dx11 ? "disponível" : "não confirmado") +
                "  •  Direct3D 12 " + (dx12 ? "disponível" : "não confirmado");
            system.Hint = system.Detail + ".\n\nTeste com nível de recurso 11_0. Em PCs com mais de uma GPU, o jogo pode usar outro adaptador.\n\n" + system.Hint;
            if (!dx11)
            {
                system.Status = "Verificar GPU";
                system.NeedsAttention = true;
                system.Action = "Ver drivers";
            }
        }

        static void Unavailable(GameComponent system)
        {
            system.Detail = "O Windows não conseguiu testar a GPU padrão.";
            system.Status = "Verificar";
            system.NeedsAttention = true;
            system.Action = "Windows Update";
        }
    }
}
