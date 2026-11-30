@echo off
echo ==========================================================
echo   Pengecekan Jaringan dan Port 5000 untuk SHARP Dashboard
echo ==========================================================
echo.
echo [1] IP Address PC Server Ini:
echo ----------------------------------------------------------
ipconfig | findstr /i "IPv4"
echo ----------------------------------------------------------
echo Catat IP di atas (misalnya: 192.168.x.x atau 100.100.x.x) 
echo untuk diakses dari komputer/perangkat lain.
echo.
echo [2] Status Port 5000 (Apakah dashboard sedang berjalan?):
echo ----------------------------------------------------------
netstat -ano | findstr :5000
echo ----------------------------------------------------------
echo Jika ada baris dengan status "LISTENING", berarti aplikasi berjalan.
echo Jika kosong, pastikan Anda sudah menjalankan file executable (.exe) dashboard terlebih dahulu.
echo.
pause
