@echo off
chcp 65001 >nul
title Cheat ID Finder - Drag and Drop
cd /d "%~dp0"

if "%~1"=="" (
    echo.
    echo  Drag and drop a FILE or FOLDER onto this .bat file!
    echo  Example: drop InfiniteBsoda.dll here.
    echo.
    pause
    exit /b 0
)

if not exist "bin\Release\net10.0\CheatIdFinder.dll" (
    echo  Building first time...
    dotnet build CheatIdFinder.csproj -c Release -v quiet >nul 2>&1
)

echo.
echo  ============================================================
echo    SCANNING: %~1
echo  ============================================================
echo.
dotnet "bin\Release\net10.0\CheatIdFinder.dll" "%~1" --all
echo.
echo  ------------------------------------------------------------
echo  Press any key to close...
pause >nul
