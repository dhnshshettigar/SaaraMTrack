using System;

namespace SaaraMTrack.Models
{
    public class LeadPricing
    {
        public int LeadPricingId { get; set; }
        public int LeadId { get; set; }
        public int ProductId { get; set; }
        public decimal BasePrice { get; set; }
        public decimal DiscountPercent { get; set; }
        public decimal CgstAmount { get; set; }
        public decimal SgstAmount { get; set; }
        public decimal IgstAmount { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal TotalPayable { get; set; }
        public decimal GstRate { get; set; }
        public string SacCode { get; set; }
        public string TaxMode { get; set; }
        public DateTime LockedOn { get; set; }
    }
}
