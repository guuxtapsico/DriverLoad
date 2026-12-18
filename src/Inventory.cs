using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Text.RegularExpressions;

namespace DriverLoad
{
    internal sealed class Device
    {
        internal string Name, Category, Version, Provider, Date;
        internal string[] Ids = new string[0];
        internal int Code;
        internal bool BasicDisplay;
        internal bool Missing { get { return Code == 28; } }
        internal bool Review { get { return !Missing && (Code != 0 || BasicDisplay); } }
        internal string Advice
        {
            get
            {
                switch (Code)
                {
                    case 0: return BasicDisplay ? "O Windows usa o driver de vídeo básico. Procure o pacote da sua placa no site do fabricante." :
                        "O Windows reconheceu o dispositivo e não informou erros.";
                    case 14: return "Reinicie o computador para concluir a configuração.";
                    case 22: return "Dispositivo desativado. Confira se deseja ativá-lo no Gerenciador de Dispositivos.";
                    case 28: return "O Windows não conseguiu instalar um driver. Confira as atualizações opcionais ou o suporte do fabricante.";
                    case -1: return "O Windows não informou o estado deste dispositivo.";
                    default: return "O Windows informou o código " + Code + ". Verifique as propriedades no Gerenciador de Dispositivos.";
                }
            }
        }
    }

    internal sealed partial class Inventory
    {
        internal const string Video = "Vídeo", Audio = "Áudio", Network = "Rede", Radio = "Bluetooth", Camera = "Câmera";
        internal List<Device> Devices = new List<Device>();
        internal bool VersionsRead = true;
        internal string OS = "Windows";

        internal static string Category(string cls)
        {
            switch ((cls ?? "").Trim().ToUpperInvariant())
            {
                case "DISPLAY": return Video;
                case "MEDIA": return Audio;
                case "NET": return Network;
                case "BLUETOOTH": return Radio;
                case "CAMERA": return Camera;
                default: return null;
            }
        }

        // Só inferimos a classe de dispositivos sem driver e sem classe definida.
        internal static string Classify(string cls, string id, string[] ids, int code)
        {
            if (Regex.IsMatch(id, @"^(SWD|SW|ROOT|BTHENUM|BTHLEDEVICE|BTH)\\", RegexOptions.IgnoreCase)) return null;
            string known = Category(cls);
            if (known != null) return known;
            if (code != 28 || !(String.IsNullOrWhiteSpace(cls) || String.Equals(cls, "Unknown", StringComparison.OrdinalIgnoreCase))) return null;
            foreach (var raw in ids)
            {
                string item = raw.ToUpperInvariant();
                if (item.StartsWith(@"PCI\CC_03")) return Video;
                if (item.StartsWith(@"PCI\CC_02")) return Network;
                if (item.StartsWith(@"HDAUDIO\FUNC_01") || item.StartsWith(@"PCI\CC_0403") ||
                    item.StartsWith(@"PCI\CC_0401") || item.StartsWith(@"USB\CLASS_01")) return Audio;
                if (item.StartsWith(@"USB\CLASS_0E")) return Camera;
                if (item.StartsWith(@"USB\CLASS_E0&SUBCLASS_01&PROT_01")) return Radio;
            }
            return null;
        }

        static void Query(string query, Action<ManagementObject> visit)
        {
            using (var s = new ManagementObjectSearcher(query))
            using (var results = s.Get())
                foreach (ManagementObject row in results)
                    using (row) visit(row);
        }

        internal static Inventory Read()
        {
            var inv = new Inventory();
            inv.ReadHardware();
            inv.Games = GameComponents.Read();
            GraphicsCheck.Probe(inv.Games.Single(c => c.Id == GameComponents.Windows));
            try
            {
                Query("SELECT Caption FROM Win32_OperatingSystem", row =>
                    inv.OS = Convert.ToString(row["Caption"]).Replace("Microsoft ", ""));
            }
            catch (ManagementException) { }

            var byId = new Dictionary<string, Device>(StringComparer.OrdinalIgnoreCase);
            Query("SELECT DeviceID, Name, PNPClass, HardwareID, CompatibleID, ConfigManagerErrorCode, Service FROM Win32_PnPEntity WHERE Present = TRUE", row =>
            {
                string id = Convert.ToString(row["DeviceID"]);
                if (id.Length == 0) return;
                int code = row["ConfigManagerErrorCode"] == null ? -1 : Convert.ToInt32(row["ConfigManagerErrorCode"]);
                string[] ids = (row["HardwareID"] as string[] ?? new string[0])
                    .Concat(row["CompatibleID"] as string[] ?? new string[0]).Where(x => !String.IsNullOrWhiteSpace(x)).ToArray();
                string cat = Classify(Convert.ToString(row["PNPClass"]), id, ids, code);
                if (cat == null) return;
                string name = Convert.ToString(row["Name"]);
                var d = new Device {
                    Name = String.IsNullOrWhiteSpace(name) ? cat + " • dispositivo sem nome" : name,
                    Ids = ids, Category = cat, Code = code,
                    BasicDisplay = String.Equals(Convert.ToString(row["Service"]), "BasicDisplay", StringComparison.OrdinalIgnoreCase)
                };
                byId[id] = d;
            });
            inv.Devices.AddRange(byId.Values);
            try
            {
                Query("SELECT DeviceID, DriverVersion, DriverProviderName, DriverDate FROM Win32_PnPSignedDriver", row =>
                {
                    Device d;
                    if (!byId.TryGetValue(Convert.ToString(row["DeviceID"]), out d) || d.Missing) return;
                    d.Version = Convert.ToString(row["DriverVersion"]);
                    d.Provider = Convert.ToString(row["DriverProviderName"]);
                    DateTime day;
                    string raw = Convert.ToString(row["DriverDate"]);
                    if (raw.Length >= 8 && DateTime.TryParseExact(raw.Substring(0, 8), "yyyyMMdd",
                        System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out day))
                        d.Date = day.ToString("dd/MM/yyyy");
                });
            }
            catch (Exception) { inv.VersionsRead = false; }
            return inv;
        }
    }
}
