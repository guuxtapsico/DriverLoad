# DriverLoad

Aplicativo portátil em português para conferir drivers de vídeo, áudio, rede, Bluetooth e câmeras no Windows. Ao abrir, o DriverLoad identifica os dispositivos presentes, lê as versões instaladas e consulta o Windows Update.

![Tela do DriverLoad com dados fictícios, um driver ausente e uma oferta disponível](docs/driverload.png)

*A imagem usa dados de demonstração. Os resultados dependem do hardware e do serviço de atualização do computador.*

## Como usar

1. Use o Windows 10 ou 11 com .NET Framework 4.8 ou superior. Abra `DriverLoad.exe` e aguarde a análise. A consulta online pode demorar até dois minutos.
2. Selecione um dispositivo para ver os detalhes. **Sem driver** indica o código 28 do Windows. **Verificar** inclui outros estados, como um dispositivo desativado ou o adaptador de vídeo básico da Microsoft.
3. Em **Atualizações**, confira os pacotes oferecidos pelo Windows. Um pacote opcional pode ser uma alternativa ao driver atual. Verifique o modelo e a necessidade antes de prosseguir.
4. Salve seu trabalho e clique em **Atualizar** ao lado do pacote. O DriverLoad confere de novo a oferta, baixa, instala e atualiza a lista. O Windows pode solicitar permissão de administrador. Se houver uma licença pendente, leia os termos e escolha se aceita. A tela, a rede ou o som podem ser interrompidos. O programa nunca reinicia o PC automaticamente.
5. A aba **Recomendações** mostra possíveis ajustes de RAM, o uso do adaptador de vídeo básico ou um pedido de reinício do dispositivo. Nenhuma recomendação altera a BIOS.

## Como o DriverLoad compara a memória

O painel mostra a capacidade, o tipo e a taxa configurada (MT/s). O programa lê os dados que o firmware fornece ao Windows por [Win32_PhysicalMemory](https://learn.microsoft.com/windows/win32/cimwin32prov/win32-physicalmemory). A taxa configurada não é uma medição em tempo real.

A referência é estimada a partir de códigos de alguns modelos XPG, [Corsair](https://help.corsair.com/hc/en-us/articles/8528259685901-RAM-How-to-Read-the-CORSAIR-memory-part-number) e [Kingston](https://www.kingston.com/en/memory/memory-part-number-decoder). Nos outros modelos, o app usa o campo Speed, que pode repetir a taxa configurada e omitir perfis adicionais. A comparação usa a menor referência do conjunto e tolera diferenças de 2%. Se faltarem dados ou as taxas configuradas divergirem, o programa evita recomendar um aumento.

O DriverLoad não lê diretamente os perfis XMP ou EXPO. Confirme a compatibilidade da placa-mãe, do processador e de todos os módulos antes de avaliar um perfil. O ganho de desempenho varia.

![Exemplo de comparação das taxas da RAM](docs/recomendacoes.png)

## Limites e privacidade

- O programa usa o catálogo configurado no Windows. As ofertas podem variar conforme a política da organização. A ausência de ofertas não garante a versão mais recente do fabricante.
- A análise local usa WMI e filtra classes de dispositivos Plug and Play. Algumas portas e interfaces virtuais são excluídas. Dispositivos sem classe só aparecem quando um identificador compatível permite reconhecer a categoria. O programa não busca BIOS, firmware, pacotes de chipset nem atualizações gerais do sistema.
- A consulta online usa o agente do Windows Update. O DriverLoad não envia o inventário para o GitHub nem mantém um serviço próprio de telemetria. Se a consulta falhar, a análise é marcada como parcial.
- A instalação é individual. O processo elevado confere novamente a classe, o identificador e a revisão do pacote no catálogo. Não recebe endereços de download nem caminhos de instaladores externos.

## Compilar e testar

Na pasta do projeto, abra o Windows PowerShell. O script usa o compilador C# do .NET Framework e WPF, sem baixar bibliotecas.

```powershell
.\build.ps1 -Test
.\bin\DriverLoad.exe
```

O parâmetro `-Test` usa dados fictícios e gera uma prévia em `bin/demo.png`. Use `-Inspect` para também ler o inventário local e consultar o Windows Update. O fluxo de instalação é simulado. Os testes não instalam drivers. As prévias com dados locais ficam em `bin/`, pasta ignorada pelo Git.

## Referências da Microsoft

- [Consulta de atualizações pela API do Windows Update](https://learn.microsoft.com/windows/win32/api/wuapi/nf-wuapi-iupdatesearcher-search)
- [Metadados de um pacote de driver](https://learn.microsoft.com/windows/win32/api/wuapi/nn-wuapi-iwindowsdriverupdate)
- [Código 28 no Gerenciador de Dispositivos](https://learn.microsoft.com/windows-hardware/drivers/install/cm-prob-failed-install)
- [Download e instalação pelo agente do Windows Update](https://learn.microsoft.com/windows/win32/wua_sdk/searching--downloading--and-installing-updates)
