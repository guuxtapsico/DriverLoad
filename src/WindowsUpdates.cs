using System;
using System.Collections.Generic;
using System.Linq;

namespace DriverLoad
{
    internal sealed class Offer
    {
        internal string Title, Category, HardwareId, Model, Key, Date;
        internal bool Optional;
        internal Device FindDevice(IEnumerable<Device> devices)
        {
            if (String.IsNullOrWhiteSpace(HardwareId)) return null;
            var matches = devices.Where(d => d.Category == Category &&
                d.Ids.Contains(HardwareId, StringComparer.OrdinalIgnoreCase)).Take(2).ToList();
            return matches.Count == 1 ? matches[0] : null;
        }
    }

    internal sealed class Catalog
    {
        internal List<Offer> Offers = new List<Offer>();
        internal string Warning;
        internal const string Filter = "IsInstalled=0 and IsHidden=0 and Type='Driver'";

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
            if ((int)update.Type != 2 || update.IsHidden || update.IsInstalled) return null;
            string category = Inventory.Category((string)update.DriverClass);
            if (category == null) return null;
            return new Offer {
                Key = Guid.Parse((string)update.Identity.UpdateID).ToString("D") + ":" + (int)update.Identity.RevisionNumber,
                Category = category, Title = (string)update.Title, Model = (string)update.DriverModel,
                HardwareId = (string)update.DriverHardwareID, Optional = (bool)update.BrowseOnly,
                Date = ((DateTime)update.DriverVerDate).ToString("dd/MM/yyyy")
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
        internal static string Install(string key, Func<string, bool> confirm, Action<string> progress)
        {
            dynamic s = Session();
            dynamic result = Search(s);
            if ((int)result.ResultCode != 2)
                throw new InvalidOperationException("A nova consulta ao Windows Update foi incompleta. Tente novamente.");
            for (int i = 0; i < result.Updates.Count; i++)
            {
                dynamic update = result.Updates.Item(i);
                Offer offer = ReadOffer(update);
                if (offer == null || offer.Key != key) continue;
                dynamic installer = s.CreateUpdateInstaller();
                if (installer.IsBusy || installer.RebootRequiredBeforeInstallation)
                    throw new InvalidOperationException("Há outra instalação ou reinicialização pendente. Confira o Windows Update.");
                if (update.InstallationBehavior.CanRequestUserInput || !update.EulaAccepted)
                    throw new InvalidOperationException("Este pacote exige interação ou aceite de licença. Conclua pelo Windows Update.");
                string question = offer.Title + "\n\n" + offer.Category + "  •  " + offer.Model + "\nData do driver: " + offer.Date +
                    (offer.Optional ? "\n\nAtualização opcional. Instale apenas se precisar dela." : "") +
                    "\n\nSalve seu trabalho. A tela, o som ou a rede podem ser interrompidos e pode ser necessário reiniciar.\n\nBaixar e instalar este driver agora?";
                if (!confirm(question)) return "Instalação cancelada.";
                dynamic set = Create("Microsoft.Update.UpdateColl");
                set.Add(update);
                if (!update.IsDownloaded)
                {
                    progress("Baixando o driver pelo Windows Update…");
                    dynamic downloader = s.CreateUpdateDownloader();
                    downloader.Updates = set;
                    dynamic download = downloader.Download();
                    Check((object)download.GetUpdateResult(0), "baixar");
                }
                progress("Instalando o driver. Aguarde…");
                installer.Updates = set;
                installer.AllowSourcePrompts = false;
                dynamic installation = installer.Install();
                Check((object)installation.GetUpdateResult(0), "instalar");
                return installation.RebootRequired ? "Driver instalado. Reinicie o computador para concluir." : "Driver instalado com sucesso.";
            }
            throw new InvalidOperationException("O pacote já não está disponível. Faça uma nova análise.");
        }

        static void Check(dynamic result, string action)
        {
            if ((int)result.ResultCode != 2)
                throw new InvalidOperationException("O Windows não confirmou a operação de " + action +
                    " o driver (0x" + ((int)result.HResult).ToString("X8") + "). Confira o Windows Update.");
        }
    }
}
