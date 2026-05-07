using System;
using System.Collections.Generic;

namespace SaaraMTrack.Models
{
    public class ActivityReportViewModel
    {
        public List<ActivityReport> Reports { get; set; }

        public int CurrentPage { get; set; }
        public int PageSize { get; set; }
        public int TotalRecords { get; set; }

        public int TotalPages => (int)Math.Ceiling((double)TotalRecords / PageSize);

        public int? AreaId { get; set; }
        public int? UserId { get; set; }
        public int? GroupId { get; set; }
        public string LeadStatus { get; set; }
        public DateTime? TranDateFrom { get; set; }
        public DateTime? TranDateTo { get; set; }
        public DateTime? NextActionDateFrom { get; set; }
        public DateTime? NextActionDateTo { get; set; }
        public string LeadName { get; set; }
    }
}
