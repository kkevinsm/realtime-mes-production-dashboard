using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MySql.Data.MySqlClient;

namespace CentralizedDashboard.Services
{
    /// <summary>
    /// Background service for portfolio/demo mode that keeps monitoring_centralized_v2
    /// populated with fresh, realistic dummy production telemetry using the active shift prefix (S1/S2/S3).
    /// </summary>
    public class DummySimulationBackgroundService : BackgroundService
    {
        private readonly IConfiguration _configuration;
        private readonly ShiftConfigService _shiftConfigService;
        private readonly ILogger<DummySimulationBackgroundService> _logger;
        private readonly Random _random = new();

        // Active simulated error episodes: machine name -> (elapsedSeconds, targetDurationSeconds)
        private readonly Dictionary<string, (int Elapsed, int Duration)> _activeErrorsA = new();
        private readonly Dictionary<string, (int Elapsed, int Duration)> _activeErrorsB = new();
        private int _tickCount = 0;

        private static readonly string[] Machines =
        {
            "Auto Bellow Error",
            "Base to Tub Stop",
            "Turn Machine Error",
            "Flange Screw Stop",
            "Wiring Stop",
            "Half Transfer Error",
            "Visual Instructional Stop",
            "Auto Water Error",
            "I/W Test Error",
            "FA Stop",
            "Washing Perform Test Error",
            "Feed Water Stop",
            "Inspection Room Stop",
            "Dehydration Test Error",
            "Back Cover Stop",
            "Waranty Stop",
            "Transfer Packing Error",
            "Bottom Pad Stop",
            "Packing Stop",
            "Finish Packing Stop",
            "Auto Folding Error",
            "Straping #1 Error",
            "Straping #2 Error",
            "Lifter Error"
        };

        public DummySimulationBackgroundService(
            IConfiguration configuration,
            ShiftConfigService shiftConfigService,
            ILogger<DummySimulationBackgroundService> logger)
        {
            _configuration = configuration;
            _shiftConfigService = shiftConfigService;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var enabled = _configuration.GetValue<bool>("Simulation:Enabled", true);
            if (!enabled)
            {
                _logger.LogInformation("DummySimulationBackgroundService is disabled.");
                return;
            }

            // Heartbeat tick every 3s so Home.razor's 5-second freshness window stays alive during active errors
            const int heartbeatSeconds = 3;
            var counterIntervalSeconds = Math.Max(3, _configuration.GetValue<int>("Simulation:IntervalSeconds", 10));
            var counterEveryTicks = Math.Max(1, counterIntervalSeconds / heartbeatSeconds);

            var connectionString = _configuration.GetConnectionString("DefaultConnection")
                ?? "Server=localhost;Port=3306;Database=monitoring_centralized_v2;User=root;Password=rootpassword;";

            _logger.LogInformation(
                "DummySimulationBackgroundService started (heartbeat: {Heartbeat}s, counter interval: ~{Counter}s).",
                heartbeatSeconds, counterEveryTicks * heartbeatSeconds);

            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);

            // Seed initial active errors so the dashboard looks alive immediately
            EnsureMinimumActiveErrors(_activeErrorsA, 2);
            EnsureMinimumActiveErrors(_activeErrorsB, 2);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await SimulateTickAsync(connectionString, heartbeatSeconds, counterEveryTicks, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning("Simulation tick skipped: {Message}", ex.Message);
                }

                await Task.Delay(TimeSpan.FromSeconds(heartbeatSeconds), stoppingToken);
            }
        }

        private async Task SimulateTickAsync(string connectionString, int stepSeconds, int counterEveryTicks, CancellationToken ct)
        {
            await using var conn = new MySqlConnection(connectionString);
            await conn.OpenAsync(ct);

            var now = DateTime.Now;
            var shiftPrefix = _shiftConfigService.GetCurrentShift(); // "S1", "S2", or "S3"

            // 1. Advance active machine error episodes for Line A and Line B
            await AdvanceLineErrorsAsync(conn, "centralized_logs", _activeErrorsA, shiftPrefix, stepSeconds, now, ct);
            await AdvanceLineErrorsAsync(conn, "centralized_logs_b", _activeErrorsB, shiftPrefix, stepSeconds, now, ct);

            // 2. Update production counters & Auto Bellow telemetry periodically
            if (_tickCount % counterEveryTicks == 0)
            {
                await UpdateCountersAndAutoBellowAsync(conn, now, ct);
            }

            // 3. Periodically prune old simulation rows (> 24h) to keep MySQL fast
            if (_tickCount > 0 && _tickCount % 200 == 0)
            {
                await PruneOldSimulationRowsAsync(conn, ct);
            }

            _tickCount++;
        }

        private async Task AdvanceLineErrorsAsync(
            MySqlConnection conn,
            string tableName,
            Dictionary<string, (int Elapsed, int Duration)> activeErrors,
            string shiftPrefix,
            int stepSeconds,
            DateTime now,
            CancellationToken ct)
        {
            var completed = new List<string>();
            var keys = activeErrors.Keys.ToList();

            foreach (var machine in keys)
            {
                var (elapsed, duration) = activeErrors[machine];
                var nextElapsed = elapsed + stepSeconds;
                var fullName = $"{shiftPrefix} - {machine}";

                if (nextElapsed >= duration)
                {
                    // Resolve error back to 0
                    await InsertMachineLogAsync(conn, tableName, fullName, 0, now, ct);
                    completed.Add(machine);
                }
                else
                {
                    activeErrors[machine] = (nextElapsed, duration);
                    await InsertMachineLogAsync(conn, tableName, fullName, nextElapsed, now, ct);
                }
            }

            foreach (var machine in completed)
            {
                activeErrors.Remove(machine);
            }

            // Keep 1-3 realistic active errors running per line
            int desiredCount = _random.Next(1, 4);
            if (activeErrors.Count < desiredCount)
            {
                EnsureMinimumActiveErrors(activeErrors, desiredCount);
            }
        }

        private void EnsureMinimumActiveErrors(Dictionary<string, (int Elapsed, int Duration)> activeErrors, int targetCount)
        {
            int guard = 0;
            while (activeErrors.Count < targetCount && guard < 20)
            {
                guard++;
                var candidate = Machines[_random.Next(Machines.Length)];
                if (!activeErrors.ContainsKey(candidate))
                {
                    // Realistic error episode between 18 and 48 seconds
                    activeErrors[candidate] = (0, _random.Next(18, 49));
                }
            }
        }

        private async Task UpdateCountersAndAutoBellowAsync(MySqlConnection conn, DateTime now, CancellationToken ct)
        {
            int counterA = await GetLatestIntAsync(conn, "SELECT counter FROM counter_output_a ORDER BY date_time DESC LIMIT 1", 412, ct);
            int counterB = await GetLatestIntAsync(conn, "SELECT counter FROM counter_output_b ORDER BY date_time DESC LIMIT 1", 389, ct);
            int targetA = await GetLatestIntAsync(conn, "SELECT target FROM target_plan_a ORDER BY date_time DESC LIMIT 1", 500, ct);
            int targetB = await GetLatestIntAsync(conn, "SELECT target FROM target_plan_b ORDER BY date_time DESC LIMIT 1", 480, ct);

            counterA = counterA >= targetA + 40 ? 120 : counterA + _random.Next(1, 4);
            counterB = counterB >= targetB + 40 ? 115 : counterB + _random.Next(1, 4);

            await ExecuteAsync(conn, "INSERT INTO counter_output_a (counter, date_time) VALUES (@val, @dt)", counterA, now, ct);
            await ExecuteAsync(conn, "INSERT INTO counter_output_b (counter, date_time) VALUES (@val, @dt)", counterB, now, ct);
            await ExecuteAsync(conn, "INSERT INTO difference_a (difference, date_time) VALUES (@val, @dt)", counterA - targetA, now, ct);
            await ExecuteAsync(conn, "INSERT INTO difference_b (difference, date_time) VALUES (@val, @dt)", counterB - targetB, now, ct);

            await ExecuteAsync(conn,
                "INSERT INTO target_plan_a (target, date_time) SELECT @val, @dt FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM target_plan_a WHERE DATE(date_time) = CURDATE())",
                targetA, now, ct);
            await ExecuteAsync(conn,
                "INSERT INTO target_plan_b (target, date_time) SELECT @val, @dt FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM target_plan_b WHERE DATE(date_time) = CURDATE())",
                targetB, now, ct);

            float cycleTime = (float)Math.Round(11.5 + _random.NextDouble() * 3.0, 2);
            double s1Torque = Math.Round(42.0 + _random.NextDouble() * 14.0, 2);
            double s1Droop = Math.Round(1.2 + _random.NextDouble() * 0.9, 2);
            double s2Torque = Math.Round(40.0 + _random.NextDouble() * 14.0, 2);
            double s2Droop = Math.Round(1.1 + _random.NextDouble() * 0.9, 2);
            float threshold = 0.75f;
            float anomaly = (float)Math.Round(0.18 + _random.NextDouble() * 0.65, 3);
            string judgement = anomaly >= threshold ? "NG" : "OK";

            const string autoBellowSql = @"
                INSERT INTO auto_bellow_system
                    (created_at, model_id, cycle_time, s1_torque_peak, s1_droop_peak, s2_torque_peak, s2_droop_peak, anomaly_score, threshold_limit, judgement)
                VALUES
                    (@dt, @modelId, @cycleTime, @s1T, @s1D, @s2T, @s2D, @anomaly, @threshold, @judgement)";

            await using var abCmd = new MySqlCommand(autoBellowSql, conn);
            abCmd.Parameters.AddWithValue("@dt", now);
            abCmd.Parameters.AddWithValue("@modelId", _random.Next(1, 4));
            abCmd.Parameters.AddWithValue("@cycleTime", cycleTime);
            abCmd.Parameters.AddWithValue("@s1T", s1Torque);
            abCmd.Parameters.AddWithValue("@s1D", s1Droop);
            abCmd.Parameters.AddWithValue("@s2T", s2Torque);
            abCmd.Parameters.AddWithValue("@s2D", s2Droop);
            abCmd.Parameters.AddWithValue("@anomaly", anomaly);
            abCmd.Parameters.AddWithValue("@threshold", threshold);
            abCmd.Parameters.AddWithValue("@judgement", judgement);
            await abCmd.ExecuteNonQueryAsync(ct);
        }

        private static async Task PruneOldSimulationRowsAsync(MySqlConnection conn, CancellationToken ct)
        {
            const string pruneSql = @"
                DELETE FROM centralized_logs WHERE waktu < DATE_SUB(NOW(), INTERVAL 24 HOUR);
                DELETE FROM centralized_logs_b WHERE waktu < DATE_SUB(NOW(), INTERVAL 24 HOUR);
                DELETE FROM counter_output_a WHERE date_time < DATE_SUB(NOW(), INTERVAL 24 HOUR);
                DELETE FROM counter_output_b WHERE date_time < DATE_SUB(NOW(), INTERVAL 24 HOUR);
                DELETE FROM difference_a WHERE date_time < DATE_SUB(NOW(), INTERVAL 24 HOUR);
                DELETE FROM difference_b WHERE date_time < DATE_SUB(NOW(), INTERVAL 24 HOUR);
                DELETE FROM auto_bellow_system WHERE created_at < DATE_SUB(NOW(), INTERVAL 24 HOUR);";

            await using var cmd = new MySqlCommand(pruneSql, conn);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        private static async Task<int> GetLatestIntAsync(MySqlConnection conn, string sql, int fallback, CancellationToken ct)
        {
            await using var cmd = new MySqlCommand(sql, conn);
            var result = await cmd.ExecuteScalarAsync(ct);
            return result != null && result != DBNull.Value ? Convert.ToInt32(result) : fallback;
        }

        private static async Task ExecuteAsync(MySqlConnection conn, string sql, int val, DateTime dt, CancellationToken ct)
        {
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@val", val);
            cmd.Parameters.AddWithValue("@dt", dt);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        private static async Task InsertMachineLogAsync(MySqlConnection conn, string table, string machine, int timer, DateTime dt, CancellationToken ct)
        {
            var sql = $"INSERT INTO `{table}` (nama_mesin_proses, data_timer, waktu) VALUES (@machine, @timer, @dt)";
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@machine", machine);
            cmd.Parameters.AddWithValue("@timer", timer);
            cmd.Parameters.AddWithValue("@dt", dt);
            await cmd.ExecuteNonQueryAsync(ct);
        }
    }
}
