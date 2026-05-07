using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace SaaraMTrack.Models
{
    public class Area
    {
        public int AreaId { get; set; }
        [Required]
        public string AreaName { get; set; }
        [Required]
        [RegularExpression("^[0-9]{6}$", ErrorMessage = "Pin code must be 6 digits.")]
        public string PinCode { get; set; }
        public bool IsActive { get; set; }
    }
}