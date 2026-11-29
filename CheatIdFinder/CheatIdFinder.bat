@echo off
chcp 65001 >nul
title Cheat ID Finder
cd /d "%~dp0"
echo.
echo  ============================================================
echo    CHEAT ID FINDER - Find cheat IDs inside files
echo  ============================================================
echo.
if not exist "bin\Release\net10.0\CheatIdFinder.dll" (
    echo  Building first time...
    dotnet build CheatIdFinder.csproj -c Release -v quiet >nul 2>&1
)
echo  Give a FILE or FOLDER path, or drag it onto SurukleBirak.bat
echo  Type q to exit.
echo.
:start
set TARGET=
set /p TARGET=Path:
if "%TARGET%"=="q" exit /b 0
if "%TARGET%"=="" goto start
dotnet "bin\Release\net10.0\CheatIdFinder.dll" "%TARGET%" --all
echo.
goto start
