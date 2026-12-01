using System.Collections.Generic;

namespace CentralizedDashboard.Models
{
    public class DashboardSnapshot
    {
        public List<ErrorLog> LogsLineA { get; set; } = new();
        public List<ErrorLog> LogsLineB { get; set; } = new();
        public ModelName? ModelName { get; set; }
        public CounterOutput? CounterLineA { get; set; }
        public CounterOutput? CounterLineB { get; set; }
        public Difference? DifferenceLineA { get; set; }
        public Difference? DifferenceLineB { get; set; }
        public TargetPlan? TargetPlanLineA { get; set; }
        public TargetPlan? TargetPlanLineB { get; set; }
        public ManualStatus? ManualStatusLineA { get; set; }
        public ManualStatus? ManualStatusLineB { get; set; }
    }
}
