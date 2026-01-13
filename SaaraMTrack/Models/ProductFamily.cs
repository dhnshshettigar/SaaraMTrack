using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace SaaraMTrack.Models
{
    public class ProductFamily
    {
        public int ProductFamilyId { get; set; }
        [Required]
        public string ProductFamilyName { get; set; }
        public bool IsActive { get; set; }
    }
}