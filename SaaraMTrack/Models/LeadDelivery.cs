using System;

namespace SaaraMTrack.Models
{
    public class LeadDelivery
    {
        public int LeadDeliveryId { get; set; }
        public int LeadId { get; set; }
        public int ProductId { get; set; }
        public string SerialNumber { get; set; }
        public DateTime GeneratedOn { get; set; }
    }
}
