using Microsoft.Extensions.Configuration;
using MySql.Data.MySqlClient;

namespace CentralizedDashboard.Services
{
    /// <summary>
    /// Ensures all required tables and initial dummy records exist on startup.
    /// Useful for cloud deployments (e.g. Railway) where MySQL starts empty.
    /// </summary>
    public static class DatabaseInitializer
    {
        public static void EnsureInitialized(IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return;
            }

            try
            {
                using var conn = new MySqlConnection(connectionString);
                conn.Open();

                using var cmd = new MySqlCommand(InitSql, conn);
                cmd.CommandTimeout = 30;
                cmd.ExecuteNonQuery();

                Console.WriteLine("✅ Database schema & initial dummy data verified.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ DatabaseInitializer skipped: {ex.Message}");
            }
        }

        private const string InitSql = @"
CREATE TABLE IF NOT EXISTS `shift_configuration` (
    `id` INT AUTO_INCREMENT PRIMARY KEY,
    `shift_name` VARCHAR(50) NOT NULL UNIQUE,
    `start_time` TIME NOT NULL,
    `end_time` TIME NOT NULL,
    `is_overtime` TINYINT(1) NOT NULL DEFAULT 0,
    `updated_at` DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    INDEX `idx_shift_name` (`shift_name`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

INSERT IGNORE INTO `shift_configuration` (`shift_name`, `start_time`, `end_time`, `is_overtime`, `updated_at`)
VALUES
    ('Shift 1', '07:56:00', '17:00:00', 0, NOW()),
    ('Shift 2', '17:01:00', '00:25:00', 0, NOW()),
    ('Shift 3', '00:26:00', '07:55:00', 0, NOW()),
    ('Shift 1 (Overtime)', '08:00:00', '15:40:00', 1, NOW()),
    ('Shift 2 (Overtime)', '15:41:00', '23:10:00', 1, NOW()),
    ('Shift 3 (Overtime)', '23:11:00', '07:59:00', 1, NOW());

CREATE TABLE IF NOT EXISTS `centralized_logs` (
    `id` INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    `nama_mesin_proses` VARCHAR(100) NOT NULL,
    `data_timer` INT NOT NULL DEFAULT 0,
    `waktu` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    INDEX `idx_mesin_waktu` (`nama_mesin_proses`, `waktu`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `centralized_logs_b` (
    `id` INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    `nama_mesin_proses` VARCHAR(100) NOT NULL,
    `data_timer` INT NOT NULL DEFAULT 0,
    `waktu` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    INDEX `idx_mesin_waktu_b` (`nama_mesin_proses`, `waktu`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `model_name_a` (
    `id` INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    `model_a` VARCHAR(100) NOT NULL,
    `updated_at` DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

INSERT INTO `model_name_a` (`model_a`)
SELECT 'ES-T95CR (SIM)' FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `model_name_a`);

CREATE TABLE IF NOT EXISTS `model_name_b` (
    `id` INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    `model_b` VARCHAR(100) NOT NULL,
    `updated_at` DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

INSERT INTO `model_name_b` (`model_b`)
SELECT 'ES-T85CR (SIM)' FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `model_name_b`);

CREATE TABLE IF NOT EXISTS `counter_output_a` (
    `id` INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    `counter` INT NOT NULL,
    `date_time` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `counter_output_b` (
    `id` INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    `counter` INT NOT NULL,
    `date_time` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `target_plan_a` (
    `id` INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    `target` INT NOT NULL,
    `date_time` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `target_plan_b` (
    `id` INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    `target` INT NOT NULL,
    `date_time` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `difference_a` (
    `id` INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    `difference` INT NOT NULL,
    `date_time` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `difference_b` (
    `id` INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    `difference` INT NOT NULL,
    `date_time` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `auto_bellow_system` (
    `id` INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    `created_at` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `model_id` INT NOT NULL DEFAULT 1,
    `cycle_time` FLOAT NOT NULL DEFAULT 12.5,
    `s1_torque_peak` DOUBLE NOT NULL DEFAULT 48.2,
    `s1_droop_peak` DOUBLE NOT NULL DEFAULT 1.5,
    `s2_torque_peak` DOUBLE NOT NULL DEFAULT 46.8,
    `s2_droop_peak` DOUBLE NOT NULL DEFAULT 1.4,
    `anomaly_score` FLOAT NOT NULL DEFAULT 0.32,
    `threshold_limit` FLOAT NOT NULL DEFAULT 0.75,
    `judgement` VARCHAR(20) NOT NULL DEFAULT 'OK'
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `machine_manual_status_a` (
    `id` INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    `process_name` VARCHAR(100) NOT NULL,
    `is_manual_mode` INT NOT NULL DEFAULT 0,
    `manual_started_at` DATETIME NULL,
    `updated_at` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

INSERT INTO `machine_manual_status_a` (`process_name`, `is_manual_mode`, `manual_started_at`, `updated_at`)
SELECT 'Auto Bellow Error', 0, NULL, NOW() FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `machine_manual_status_a`);

CREATE TABLE IF NOT EXISTS `machine_manual_status_b` (
    `id` INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    `process_name` VARCHAR(100) NOT NULL,
    `is_manual_mode` INT NOT NULL DEFAULT 0,
    `manual_started_at` DATETIME NULL,
    `updated_at` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

INSERT INTO `machine_manual_status_b` (`process_name`, `is_manual_mode`, `manual_started_at`, `updated_at`)
SELECT 'Auto Bellow Error', 0, NULL, NOW() FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `machine_manual_status_b`);

CREATE TABLE IF NOT EXISTS `shift_accumulation_a` (
    `id` INT NOT NULL AUTO_INCREMENT,
    `date` DATE NOT NULL,
    `shift_number` INT NOT NULL,
    `total_seconds` INT NOT NULL DEFAULT 0,
    `updated_at` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    PRIMARY KEY (`id`),
    UNIQUE KEY `unique_date_shift` (`date`, `shift_number`),
    INDEX `idx_date` (`date`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `shift_accumulation_b` (
    `id` INT NOT NULL AUTO_INCREMENT,
    `date` DATE NOT NULL,
    `shift_number` INT NOT NULL,
    `total_seconds` INT NOT NULL DEFAULT 0,
    `updated_at` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    PRIMARY KEY (`id`),
    UNIQUE KEY `unique_date_shift` (`date`, `shift_number`),
    INDEX `idx_date` (`date`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `accumulation_history_a` (
    `id` INT NOT NULL AUTO_INCREMENT,
    `tanggal_produksi` DATE NOT NULL,
    `shift` INT NOT NULL,
    `nama_mesin_proses` VARCHAR(100) NOT NULL,
    `total_akumulasi` INT NOT NULL DEFAULT 0,
    `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `updated_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    PRIMARY KEY (`id`),
    UNIQUE KEY `unique_date_shift_machine` (`tanggal_produksi`, `shift`, `nama_mesin_proses`),
    INDEX `idx_date_shift` (`tanggal_produksi`, `shift`),
    INDEX `idx_machine` (`nama_mesin_proses`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `accumulation_history_b` (
    `id` INT NOT NULL AUTO_INCREMENT,
    `tanggal_produksi` DATE NOT NULL,
    `shift` INT NOT NULL,
    `nama_mesin_proses` VARCHAR(100) NOT NULL,
    `total_akumulasi` INT NOT NULL DEFAULT 0,
    `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `updated_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    PRIMARY KEY (`id`),
    UNIQUE KEY `unique_date_shift_machine` (`tanggal_produksi`, `shift`, `nama_mesin_proses`),
    INDEX `idx_date_shift` (`tanggal_produksi`, `shift`),
    INDEX `idx_machine` (`nama_mesin_proses`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
";
    }
}
