namespace CentralizedDashboard.Models
{
    public class AutoBellowRecord
    {
        public int id { get; set; }
        public DateTime created_at { get; set; }
        public int model_id { get; set; }
        public float cycle_time { get; set; }
        public double s1_torque_peak { get; set; }
        public double s1_droop_peak { get; set; }
        public double s2_torque_peak { get; set; }
        public double s2_droop_peak { get; set; }
        public float anomaly_score { get; set; }
        public float threshold_limit { get; set; }
        public string judgement { get; set; } = string.Empty;
    }
}