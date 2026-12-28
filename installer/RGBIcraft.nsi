; Instalador do RGBIcraft. Gere com: .\build.ps1 -Installer
; O driver da MAXSUN não vai no pacote: get-driver.ps1 o baixa e confere os hashes.
Unicode true
!ifndef VERSION
  !error "Defina a versão com -DVERSION=x.y.z"
!endif

!include MUI2.nsh
!include x64.nsh
!include WinVer.nsh
!include LogicLib.nsh

!define REGKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\RGBIcraft"

Name "RGBIcraft"
OutFile "..\dist\RGBIcraft-Setup-${VERSION}.exe"
RequestExecutionLevel admin
SetCompressor /SOLID lzma
ShowInstDetails show
VIProductVersion "${VERSION}.0"
VIAddVersionKey /LANG=0 "ProductName" "RGBIcraft"
VIAddVersionKey /LANG=0 "FileDescription" "RGBIcraft Setup"
VIAddVersionKey /LANG=0 "FileVersion" "${VERSION}"
VIAddVersionKey /LANG=0 "LegalCopyright" "RGBIcraft"

!define MUI_ICON "..\src\RGBIcraft\Resources\app.ico"
!define MUI_UNICON "..\src\RGBIcraft\Resources\app.ico"
!define MUI_WELCOMEPAGE_TEXT "$(WelcomeText)"
!define MUI_FINISHPAGE_RUN "$INSTDIR\RGBIcraft.exe"

; Sem página de pasta: a tarefa de logon roda o app como administrador, então
; ele precisa ficar em uma pasta que só administradores alteram.
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

; O primeiro é usado quando o Windows não está em nenhum dos dois idiomas.
!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "PortugueseBR"

LangString WelcomeText ${LANG_ENGLISH} "This will install RGBIcraft ${VERSION}, the lighting control for the MAXSUN Intel Arc B580 iCraft.$\r$\n$\r$\nThe MAXSUN driver is not included. It will be downloaded and verified during installation, so you need to be connected to the internet.$\r$\n$\r$\nClose other RGB programs before continuing."
LangString WelcomeText ${LANG_PORTUGUESEBR} "Este assistente instala o RGBIcraft ${VERSION}, o controle de luz da MAXSUN Intel Arc B580 iCraft.$\r$\n$\r$\nO driver da MAXSUN não está incluído. Ele será baixado e conferido durante a instalação, por isso é preciso estar conectado à internet.$\r$\n$\r$\nFeche outros programas de RGB antes de continuar."
LangString Unsupported ${LANG_ENGLISH} "RGBIcraft requires 64-bit Windows 10 or 11."
LangString Unsupported ${LANG_PORTUGUESEBR} "O RGBIcraft requer o Windows 10 ou 11 de 64 bits."
LangString GettingDriver ${LANG_ENGLISH} "Downloading and verifying the MAXSUN driver. This can take a few minutes..."
LangString GettingDriver ${LANG_PORTUGUESEBR} "Baixando e conferindo o driver da MAXSUN. Isso pode levar alguns minutos..."
LangString DriverFailed ${LANG_ENGLISH} "The MAXSUN driver could not be downloaded or verified. See the details in the installer window.$\r$\n$\r$\nCheck your connection and try again. You can also download Light_Controller_Driver.zip in the browser (address in the README) and leave it in the same folder as this installer."
LangString DriverFailed ${LANG_PORTUGUESEBR} "Não foi possível baixar ou conferir o driver da MAXSUN. Veja os detalhes na janela do instalador.$\r$\n$\r$\nConfira a conexão e tente de novo. Você também pode baixar o Light_Controller_Driver.zip pelo navegador (endereço no README) e deixá-lo na mesma pasta deste instalador."
LangString StillOpen ${LANG_ENGLISH} "RGBIcraft is still open. Exit it from the tray icon and try again."
LangString StillOpen ${LANG_PORTUGUESEBR} "O RGBIcraft ainda está aberto. Encerre-o pelo ícone da bandeja e tente de novo."

; Pede para o app sair, o que também remove o driver do Windows, e espera o arquivo ser liberado.
!macro CloseApp UN
Function ${UN}CloseApp
  ${IfNot} ${FileExists} "$INSTDIR\RGBIcraft.exe"
    Return
  ${EndIf}
  retry:
  ExecWait '"$INSTDIR\RGBIcraft.exe" --quit'
  StrCpy $1 0
  ${Do}
    ClearErrors
    FileOpen $0 "$INSTDIR\RGBIcraft.exe" a
    ${IfNot} ${Errors}
      FileClose $0
      Return
    ${EndIf}
    Sleep 500
    IntOp $1 $1 + 1
  ${LoopUntil} $1 >= 60
  MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "$(StillOpen)" /SD IDCANCEL IDRETRY retry
  Abort "$(StillOpen)"
FunctionEnd
!macroend
!insertmacro CloseApp ""
!insertmacro CloseApp "un."

Function .onInit
  ${IfNot} ${RunningX64}
  ${OrIfNot} ${AtLeastWin10}
    MessageBox MB_OK|MB_ICONSTOP "$(Unsupported)" /SD IDOK
    Abort
  ${EndIf}
  StrCpy $INSTDIR "$PROGRAMFILES64\RGBIcraft"
  SetRegView 64
  SetShellVarContext all
FunctionEnd

Function un.onInit
  StrCpy $INSTDIR "$PROGRAMFILES64\RGBIcraft"
  SetRegView 64
  SetShellVarContext all
FunctionEnd

Section
  ; O driver vem primeiro: se falhar, uma versão já instalada continua intacta.
  SetOutPath "$INSTDIR\setup"
  File "..\get-driver.ps1"
  SetOutPath "$INSTDIR"

  driver:
  DetailPrint "$(GettingDriver)"
  StrCpy $2 ""
  ${If} ${FileExists} "$EXEDIR\Light_Controller_Driver.zip"
    StrCpy $2 '-ZipPath "$EXEDIR\Light_Controller_Driver.zip"'
  ${EndIf}
  nsExec::ExecToLog '"$WINDIR\sysnative\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$INSTDIR\setup\get-driver.ps1" -DriverDir "$INSTDIR\Driver" -WorkDir "$INSTDIR\setup" $2'
  Pop $0
  ${If} $0 != "0"
  ${OrIfNot} ${FileExists} "$INSTDIR\Driver\IntelXeGraphicI2cDeviceDriver.sys"
  ${OrIfNot} ${FileExists} "$INSTDIR\Driver\IntelXeGraphicI2cDeviceDriver.inf"
  ${OrIfNot} ${FileExists} "$INSTDIR\Driver\IntelXeGraphicI2cDeviceDriver.cat"
    MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "$(DriverFailed)" /SD IDCANCEL IDRETRY driver
    SetOutPath "$TEMP"
    RMDir /r "$INSTDIR\setup"
    ${IfNot} ${FileExists} "$INSTDIR\RGBIcraft.exe"
      RMDir /r "$INSTDIR\Driver"
      RMDir "$INSTDIR"
    ${EndIf}
    SetErrorLevel 2
    Abort "$(DriverFailed)"
  ${EndIf}
  RMDir /r "$INSTDIR\setup"

  Call CloseApp
  File "..\dist\app\RGBIcraft.exe"
  ; Encerra também uma cópia portátil aberta de outra pasta.
  ExecWait '"$INSTDIR\RGBIcraft.exe" --quit'
  File "..\LICENSE"
  File "..\THIRD_PARTY_NOTICES.md"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$SMPROGRAMS\RGBIcraft.lnk" "$INSTDIR\RGBIcraft.exe"

  WriteRegStr HKLM "${REGKEY}" "DisplayName" "RGBIcraft"
  WriteRegStr HKLM "${REGKEY}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKLM "${REGKEY}" "Publisher" "RGBIcraft"
  WriteRegStr HKLM "${REGKEY}" "DisplayIcon" "$INSTDIR\RGBIcraft.exe"
  WriteRegStr HKLM "${REGKEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKLM "${REGKEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegStr HKLM "${REGKEY}" "QuietUninstallString" '"$INSTDIR\Uninstall.exe" /S'
  WriteRegDWORD HKLM "${REGKEY}" "NoModify" 1
  WriteRegDWORD HKLM "${REGKEY}" "NoRepair" 1
SectionEnd

Section "Uninstall"
  Call un.CloseApp
  nsExec::Exec '"$SYSDIR\schtasks.exe" /Delete /TN RGBIcraft /F'
  Pop $0
  Delete "$SMPROGRAMS\RGBIcraft.lnk"
  Delete "$INSTDIR\RGBIcraft.exe"
  Delete "$INSTDIR\LICENSE"
  Delete "$INSTDIR\THIRD_PARTY_NOTICES.md"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir /r "$INSTDIR\Driver"
  RMDir /r "$INSTDIR\setup"
  RMDir "$INSTDIR"
  RMDir "$APPDATA\RGBIcraft"
  DeleteRegKey HKLM "${REGKEY}"
SectionEnd
