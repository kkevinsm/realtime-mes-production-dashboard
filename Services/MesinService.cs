using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;
using Dapper;
using CentralizedDashboard.Models; 

using Microsoft.Extensions.Configuration;

namespace CentralizedDashboard.Services
{
    public class MesinService
    {
        private readonly string connectionString;

        public MesinService(IConfiguration configuration)
        {
            connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? "Server=localhost;Port=3306;Database=monitoring_centralized_v2;User=root;Password=rootpassword;";
        }

        // Batch async query: fetches all dashboard data in a single MySQL connection & round-trip
        public async Task<DashboardSnapshot> GetDashboardSnapshotAsync()
        {
            const string sql = @"
                SELECT t1.*
                FROM centralized_logs t1
                INNER JOIN (
                    SELECT nama_mesin_proses, MAX(waktu) AS latest_time
                    FROM centralized_logs
                    GROUP BY nama_mesin_proses
                ) t2
                ON t1.nama_mesin_proses = t2.nama_mesin_proses
                AND t1.waktu = t2.latest_time
                ORDER BY t1.waktu DESC;

                SELECT t1.*
                FROM centralized_logs_b t1
                INNER JOIN (
                    SELECT nama_mesin_proses, MAX(waktu) AS latest_time
                    FROM centralized_logs_b
                    GROUP BY nama_mesin_proses
                ) t2
                ON t1.nama_mesin_proses = t2.nama_mesin_proses
                AND t1.waktu = t2.latest_time
                ORDER BY t1.waktu DESC;

                SELECT
                    (SELECT model_a FROM model_name_a ORDER BY id DESC LIMIT 1) AS model_a,
                    (SELECT model_b FROM model_name_b ORDER BY id DESC LIMIT 1) AS model_b;

                SELECT id, counter, date_time FROM counter_output_a ORDER BY date_time DESC LIMIT 1;
                SELECT id, counter, date_time FROM counter_output_b ORDER BY date_time DESC LIMIT 1;
                SELECT id, difference, date_time FROM difference_a ORDER BY date_time DESC LIMIT 1;
                SELECT id, difference, date_time FROM difference_b ORDER BY date_time DESC LIMIT 1;
                SELECT id, target, date_time FROM target_plan_a ORDER BY date_time DESC LIMIT 1;
                SELECT id, target, date_time FROM target_plan_b ORDER BY date_time DESC LIMIT 1;

                SELECT id, process_name, is_manual_mode, manual_started_at, updated_at
                FROM machine_manual_status_a
                WHERE process_name = 'Auto Bellow Error'
                ORDER BY updated_at DESC LIMIT 1;

                SELECT id, process_name, is_manual_mode, manual_started_at, updated_at
                FROM machine_manual_status_b
                WHERE process_name = 'Auto Bellow Error'
                ORDER BY updated_at DESC LIMIT 1;";

            await using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            using var multi = await connection.QueryMultipleAsync(sql);
            var snapshot = new DashboardSnapshot
            {
                LogsLineA = (await multi.ReadAsync<ErrorLog>()).ToList(),
                LogsLineB = (await multi.ReadAsync<ErrorLog>()).ToList(),
                ModelName = await multi.ReadFirstOrDefaultAsync<ModelName>(),
                CounterLineA = await multi.ReadFirstOrDefaultAsync<CounterOutput>(),
                CounterLineB = await multi.ReadFirstOrDefaultAsync<CounterOutput>(),
                DifferenceLineA = await multi.ReadFirstOrDefaultAsync<Difference>(),
                DifferenceLineB = await multi.ReadFirstOrDefaultAsync<Difference>(),
                TargetPlanLineA = await multi.ReadFirstOrDefaultAsync<TargetPlan>(),
                TargetPlanLineB = await multi.ReadFirstOrDefaultAsync<TargetPlan>(),
                ManualStatusLineA = await multi.ReadFirstOrDefaultAsync<ManualStatus>(),
                ManualStatusLineB = await multi.ReadFirstOrDefaultAsync<ManualStatus>()
            };

            return snapshot;
        }

        // ✅ MASIH DIPAKAI - untuk Dashboard.razor (status mesin real-time)
        public List<ErrorLog> GetLatestLogs()
        {
            using (var connection = new MySqlConnection(connectionString))
            {
                connection.Open();

                string sql = @"
                    SELECT t1.* 
                    FROM centralized_logs t1
                    INNER JOIN (
                        SELECT nama_mesin_proses, MAX(waktu) as latest_time
                        FROM centralized_logs
                        GROUP BY nama_mesin_proses
                    ) t2 
                    ON t1.nama_mesin_proses = t2.nama_mesin_proses 
                    AND t1.waktu = t2.latest_time
                    ORDER BY t1.waktu DESC";
                
                var hasil = connection.Query<ErrorLog>(sql).ToList();
                return hasil;
            }
        }
        
        public List<ErrorLog> GetLatestLogsLineB()
        {
            using (var connection = new MySqlConnection(connectionString))
            {
                connection.Open();

                // Ambil data terbaru untuk setiap mesin Line B (GROUP BY nama_mesin_proses)
                string sql = @"
                    SELECT t1.* 
                    FROM centralized_logs_b t1
                    INNER JOIN (
                        SELECT nama_mesin_proses, MAX(waktu) as latest_time
                        FROM centralized_logs_b
                        GROUP BY nama_mesin_proses
                    ) t2 
                    ON t1.nama_mesin_proses = t2.nama_mesin_proses 
                    AND t1.waktu = t2.latest_time
                    ORDER BY t1.waktu DESC";
                
                var hasil = connection.Query<ErrorLog>(sql).ToList();
                return hasil;
            }
        }

        public ModelName? GetLatestModelName()
        {
            try
            {
                using var connection = new MySqlConnection(connectionString);
                connection.Open();
                
                // Query untuk Line A dan Line B dalam satu query
                var query = @"SELECT 
                                (SELECT model_a FROM model_name_a ORDER BY id DESC LIMIT 1) as model_a,
                                (SELECT model_b FROM model_name_b ORDER BY id DESC LIMIT 1) as model_b";
                var modelName = connection.QueryFirstOrDefault<ModelName>(query);
                
                return modelName;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting model name: {ex.Message}");
                return null;
            }
        }

        // Get latest counter for Line A
        public CounterOutput? GetLatestCounterA()
        {
            CounterOutput? result = null;
            
            try
            {
                using (var connection = new MySqlConnection(connectionString))
                {
                    connection.Open();
                    
                    string query = @"SELECT id, counter, date_time 
                                    FROM counter_output_a 
                                    ORDER BY date_time DESC 
                                    LIMIT 1";
                    
                    using (var command = new MySqlCommand(query, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            result = new CounterOutput
                            {
                                id = reader.GetInt32("id"),
                                counter = reader.GetInt32("counter"),
                                date_time = reader.GetDateTime("date_time")
                            };
                        }
                    }
                }
            }
            catch
            {
                // Silent fail if table doesn't exist
            }
            
            return result;
        }
        
        // Get latest counter for Line B (jika sudah ada tabel counter_output_b)
        public CounterOutput? GetLatestCounterB()
        {
            CounterOutput? result = null;
            
            try
            {
                using (var connection = new MySqlConnection(connectionString))
                {
                    connection.Open();
                    
                    string query = @"SELECT id, counter, date_time 
                                    FROM counter_output_b 
                                    ORDER BY date_time DESC 
                                    LIMIT 1";
                    
                    using (var command = new MySqlCommand(query, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            result = new CounterOutput
                            {
                                id = reader.GetInt32("id"),
                                counter = reader.GetInt32("counter"),
                                date_time = reader.GetDateTime("date_time")
                            };
                        }
                    }
                }
            }
            catch
            {
                // Silent fail if table doesn't exist
            }
            
            return result;
        }
        
        // Get latest difference for Line A
        public Difference? GetLatestDifferenceA()
        {
            Difference? result = null;
            
            try
            {
                using (var connection = new MySqlConnection(connectionString))
                {
                    connection.Open();
                    
                    string query = @"SELECT id, difference, date_time 
                                    FROM difference_a 
                                    ORDER BY date_time DESC 
                                    LIMIT 1";
                    
                    using (var command = new MySqlCommand(query, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            result = new Difference
                            {
                                id = reader.GetInt32("id"),
                                difference = reader.GetInt32("difference"),
                                date_time = reader.GetDateTime("date_time")
                            };
                        }
                    }
                }
            }
            catch
            {
                // Silent fail if table doesn't exist
            }
            
            return result;
        }
        
        // Get latest difference for Line B
        public Difference? GetLatestDifferenceB()
        {
            Difference? result = null;
            
            try
            {
                using (var connection = new MySqlConnection(connectionString))
                {
                    connection.Open();
                    
                    string query = @"SELECT id, difference, date_time 
                                    FROM difference_b 
                                    ORDER BY date_time DESC 
                                    LIMIT 1";
                    
                    using (var command = new MySqlCommand(query, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            result = new Difference
                            {
                                id = reader.GetInt32("id"),
                                difference = reader.GetInt32("difference"),
                                date_time = reader.GetDateTime("date_time")
                            };
                        }
                    }
                }
            }
            catch
            {
                // Silent fail if table doesn't exist
            }
            
            return result;
        }
        
        // Get latest target plan for Line A
        public TargetPlan? GetLatestTargetPlanA()
        {
            TargetPlan? result = null;
            
            try
            {
                using (var connection = new MySqlConnection(connectionString))
                {
                    connection.Open();
                    
                    string query = @"SELECT id, target, date_time 
                                    FROM target_plan_a 
                                    ORDER BY date_time DESC 
                                    LIMIT 1";
                    
                    using (var command = new MySqlCommand(query, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            result = new TargetPlan
                            {
                                id = reader.GetInt32("id"),
                                target = reader.GetInt32("target"),
                                date_time = reader.GetDateTime("date_time")
                            };
                        }
                    }
                }
            }
            catch
            {
                // Silent fail if table doesn't exist
            }
            
            return result;
        }
        
        // Get latest target plan for Line B
        public TargetPlan? GetLatestTargetPlanB()
        {
            TargetPlan? result = null;
            
            try
            {
                using (var connection = new MySqlConnection(connectionString))
                {
                    connection.Open();
                    
                    string query = @"SELECT id, target, date_time 
                                    FROM target_plan_b 
                                    ORDER BY date_time DESC 
                                    LIMIT 1";
                    
                    using (var command = new MySqlCommand(query, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            result = new TargetPlan
                            {
                                id = reader.GetInt32("id"),
                                target = reader.GetInt32("target"),
                                date_time = reader.GetDateTime("date_time")
                            };
                        }
                    }
                }
            }
            catch
            {
                // Silent fail if table doesn't exist
            }
            
            return result;
        }
        
        // Get accumulated timer for all stops (akumulasi per episode downtime per process)
        public int GetAccumulatedTimer(string shift, List<string> processNames)
        {
            int totalSeconds = 0;
            
            try
            {
                using (var connection = new MySqlConnection(connectionString))
                {
                    connection.Open();
                    
                    foreach (var processName in processNames)
                    {
                        var fullName = $"{shift} - {processName}";
                        
                        // Ambil seluruh histori untuk satu mesin, diurutkan berdasarkan waktu ASC
                        string query = @"SELECT waktu, data_timer 
                                        FROM centralized_logs
                                        WHERE nama_mesin_proses = @ProcessName
                                        ORDER BY waktu ASC";
                        
                        using (var command = new MySqlCommand(query, connection))
                        {
                            command.Parameters.AddWithValue("@ProcessName", fullName);
                            
                            using (var reader = command.ExecuteReader())
                            {
                                DateTime? lastTime = null;
                                int currentEpisodeMax = 0;
                                const int episodeGapSeconds = 3; // jeda minimal antar episode
                                
                                while (reader.Read())
                                {
                                    var waktu = reader.GetDateTime("waktu");
                                    var dataTimer = reader.GetInt32("data_timer");
                                    
                                    if (lastTime == null)
                                    {
                                        // Mulai episode pertama
                                        currentEpisodeMax = dataTimer;
                                        lastTime = waktu;
                                        continue;
                                    }
                                    
                                    var diff = (waktu - lastTime.Value).TotalSeconds;
                                    
                                    if (diff <= episodeGapSeconds)
                                    {
                                        // Masih dalam episode yang sama, ambil nilai maksimum timer
                                        if (dataTimer > currentEpisodeMax)
                                            currentEpisodeMax = dataTimer;
                                    }
                                    else
                                    {
                                        // Jeda > 3 detik, anggap episode selesai
                                        totalSeconds += currentEpisodeMax;
                                        
                                        // Mulai episode baru
                                        currentEpisodeMax = dataTimer;
                                    }
                                    
                                    lastTime = waktu;
                                }
                                
                                // Tambahkan episode terakhir jika ada
                                if (lastTime != null)
                                {
                                    totalSeconds += currentEpisodeMax;
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] GetAccumulatedTimer: {ex.Message}");
            }
            
            return totalSeconds;
        }
        
        // Get accumulated timer for Line B (akumulasi per episode downtime per process)
        public int GetAccumulatedTimerLineB(string shift, List<string> processNames)
        {
            int totalSeconds = 0;
            
            try
            {
                using (var connection = new MySqlConnection(connectionString))
                {
                    connection.Open();
                    
                    foreach (var processName in processNames)
                    {
                        var fullName = $"{shift} - {processName}";
                        
                        string query = @"SELECT waktu, data_timer 
                                        FROM centralized_logs_b
                                        WHERE nama_mesin_proses = @ProcessName
                                        ORDER BY waktu ASC";
                        
                        using (var command = new MySqlCommand(query, connection))
                        {
                            command.Parameters.AddWithValue("@ProcessName", fullName);
                            
                            using (var reader = command.ExecuteReader())
                            {
                                DateTime? lastTime = null;
                                int currentEpisodeMax = 0;
                                const int episodeGapSeconds = 3;
                                
                                while (reader.Read())
                                {
                                    var waktu = reader.GetDateTime("waktu");
                                    var dataTimer = reader.GetInt32("data_timer");
                                    
                                    if (lastTime == null)
                                    {
                                        currentEpisodeMax = dataTimer;
                                        lastTime = waktu;
                                        continue;
                                    }
                                    
                                    var diff = (waktu - lastTime.Value).TotalSeconds;
                                    
                                    if (diff <= episodeGapSeconds)
                                    {
                                        if (dataTimer > currentEpisodeMax)
                                            currentEpisodeMax = dataTimer;
                                    }
                                    else
                                    {
                                        totalSeconds += currentEpisodeMax;
                                        currentEpisodeMax = dataTimer;
                                    }
                                    
                                    lastTime = waktu;
                                }
                                
                                if (lastTime != null)
                                {
                                    totalSeconds += currentEpisodeMax;
                                }
                            }
                        }
                    }
                }
            }
            catch
            {
                // Silent fail jika tabel belum ada
            }
            
            return totalSeconds;
        }

        // Get accumulated timer for all stops (akumulasi per episode downtime per process) dengan filter waktu shift
        public int GetAccumulatedTimer(string shift, List<string> processNames, DateTime shiftStart, DateTime shiftEnd)
        {
            int totalSeconds = 0;
            
            try
            {
                using (var connection = new MySqlConnection(connectionString))
                {
                    connection.Open();
                    
                    // Hitung batas akhir shift - jika shift end sudah lewat, gunakan waktu sekarang
                    DateTime effectiveShiftEnd = DateTime.Now < shiftEnd ? DateTime.Now : shiftEnd;
                    
                    foreach (var processName in processNames)
                    {
                        var fullName = $"{shift} - {processName}";
                        
                        // Ambil histori dalam rentang waktu shift, diurutkan berdasarkan waktu ASC
                        string query = @"SELECT waktu, data_timer 
                                        FROM centralized_logs
                                        WHERE nama_mesin_proses = @ProcessName
                                          AND waktu >= @ShiftStart
                                          AND waktu <= @ShiftEnd
                                        ORDER BY waktu ASC";
                        
                        using (var command = new MySqlCommand(query, connection))
                        {
                            command.Parameters.AddWithValue("@ProcessName", fullName);
                            command.Parameters.AddWithValue("@ShiftStart", shiftStart);
                            command.Parameters.AddWithValue("@ShiftEnd", effectiveShiftEnd);
                            
                            using (var reader = command.ExecuteReader())
                            {
                                DateTime? lastTime = null;
                                int currentEpisodeMax = 0;
                                const int episodeGapSeconds = 3; // jeda minimal antar episode
                                
                                while (reader.Read())
                                {
                                    var waktu = reader.GetDateTime("waktu");
                                    var dataTimer = reader.GetInt32("data_timer");
                                    
                                    if (lastTime == null)
                                    {
                                        currentEpisodeMax = dataTimer;
                                        lastTime = waktu;
                                        continue;
                                    }
                                    
                                    var diff = (waktu - lastTime.Value).TotalSeconds;
                                    
                                    if (diff <= episodeGapSeconds)
                                    {
                                        if (dataTimer > currentEpisodeMax)
                                            currentEpisodeMax = dataTimer;
                                    }
                                    else
                                    {
                                        totalSeconds += currentEpisodeMax;
                                        currentEpisodeMax = dataTimer;
                                    }
                                    
                                    lastTime = waktu;
                                }
                                
                                if (lastTime != null)
                                {
                                    totalSeconds += currentEpisodeMax;
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] GetAccumulatedTimer: {ex.Message}");
            }
            
            return totalSeconds;
        }
        
        // Get accumulated timer for Line B (akumulasi per episode downtime per process) dengan filter waktu shift
        public int GetAccumulatedTimerLineB(string shift, List<string> processNames, DateTime shiftStart, DateTime shiftEnd)
        {
            int totalSeconds = 0;
            
            try
            {
                using (var connection = new MySqlConnection(connectionString))
                {
                    connection.Open();
                    
                    // Hitung batas akhir shift - jika shift end sudah lewat, gunakan waktu sekarang
                    DateTime effectiveShiftEnd = DateTime.Now < shiftEnd ? DateTime.Now : shiftEnd;
                    
                    foreach (var processName in processNames)
                    {
                        var fullName = $"{shift} - {processName}";
                        
                        string query = @"SELECT waktu, data_timer 
                                        FROM centralized_logs_b
                                        WHERE nama_mesin_proses = @ProcessName
                                          AND waktu >= @ShiftStart
                                          AND waktu <= @ShiftEnd
                                        ORDER BY waktu ASC";
                        
                        using (var command = new MySqlCommand(query, connection))
                        {
                            command.Parameters.AddWithValue("@ProcessName", fullName);
                            command.Parameters.AddWithValue("@ShiftStart", shiftStart);
                            command.Parameters.AddWithValue("@ShiftEnd", effectiveShiftEnd);
                            
                            using (var reader = command.ExecuteReader())
                            {
                                DateTime? lastTime = null;
                                int currentEpisodeMax = 0;
                                const int episodeGapSeconds = 3;
                                
                                while (reader.Read())
                                {
                                    var waktu = reader.GetDateTime("waktu");
                                    var dataTimer = reader.GetInt32("data_timer");
                                    
                                    if (lastTime == null)
                                    {
                                        currentEpisodeMax = dataTimer;
                                        lastTime = waktu;
                                        continue;
                                    }
                                    
                                    var diff = (waktu - lastTime.Value).TotalSeconds;
                                    
                                    if (diff <= episodeGapSeconds)
                                    {
                                        if (dataTimer > currentEpisodeMax)
                                            currentEpisodeMax = dataTimer;
                                    }
                                    else
                                    {
                                        totalSeconds += currentEpisodeMax;
                                        currentEpisodeMax = dataTimer;
                                    }
                                    
                                    lastTime = waktu;
                                }
                                
                                if (lastTime != null)
                                {
                                    totalSeconds += currentEpisodeMax;
                                }
                            }
                        }
                    }
                }
            }
            catch
            {
                // Silent fail jika tabel belum ada
            }
            
            return totalSeconds;
        }

        public AutoBellowRecord? GetLatestAutoBellowRecord()
        {
            try
            {
                using var connection = new MySqlConnection(connectionString);
                connection.Open();

                const string sql = @"SELECT id, created_at, model_id, cycle_time,
                                             s1_torque_peak, s1_droop_peak,
                                             s2_torque_peak, s2_droop_peak,
                                             anomaly_score, threshold_limit, judgement
                                      FROM auto_bellow_system
                                      ORDER BY created_at DESC
                                      LIMIT 1";

                var record = connection.QueryFirstOrDefault<AutoBellowRecord>(sql);
                return record;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] GetLatestAutoBellowRecord: {ex.Message}");
                return null;
            }
        }

        // Get latest manual status for Auto Bellow Error Line A
        public ManualStatus? GetLatestManualStatusA()
        {
            try
            {
                using var connection = new MySqlConnection(connectionString);
                connection.Open();
                
                var query = @"
                    SELECT id, process_name, is_manual_mode, manual_started_at, updated_at 
                    FROM machine_manual_status_a 
                    WHERE process_name = 'Auto Bellow Error'
                    ORDER BY updated_at DESC 
                    LIMIT 1";
                
                return connection.QueryFirstOrDefault<ManualStatus>(query);
            }
            catch
            {
                return null;
            }
        }

        // Get latest manual status for Auto Bellow Error Line B
        public ManualStatus? GetLatestManualStatusB()
        {
            try
            {
                using var connection = new MySqlConnection(connectionString);
                connection.Open();
                
                var query = @"
                    SELECT id, process_name, is_manual_mode, manual_started_at, updated_at 
                    FROM machine_manual_status_b 
                    WHERE process_name = 'Auto Bellow Error'
                    ORDER BY updated_at DESC 
                    LIMIT 1";
                
                return connection.QueryFirstOrDefault<ManualStatus>(query);
            }
            catch
            {
                return null;
            }
        }
    }
}