-- ================================================================
-- QUERY CREATE TABLE shift_accumulation_a dan shift_accumulation_b
-- ================================================================
-- Tabel ini menyimpan total akumulasi per shift untuk setiap hari
-- Database: monitoring_centralized
-- ================================================================

-- ================================================================
-- TABLE: shift_accumulation_a (Line A)
-- ================================================================
CREATE TABLE IF NOT EXISTS `shift_accumulation_a` (
    `id` INT NOT NULL AUTO_INCREMENT,
    `date` DATE NOT NULL COMMENT 'Tanggal produksi',
    `shift_number` INT NOT NULL COMMENT 'Nomor shift (1, 2, atau 3)',
    `total_seconds` INT NOT NULL DEFAULT 0 COMMENT 'Total akumulasi semua mesin dalam detik',
    `updated_at` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP COMMENT 'Waktu terakhir diupdate',
    PRIMARY KEY (`id`),
    UNIQUE KEY `unique_date_shift` (`date`, `shift_number`),
    INDEX `idx_date` (`date`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci COMMENT='Total akumulasi per shift untuk Line A';

-- ================================================================
-- TABLE: shift_accumulation_b (Line B)
-- ================================================================
CREATE TABLE IF NOT EXISTS `shift_accumulation_b` (
    `id` INT NOT NULL AUTO_INCREMENT,
    `date` DATE NOT NULL COMMENT 'Tanggal produksi',
    `shift_number` INT NOT NULL COMMENT 'Nomor shift (1, 2, atau 3)',
    `total_seconds` INT NOT NULL DEFAULT 0 COMMENT 'Total akumulasi semua mesin dalam detik',
    `updated_at` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP COMMENT 'Waktu terakhir diupdate',
    PRIMARY KEY (`id`),
    UNIQUE KEY `unique_date_shift` (`date`, `shift_number`),
    INDEX `idx_date` (`date`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci COMMENT='Total akumulasi per shift untuk Line B';

