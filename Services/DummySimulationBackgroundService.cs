using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MySql.Data.MySqlClient;

namespace CentralizedDashboard.Services
{
    /// <summary>
    /// Background service for portfolio/demo mode that keeps monitoring_centralized_v2
    /// populated with fresh, realistic dummy production telemetry.
    /// </summary>
    public class DummySimulationBackgroundService : BackgroundService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<DummySimulationBackgroundService> _logger;
        private readonly Random _random = new();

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
            ILogger<DummySimulationBackgroundService> logger)
        {
            _configuration = configuration;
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

            var intervalSeconds = Math.Max(3, _configuration.GetValue<int>("Simulation:IntervalSeconds", 10));
            var connectionString = _configuration.GetConnectionString("DefaultConnection")
                ?? "Server=localhost;Port=3306;Database=monitoring_centralized_v2;User=root;Password=rootpassword;";

            _logger.LogInformation("DummySimulationBackgroundService started (interval: {Interval}s).", intervalSeconds);

            // Wait briefly for DB readiness on container startup
            await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await SimulateTickAsync(connectionString, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning("Simulation tick skipped: {Message}", ex.Message);
                }

                await Task.Delay(TimeSpan.FromSeconds(intervalSeconds), stoppingToken);
            }
        }

        private async Task SimulateTickAsync(string connectionString, CancellationToken ct)
        {
            await using var conn = new MySqlConnection(connectionString);
            await conn.OpenAsync(ct);

            var now = DateTime.Now;

            // 1. Update Line A & Line B counters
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

            // Ensure target_plan has a row for today
            await ExecuteAsync(conn,
                "INSERT INTO target_plan_a (target, date_time) SELECT @val, @dt FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM target_plan_a WHERE DATE(date_time) = CURDATE())",
                targetA, now, ct);
            await ExecuteAsync(conn,
                "INSERT INTO target_plan_b (target, date_time) SELECT @val, @dt FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM target_plan_b WHERE DATE(date_time) = CURDATE())",
                targetB, now, ct);

            // 2. Simulate 1 random machine log on Line A and 1 on Line B
            var machineA = Machines[_random.Next(Machines.Length)];
            var machineB = Machines[_random.Next(Machines.Length)];
            int timerA = _random.Next(100) < 25 ? _random.Next(15, 95) : 0;
            int timerB = _random.Next(100) < 25 ? _random.Next(15, 95) : 0;

            await InsertMachineLogAsync(conn, "centralized_logs", machineA, timerA, now, ct);
            await InsertMachineLogAsync(conn, "centralized_logs_b", machineB, timerB, now, ct);

            // 3. Simulate Auto Bellow System telemetry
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
