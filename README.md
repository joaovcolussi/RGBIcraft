# RGBIcraft

**Português** · [English](#english)

Controle de iluminação RGB para a **MAXSUN Intel Arc B580 iCraft 12G** no Windows — sem o Maxsun Sync e sem precisar de placa-mãe MAXSUN.

![Interface do RGBIcraft](docs/screenshot.png)

O app carrega o driver oficial de ponte I²C da MAXSUN só enquanto está aberto, conversa direto com o controlador de luz da placa e remove o driver do Windows ao encerrar. Não precisa de serviço em segundo plano, conta na nuvem ou runtime .NET instalado.

## O que ele faz

- **7 efeitos:** Sólida, Gradiente, Arco-íris, Respiração, Onda, Cometa e Personalizado (cor individual dos 30 LEDs).
- **Prévia ao vivo** da placa, com os LEDs acesos e ventoinhas animadas.
- **Cores rápidas**, campo hexadecimal (`#RRGGBB`) e seletor de cor completo do Windows.
- **Brilho** (0–100%) e **velocidade** dos efeitos animados.
- **Ligar/desligar** as luzes sem perder as configurações.
- **Bandeja do sistema:** fechar a janela (X) mantém o app rodando para segurar efeitos animados; o menu do ícone permite abrir, ligar/desligar ou sair.
- **Início com o Windows** ligado por padrão: uma tarefa agendada abre o app oculto na bandeja ao fazer logon e reaplica sua última iluminação.
- **Baixo consumo:** cor fixa gera um único quadro e depois o app fica praticamente parado; ao ir para a bandeja, a memória da interface é liberada.
- **Português e inglês**, com [troca na hora](#idioma) em **Ajustes**.
- **Tema escuro**, janela fixa de 1180×760 que escala com o DPI.

## Uso rápido

1. Instale com o [`RGBIcraft-Setup`](#instalador) e abra o **RGBIcraft** pelo menu Iniciar, ou gere a versão portátil com [`.\build.ps1`](#compilar-do-zero) e execute **`dist\RGBIcraft.exe`**. O Windows vai pedir permissão de administrador — é necessário porque apenas administradores podem carregar o driver de ponte.
2. Na primeira execução o app já vem com **vermelho sólido (`#FF0000`) em 100%**, além de **Iniciar com o Windows** e **Manter na bandeja** ativados.
3. Escolha um efeito, mexa nas cores, brilho ou velocidade. Tudo é aplicado na placa na hora.
4. Para fechar de vez, use **Encerrar** na barra lateral ou **Sair** no menu do ícone da bandeja. O driver temporário é removido nesse momento.

> Se a janela estiver fechada na bandeja, **execute o `RGBIcraft.exe` novamente**: ele traz a janela existente de volta em vez de abrir uma segunda cópia. O ícone também pode estar no “^” ao lado do relógio (o Windows 11 esconde ícones novos na bandeja por padrão).

### Instalador

O `RGBIcraft-Setup-<versão>.exe`, quando anexado, fica nos arquivos da [release](https://github.com/joaovcolussi/RGBIcraft/releases). Ele instala o app em `C:\Program Files\RGBIcraft`, cria o atalho no menu Iniciar e pode ser removido em **Configurações → Aplicativos**.

- **Precisa de internet:** o driver da MAXSUN não vai no instalador. Ele é baixado do Internet Archive durante a instalação e só é aceito se os hashes SHA-256 conferirem. Depois disso, o app funciona sem internet.
- **Se o download falhar:** baixe o [`Light_Controller_Driver.zip`](https://web.archive.org/web/20250607024956if_/https://download.maxsun.com.cn:8443/vga/intel/Graphic_Light_Controller/Light_Controller_Driver.zip) pelo navegador, deixe-o na mesma pasta do instalador e tente de novo. O extrator ainda é baixado do GitHub.
- **Aviso do SmartScreen:** o instalador não tem assinatura digital, então o Windows pode mostrar “O Windows protegeu o computador”. Só continue se você o baixou da release deste repositório.
- **Atualizar:** execute o instalador novo. Ele fecha o app aberto e mantém suas configurações.
- **Se você usava a versão portátil:** abra o app instalado uma vez, para a tarefa de início com o Windows passar a apontar para ele, e apague a cópia antiga.
- **Desinstalar** remove o app, o driver baixado e a tarefa de início. As configurações em `%LOCALAPPDATA%\RGBIcraft` ficam.

### Argumentos de linha de comando (avançado)

| Argumento | Efeito |
|---|---|
| `--tray` | Inicia oculto na bandeja (é o que a tarefa de inicialização usa). |
| `--show` | Mostra a janela de uma instância que já está rodando. |
| `--quit` | Encerra a instância em execução de forma limpa, removendo o driver temporário. |

## Efeitos

| Efeito | O que faz | Cores | Animado |
|---|---|---|---|
| **Sólida** | Uma cor em todos os LEDs. | 1 | Não |
| **Gradiente** | Transição suave entre duas cores ao longo dos 30 LEDs. | 2 | Não |
| **Arco-íris** | Cores do arco-íris girando pelo contorno da placa. | — | Sim |
| **Respiração** | A cor escolhida pulsa suavemente. | 1 | Sim |
| **Onda** | Duas cores se misturam em ondas que percorrem a placa. | 2 | Sim |
| **Cometa** | Um ponto de luz com cauda atravessa os LEDs. | 1 | Sim |
| **Personalizado** | Você escolhe a cor de cada LED (grade de 30 cores, “Preencher tudo” e “Arco-íris”). Também dá para clicar direto nos LEDs da prévia. | 30 | Não |

- **Brilho** multiplica a intensidade de qualquer efeito (0% apaga os LEDs sem desligar o efeito).
- **Velocidade** só vale para efeitos animados; nos estáticos o controle fica desabilitado.
- Efeitos **estáticos** não precisam de atualizações contínuas: a placa mantém o último quadro mesmo depois que o app fecha, até o próximo comando ou ciclo de energia. Com o app aberto, o quadro é reenviado a cada 2 s no primeiro minuto e depois a cada 30 s, porque a placa pode ignorar os primeiros quadros logo após ligar.
- Efeitos **animados** precisam do app aberto (visível ou na bandeja) para gerar os quadros a ~20 fps.
- A prévia é ilustrativa: o contorno da placa mostra os 30 LEDs na ordem em que o controlador os recebe, não um mapa físico exato da luminária.

## Idioma

O app inteiro (janela, bandeja, avisos, mensagens de erro e log) está em português e inglês.

- Até você escolher, ele segue o idioma do Windows: português se o Windows estiver em português, inglês nos demais casos.
- Para trocar, abra **Ajustes → Idioma (Language)** e clique em **Português** ou **English**. A mudança vale na hora, sem reiniciar, e fica salva.
- Mensagens que vêm do próprio Windows, como a descrição de um erro do sistema ou o seletor de cores, continuam no idioma do Windows.

## Consumo

Medições feitas na máquina de teste com o executável final (Windows 11, processador com 16 threads):

| Situação | CPU | Memória (working set) |
|---|---|---|
| Vermelho fixo, janela oculta na bandeja (medido na 1.0.0) | **0 ms em 8 s** (0%) | **~10 MB** |
| Arco-íris animado, janela oculta na bandeja | ~0,6% de um núcleo | ~10–20 MB |
| Arco-íris animado, janela aberta | ~12–15% de um núcleo | ~100–170 MB |
| App recém-aberto e parado no vermelho | ~0% após o primeiro quadro | conforme o uso da interface |

- A renderização é toda em GDI+ na CPU; o app não usa a GPU para desenhar a interface.
- O trabalhador de luz só acorda quando há mudança de configuração ou reenvio periódico (efeitos estáticos) ou a cada 50 ms (efeitos animados).
- A prévia só é redesenhada com a janela visível e para efeitos animados; na bandeja ela para.
- Ao ocultar, o app coleta o lixo da interface e devolve as páginas físicas ao Windows; ao reabrir, elas são carregadas sob demanda.
- Não há telemetria, atualizações automáticas nem acesso à internet.

## Início com o Windows

Ao abrir normalmente com **Iniciar com o Windows** marcado (padrão), o app cria/atualiza uma tarefa agendada chamada `RGBIcraft`:

- Dispara no logon do usuário atual, com atraso de 8 segundos.
- Roda com privilégios mais altos (`HighestAvailable`), então **não pede UAC** no logon.
- Executa `"<caminho do RGBIcraft.exe>" --tray` e é encerrada de forma limpa quando você usa **Sair** ou `--quit`.

Para conferir:

```powershell
schtasks /Query /TN RGBIcraft /XML
```

> **Segurança:** a tarefa abre o executável como administrador sem pedir UAC. Se ele estiver em uma pasta que qualquer programa pode alterar (Área de Trabalho, Downloads), um malware poderia trocá-lo e ganhar esse privilégio. Prefira guardar o `RGBIcraft.exe` em `C:\Program Files\RGBIcraft` e abri-lo uma vez de lá.

Para desligar, use o interruptor **Iniciar com o Windows** em **Ajustes** (o app apaga a tarefa). Se você mover o executável de pasta, abra-o uma vez no novo local: a tarefa é atualizada para o novo caminho.

## Como funciona (para curiosos)

1. O app usa o pacote de driver oficial `IntelXeGraphicI2cDeviceDriver` (versão 9.33.21.740), embutido no executável portátil ou guardado na pasta `Driver` da versão instalada, e confere os hashes SHA-256 antes de usar. Os arquivos temporários ficam em `%WINDIR%\Temp`, onde um programa sem privilégio de administrador não consegue trocá-los.
2. Ao conectar, o app publica o driver com `SetupCopyOEMInfW`, vincula-o ao dispositivo filho de I²C da GPU com `UpdateDriverForPlugAndPlayDevicesW` e abre `\\.\NF_I2C_BUS_00_0X0043`.
3. Faz uma leitura de identificação (`0x00` → resposta de 16 bytes). Só continua se a assinatura começar com `ISK` e terminar com `AP` — na sua placa: `ISK0002 · FW 0002`.
4. Cada quadro tem **95 bytes**: cabeçalho `00 53 02 1E 00` + 30 LEDs em ordem **G, R, B**. A escrita segue o mesmo fluxo do HAL oficial: abre a sessão periférica, envia o quadro, aguarda 50 ms, fecha a sessão.
5. Ao sair (ou se a conexão falhar), o app fecha o dispositivo, remove o pacote com `DiUninstallDriverW` e confere se ele sumiu. O dispositivo PnP original da Intel não é removido.
6. Se o app for encerrado à força, o pacote pode ficar instalado; a próxima abertura o reutiliza e o remove ao encerrar. Se a placa parar de responder, ou se a conexão falhar no logon, o app refaz a sessão sozinho com esperas de 2 a 60 s. A trava de acesso é um arquivo com `DeleteOnClose`, então também é liberada automaticamente pelo Windows.

Arquivos do app:

- Configurações: `%LOCALAPPDATA%\RGBIcraft\settings.json` (apagar o arquivo restaura os padrões: vermelho sólido, início com o Windows ligado).
- Log de diagnóstico: `%LOCALAPPDATA%\RGBIcraft\rgbicraft.log`.

## Limitações e avisos

- Desenvolvido e testado para a **MAXSUN Intel Arc B580 iCraft 12G** (subsistema PCI `8068:6688`, 30 LEDs, driver Intel Arc 32.0.101.9261). Outros modelos da MAXSUN/Intel não foram testados e podem usar outro controlador.
- Não é afiliado, patrocinado ou endossado pela MAXSUN ou Intel. O protocolo não é documentado oficialmente e pode mudar com futuras versões de firmware/driver.
- Não use junto com o Maxsun Sync/Aura ou outro programa que esteja controlando a mesma ponte I²C ao mesmo tempo. Feche esses programas antes.
- O driver de ponte só fica ativo enquanto o RGBIcraft está aberto. Isso é intencional: é o que dispensa instalação permanente e serviço de fundo.
- Em placas com o ícone da bandeja oculto, ative “Mostrar ícone oculto” ou arraste o ícone do RGBIcraft para a bandeja visível nas configurações do Windows.

## Solução de problemas

- **“Não foi possível conectar” / “Nenhum dispositivo I²C compatível…”** — confirme que a placa está bem encaixada e reconhecida no Gerenciador de Dispositivos; atualize o driver da Intel Arc e tente de novo. Feche outros utilitários de RGB.
- **“Outro programa está usando o controlador de luz agora”** — feche o outro utilitário de RGB (ou uma instância antiga do RGBIcraft) e clique em **Tentar novamente**.
- **A cor não muda ao ligar o PC** — atualize para a versão 1.0.1 ou mais recente; se continuar, confira o log.
- **UAC negado** — o app precisa de administrador para publicar o driver temporário; autorize a elevação.
- **O ícone sumiu da bandeja** — execute o `RGBIcraft.exe` novamente (ele mostra a janela existente) ou procure no “^” da bandeja.
- **Resetar tudo** — saia pelo botão **Encerrar**, apague `%LOCALAPPDATA%\RGBIcraft\settings.json` e abra o app de novo.
- **Remover um driver que ficou de uma execução forçada** — abra o RGBIcraft e saia normalmente; ele limpa o pacote. Em último caso, como administrador: `pnputil /enum-drivers`, localize o `oemNN.inf` de `IntelXeGraphicI2cDeviceDriver` e use `pnputil /delete-driver oemNN.inf /uninstall /force`.
- **Log:** abra **Ajustes → Abrir pasta de dados** para ver `settings.json` e `rgbicraft.log`.

## Compilar do zero

Requisitos: Windows 10/11 x64, SDK do .NET 10 e PowerShell 5.1+.

```powershell
.\build.ps1
```

Na primeira vez, o script chama `get-driver.ps1`, que baixa o driver da MAXSUN da origem e confere os hashes SHA-256 (o driver não é redistribuído aqui). Depois ele gera um único `dist\RGBIcraft.exe` (autocontido, ~47 MB, não precisa de .NET instalado no PC de destino). O projeto também compila normalmente pela IDE (Visual Studio 2022 com carga de trabalho .NET Desktop) abrindo `src\RGBIcraft\RGBIcraft.csproj`.

Para gerar o instalador, instale também o [NSIS 3](https://nsis.sourceforge.io) e execute:

```powershell
.\build.ps1 -Installer
```

O resultado é `dist\RGBIcraft-Setup-<versão>.exe`, sem o driver dentro.

Testes do motor de luz e do idioma (não precisam da placa nem do driver):

```powershell
dotnet test tests\RGBIcraft.Tests
```

> O driver oficial é de propriedade da MAXSUN. O executável portátil o embute; confira os direitos sobre ele antes de redistribuir esse binário. O instalador não o contém. Veja [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) para origem, hashes, assinatura e créditos.

## Estrutura

```text
RGBIcraft/
├─ dist/RGBIcraft.exe              executável final (gerado, fora do Git)
├─ get-driver.ps1                  baixa e confere o driver da MAXSUN
├─ build.ps1                       compila e publica em dist/ (-Installer gera o instalador)
├─ installer/RGBIcraft.nsi         instalador (NSIS)
├─ src/RGBIcraft/
│  ├─ Program.cs                   ponto de entrada, instância única, --tray/--show/--quit
│  ├─ Core/
│  │  ├─ Models.cs                 cores, efeitos, configurações e JSON
│  │  ├─ Effects.cs                geração dos quadros de 30 LEDs
│  │  ├─ LightingEngine.cs         trabalhador de envio (estático ou ~20 fps)
│  │  ├─ DriverSession.cs          publica, vincula e remove o driver temporário
│  │  ├─ I2cDevice.cs              comunicação com \\.\NF_I2C_BUS_00_0X0043
│  │  ├─ NativeMethods.cs          P/Invoke (kernel32, setupapi, newdev)
│  │  ├─ StartupManager.cs         tarefa agendada de logon
│  │  ├─ SettingsStore.cs          %LOCALAPPDATA%\RGBIcraft\settings.json
│  │  ├─ Loc.cs                    idioma do app; textos em português e inglês
│  │  ├─ AdminTemp.cs              arquivos temporários protegidos em %WINDIR%\Temp
│  │  └─ Log.cs                    log de diagnóstico
│  ├─ UI/                          janela, páginas, tema e controles desenhados à mão
│  └─ Resources/                   ícone e pacote de driver embutido
├─ tests/RGBIcraft.Tests/          testes do motor de luz e do idioma
├─ tools/generate_icon.py          gerador do ícone
├─ docs/screenshot.png             captura usada neste guia
├─ THIRD_PARTY_NOTICES.md
└─ LICENSE                         MIT (apenas o código do RGBIcraft)
```

## English

RGBIcraft controls the RGB lighting of the **MAXSUN Intel Arc B580 iCraft 12G** on Windows, without Maxsun Sync and without a MAXSUN motherboard. It loads MAXSUN's official I²C bridge driver only while the app is open and removes it on exit.

- **Effects:** Solid, Gradient, Rainbow, Breathing, Wave, Comet and Custom (individual color for each of the 30 LEDs), with brightness, speed and a live preview.
- **Language:** the app follows the Windows language (Portuguese or English). To change it, open **Settings → Language (Idioma)**; it switches right away.
- **Tray and startup:** closing the window keeps the app in the tray, and by default it starts with Windows and reapplies your last lighting. Both can be turned off in **Settings**. To quit, use **Exit**.
- **Install:** run `RGBIcraft-Setup-<version>.exe` from the [release](https://github.com/joaovcolussi/RGBIcraft/releases) files, when attached. The MAXSUN driver is not included: it is downloaded from the Internet Archive during installation and checked against its SHA-256 hashes, so you need an internet connection. The installer is not digitally signed, so SmartScreen may show a warning.
- **Build:** on Windows 10/11 x64 with the .NET 10 SDK, run `.\build.ps1`. It downloads the MAXSUN driver, checks its SHA-256 hashes and generates `dist\RGBIcraft.exe` (add `-Installer` to build the installer, which requires NSIS 3). Run it as administrator; this is required to load the driver.
- **Security:** the startup task runs the app as administrator without a UAC prompt, so keep the executable in a protected folder such as `C:\Program Files\RGBIcraft`.
- **Compatibility:** only tested on the card above (PCI subsystem `8068:6688`). Close other RGB programs before using it. This project is not affiliated with MAXSUN or Intel.

If something goes wrong, check `%LOCALAPPDATA%\RGBIcraft\rgbicraft.log`.

## Créditos

- Pesquisa inicial de protocolo e fluxo do driver: [NeneNyann/maxsun-b580-rgb](https://github.com/NeneNyann/maxsun-b580-rgb) (MIT).
- Driver de ponte I²C: MAXSUN, assinado por Microsoft Windows Hardware Compatibility Publisher.
- Extração do instalador oficial: innoextract.
- Código, interface e identidade visual do RGBIcraft: feitos para este projeto.

Licença do código: [MIT](LICENSE).
