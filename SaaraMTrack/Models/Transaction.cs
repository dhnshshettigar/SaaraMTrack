using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace SaaraMTrack.Models
{
    public class Transaction
    {
        public int TransactionId { get; set; }

        [Required]
        public int LeadId { get; set; }

        [Required]
        public int ProductId { get; set; }

        [Display(Name = "Invoice Number")]
        public string InvoiceNumber { get; set; }

        [Required]
        [Display(Name = "Transaction Date")]
        public DateTime TransactionDate { get; set; }

        [Display(Name = "Product Price")]
        public decimal ProductPrice { get; set; }

        [Display(Name = "Tax Amount")]
        public decimal TaxAmount { get; set; }

        [Display(Name = "CGST Amount")]
        public decimal CgstAmount { get; set; }

        [Display(Name = "SGST Amount")]
        public decimal SgstAmount { get; set; }

        [Display(Name = "IGST Amount")]
        public decimal IgstAmount { get; set; }

        [Display(Name = "GST Rate")]
        public decimal GstRate { get; set; }

        [Display(Name = "SAC Code")]
        public string SacCode { get; set; }

        [Display(Name = "Document Type")]
        public string DocumentType { get; set; }

        [Display(Name = "Document Number")]
        public string DocumentNumber { get; set; }

        [Display(Name = "Total Payable")]
        public decimal TotalPayable { get; set; }

        [Range(0, 100)]
        [Display(Name = "Discount (%)")]
        public decimal DiscountPercent { get; set; }

        [Display(Name = "Advance Paid")]
        public decimal AdvancePaid { get; set; }

        [Display(Name = "Payment Type")]
        public string PaymentType { get; set; }

        [Display(Name = "Payment Mode")]
        public string PaymentMode { get; set; }

        [Display(Name = "Payment Reference")]
        [StringLength(100)]
        public string PaymentReferenceNumber { get; set; }

        [Display(Name = "Remarks")]
        public string Remarks { get; set; }

        [Display(Name = "Product Serial Number")]
        public string ProductSerialNumber { get; set; }

        public DateTime CreatedDate { get; set; }
        public bool IsActive { get; set; }

        /* ---------- Display / UI Only (Not DB Columns) ---------- */

        public string LeadName { get; set; }
        public string ProductName { get; set; }
    }
}