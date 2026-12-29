@echo off
setlocal
pushd "%~dp0"
echo Building the Windows gradebook in a separate output folder...
dotnet build "Coursework\Coursework.csproj" -c Debug -f net10.0-windows10.0.19041.0 -r win-x64 -p:BaseOutputPath=bin/SQLite/
if errorlevel 1 goto failed
set "APP=Coursework\bin\SQLite\Debug\net10.0-windows10.0.19041.0\win-x64\Coursework.exe"
if not exist "%APP%" goto failed
echo Select your original grades.db when Gradebook opens.
start "" /wait "%APP%"
if errorlevel 1 goto failed
popd
exit /b 0
:failed
echo Build or launch failed. Keep this window open to review the output.
echo Close previous Coursework windows before rebuilding. See README.md.
pause
popd
exit /b 1
