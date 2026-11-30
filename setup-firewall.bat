@echo off
:: Memeriksa hak Administrator
openfiles >nul 2>&1
if %errorlevel% neq 0 (
    echo ==========================================================
    echo  ERROR: Harap jalankan file ini sebagai ADMINISTRATOR!
    echo  (Klik kanan pada file ini lalu pilih "Run as Administrator")
    echo ==========================================================
    pause
    exit /b
)

echo ==========================================================
echo   Membuka Port 5000 di Windows Firewall untuk SHARP Dashboard
echo ==========================================================
echo.
echo Menambahkan aturan inbound rule untuk TCP Port 5000...
netsh advfirewall firewall add rule name="SHARP Dashboard" dir=in action=allow protocol=TCP localport=5000

echo.
echo Verifikasi Aturan Firewall yang Baru Dibuat:
netsh advfirewall firewall show rule name="SHARP Dashboard"
echo.
echo ==========================================================
echo Selesai! Port 5000 sekarang dapat diakses dalam jaringan LAN/WiFi.
echo ==========================================================
pause
