@echo off
title Nha thuoc Dong Y 84
set "DOTNET_ROOT=D:\tools\dotnet"
set "DOTNET_CLI_HOME=D:\tools\dotnet-home"
set "NUGET_PACKAGES=D:\tools\nuget-packages"
set "PATH=D:\tools\dotnet;D:\tools\mysql\bin;%PATH%"

netstat -an | findstr ":3306 " >nul
if errorlevel 1 (
    echo Khoi dong MySQL 8.4 Server...
    start "MySQL 8.4 Server" /MIN "D:\tools\mysql\bin\mysqld.exe" --defaults-file="D:\tools\mysql\my.ini"
    timeout /t 4 /nobreak >nul
)

echo Khoi dong ung dung Web ASP.NET Core MVC tai http://localhost:5089 ...
cd /d "%~dp0\.."
start "" "http://localhost:5089"
dotnet run --project src\DongYPharmacy.Web\DongYPharmacy.Web.csproj --urls http://localhost:5089
pause
