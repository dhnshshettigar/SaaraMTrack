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

        [Display(Name = "Invoice Amount (Before Tax)")]
        public decimal InvoiceAmountBT { get; set; }

        [Display(Name = "Invoice Amount (After Tax)")]
        public decimal InvoiceAmountAT { get; set; }

        [Display(Name = "Net Amount")]
        public decimal NetAmount { get; set; }

        [Display(Name = "Product Serial Number")]
        public string ProductSerialNumber { get; set; }

        [Display(Name = "Paid Amount")]
        public decimal PaidAmount { get; set; }

        public DateTime CreatedDate { get; set; }

        /* ---------- Display / UI Only (Not DB Columns) ---------- */

        public string LeadName { get; set; }
        public string ProductName { get; set; }
    }
}