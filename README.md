# DriverLoad

**[Baixar DriverLoad.exe para Windows](https://github.com/guuxtapsico/DriverLoad/releases/latest/download/DriverLoad.exe)** · [Histórico de versões](https://github.com/guuxtapsico/DriverLoad/releases)

Aplicativo portátil em português para verificar as atualizações do Windows e os drivers de vídeo, áudio, rede, Bluetooth e câmeras. Ao abrir, o DriverLoad identifica os dispositivos presentes, lê as versões instaladas e consulta o Windows Update.

![Tela do DriverLoad com dados fictícios, um driver ausente e uma oferta disponível](docs/driverload.png)

*A imagem usa dados de demonstração. Os resultados dependem do hardware e do serviço de atualização do computador.*

## Como usar

1. Use o Windows 10 ou 11 com .NET Framework 4.8 ou superior. Abra `DriverLoad.exe` e aguarde a análise. A consulta online pode demorar até dois minutos.
2. Selecione um dispositivo para ver os detalhes. **Sem driver** indica o código 28 do Windows. **Verificar** inclui outros estados, como um dispositivo desativado ou o adaptador de vídeo básico da Microsoft.
3. A primeira aba, **Atualizações**, reúne os pacotes do sistema e os drivers disponíveis. **Todos** inclui também o inventário local. Se a consulta encontrar ofertas, o aplicativo abre **Atualizações**, preservando uma aba que você já tenha escolhido. Um pacote opcional pode ser uma alternativa ao driver atual. Verifique o modelo e a necessidade antes de prosseguir.
4. Salve seu trabalho e clique em **Atualizar** ao lado do pacote. O DriverLoad confere de novo a oferta, baixa, instala e atualiza a lista. O Windows pode solicitar permissão de administrador. Se houver uma licença pendente, leia os termos e escolha se aceita. A tela, a rede ou o som podem ser interrompidos. O programa nunca reinicia o PC automaticamente.
5. Em **Recomendações**, consulte **FiveM e ReShade**. Use o botão **Hardware** para ver possíveis ajustes de RAM, o uso do adaptador de vídeo básico ou um pedido de reinício do dispositivo. Nenhuma recomendação altera a BIOS.

## Atualização do aplicativo

O DriverLoad verifica a última versão estável em [GitHub Releases](https://github.com/guuxtapsico/DriverLoad/releases) ao iniciar e a cada hora enquanto estiver aberto. Clique no número da versão no topo para consultar novamente. A verificação envia requisições públicas ao GitHub sem transmitir o inventário do computador.

![Exemplo de uma nova versão do DriverLoad e atualizações do Windows](docs/atualizacao.png)

Quando o aviso **Atualização de aplicativo disponível** aparecer, clique em **Atualizar agora**. O DriverLoad baixa o executável, verifica a versão e o SHA-256 informado pelo GitHub, substitui o arquivo e reabre. A pasta precisa permitir gravação. O arquivo anterior fica ao lado do executável, com o sufixo `.bak`. Se a nova versão não confirmar a abertura, o aplicativo tenta restaurar a anterior. Uma falha no GitHub não impede a análise do Windows.

### Publicar uma versão

O fluxo em `.github/workflows/release.yml` compila no Windows e executa os testes ao receber uma tag no formato `vMAJOR.MINOR.PATCH`. A versão do executável é derivada da tag. Após os testes, o fluxo publica a release com o anexo `DriverLoad.exe`. Por exemplo, para publicar a versão 1.3.0 no repositório configurado com o GitHub Actions habilitado, use estes comandos no commit desejado.

```powershell
git tag v1.3.0
git push origin v1.3.0
```

Para as próximas versões, incremente o número da tag. Um commit comum na branch principal não aciona atualizações. O aplicativo verifica o proprietário e o nome do repositório, ignora rascunhos e prévias e exige o [digest do executável publicado](https://docs.github.com/en/rest/releases/assets#get-a-release-asset). A confiança depende da segurança da conta e do repositório. O hash detecta divergências no download e não substitui uma assinatura independente do editor.

## FiveM e ReShade

![Exemplo com o Visual C++ ausente e bibliotecas antigas opcionais](docs/jogos.png)

O painel reúne verificações locais. O contador inclui pendências e dicas de hardware. Bibliotecas opcionais ausentes ficam visíveis sem gerar alertas. Clique no nome de um componente para ver os arquivos ou o critério usado.

| Componente | Como interpretar |
| --- | --- |
| DirectX do Windows | Verifica D3D11, D3D12, DXGI e o compilador 47. Testa [Direct3D 11](https://learn.microsoft.com/windows/win32/api/d3d11/nf-d3d11-d3d11createdevice) e [Direct3D 12](https://learn.microsoft.com/windows/win32/api/d3d12/nf-d3d12-d3d12createdevice) na GPU padrão com nível mínimo 11_0. O jogo pode usar outra GPU. Atualizações do sistema são gerenciadas pelo Windows Update. |
| .NET Framework | O [ReShade](https://reshade.me/) requer a versão 4.8 ou superior. O DriverLoad consulta o Registro e oferece o [instalador da Microsoft](https://dotnet.microsoft.com/en-us/download/dotnet-framework/net48) quando necessário. Em sistemas antigos que não conseguem abrir o próprio DriverLoad, primeiro instale o .NET Framework. |
| [Visual C++ v14 x64](https://learn.microsoft.com/cpp/windows/latest-supported-vc-redist/) | Biblioteca compartilhada usada por alguns jogos e complementos. Verifica os arquivos principais e compara a versão registrada com a referência 14.52.37025.0. A aplicação não tenta substituir uma versão mais nova por uma antiga. |
| [DirectX legado](https://www.microsoft.com/en-us/download/details.aspx?id=8109) | Bibliotecas opcionais para jogos antigos. Verifica D3DX9/10/11 e D3DCompiler da versão 43, XInput 1.3 e XAudio 2.7 em 64 bits. Instale somente se o jogo ou mod precisar. O pacote de junho de 2010 não atualiza o DirectX 11/12 e não pode ser desinstalado separadamente. |

**Baixar e instalar** inicia a instalação do componente escolhido. Feche o jogo primeiro. O Windows pode pedir autorização de administrador. O DriverLoad confere a integridade do pacote com SHA-256, executa o instalador da Microsoft e repete a análise. Uma alteração no pacote interrompe a instalação até que o catálogo seja revisado. Não há download de DLLs avulsas, injeção de efeitos ou alterações nas pastas do FiveM e do ReShade. As verificações não garantem a compatibilidade com cada mod ou servidor.

## Como o DriverLoad compara a memória

O painel mostra a capacidade, o tipo e a taxa configurada (MT/s). O programa lê os dados que o firmware fornece ao Windows por [Win32_PhysicalMemory](https://learn.microsoft.com/windows/win32/cimwin32prov/win32-physicalmemory). A taxa configurada não é uma medição em tempo real.

A referência é estimada a partir de códigos de alguns modelos XPG, [Corsair](https://help.corsair.com/hc/en-us/articles/8528259685901-RAM-How-to-Read-the-CORSAIR-memory-part-number) e [Kingston](https://www.kingston.com/en/memory/memory-part-number-decoder). Nos outros modelos, o app usa o campo Speed, que pode repetir a taxa configurada e omitir perfis adicionais. A comparação usa a menor referência do conjunto e tolera diferenças de 2%. Se faltarem dados ou as taxas configuradas divergirem, o programa evita recomendar um aumento.

O DriverLoad não lê diretamente os perfis XMP ou EXPO. Confirme a compatibilidade da placa-mãe, do processador e de todos os módulos antes de avaliar um perfil. O ganho de desempenho varia.

![Exemplo de comparação das taxas da RAM](docs/recomendacoes.png)

## Limites e privacidade

- O programa usa o catálogo configurado no Windows. As ofertas podem variar conforme a política da organização. A ausência de ofertas não garante a versão mais recente do fabricante.
- A análise local usa WMI e filtra classes de dispositivos Plug and Play. Algumas portas e interfaces virtuais são excluídas. Dispositivos sem classe só aparecem quando um identificador compatível permite reconhecer a categoria. O filtro de drivers exclui as classes de BIOS, firmware e chipset. A consulta inclui ainda os pacotes de sistema que o agente do Windows Update classifica como software.
- A consulta online usa o agente do Windows Update. O DriverLoad não envia o inventário para o GitHub nem mantém um serviço próprio de telemetria. Se a consulta falhar, a análise é marcada como parcial.
- A instalação é individual. O processo elevado confere novamente a classe, o identificador e a revisão do pacote no catálogo. Não recebe endereços de download nem caminhos de instaladores externos.

## Compilar e testar

Na pasta do projeto, abra o Windows PowerShell. O script usa o compilador C# do .NET Framework e WPF, sem baixar bibliotecas.

```powershell
.\build.ps1 -Test
.\bin\DriverLoad.exe
```

O parâmetro `-Test` usa dados fictícios e gera uma prévia em `bin/demo.png`. Use `-Inspect` para também ler o inventário local e consultar o Windows Update. O fluxo de instalação é simulado. Os testes não instalam drivers. Depois de compilar os testes, execute `bin\Tests.exe --downloads` para verificar os três downloads reais da Microsoft sem executar os instaladores. As prévias com dados locais ficam em `bin/`, pasta ignorada pelo Git.

## Referências da Microsoft

- [Consulta de atualizações pela API do Windows Update](https://learn.microsoft.com/windows/win32/api/wuapi/nf-wuapi-iupdatesearcher-search)
- [Metadados de um pacote de driver](https://learn.microsoft.com/windows/win32/api/wuapi/nn-wuapi-iwindowsdriverupdate)
- [Código 28 no Gerenciador de Dispositivos](https://learn.microsoft.com/windows-hardware/drivers/install/cm-prob-failed-install)
- [Download e instalação pelo agente do Windows Update](https://learn.microsoft.com/windows/win32/wua_sdk/searching--downloading--and-installing-updates)
