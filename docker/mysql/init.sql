-- ================================================================
-- Database Initialization & Dummy Data for Portfolio Simulation
-- Database: monitoring_centralized_v2
-- ================================================================

CREATE DATABASE IF NOT EXISTS `monitoring_centralized_v2`
  CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;

USE `monitoring_centralized_v2`;

-- 1. shift_configuration (includes is_overtime column)
CREATE TABLE IF NOT EXISTS `shift_configuration` (
    `id` INT AUTO_INCREMENT PRIMARY KEY,
    `shift_name` VARCHAR(50) NOT NULL UNIQUE,
    `start_time` TIME NOT NULL,
    `end_time` TIME NOT NULL,
    `is_overtime` TINYINT(1) NOT NULL DEFAULT 0,
    `updated_at` DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    INDEX `idx_shift_name` (`shift_name`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

INSERT INTO `shift_configuration` (`shift_name`, `start_time`, `end_time`, `is_overtime`, `updated_at`)
VALUES
    ('Shift 1', '07:56:00', '17:00:00', 0, NOW()),
    ('Shift 2', '17:01:00', '00:25:00', 0, NOW()),
    ('Shift 3', '00:26:00', '07:55:00', 0, NOW()),
    ('Shift 1 (Overtime)', '08:00:00', '15:40:00', 1, NOW()),
    ('Shift 2 (Overtime)', '15:41:00', '23:10:00', 1, NOW()),
    ('Shift 3 (Overtime)', '23:11:00', '07:59:00', 1, NOW())
ON DUPLICATE KEY UPDATE
    `start_time` = VALUES(`start_time`),
    `end_time` = VALUES(`end_time`),
    `is_overtime` = VALUES(`is_overtime`),
    `updated_at` = NOW();

-- 2. centralized_logs (Line A) & centralized_logs_b (Line B)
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

INSERT INTO `centralized_logs` (`nama_mesin_proses`, `data_timer`, `waktu`) VALUES
('Auto Bellow Error', 0, NOW()),
('Base to Tub Stop', 0, NOW()),
('Turn Machine Error', 45, DATE_SUB(NOW(), INTERVAL 2 MINUTE)),
('Flange Screw Stop', 0, NOW()),
('Wiring Stop', 0, NOW()),
('Half Transfer Error', 28, DATE_SUB(NOW(), INTERVAL 4 MINUTE)),
('Visual Instructional Stop', 0, NOW()),
('Auto Water Error', 0, NOW()),
('I/W Test Error', 0, NOW()),
('FA Stop', 0, NOW()),
('Washing Perform Test Error', 35, DATE_SUB(NOW(), INTERVAL 6 MINUTE)),
('Feed Water Stop', 0, NOW()),
('Inspection Room Stop', 0, NOW()),
('Dehydration Test Error', 0, NOW()),
('Back Cover Stop', 0, NOW()),
('Waranty Stop', 0, NOW()),
('Transfer Packing Error', 0, NOW()),
('Bottom Pad Stop', 0, NOW()),
('Packing Stop', 0, NOW()),
('Finish Packing Stop', 0, NOW()),
('Auto Folding Error', 0, NOW()),
('Straping #1 Error', 0, NOW()),
('Straping #2 Error', 0, NOW()),
('Lifter Error', 0, NOW());

INSERT INTO `centralized_logs_b` (`nama_mesin_proses`, `data_timer`, `waktu`) VALUES
('Auto Bellow Error', 0, NOW()),
('Base to Tub Stop', 0, NOW()),
('Turn Machine Error', 0, NOW()),
('Flange Screw Stop', 22, DATE_SUB(NOW(), INTERVAL 3 MINUTE)),
('Wiring Stop', 0, NOW()),
('Half Transfer Error', 0, NOW()),
('Visual Instructional Stop', 0, NOW()),
('Auto Water Error', 52, DATE_SUB(NOW(), INTERVAL 5 MINUTE)),
('I/W Test Error', 0, NOW()),
('FA Stop', 0, NOW()),
('Washing Perform Test Error', 0, NOW()),
('Feed Water Stop', 0, NOW()),
('Inspection Room Stop', 0, NOW()),
('Dehydration Test Error', 0, NOW()),
('Back Cover Stop', 0, NOW()),
('Waranty Stop', 0, NOW()),
('Transfer Packing Error', 0, NOW()),
('Bottom Pad Stop', 0, NOW()),
('Packing Stop', 0, NOW()),
('Finish Packing Stop', 0, NOW()),
('Auto Folding Error', 0, NOW()),
('Straping #1 Error', 0, NOW()),
('Straping #2 Error', 0, NOW()),
('Lifter Error', 0, NOW());

-- 3. model_name_a & model_name_b
CREATE TABLE IF NOT EXISTS `model_name_a` (
    `id` INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    `model_a` VARCHAR(100) NOT NULL,
    `updated_at` DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `model_name_b` (
    `id` INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    `model_b` VARCHAR(100) NOT NULL,
    `updated_at` DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

INSERT INTO `model_name_a` (`model_a`) VALUES ('ES-T95CR (SIM)');
INSERT INTO `model_name_b` (`model_b`) VALUES ('ES-T85CR (SIM)');

-- 4. counter_output_a/b, target_plan_a/b, difference_a/b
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

INSERT INTO `counter_output_a` (`counter`, `date_time`) VALUES (412, NOW());
INSERT INTO `counter_output_b` (`counter`, `date_time`) VALUES (389, NOW());
INSERT INTO `target_plan_a` (`target`, `date_time`) VALUES (500, NOW());
INSERT INTO `target_plan_b` (`target`, `date_time`) VALUES (480, NOW());
INSERT INTO `difference_a` (`difference`, `date_time`) VALUES (-88, NOW());
INSERT INTO `difference_b` (`difference`, `date_time`) VALUES (-91, NOW());

-- 5. auto_bellow_system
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

INSERT INTO `auto_bellow_system`
    (`created_at`, `model_id`, `cycle_time`, `s1_torque_peak`, `s1_droop_peak`, `s2_torque_peak`, `s2_droop_peak`, `anomaly_score`, `threshold_limit`, `judgement`)
VALUES
    (NOW(), 1, 12.4, 48.2, 1.52, 46.9, 1.41, 0.31, 0.75, 'OK');

-- 6. machine_manual_status_a & machine_manual_status_b
CREATE TABLE IF NOT EXISTS `machine_manual_status_a` (
    `id` INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    `process_name` VARCHAR(100) NOT NULL,
    `is_manual_mode` INT NOT NULL DEFAULT 0,
    `manual_started_at` DATETIME NULL,
    `updated_at` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `machine_manual_status_b` (
    `id` INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    `process_name` VARCHAR(100) NOT NULL,
    `is_manual_mode` INT NOT NULL DEFAULT 0,
    `manual_started_at` DATETIME NULL,
    `updated_at` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

INSERT INTO `machine_manual_status_a` (`process_name`, `is_manual_mode`, `manual_started_at`, `updated_at`)
VALUES ('Auto Bellow Error', 0, NULL, NOW());

INSERT INTO `machine_manual_status_b` (`process_name`, `is_manual_mode`, `manual_started_at`, `updated_at`)
VALUES ('Auto Bellow Error', 0, NULL, NOW());

-- 7. shift_accumulation_a & shift_accumulation_b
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

-- 8. accumulation_history_a & accumulation_history_b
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
