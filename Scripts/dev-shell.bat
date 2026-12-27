@echo off
title DongYPharmacy1 Dev Shell (.NET 10 + MySQL 8.4)
set "DOTNET_ROOT=D:\tools\dotnet"
set "DOTNET_CLI_HOME=D:\tools\dotnet-home"
set "NUGET_PACKAGES=D:\tools\nuget-packages"
set "PATH=D:\tools\dotnet;D:\tools\mysql\bin;%PATH%"
cd /d "%~dp0\.."
echo ============================================================
echo  Moi truong phat trien DongYPharmacy1
echo  - Project : %CD%
echo  - Database: dongy_pharmacy_db
echo ============================================================
dotnet --version
mysql --version
cmd /k
