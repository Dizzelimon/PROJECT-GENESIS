Unicode true
!include "MUI2.nsh"
!include "x64.nsh"
!define APP "PROJECT GENESIS"
!define REG "Software\Microsoft\Windows\CurrentVersion\Uninstall\ProjectGenesis"
Name "${APP}"
OutFile "${OUTPUT}"
RequestExecutionLevel user
SetCompressor /SOLID lzma
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "Russian"

Function .onInit
  ${IfNot} ${RunningX64}
    MessageBox MB_OK "Нужна 64-разрядная Windows."
    Abort
  ${EndIf}
  StrCpy $INSTDIR "$LOCALAPPDATA\Programs\ProjectGenesis"
  IfFileExists "$INSTDIR\*.*" 0 ready
    MessageBox MB_OK "Каталог уже занят. Удалите прошлую версию через параметры Windows. Миры сохранятся."
    Abort
  ready:
FunctionEnd

Section
  SetShellVarContext current
  SetOutPath "$INSTDIR"
  ClearErrors
  !include "payload.nsh"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  IfErrors failed
  CreateShortcut "$SMPROGRAMS\Project Genesis.lnk" "$INSTDIR\Genesis.exe"
  CreateShortcut "$DESKTOP\Project Genesis.lnk" "$INSTDIR\Genesis.exe"
  WriteRegStr HKCU "${REG}" "DisplayName" "${APP}"
  WriteRegStr HKCU "${REG}" "DisplayIcon" "$INSTDIR\Genesis.exe"
  WriteRegStr HKCU "${REG}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "${REG}" "NoModify" 1
  WriteRegDWORD HKCU "${REG}" "NoRepair" 1
  IfErrors failed
  Goto done
  failed:
    Abort "Ошибка установки"
  done:
SectionEnd

Section "Uninstall"
  SetShellVarContext current
  StrCmp $INSTDIR "$LOCALAPPDATA\Programs\ProjectGenesis" +2
    Abort
  ClearErrors
  !include "remove.nsh"
  IfErrors busy
  Delete "$SMPROGRAMS\Project Genesis.lnk"
  Delete "$DESKTOP\Project Genesis.lnk"
  DeleteRegKey HKCU "${REG}"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  Goto done
  busy:
    Abort "Закройте игру и повторите удаление."
  done:
SectionEnd
