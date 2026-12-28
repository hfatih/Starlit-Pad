Unicode true
RequestExecutionLevel user
ManifestDPIAware true
SetCompressor zlib
!include "MUI2.nsh"
!include "x64.nsh"
!include "WinVer.nsh"
!include "WordFunc.nsh"

!define APP "Starlit Pad"
!define ARP "Software\Microsoft\Windows\CurrentVersion\Uninstall\StarlitPad"
Name "${APP}"
OutFile "..\dist\Starlit-Pad-Setup.exe"
InstallDir "$LOCALAPPDATA\Programs\${APP}"
BrandingText "${APP}    ·    ${VERSION}"
VIProductVersion "${VERSION}.0"
VIAddVersionKey /LANG=1055 "ProductName" "${APP}"
VIAddVersionKey /LANG=1055 "FileDescription" "Starlit Pad Kurulum ve Kaldırma"
VIAddVersionKey /LANG=1055 "CompanyName" "${APP}"
VIAddVersionKey /LANG=1055 "LegalCopyright" "Starlit Pad · GPL-3.0-only"
VIAddVersionKey /LANG=1055 "FileVersion" "${VERSION}"
VIAddVersionKey /LANG=1055 "ProductVersion" "${VERSION}"
!define MUI_ICON "..\docs\pad.ico"
!define MUI_UNICON "..\docs\pad.ico"
!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TITLE "Starlit Pad ${VERSION}"
!define MUI_WELCOMEPAGE_TEXT "Uygulama bu Windows hesabına kurulur. Başlat menüsünden Starlit Pad’i açabilirsin.$\r$\n$\r$\nVar olan profiller, ayarlar ve yedekler korunur. Güncellemeden önce uygulamayı kapat."
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN "$INSTDIR\StarlitPad.exe"
!define MUI_FINISHPAGE_RUN_TEXT "Starlit Pad’i aç"
!define MUI_FINISHPAGE_RUN_NOTCHECKED
!insertmacro MUI_PAGE_FINISH
!define MUI_UNCONFIRMPAGE_TEXT_TOP "Starlit Pad uygulaması kaldırılacak. Yerel profiller, ayarlar ve yedekler korunacak."
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "Turkish"

Function .onInit
  ${IfNot} ${RunningX64}
  ${OrIfNot} ${AtLeastWin10}
    MessageBox MB_OK|MB_ICONSTOP "Windows 10 veya 11 x64 gerekli." /SD IDOK
    SetErrorLevel 3
    Quit
  ${EndIf}
  SetRegView 64
  SetShellVarContext current
  StrCpy $INSTDIR "$LOCALAPPDATA\Programs\${APP}"
  ReadRegStr $0 HKCU "${ARP}" "DisplayVersion"
  ${If} $0 != ""
    ${VersionCompare} "$0" "${VERSION}" $1
    ${If} $1 == 1
      MessageBox MB_OK|MB_ICONSTOP "Daha yeni bir sürüm yüklü." /SD IDOK
      SetErrorLevel 4
      Quit
    ${EndIf}
  ${EndIf}
FunctionEnd

Section "Starlit Pad"
  SetOutPath "$INSTDIR"
  File "..\dist\app\StarlitPad.exe"
  File "..\dist\app\Kullanim.md"
  File "..\dist\app\LICENSE"
  File "..\dist\app\HidSharp-LICENSE.txt"
  File "..\dist\app\Dotnet-LICENSE.txt"
  File "..\dist\app\Desktop-LICENSE.txt"
  File "..\dist\app\ThirdPartyNotices.txt"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$SMPROGRAMS\${APP}.lnk" "$INSTDIR\StarlitPad.exe"
  WriteRegStr HKCU "${ARP}" "DisplayName" "${APP}"
  WriteRegStr HKCU "${ARP}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${ARP}" "Publisher" "${APP}"
  WriteRegStr HKCU "${ARP}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${ARP}" "DisplayIcon" "$INSTDIR\StarlitPad.exe"
  WriteRegStr HKCU "${ARP}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegStr HKCU "${ARP}" "QuietUninstallString" '"$INSTDIR\Uninstall.exe" /S'
  WriteRegDWORD HKCU "${ARP}" "NoModify" 1
  WriteRegDWORD HKCU "${ARP}" "NoRepair" 1
SectionEnd

Section "Uninstall"
  SetRegView 64
  SetShellVarContext current
  ${If} $INSTDIR != "$LOCALAPPDATA\Programs\${APP}"
    SetErrorLevel 2
    Quit
  ${EndIf}
  ClearErrors
  Delete "$INSTDIR\StarlitPad.exe"
  IfErrors 0 +4
    MessageBox MB_OK|MB_ICONSTOP "Starlit Pad’i kapatıp tekrar dene." /SD IDOK
    SetErrorLevel 2
    Quit
  Delete "$INSTDIR\Kullanim.md"
  Delete "$INSTDIR\LICENSE"
  Delete "$INSTDIR\HidSharp-LICENSE.txt"
  Delete "$INSTDIR\Dotnet-LICENSE.txt"
  Delete "$INSTDIR\Desktop-LICENSE.txt"
  Delete "$INSTDIR\ThirdPartyNotices.txt"
  Delete "$INSTDIR\Uninstall.exe"
  Delete "$SMPROGRAMS\${APP}.lnk"
  DeleteRegKey HKCU "${ARP}"
  RMDir "$INSTDIR"
SectionEnd
