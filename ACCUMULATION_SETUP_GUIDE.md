# Panduan Setup Tabel AccumulationHistory

## 1. Buat Tabel di Database

Jalankan script SQL berikut di SQL Server Management Studio atau Azure Data Studio:

```sql
-- File: create_accumulation_history_table.sql
```

Atau jalankan file: `create_accumulation_history_table.sql`

## 2. Register Service di Program.cs

Tambahkan service ke dependency injection:

```csharp
// File: Program.cs
builder.Services.AddScoped<AccumulationHistoryService>();
```

## 3. Cara Penggunaan

### A. Simpan Akumulasi (Manual)

Inject service di Razor page atau service lain:

```csharp
@inject AccumulationHistoryService AccHistoryService

// Simpan satu mesin
AccHistoryService.SaveAccumulation(
    DateTime.Now.Date,  // tanggal
    1,                  // shift
    "S1 - Base to Tub Stop",  // nama mesin/proses
    3600                // total detik
);

// Simpan batch (semua mesin sekaligus)
var accumulations = new Dictionary<string, int>
{
    { "S1 - Base to Tub Stop", 3600 },
    { "S1 - Flange Screw Stop", 1800 },
    { "S1 - Auto Bellow Error", 900 }
};

AccHistoryService.SaveBatchAccumulation(
    DateTime.Now.Date,
    1,
    accumulations
);
```

### B. Ambil Data Akumulasi

```csharp
// Ambil semua akumulasi untuk shift tertentu
var data = AccHistoryService.GetAccumulation(DateTime.Now.Date, 1);

// Ambil akumulasi satu mesin
int total = AccHistoryService.GetAccumulationForMachine(
    DateTime.Now.Date, 
    1, 
    "S1 - Base to Tub Stop"
);

// Ambil total akumulasi shift
int totalShift = AccHistoryService.GetTotalAccumulationForShift(
    DateTime.Now.Date, 
    1
);

// Ambil berdasarkan range tanggal
var rangeData = AccHistoryService.GetAccumulationByDateRange(
    DateTime.Now.AddDays(-7),
    DateTime.Now,
    shift: 1 // optional
);
```

## 4. Otomasi Penyimpanan

### Opsi A: Background Service (Recommended)

Buat scheduled background service yang berjalan setiap akhir shift:

```csharp
// File: Services/AccumulationSaverBackgroundService.cs

public class AccumulationSaverBackgroundService : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            // Cek apakah sudah waktunya save (misalnya setiap akhir shift)
            // Hitung semua akumulasi
            // Simpan ke database
            
            await Task.Delay(TimeSpan.FromMinutes(30), stoppingToken);
        }
    }
}
```

### Opsi B: Scheduled Job dengan Hangfire/Quartz

Install Hangfire dan setup recurring job.

### Opsi C: Manual Trigger

Tambahkan button di UI untuk trigger save:

```csharp
private async Task SaveCurrentAccumulation()
{
    var accumulations = new Dictionary<string, int>();
    
    // Loop semua mesin/proses
    foreach (var machine in allMachines)
    {
        var total = GetAccumulationForMachine($"S{shift} - {machine}");
        accumulations.Add($"S{shift} - {machine}", total);
    }
    
    AccHistoryService.SaveBatchAccumulation(targetDate, shift, accumulations);
}
```

## 5. Keuntungan Menggunakan Tabel Ini

✅ **Performa Lebih Cepat**: Tidak perlu hitung ulang dari raw logs  
✅ **Data Historical**: Tersimpan permanen untuk analisis  
✅ **Reporting**: Mudah membuat laporan dan trend  
✅ **Backup**: Data akumulasi tetap ada meski log dihapus  
✅ **Audit Trail**: Ada CreatedAt dan UpdatedAt untuk tracking  

## 6. Maintenance

### Hapus Data Lama

```csharp
// Hapus data lebih dari 1 tahun
var oldDate = DateTime.Now.AddYears(-1);
// Implementasi query DELETE WHERE TanggalProduksi < @oldDate
```

### Re-calculate Data

Jika ada kesalahan data, bisa di-recalculate dari ErrorLog dan update.

## 7. Query Berguna

```sql
-- Total akumulasi per shift hari ini
SELECT Shift, SUM(TotalAkumulasi) as Total
FROM AccumulationHistory
WHERE TanggalProduksi = CAST(GETDATE() AS DATE)
GROUP BY Shift;

-- Top 10 mesin dengan akumulasi terbesar minggu ini
SELECT TOP 10 NamaMesinProses, SUM(TotalAkumulasi) as Total
FROM AccumulationHistory
WHERE TanggalProduksi >= DATEADD(day, -7, CAST(GETDATE() AS DATE))
GROUP BY NamaMesinProses
ORDER BY Total DESC;

-- Trend akumulasi per hari (7 hari terakhir)
SELECT TanggalProduksi, Shift, SUM(TotalAkumulasi) as Total
FROM AccumulationHistory
WHERE TanggalProduksi >= DATEADD(day, -7, CAST(GETDATE() AS DATE))
GROUP BY TanggalProduksi, Shift
ORDER BY TanggalProduksi DESC, Shift;
```
