using System;
using System.Collections.Generic;
using System.Linq;

namespace DriverLoad
{
    internal sealed class Offer
    {
        internal string Title, Category, HardwareId, Model, Key, Date;
        internal bool Optional, IsWindows;
        internal Device FindDevice(IEnumerable<Device> devices)
        {
            if (IsWindows || String.IsNullOrWhiteSpace(HardwareId)) return null;
            var matches = devices.Where(d => d.Category == Category &&
                d.Ids.Contains(HardwareId, StringComparer.OrdinalIgnoreCase)).Take(2).ToList();
            return matches.Count == 1 ? matches[0] : null;
        }
    }

    internal sealed class Catalog
    {
        internal List<Offer> Offers = new List<Offer>();
        internal string Warning;
        internal const string Filter = "IsInstalled=0 and IsHidden=0";

        static dynamic Create(string id)
        {
            return Activator.CreateInstance(Type.GetTypeFromProgID(id, true));
        }

        static dynamic Session()
        {
            dynamic s = Create("Microsoft.Update.Session");
            s.ClientApplicationID = "DriverLoad";
            return s;
        }

        static dynamic Search(dynamic session)
        {
            dynamic searcher = session.CreateUpdateSearcher();
            searcher.Online = true;
            return searcher.Search(Filter);
        }

        internal static Offer ReadOffer(dynamic update)
        {
            int type = (int)update.Type;
            if ((type != 1 && type != 2) || update.IsHidden || update.IsInstalled) return null;
            bool windows = type == 1;
            string category = windows ? "Windows Update" : Inventory.Category((string)update.DriverClass);
            if (category == null) return null;
            return new Offer {
                Key = Guid.Parse((string)update.Identity.UpdateID).ToString("D") + ":" + (int)update.Identity.RevisionNumber,
                Category = category, Title = (string)update.Title, IsWindows = windows,
                Model = windows ? null : (string)update.DriverModel,
                HardwareId = windows ? null : (string)update.DriverHardwareID, Optional = (bool)update.BrowseOnly,
                Date = windows ? null : ((DateTime)update.DriverVerDate).ToString("dd/MM/yyyy")
            };
        }

        internal static string ErrorCode(Exception ex)
        {
            return "0x" + ex.HResult.ToString("X8");
        }

        internal static Catalog Read()
        {
            var catalog = new Catalog();
            try
            {
                dynamic result = Search(Session());
                if ((int)result.ResultCode != 2)
                    catalog.Warning = "O Windows Update retornou uma lista incompleta.";
                for (int i = 0; i < result.Updates.Count; i++)
                {
                    try
                    {
                        Offer o = ReadOffer(result.Updates.Item(i));
                        if (o != null) catalog.Offers.Add(o);
                    }
                    catch (Exception ex) { catalog.Warning = "Alguns pacotes não puderam ser verificados (" + ErrorCode(ex) + ")."; }
                }
            }
            catch (Exception ex)
            {
                catalog.Warning = "Windows Update indisponível (" + ErrorCode(ex) + "). Confira a conexão e tente novamente.";
            }
            return catalog;
        }

        // Usado apenas no processo elevado. Não recebe caminhos, URLs ou comandos externos.
        internal static int Install(string key, Func<string, bool> license, Action<string> progress)
        {
            return InstallFrom((object)Session(), () => Create("Microsoft.Update.UpdateColl"), key, license, progress);
        }

        internal static int InstallFrom(dynamic s, Func<object> collection, string key, Func<string, bool> license, Action<string> progress)
        {
            dynamic result = Search(s);
            if ((int)result.ResultCode != 2)
                throw new InvalidOperationException("A nova consulta ao Windows Update foi incompleta. Tente novamente.");
            for (int i = 0; i < result.Updates.Count; i++)
            {
                dynamic update = result.Updates.Item(i);
                string current = Guid.Parse((string)update.Identity.UpdateID).ToString("D") + ":" + (int)update.Identity.RevisionNumber;
                if (current != key) continue;
                Offer offer = ReadOffer(update);
                if (offer == null || offer.Key != key) continue;
                dynamic installer = s.CreateUpdateInstaller();
                if (installer.IsBusy || installer.RebootRequiredBeforeInstallation)
                    throw new InvalidOperationException("Há outra instalação ou reinicialização pendente. Confira o Windows Update.");
                if (!update.EulaAccepted)
                {
                    string terms = (string)update.EulaText;
                    if (String.IsNullOrWhiteSpace(terms)) throw new InvalidOperationException("Não foi possível obter a licença do pacote.");
                    if (!license(offer.Title + "\n\n" + terms)) return 1223;
                    update.AcceptEula();
                }
                dynamic set = collection();
                set.Add(update);
                if (!update.IsDownloaded)
                {
                    progress("Baixando o pacote pelo Windows Update…");
                    dynamic downloader = s.CreateUpdateDownloader();
                    downloader.Updates = set;
                    dynamic download = downloader.Download();
                    Check((object)download.GetUpdateResult(0), "baixar");
                }
                progress("Instalando a atualização. Aguarde…");
                installer.Updates = set;
                installer.AllowSourcePrompts = false;
                dynamic installation = installer.Install();
                Check((object)installation.GetUpdateResult(0), "instalar");
                return installation.RebootRequired ? 3010 : 0;
            }
            throw new InvalidOperationException("O pacote já não está disponível. Faça uma nova análise.");
        }

        static void Check(dynamic result, string action)
        {
            if ((int)result.ResultCode != 2)
                throw new InvalidOperationException("O Windows não confirmou a operação de " + action +
                    " o pacote (0x" + ((int)result.HResult).ToString("X8") + "). Confira o Windows Update.");
        }
    }
}
