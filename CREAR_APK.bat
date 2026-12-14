@echo off
setlocal EnableExtensions DisableDelayedExpansion
pushd "%~dp0" || exit /b 1
set "EDITOR="
set "BASE=%ProgramFiles%\Unity\Hub\Editor"
if exist "%BASE%\6000.0.74f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platforms" set "EDITOR=%BASE%\6000.0.74f1\Editor\Unity.exe"
if not defined EDITOR for /d %%V in ("%BASE%\6000.0.74f1") do if exist "%%~fV\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platforms" set "EDITOR=%%~fV\Editor\Unity.exe"
if defined EDITOR goto comprobar
echo No se encontro Unity 6.0 LTS (6000.0.74f1) con Android en la carpeta habitual.
echo Si lo instalaste en otra ruta, arrastra Unity.exe aqui y pulsa Enter.
set /p "EDITOR=Unity.exe: "
if not defined EDITOR goto falta
set "EDITOR=%EDITOR:"=%"
:comprobar
if not exist "%EDITOR%" goto falta
for %%V in ("%EDITOR%") do set "ANDROID=%%~dpVData\PlaybackEngines\AndroidPlayer"
if not exist "%ANDROID%\SDK\platforms" goto falta
if not exist "%ANDROID%\NDK" goto falta
if not exist "%ANDROID%\OpenJDK\bin\java.exe" goto falta
echo Cierra este proyecto en Unity antes de continuar. Manten internet conectado.
echo Editor: "%EDITOR%"
echo La primera compilacion puede tardar varios minutos.
echo Puedes consultar el progreso en Compilacion.log
start "" /wait "%EDITOR%" -batchmode -quit -projectPath "%CD%" -buildTarget Android -executeMethod CompilarBrecha.CrearAPK -logFile "%CD%\Compilacion.log"
if errorlevel 1 goto fallo
if not exist "APK\BrechaAR.apk" goto fallo
echo Listo. Copia BrechaAR.apk a tu Xiaomi 14T.
explorer.exe /select,"%CD%\APK\BrechaAR.apk"
popd
pause
exit /b 0
:falta
echo En Unity Hub instala Unity 6.0 LTS (6000.0.74f1) con Android Build Support,
echo Android SDK and NDK Tools y OpenJDK. Luego vuelve a ejecutar este archivo.
goto salir
:fallo
echo Error de compilacion. Consulta Compilacion.log en esta carpeta.
if exist Compilacion.log findstr /i /c:"error CS" /c:"BuildFailedException" /c:"Exception:" Compilacion.log
:salir
popd
pause
exit /b 1
