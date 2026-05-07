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
        [Required(ErrorMessage = "Company Address is required")]
        public string CompanyAddress { get; set; }
        [Required]
        public string State { get; set; }
        [RegularExpression("^([0-9]{2}[A-Z]{5}[0-9]{4}[A-Z]{1}[1-9A-Z]{1}Z[0-9A-Z]{1})?$", ErrorMessage = "Invalid GSTIN format.")]
        public string GSTIN { get; set; }
        [Required(ErrorMessage = "Contact Person is required")]
        public string ContactPerson { get; set; }
        [Required(ErrorMessage = "Mobile Number is required")]
        public string MobileNumber { get; set; }
        public string AlternateMobileNumber { get; set; }
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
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