using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Text.RegularExpressions;

namespace DriverLoad
{
    internal sealed class Module
    {
        internal string Part = "";
        internal int Type, Configured, Speed;
        internal long Bytes;

        // Os padrões são restritos a famílias cujo código contém a taxa DDR.
        // A leitura do firmware pode repetir a taxa configurada mesmo com perfil XMP.
        internal int ModelRate
        {
            get
            {
                string code = (Part ?? "").Trim().ToUpperInvariant();
                var match = Regex.Match(code, @"^AX4U(?<rate>2666|3000|3200|3600)(?:4|8|16|32)G\d{2}[A-Z0-9-]+$");
                if (!match.Success) match = Regex.Match(code, @"^CM[A-Z0-9]{1,3}\d+GX[45]M\d[A-Z]?(?<rate>\d{4})[CZ]\d{2}[A-Z0-9]*$");
                if (!match.Success) match = Regex.Match(code, @"^KF[45](?<rate>\d{2})C\d{2}[A-Z0-9/-]+$");
                if (!match.Success) return 0;
                string digits = match.Groups["rate"].Value;
                int value = Int32.Parse(digits) * (digits.Length == 2 ? 100 : 1);
                return Valid(value) ? value : 0;
            }
        }
        internal static bool Valid(int rate) { return rate >= 400 && rate <= 16000; }
        internal int Reference { get { return ModelRate > 0 ? ModelRate : Valid(Speed) ? Speed : 0; } }
        internal string Kind
        {
            get
            {
                switch (Type)
                {
                    case 24: return "DDR3";
                    case 26: return "DDR4";
                    case 30: return "LPDDR4";
                    case 34: return "DDR5";
                    case 35: return "LPDDR5";
                    default: return "";
                }
            }
        }
    }

    internal sealed class Recommendation
    {
        internal string Title, Detail;
        internal int Current, Target;
    }

    internal sealed partial class Inventory
    {
        internal string Cpu = "", Board = "";
        internal int Cores, Threads;
        internal List<Module> Ram = new List<Module>();

        internal string RamSize
        {
            get
            {
                if (Ram.Count == 0 || Ram.Any(m => m.Bytes <= 0)) return "Capacidade indisponível";
                return (Ram.Sum(m => m.Bytes) / 1073741824.0).ToString("0.#") + " GB" +
                    (Ram.Select(m => m.Kind).Distinct().Count() == 1 ? " " + Ram[0].Kind : "");
            }
        }

        internal int RamRate
        {
            get
            {
                return Ram.Count > 0 && Module.Valid(Ram[0].Configured) && Ram.All(m => m.Configured == Ram[0].Configured)
                    ? Ram[0].Configured : 0;
            }
        }

        internal string RamSummary
        {
            get
            {
                if (Ram.Count == 0) return "Dados indisponíveis";
                string layout = Ram.Count + (Ram.Count == 1 ? " módulo" : " módulos");
                if (Ram.All(m => m.Bytes > 0 && m.Bytes == Ram[0].Bytes))
                    layout = Ram.Count + " × " + (Ram[0].Bytes / 1073741824.0).ToString("0.#") + " GB";
                return layout + "  •  " + (RamRate > 0 ? RamRate + " MT/s" : "Taxa incerta");
            }
        }

        internal int RamReference
        {
            get
            {
                if (RamRate == 0 || Ram.Any(m => m.Reference == 0)) return 0;
                // O módulo mais lento limita a comparação em kits mistos.
                return Ram.Min(m => m.Reference);
            }
        }

        internal string MemoryNote
        {
            get
            {
                if (RamReference == 0) return "Faltam dados para comparar a velocidade da memória.";
                if (Ram.Any(m => m.ModelRate == 0) && RamReference == RamRate)
                    return "A taxa coincide com a informada pelo firmware. Perfis adicionais podem não aparecer no Windows.";
                return "Memória configurada em " + RamRate + " MT/s. Referência dos módulos de " + RamReference + " MT/s.";
            }
        }

        internal List<Recommendation> Suggestions()
        {
            var list = new List<Recommendation>();
            int target = RamReference;
            if (target > RamRate * 1.02 && Ram.All(m => m.Type == 24 || m.Type == 26 || m.Type == 34))
            {
                bool model = Ram.All(m => m.ModelRate != 0);
                list.Add(new Recommendation {
                    Title = "Confira o perfil da memória RAM", Current = RamRate, Target = target,
                    Detail = "A memória está configurada abaixo da taxa " + (model ? "indicada pelo modelo dos módulos." : "informada pelo firmware.") +
                        " Um perfil compatível pode melhorar o desempenho.\n\nConfira os limites da placa-mãe e do processador antes de avaliar " +
                        (Ram.All(m => m.Type == 26) ? "o perfil XMP" : "um perfil XMP ou EXPO") +
                        " na BIOS. O DriverLoad não altera essas configurações."
                });
            }
            if (Devices.Any(d => d.BasicDisplay))
                list.Add(new Recommendation { Title = "Verifique o driver de vídeo", Detail =
                    "O Windows usa o adaptador básico de vídeo. Confira se há um pacote para a sua placa em Atualizações." });
            if (Devices.Any(d => d.Code == 14))
                list.Add(new Recommendation { Title = "Reinicie para concluir a configuração", Detail =
                    "Salve seu trabalho e reinicie o computador. Depois, faça outra análise para conferir os dispositivos." });
            return list;
        }

        static void OptionalQuery(string sql, Action<ManagementObject> read)
        {
            try { Query(sql, read); }
            catch (ManagementException) { }
            catch (UnauthorizedAccessException) { }
            catch (System.Runtime.InteropServices.COMException) { }
        }

        static int Rate(object value)
        {
            int rate;
            return Int32.TryParse(Convert.ToString(value), out rate) && Module.Valid(rate) ? rate : 0;
        }

        void ReadHardware()
        {
            OptionalQuery("SELECT Name, NumberOfCores, NumberOfLogicalProcessors FROM Win32_Processor", row =>
            {
                Cpu = Regex.Replace(Convert.ToString(row["Name"]).Replace("(R)", "").Replace("(TM)", "").Trim(),
                    @"\s+(\d+-Core Processor|CPU @ .*|with Radeon Graphics)$", "", RegexOptions.IgnoreCase);
                Cpu = Regex.Replace(Cpu, @"\s+", " ");
                Cores += Convert.ToInt32(row["NumberOfCores"]);
                Threads += Convert.ToInt32(row["NumberOfLogicalProcessors"]);
            });
            OptionalQuery("SELECT Product FROM Win32_BaseBoard", row => Board = Convert.ToString(row["Product"]).Trim());
            OptionalQuery("SELECT PartNumber, Capacity, SMBIOSMemoryType, Speed, ConfiguredClockSpeed FROM Win32_PhysicalMemory", row =>
            {
                Ram.Add(new Module {
                    Part = Convert.ToString(row["PartNumber"]).Trim(), Bytes = Convert.ToInt64(row["Capacity"]),
                    Type = Convert.ToInt32(row["SMBIOSMemoryType"]), Speed = Rate(row["Speed"]),
                    Configured = Rate(row["ConfiguredClockSpeed"])
                });
            });
        }
    }
}
