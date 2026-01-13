using System;
using System.Collections.Generic;

namespace SaaraMTrack.Models
{
    public class DashboardViewModel
    {
        public int TotalLeads { get; set; }
        public int TotalActivities { get; set; }
        public int TotalTransactions { get; set; }

        public List<RecentLeadViewModel> RecentLeads { get; set; }
    }

    public class RecentLeadViewModel
    {
        public int LeadId { get; set; }
        public string LeadName { get; set; }
        public string AreaName { get; set; }
        public string LeadStatus { get; set; }
    }
}
