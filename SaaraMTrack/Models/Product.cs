using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace SaaraMTrack.Models
{
    public class Product
    {
        public int ProductId { get; set; }

        [Required]
        public int ProductFamilyId { get; set; }

        [Required]
        public string ProductName { get; set; }

        public string Description { get; set; }

        [Required]
        public decimal DealerPriceBt { get; set; }

        [Required]
        public decimal EndUserPriceBt { get; set; }

        [Required]
        public decimal BoxPriceBt { get; set; }

        public bool IsActive { get; set; }

        // Display-only
        public string ProductFamilyName { get; set; }
    }
}