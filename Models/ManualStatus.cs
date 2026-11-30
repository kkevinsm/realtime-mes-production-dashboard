namespace CentralizedDashboard.Models;

public class ManualStatus
{
    public int id { get; set; }
    public string process_name { get; set; } = string.Empty;
    public int is_manual_mode { get; set; }
    public DateTime? manual_started_at { get; set; }
    public DateTime updated_at { get; set; }
}