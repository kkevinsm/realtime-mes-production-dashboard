# 🌐 Network Access Guide - SHARP Dashboard

## 📍 **SERVER PC INFO**
- **IP LAN (Wired):** `100.100.100.145`
- **IP WiFi (Wireless):** `192.168.190.171`
- **Port:** `5000`

---

## 🖥️ **CARA AKSES DASHBOARD**

### **Dari Server PC (Yang Jalankan .exe)**
```
http://localhost:5000
```
✅ Otomatis terbuka saat .exe dijalankan

### **Dari PC Lain - Via LAN Kabel**
```
http://100.100.100.145:5000
```

### **Dari PC Lain - Via WiFi**
```
http://192.168.190.171:5000
```

### **Dari Smartphone/Tablet**
```
http://192.168.190.171:5000
```
📱 Buka di browser (Chrome/Safari)

---

## 🔥 **SETUP WINDOWS FIREWALL (WAJIB!)**

### **Quick Setup - Command Line (Run as Administrator)**

Buka **Command Prompt** sebagai Administrator, lalu jalankan:

```cmd
netsh advfirewall firewall add rule name="SHARP Dashboard" dir=in action=allow protocol=TCP localport=5000
```

**Output yang benar:**
```
Ok.
```

### **Verify Firewall Rule:**
```cmd
netsh advfirewall firewall show rule name="SHARP Dashboard"
```

---

## ✅ **TESTING KONEKSI**

### **Step 1: Test di Server PC**
1. Jalankan `.exe`
2. Browser otomatis terbuka
3. Pastikan dashboard muncul ✅

### **Step 2: Test dari PC Lain**
1. Pastikan PC dalam network yang sama
2. Buka browser di PC client
3. Akses: `http://100.100.100.145:5000` (LAN) atau `http://192.168.190.171:5000` (WiFi)
4. Dashboard harus muncul ✅

### **Step 3: Troubleshooting**

**Problem: Connection Refused / Can't Connect**

✅ **Solution 1:** Check Windows Firewall
```cmd
# Disable firewall temporarily untuk testing
netsh advfirewall set allprofiles state off

# Enable kembali setelah testing
netsh advfirewall set allprofiles state on
```

✅ **Solution 2:** Check apakah aplikasi berjalan
```cmd
netstat -ano | findstr :5000
```
Harus ada output yang menunjukkan port 5000 listening

✅ **Solution 3:** Check IP Address
```cmd
ipconfig
```
Pastikan IP sesuai:
- **Ethernet adapter:** `100.100.100.145`
- **Wireless adapter:** `192.168.190.171`

✅ **Solution 4:** Ping dari PC Client ke Server
```cmd
ping 100.100.100.145
```
Harus reply, bukan timeout

---

## 🔒 **SECURITY NOTES**

### **Port 5000 hanya terbuka untuk:**
- ✅ Local network (LAN/WiFi internal)
- ❌ Internet (tidak bisa diakses dari luar network)

### **Rekomendasi:**
- Gunakan **Private network** bukan Public
- Jangan share kredensial database
- Monitor akses via console log

---

## 📊 **NETWORK TOPOLOGY**

```
Internet
    │
    ├─ Router/Gateway
    │       │
    │       ├─ [LAN] Server PC (100.100.100.145) ← Dashboard .exe
    │       │         Port: 5000
    │       │         MySQL: localhost:3306
    │       │
    │       ├─ [LAN] Client PC 1
    │       │         Browser: http://100.100.100.145:5000
    │       │
    │       ├─ [WiFi] Client PC 2 (192.168.190.xxx)
    │       │         Browser: http://192.168.190.171:5000
    │       │
    │       └─ [WiFi] Mobile Device
    │                 Browser: http://192.168.190.171:5000
```

---

## 🎯 **COMMON URLs**

| Device | Network | URL |
|--------|---------|-----|
| Server PC | Local | `http://localhost:5000` |
| Client PC | LAN (Wired) | `http://100.100.100.145:5000` |
| Client PC | WiFi | `http://192.168.190.171:5000` |
| Smartphone | WiFi | `http://192.168.190.171:5000` |

---

## 📞 **Support & Contact**

Jika ada masalah koneksi:
1. Check Windows Firewall settings
2. Verify IP address dengan `ipconfig`
3. Test ping dari client ke server
4. Check aplikasi berjalan di Task Manager

**Created by:** DTEO - ITS