# Créditos e avisos de terceiros

## Driver oficial de ponte I²C da MAXSUN

- Arquivos: `src/RGBIcraft/Resources/Driver/IntelXeGraphicI2cDeviceDriver.{sys,inf,cat}`
- Origem: pacote oficial **MaxSun Xe Graphic Light Controller 1.1** (`Light_Controller_Driver.zip`), publicado pela MAXSUN em
  `https://download.maxsun.com.cn:8443/vga/intel/Graphic_Light_Controller/Light_Controller_Driver.zip`.
- Como o arquivo nesse endereço foi substituído pela MAXSUN por um driver de placa-mãe (ACPI `STC0001`), a versão usada aqui foi recuperada do snapshot oficial de 07/06/2025 no Internet Archive:
  `https://web.archive.org/web/20250607024956if_/https://download.maxsun.com.cn:8443/vga/intel/Graphic_Light_Controller/Light_Controller_Driver.zip`
- Hashes SHA-256 (verificados em tempo de compilação e em tempo de execução pelo app):
  - ZIP: `253E7CB9695BAA5D1CD500A4CBD6BF4AE2728830138432A2B29671A1239E09D9`
  - `IntelXeGraphicI2cDeviceDriver.sys`: `B3E9B76DA94FA1B6D3DBD19593238D0C841F191E628776B41A8754019CCBC6AC`
  - `IntelXeGraphicI2cDeviceDriver.inf`: `9DEB9A88F15031025A947413D4954EFB6938B6DB71D26ECFBE75B6CB3DF12CD7`
  - `IntelXeGraphicI2cDeviceDriver.cat`: `440EF8D11BFC4B03096F029BD37527A5955F93BBE4D6970B6A42D9AC29AB3995`
- Assinatura: `IntelXeGraphicI2cDeviceDriver.sys` e `.cat` têm assinatura válida de **Microsoft Windows Hardware Compatibility Publisher**. O `.inf` não é assinado individualmente (é autenticado pelo `.cat`).
- Versão do driver: 9.33.21.740 (29/11/2024).
- Os arquivos **não são redistribuídos** neste repositório: `get-driver.ps1` os baixa da origem e confere os hashes. O executável compilado localmente os embute; o instalador não os contém e executa o mesmo `get-driver.ps1` no PC de quem instala. Todos os direitos sobre o driver pertencem à MAXSUN e/ou seus licenciadores. O driver é carregado temporariamente e removido do Driver Store ao encerrar o app.

## Pesquisa de protocolo

- **NeneNyann/maxsun-b580-rgb** — https://github.com/NeneNyann/maxsun-b580-rgb (licença MIT).
  Foi a fonte inicial para entender o fluxo de carregar o driver oficial, o caminho `\\.\NF_I2C_BUS_00_0X0043`, os IOCTLs de sessão periférica e o formato do quadro de 95 bytes (cabeçalho `00 53 02 1E 00` + 30 LEDs em ordem G, R, B). O código deste aplicativo foi escrito de forma independente em C#.
- **innoextract** — https://github.com/UserUnknownFactor/innoextract_win (release 670), usado apenas para extrair o instalador oficial da MAXSUN sem executá-lo. O hash do ZIP baixado foi conferido antes do uso.
- Documentação pública do Windows (SetupAPI, Newdev, Win32 DeviceIoControl, .NET WinForms).

## Software

- .NET 10 / Windows Forms (MIT, Microsoft).
- Instalador gerado com NSIS (licença zlib/libpng).
- Ícone e identidade visual do RGBIcraft: gerados para este projeto.

## Isenção

Este é um projeto comunitário independente. Não há qualquer vínculo, patrocínio ou endosso da MAXSUN, Intel ou Microsoft. O uso de drivers e protocolos não documentados é feito por sua conta e risco; alterações futuras de firmware/driver podem quebrar a compatibilidade.
