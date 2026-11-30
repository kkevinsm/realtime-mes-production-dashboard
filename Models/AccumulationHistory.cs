namespace CentralizedDashboard.Models
{
    public class AccumulationHistory
    {
        public int Id { get; set; }
        public DateTime TanggalProduksi { get; set; }
        public int Shift { get; set; }
        public string NamaMesinProses { get; set; } = "";
        public int TotalAkumulasi { get; set; } // dalam detik
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
