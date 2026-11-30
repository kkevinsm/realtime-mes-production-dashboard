using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CentralizedDashboard.Services
{
    public class ShiftAccumulationBackgroundServiceB : BackgroundService
    {
        private readonly ILogger<ShiftAccumulationBackgroundServiceB> _logger;
        private readonly IServiceProvider _serviceProvider;
        private DateTime _lastDataTimestamp = DateTime.MinValue;
        private bool _needsAccumulation = false;
        
        // Dictionary untuk menyimpan akumulasi per mesin/proses (total semua episode)
        // Key: nama_mesin_proses, Value: total akumulasi dari semua episode
        private Dictionary<string, int> _machineAccumulation = new Dictionary<string, int>();
        
        // Dictionary untuk menyimpan data_timer terakhir per mesin/proses (episode saat ini)
        // Key: nama_mesin_proses, Value: data_timer terakhir dari episode yang sedang berjalan
        private Dictionary<string, int> _lastTimerPerMachine = new Dictionary<string, int>();
        
        // Dictionary untuk tracking apakah episode baru dimulai setelah timeout
        // Key: nama_mesin_proses, Value: true jika episode baru dimulai
        private Dictionary<string, bool> _newEpisodeStarted = new Dictionary<string, bool>();
        
        // Tracking shift terakhir untuk reset otomatis
        private int _currentShift = -1;
        
        // Tracking tanggal data untuk mengatasi masalah timezone
        private DateTime _dataDate = DateTime.MinValue;

        public ShiftAccumulationBackgroundServiceB(
            ILogger<ShiftAccumulationBackgroundServiceB> logger,
            IServiceProvider serviceProvider)
        {
            _logger = logger;
            _serviceProvider = serviceProvider;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // Proses data existing saat startup
            _logger.LogInformation("ShiftAccumulationBackgroundServiceB started - Processing existing data");
            
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using (var scope = _serviceProvider.CreateScope())
                    {
                        var mesinService = scope.ServiceProvider.GetRequiredService<MesinService>();
                        
                        // Cek apakah shift sudah berganti
                        int currentShift = GetCurrentShift();
                        if (_currentShift != -1 && _currentShift != currentShift)
                        {
                            // Reset akumulasi untuk shift yang lama
                            ResetAccumulationForOldShift(_currentShift);
                        }
                        _currentShift = currentShift;
                        
                        // 1. Cek data terbaru di centralized_logs_b
                        var latestLogs = mesinService.GetLatestLogsLineB();
                        
                        if (latestLogs != null && latestLogs.Count > 0)
                        {
                            bool hasAnyData = false;
                            
                            // 2. Update akumulasi untuk setiap mesin yang ada datanya
                            foreach (var log in latestLogs)
                            {
                                string machineName = log.nama_mesin_proses;
                                
                                // Jika mesin ini belum ada di dictionary, inisialisasi
                                if (!_machineAccumulation.ContainsKey(machineName))
                                {
                                    _machineAccumulation[machineName] = 0;
                                }
                                
                                // Deteksi data baru atau data yang belum diproses
                                bool isNewData = log.waktu > _lastDataTimestamp;
                                bool isFirstRun = _lastDataTimestamp == DateTime.MinValue;
                                
                                if (isNewData || isFirstRun)
                                {
                                    // Update data_timer terakhir untuk episode yang sedang berjalan
                                    _lastTimerPerMachine[machineName] = log.data_timer;
                                    
                                    // Update tanggal data dari log (gunakan tanggal dari data, bukan DateTime.Now)
                                    if (_dataDate == DateTime.MinValue || log.waktu.Date != _dataDate)
                                    {
                                        _dataDate = log.waktu.Date;
                                    }
                                    
                                    if (isNewData)
                                    {
                                        _lastDataTimestamp = log.waktu;
                                    }
                                    
                                    hasAnyData = true;
                                }
                            }
                            
                            // 3a. First run: langsung proses data existing
                            if (_lastDataTimestamp == DateTime.MinValue && hasAnyData)
                            {
                                _logger.LogInformation("Processing existing data on startup");
                                _lastDataTimestamp = DateTime.Now; // Set to now untuk mencegah loop
                                ProcessAndSaveAccumulation(scope);
                            }
                            // 3b. Normal operation: tunggu 2 detik timeout
                            else if (_needsAccumulation && (DateTime.Now - _lastDataTimestamp).TotalSeconds >= 2)
                            {
                                ProcessAndSaveAccumulation(scope);
                                _needsAccumulation = false;
                            }
                            
                            if (hasAnyData && _lastDataTimestamp != DateTime.MinValue)
                            {
                                _needsAccumulation = true;
                            }
                        }
                    }

                    // Cek setiap 1 detik untuk deteksi data baru
                    await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in ShiftAccumulationBackgroundServiceB");
                    await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
                }
            }
        }
        
        private void ProcessAndSaveAccumulation(IServiceScope scope)
        {
            // Tutup episode saat ini: tambahkan nilai terakhir ke total akumulasi
            foreach (var kvp in _lastTimerPerMachine)
            {
                string machineName = kvp.Key;
                int lastTimer = kvp.Value;
                
                // Jika ini episode baru atau belum pernah ditambahkan
                if (!_newEpisodeStarted.ContainsKey(machineName) || !_newEpisodeStarted[machineName])
                {
                    // Tambahkan nilai episode terakhir ke akumulasi total
                    if (!_machineAccumulation.ContainsKey(machineName))
                        _machineAccumulation[machineName] = 0;
                    
                    _machineAccumulation[machineName] += lastTimer;
                    _newEpisodeStarted[machineName] = true; // Tandai episode sudah ditambahkan
                    
                    _logger.LogInformation($"Added episode for {machineName}: {lastTimer} seconds (Total: {_machineAccumulation[machineName]})");
                }
            }
            
            // PERBEDAAN: Menggunakan Service Line B
            var accumulationService = scope.ServiceProvider.GetRequiredService<ShiftAccumulationServiceB>();
            var historyService = scope.ServiceProvider.GetRequiredService<AccumulationHistoryServiceB>();

            // Gunakan tanggal dari data, bukan DateTime.Now
            DateTime dataDate = _dataDate != DateTime.MinValue ? _dataDate : DateTime.Now.Date;
            
            // Hanya simpan data untuk shift yang sedang aktif
            int activeShift = GetCurrentShift();
            
            // Hitung total untuk shift_accumulation_b menggunakan akumulasi
            int total = CalculateShiftTotalFromAccumulation(dataDate, activeShift);
            accumulationService.SaveAccumulation(dataDate, activeShift, total);
            
            _logger.LogInformation($"Saved accumulation for Date {dataDate:yyyy-MM-dd} Shift {activeShift}: {total} seconds");
            
            // Simpan akumulasi per mesin untuk accumulation_history_b
            var perMachineAccumulation = GetPerMachineAccumulationForShift(dataDate, activeShift);
            historyService.SaveBatchAccumulation(dataDate, activeShift, perMachineAccumulation);
            
            _logger.LogInformation($"Saved {perMachineAccumulation.Count} machine records to accumulation_history_b for date {dataDate:yyyy-MM-dd}");

            // Reset flag episode untuk mesin yang baru saja disimpan, siap untuk episode berikutnya
            foreach (var key in _newEpisodeStarted.Keys.ToList())
            {
                _newEpisodeStarted[key] = false;
            }
        }
        
        private int GetCurrentShift()
        {
            DateTime now = DateTime.Now;
            TimeSpan currentTime = now.TimeOfDay;
            
            // Shift 1: 07:56 - 17:00
            if (currentTime >= new TimeSpan(7, 56, 0) && currentTime < new TimeSpan(17, 0, 0))
                return 1;
            
            // Shift 2: 17:01 - 00:25 (next day)
            if (currentTime >= new TimeSpan(17, 1, 0) || currentTime < new TimeSpan(0, 25, 0))
                return 2;
            
            // Shift 3: 00:26 - 07:55
            if (currentTime >= new TimeSpan(0, 26, 0) && currentTime < new TimeSpan(7, 55, 0))
                return 3;
            
            return 1; // Default
        }
        
        private void ResetAccumulationForOldShift(int oldShift)
        {
            string oldShiftLabel = $"S{oldShift}";
            
            // Reset semua mesin yang berhubungan dengan shift lama
            var keysToReset = _machineAccumulation.Keys.Where(k => k.StartsWith(oldShiftLabel)).ToList();
            foreach (var key in keysToReset)
            {
                _machineAccumulation[key] = 0;
            }
            
            var keysToResetTimer = _lastTimerPerMachine.Keys.Where(k => k.StartsWith(oldShiftLabel)).ToList();
            foreach (var key in keysToResetTimer)
            {
                _lastTimerPerMachine.Remove(key);
            }
            
            var keysToResetEpisode = _newEpisodeStarted.Keys.Where(k => k.StartsWith(oldShiftLabel)).ToList();
            foreach (var key in keysToResetEpisode)
            {
                _newEpisodeStarted[key] = false;
            }
        }

        private int CalculateShiftTotalFromAccumulation(DateTime date, int shift)
        {
            // Tentukan waktu shift
            DateTime shiftStart, shiftEnd;
            
            switch (shift)
            {
                case 1: // 07:56 - 17:00
                    shiftStart = date.Date.AddHours(7).AddMinutes(56);
                    shiftEnd = date.Date.AddHours(17);
                    break;
                case 2: // 17:01 - 00:25
                    shiftStart = date.Date.AddHours(17).AddMinutes(1);
                    shiftEnd = date.Date.AddHours(24).AddMinutes(25);
                    break;
                case 3: // 00:26 - 07:55
                    shiftStart = date.Date.AddMinutes(26);
                    shiftEnd = date.Date.AddHours(7).AddMinutes(55);
                    break;
                default:
                    return 0;
            }

            string shiftLabel = $"S{shift}";
            int totalSeconds = 0;
            
            var processStopNames = new[] {
                "Base to Tub Stop", "Flange Screw Stop", "Wiring Stop",
                "Visual Instructional Stop", "FA Stop", "Feed Water Stop",
                "Inspection Room Stop", "Back Cover Stop", "Waranty Stop",
                "Bottom Pad Stop", "Packing Stop", "Finish Packing Stop"
            };
            
            var machineStopNames = new[] {
                "Auto Bellow Error", "Turn Machine Error", "Auto Water Error",
                "Dehydration Test Error", "Cap Sensor Error", "Cap Sensor Stopper Error"
            };

            // PERBAIKAN: Gunakan _lastDataTimestamp untuk validasi, bukan DateTime.Now
            // Ini memastikan data dummy dengan tanggal lama tetap diproses
            DateTime checkTime = _lastDataTimestamp != DateTime.MinValue ? _lastDataTimestamp : DateTime.Now;
            bool isInShiftRange = (checkTime >= shiftStart && checkTime < shiftEnd);
            
            if (!isInShiftRange)
            {
                // Jika sedang memproses data lama (dummy data), tetap proses walaupun tidak dalam shift sekarang
                _logger.LogWarning($"Data timestamp {checkTime:yyyy-MM-dd HH:mm:ss} is outside shift range {shiftStart:yyyy-MM-dd HH:mm:ss} - {shiftEnd:yyyy-MM-dd HH:mm:ss}, but processing anyway for historical data");
            }

            // Hitung total dari akumulasi mesin-mesin yang ada
            foreach (var machine in processStopNames.Concat(machineStopNames))
            {
                var fullName = $"{shiftLabel} - {machine}";
                
                if (_machineAccumulation.ContainsKey(fullName))
                {
                    totalSeconds += _machineAccumulation[fullName];
                }
            }

            return totalSeconds;
        }

        private Dictionary<string, int> GetPerMachineAccumulationForShift(DateTime date, int shift)
        {
            var result = new Dictionary<string, int>();
            
            // Tentukan waktu shift
            DateTime shiftStart, shiftEnd;
            
            switch (shift)
            {
                case 1: // 07:56 - 17:00
                    shiftStart = date.Date.AddHours(7).AddMinutes(56);
                    shiftEnd = date.Date.AddHours(17);
                    break;
                case 2: // 17:01 - 00:25
                    shiftStart = date.Date.AddHours(17).AddMinutes(1);
                    shiftEnd = date.Date.AddHours(24).AddMinutes(25);
                    break;
                case 3: // 00:26 - 07:55
                    shiftStart = date.Date.AddMinutes(26);
                    shiftEnd = date.Date.AddHours(7).AddMinutes(55);
                    break;
                default:
                    return result;
            }

            string shiftLabel = $"S{shift}";
            
            var allMachines = new[] {
                "Base to Tub Stop", "Flange Screw Stop", "Wiring Stop",
                "Visual Instructional Stop", "FA Stop", "Feed Water Stop",
                "Inspection Room Stop", "Back Cover Stop", "Waranty Stop",
                "Bottom Pad Stop", "Packing Stop", "Finish Packing Stop",
                "Auto Bellow Error", "Turn Machine Error", "Auto Water Error",
                "Dehydration Test Error", "Cap Sensor Error", "Cap Sensor Stopper Error"
            };

            // PERBAIKAN: Gunakan _lastDataTimestamp untuk validasi, bukan DateTime.Now
            // Ini memastikan data dummy dengan tanggal lama tetap diproses
            DateTime checkTime = _lastDataTimestamp != DateTime.MinValue ? _lastDataTimestamp : DateTime.Now;
            bool isInShiftRange = (checkTime >= shiftStart && checkTime < shiftEnd);
            
            if (!isInShiftRange)
            {
                // Jika sedang memproses data lama (dummy data), tetap proses walaupun tidak dalam shift sekarang
                _logger.LogWarning($"Processing historical data outside current shift range");
            }

            // Ambil akumulasi per mesin yang ada (proses tetap walaupun di luar shift range)
            foreach (var machine in allMachines)
            {
                var fullName = $"{shiftLabel} - {machine}";
                
                if (_machineAccumulation.ContainsKey(fullName) && _machineAccumulation[fullName] > 0)
                {
                    result[fullName] = _machineAccumulation[fullName];
                }
            }

            return result;
        }
    }
}
