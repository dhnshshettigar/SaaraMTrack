using System;

namespace SaaraMTrack.Models
{
    public class ActivityReport
    {
        public string UserName { get; set; }
        public string GroupName { get; set; }
        public string AreaName { get; set; }
        public string LeadName { get; set; }
        public DateTime ActivityDate { get; set; }
        public DateTime? NextActionDate { get; set; }
        public string NextAction { get; set; }
        public DateTime CreatedDate { get; set; }
        public string OtherUsers { get; set; }
        public string LeadStatus { get; set; }
        public string Remarks { get; set; }
    }
}
