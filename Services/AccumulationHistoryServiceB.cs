using CentralizedDashboard.Models;
using MySql.Data.MySqlClient;

namespace CentralizedDashboard.Services
{
    public class AccumulationHistoryServiceB
    {
        private readonly string _connectionString;

        public AccumulationHistoryServiceB(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection") ?? "";
        }

        /// <summary>
        /// Simpan atau update akumulasi untuk satu mesin/proses Line B
        /// Menggunakan INSERT ... ON DUPLICATE KEY UPDATE untuk insert/update otomatis
        /// </summary>
        public void SaveAccumulation(DateTime tanggal, int shift, string namaMesin, int totalDetik)
        {
            using var connection = new MySqlConnection(_connectionString);
            connection.Open();

            var query = @"
                INSERT INTO accumulation_history_b (tanggal_produksi, shift, nama_mesin_proses, total_akumulasi)
                VALUES (@TanggalProduksi, @Shift, @NamaMesinProses, @TotalAkumulasi)
                ON DUPLICATE KEY UPDATE 
                    total_akumulasi = @TotalAkumulasi, 
                    updated_at = CURRENT_TIMESTAMP;
            ";

            using var command = new MySqlCommand(query, connection);
            command.Parameters.AddWithValue("@TanggalProduksi", tanggal.Date);
            command.Parameters.AddWithValue("@Shift", shift);
            command.Parameters.AddWithValue("@NamaMesinProses", namaMesin);
            command.Parameters.AddWithValue("@TotalAkumulasi", totalDetik);
            command.ExecuteNonQuery();
        }

        /// <summary>
        /// Simpan semua akumulasi sekaligus (batch) untuk satu shift Line B
        /// </summary>
        public void SaveBatchAccumulation(DateTime tanggal, int shift, Dictionary<string, int> accumulations)
        {
            foreach (var item in accumulations)
            {
                SaveAccumulation(tanggal, shift, item.Key, item.Value);
            }
        }

        /// <summary>
        /// Ambil semua akumulasi berdasarkan tanggal dan shift untuk Line B
        /// </summary>
        public List<AccumulationHistory> GetAccumulation(DateTime tanggal, int shift)
        {
            var results = new List<AccumulationHistory>();
            using var connection = new MySqlConnection(_connectionString);
            connection.Open();

            var query = @"
                SELECT id, tanggal_produksi, shift, nama_mesin_proses, total_akumulasi, created_at, updated_at 
                FROM accumulation_history_b 
                WHERE tanggal_produksi = @TanggalProduksi AND shift = @Shift
                ORDER BY nama_mesin_proses
            ";

            using var command = new MySqlCommand(query, connection);
            command.Parameters.AddWithValue("@TanggalProduksi", tanggal.Date);
            command.Parameters.AddWithValue("@Shift", shift);

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                results.Add(new AccumulationHistory
                {
                    Id = reader.GetInt32(0),
                    TanggalProduksi = reader.GetDateTime(1),
                    Shift = reader.GetInt32(2),
                    NamaMesinProses = reader.GetString(3),
                    TotalAkumulasi = reader.GetInt32(4),
                    CreatedAt = reader.GetDateTime(5),
                    UpdatedAt = reader.GetDateTime(6)
                });
            }

            return results;
        }

        /// <summary>
        /// Ambil total akumulasi untuk satu mesin/proses tertentu Line B
        /// </summary>
        public int GetAccumulationForMachine(DateTime tanggal, int shift, string namaMesin)
        {
            using var connection = new MySqlConnection(_connectionString);
            connection.Open();

            var query = @"
                SELECT total_akumulasi 
                FROM accumulation_history_b 
                WHERE tanggal_produksi = @TanggalProduksi 
                  AND shift = @Shift 
                  AND nama_mesin_proses = @NamaMesinProses
            ";

            using var command = new MySqlCommand(query, connection);
            command.Parameters.AddWithValue("@TanggalProduksi", tanggal.Date);
            command.Parameters.AddWithValue("@Shift", shift);
            command.Parameters.AddWithValue("@NamaMesinProses", namaMesin);

            var result = command.ExecuteScalar();
            return result != null ? Convert.ToInt32(result) : 0;
        }

        /// <summary>
        /// Ambil total akumulasi semua mesin untuk satu shift Line B
        /// </summary>
        public int GetTotalAccumulationForShift(DateTime tanggal, int shift)
        {
            using var connection = new MySqlConnection(_connectionString);
            connection.Open();

            var query = @"
                SELECT IFNULL(SUM(total_akumulasi), 0) 
                FROM accumulation_history_b 
                WHERE tanggal_produksi = @TanggalProduksi AND shift = @Shift
            ";

            using var command = new MySqlCommand(query, connection);
            command.Parameters.AddWithValue("@TanggalProduksi", tanggal.Date);
            command.Parameters.AddWithValue("@Shift", shift);

            var result = command.ExecuteScalar();
            return result != null ? Convert.ToInt32(result) : 0;
        }

        /// <summary>
        /// Ambil akumulasi berdasarkan range tanggal untuk Line B
        /// </summary>
        public List<AccumulationHistory> GetAccumulationByDateRange(DateTime startDate, DateTime endDate, int? shift = null)
        {
            var results = new List<AccumulationHistory>();
            using var connection = new MySqlConnection(_connectionString);
            connection.Open();

            var query = @"
                SELECT id, tanggal_produksi, shift, nama_mesin_proses, total_akumulasi, created_at, updated_at 
                FROM accumulation_history_b 
                WHERE tanggal_produksi BETWEEN @StartDate AND @EndDate
            ";

            if (shift.HasValue)
            {
                query += " AND shift = @Shift";
            }

            query += " ORDER BY tanggal_produksi DESC, shift, nama_mesin_proses";

            using var command = new MySqlCommand(query, connection);
            command.Parameters.AddWithValue("@StartDate", startDate.Date);
            command.Parameters.AddWithValue("@EndDate", endDate.Date);
            
            if (shift.HasValue)
            {
                command.Parameters.AddWithValue("@Shift", shift.Value);
            }

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                results.Add(new AccumulationHistory
                {
                    Id = reader.GetInt32(0),
                    TanggalProduksi = reader.GetDateTime(1),
                    Shift = reader.GetInt32(2),
                    NamaMesinProses = reader.GetString(3),
                    TotalAkumulasi = reader.GetInt32(4),
                    CreatedAt = reader.GetDateTime(5),
                    UpdatedAt = reader.GetDateTime(6)
                });
            }

            return results;
        }

        /// <summary>
        /// Hapus data akumulasi Line B (untuk keperluan maintenance)
        /// </summary>
        public void DeleteAccumulation(DateTime tanggal, int shift, string? namaMesin = null)
        {
            using var connection = new MySqlConnection(_connectionString);
            connection.Open();

            var query = "DELETE FROM accumulation_history_b WHERE tanggal_produksi = @TanggalProduksi AND shift = @Shift";
            
            if (!string.IsNullOrEmpty(namaMesin))
            {
                query += " AND nama_mesin_proses = @NamaMesinProses";
            }

            using var command = new MySqlCommand(query, connection);
            command.Parameters.AddWithValue("@TanggalProduksi", tanggal.Date);
            command.Parameters.AddWithValue("@Shift", shift);
            
            if (!string.IsNullOrEmpty(namaMesin))
            {
                command.Parameters.AddWithValue("@NamaMesinProses", namaMesin);
            }

            command.ExecuteNonQuery();
        }
    }
}
