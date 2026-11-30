-- ================================================================
-- QUERY CREATE TABLE accumulation_history_a dan accumulation_history_b
-- ================================================================
-- Tabel ini menyimpan riwayat akumulasi per mesin/proses untuk setiap shift
-- Database: monitoring_centralized
-- ================================================================

-- ================================================================
-- TABLE: accumulation_history_a (Line A)
-- ================================================================
CREATE TABLE IF NOT EXISTS `accumulation_history_a` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `tanggal_produksi` DATE NOT NULL COMMENT 'Tanggal produksi',
  `shift` INT NOT NULL COMMENT 'Nomor shift (1, 2, atau 3)',
  `nama_mesin_proses` VARCHAR(100) NOT NULL COMMENT 'Nama mesin/proses (contoh: S1 - Turn Machine Error)',
  `total_akumulasi` INT NOT NULL DEFAULT 0 COMMENT 'Total akumulasi dalam detik',
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP COMMENT 'Waktu record dibuat',
  `updated_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP COMMENT 'Waktu record terakhir diupdate',
  PRIMARY KEY (`id`),
  UNIQUE KEY `unique_date_shift_machine` (`tanggal_produksi`, `shift`, `nama_mesin_proses`),
  INDEX `idx_date_shift` (`tanggal_produksi`, `shift`),
  INDEX `idx_machine` (`nama_mesin_proses`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci COMMENT='Riwayat akumulasi per mesin untuk Line A';

-- ================================================================
-- TABLE: accumulation_history_b (Line B)
-- ================================================================
CREATE TABLE IF NOT EXISTS `accumulation_history_b` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `tanggal_produksi` DATE NOT NULL COMMENT 'Tanggal produksi',
  `shift` INT NOT NULL COMMENT 'Nomor shift (1, 2, atau 3)',
  `nama_mesin_proses` VARCHAR(100) NOT NULL COMMENT 'Nama mesin/proses (contoh: S1 - Turn Machine Error)',
  `total_akumulasi` INT NOT NULL DEFAULT 0 COMMENT 'Total akumulasi dalam detik',
  `created_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP COMMENT 'Waktu record dibuat',
  `updated_at` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP COMMENT 'Waktu record terakhir diupdate',
  PRIMARY KEY (`id`),
  UNIQUE KEY `unique_date_shift_machine` (`tanggal_produksi`, `shift`, `nama_mesin_proses`),
  INDEX `idx_date_shift` (`tanggal_produksi`, `shift`),
  INDEX `idx_machine` (`nama_mesin_proses`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci COMMENT='Riwayat akumulasi per mesin untuk Line B';
