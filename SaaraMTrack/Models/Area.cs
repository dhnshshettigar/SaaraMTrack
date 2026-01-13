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
        public bool IsActive { get; set; }
    }
}