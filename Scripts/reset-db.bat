@echo off
title Nap lai CSDL dongy_pharmacy_db
set "PATH=D:\tools\mysql\bin;%PATH%"
cd /d "%~dp0\.."

echo Dang nap file Database\dongy_pharmacy_db.sql vao MySQL...
mysql -u root -p123456 --default-character-set=utf8mb4 < "Database\dongy_pharmacy_db.sql"
if errorlevel 1 (
    echo [LOI] Khong the nap CSDL. Hay kiem tra MySQL da chay chua!
) else (
    echo [THANH CONG] Da tao lai CSDL dongy_pharmacy_db va du lieu mau!
)
pause
