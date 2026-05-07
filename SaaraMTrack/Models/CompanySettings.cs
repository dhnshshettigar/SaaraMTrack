using System;
using System.ComponentModel.DataAnnotations;

namespace SaaraMTrack.Models
{
    public class CompanySettings
    {
        public int CompanySettingsId { get; set; }
        [Required]
        public string CompanyName { get; set; }
        [Required]
        public string GSTIN { get; set; }
        [Required]
        public string State { get; set; }
        public string Address { get; set; }
        
        [EmailAddress(ErrorMessage = "Invalid Email Address")]
        public string ContactEmail { get; set; }

        [Phone(ErrorMessage = "Invalid Phone Number")]
        public string PhoneNumber { get; set; }

        public DateTime UpdatedAt { get; set; }
    }
}
