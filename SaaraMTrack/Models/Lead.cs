using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace SaaraMTrack.Models
{
    public class Lead
    {
        public int LeadId { get; set; }
        [Required]
        public string LeadName { get; set; }
        [Required]
        public int AreaId { get; set; }
        [Required]
        public int ProductId { get; set; }
        [Required]
        public DateTime StartDate { get; set; }
        public string Business { get; set; }
        [Required]
        public string CompanyName { get; set; }
        public string CompanyAddress { get; set; }
        public string ContactDetails { get; set; }
        public string ContactPerson { get; set; }
        public string MobileNumber { get; set; }
        public string EmailId { get; set; }
        public int CreatedBy { get; set; }
        public DateTime CreatedDate { get; set; }
        public bool IsActive { get; set; }
        /* Display-only fields */
        public string AreaName { get; set; }
        public string ProductName { get; set; }
        public string CurrentStatus { get; set; }
        public DateTime? LastActivityDate { get; set; }

    }
}