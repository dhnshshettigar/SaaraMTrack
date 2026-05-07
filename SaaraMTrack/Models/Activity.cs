using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace SaaraMTrack.Models
{
    public class Activity
    {
        public int ActivityId { get; set; }
        [Required]
        public int LeadId { get; set; }
        [Required]
        public DateTime ActivityDate { get; set; }
        public string Details { get; set; }
        public string NextAction { get; set; }
        public DateTime? NextActionDate { get; set; }
        [Required]
        public string LeadStatus { get; set; }
        public int CreatedBy { get; set; }
        public DateTime CreatedDate { get; set; }
        public bool IsActive { get; set; }
        public string Images { get; set; }
        /* UI / Display helpers */
        public string LeadName { get; set; }
        public string CreatedByName { get; set; }
        /* Other users involved */
        public List<int> OtherUserIds { get; set; }
        public HttpPostedFileBase[] ImageFiles { get; set; }
    }
}