using System;
using System.Collections.Generic;

namespace SaaraMTrack.Models
{
    public class DashboardViewModel
    {
        public int TotalLeads { get; set; }
        public int TotalActivities { get; set; }
        public int TotalTransactions { get; set; }

        public decimal TotalPaid { get; set; }
        public decimal TotalOutstanding { get; set; }

        public List<RecentLeadViewModel> RecentLeads { get; set; }
        public List<LeadStatusSummary> LeadStatusSummary { get; set; }
        public List<MonthlyPaymentSummary> MonthlyPayments { get; set; }
        public List<RecentNextActivityViewModel> RecentNextActivities { get; set; }
    }

    public class RecentLeadViewModel
    {
        public int LeadId { get; set; }
        public string LeadName { get; set; }
        public string AreaName { get; set; }
        public string LeadStatus { get; set; }
    }

    public class RecentNextActivityViewModel
    {
        public int ActivityId { get; set; }
        public int LeadId { get; set; }
        public string LeadName { get; set; }
        public string NextAction { get; set; }
        public DateTime NextActionDate { get; set; }
        public string LeadStatus { get; set; }
        public string CreatedByName { get; set; }
    }

    public class LeadStatusSummary
    {
        public string Status { get; set; }
        public int Count { get; set; }
        public string Color { get; set; }
    }

    public class MonthlyPaymentSummary
    {
        public string MonthLabel { get; set; }
        public decimal Paid { get; set; }
        public decimal Outstanding { get; set; }
        public decimal TotalPayable { get; set; }
    }
}
