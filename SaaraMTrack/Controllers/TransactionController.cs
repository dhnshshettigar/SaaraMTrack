using SaaraMTrack.DAL;
using SaaraMTrack.Helpers;
using SaaraMTrack.Models;
using iTextSharp.text;
using iTextSharp.text.pdf;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Web.Mvc;

namespace SaaraMTrack.Controllers
{
    public class TransactionController : Controller
    {
        private int CurrentUserId => Session["UserId"] == null ? 0 : Convert.ToInt32(Session["UserId"]);
        private int CurrentRole => Session["UserType"] == null ? 0 : Convert.ToInt32(Session["UserType"]);

        private static readonly HashSet<string> AllowedTransactionStatuses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Won",
            "Implemented",
            "Paid"
        };

        private const decimal TaxRate = 0.18m;
        private const decimal CgstRate = 0.09m;
        private const decimal SgstRate = 0.09m;
        private const string DefaultSacCode = "998314";

        private static string GetDocumentType(string paymentType)
        {
            return string.Equals(paymentType, "Final", StringComparison.OrdinalIgnoreCase)
                ? "TAX_INVOICE"
                : "RECEIPT_VOUCHER";
        }

        private int GetLeadProductId(int leadId)
        {
            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                SqlCommand cmd = new SqlCommand(
                    "SELECT ProductId FROM Leads WHERE LeadId = @LeadId AND IsActive = 1", con);
                cmd.Parameters.AddWithValue("@LeadId", leadId);
                con.Open();
                object result = cmd.ExecuteScalar();
                return result == null || result == DBNull.Value ? 0 : Convert.ToInt32(result);
            }
        }

        private string GetLeadState(int leadId)
        {
            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                SqlCommand cmd = new SqlCommand(
                    "SELECT State FROM Leads WHERE LeadId = @LeadId AND IsActive = 1", con);
                cmd.Parameters.AddWithValue("@LeadId", leadId);
                con.Open();
                object result = cmd.ExecuteScalar();
                return result == null || result == DBNull.Value ? "" : result.ToString();
            }
        }

        private decimal GetTotalPaid(int leadId, int? excludeTransactionId = null)
        {
            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = @"
                    SELECT SUM(AdvancePaid)
                    FROM Transactions
                    WHERE LeadId = @LeadId AND IsActive = 1
                    AND (@ExcludeId IS NULL OR TransactionId <> @ExcludeId)";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@LeadId", leadId);
                cmd.Parameters.AddWithValue("@ExcludeId", (object)excludeTransactionId ?? DBNull.Value);
                con.Open();
                object result = cmd.ExecuteScalar();
                return result == null || result == DBNull.Value ? 0m : Convert.ToDecimal(result);
            }
        }

        private decimal GetLeadDiscountPercent(int leadId)
        {
            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = "SELECT DiscountPercent FROM Leads WHERE LeadId = @LeadId AND IsActive = 1";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@LeadId", leadId);
                con.Open();
                object result = cmd.ExecuteScalar();
                return result == null || result == DBNull.Value ? 0m : Convert.ToDecimal(result);
            }
        }

        private decimal GetProductPrice(int productId)
        {
            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                SqlCommand cmd = new SqlCommand(
                    "SELECT EndUserPriceBt FROM Products WHERE ProductId = @ProductId AND IsActive = 1", con);
                cmd.Parameters.AddWithValue("@ProductId", productId);
                con.Open();
                object result = cmd.ExecuteScalar();
                return result == null || result == DBNull.Value ? 0m : Convert.ToDecimal(result);
            }
        }

        private LeadPricing GetLeadPricing(int leadId)
        {
            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = @"
                    SELECT TOP 1 LeadPricingId, LeadId, ProductId, BasePrice, DiscountPercent,
                           CgstAmount, SgstAmount, IgstAmount, TaxAmount, TotalPayable,
                           GstRate, SacCode, TaxMode, LockedOn
                    FROM LeadPricing
                    WHERE LeadId = @LeadId";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@LeadId", leadId);
                con.Open();
                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    if (!dr.Read()) return null;

                    return new LeadPricing
                    {
                        LeadPricingId = Convert.ToInt32(dr["LeadPricingId"]),
                        LeadId = Convert.ToInt32(dr["LeadId"]),
                        ProductId = Convert.ToInt32(dr["ProductId"]),
                        BasePrice = dr["BasePrice"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["BasePrice"]),
                        DiscountPercent = dr["DiscountPercent"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["DiscountPercent"]),
                        CgstAmount = dr["CgstAmount"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["CgstAmount"]),
                        SgstAmount = dr["SgstAmount"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["SgstAmount"]),
                        IgstAmount = dr["IgstAmount"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["IgstAmount"]),
                        TaxAmount = dr["TaxAmount"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["TaxAmount"]),
                        TotalPayable = dr["TotalPayable"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["TotalPayable"]),
                        GstRate = dr["GstRate"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["GstRate"]),
                        SacCode = dr["SacCode"] == DBNull.Value ? "" : dr["SacCode"].ToString(),
                        TaxMode = dr["TaxMode"] == DBNull.Value ? "" : dr["TaxMode"].ToString(),
                        LockedOn = dr["LockedOn"] == DBNull.Value ? DateTime.Now : Convert.ToDateTime(dr["LockedOn"])
                    };
                }
            }
        }

        private void CreateLeadPricing(int leadId, int productId, decimal basePrice, decimal discountPercent,
            decimal cgst, decimal sgst, decimal igst, decimal taxAmount, decimal totalPayable, decimal gstRate,
            string sacCode, string taxMode)
        {
            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = @"
                    INSERT INTO LeadPricing
                    (LeadId, ProductId, BasePrice, DiscountPercent, CgstAmount, SgstAmount, IgstAmount,
                     TaxAmount, TotalPayable, GstRate, SacCode, TaxMode, LockedOn)
                    VALUES
                    (@LeadId, @ProductId, @BasePrice, @DiscountPercent, @CgstAmount, @SgstAmount, @IgstAmount,
                     @TaxAmount, @TotalPayable, @GstRate, @SacCode, @TaxMode, GETDATE())";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@LeadId", leadId);
                cmd.Parameters.AddWithValue("@ProductId", productId);
                cmd.Parameters.AddWithValue("@BasePrice", basePrice);
                cmd.Parameters.AddWithValue("@DiscountPercent", discountPercent);
                cmd.Parameters.AddWithValue("@CgstAmount", cgst);
                cmd.Parameters.AddWithValue("@SgstAmount", sgst);
                cmd.Parameters.AddWithValue("@IgstAmount", igst);
                cmd.Parameters.AddWithValue("@TaxAmount", taxAmount);
                cmd.Parameters.AddWithValue("@TotalPayable", totalPayable);
                cmd.Parameters.AddWithValue("@GstRate", gstRate);
                cmd.Parameters.AddWithValue("@SacCode", sacCode ?? "");
                cmd.Parameters.AddWithValue("@TaxMode", taxMode ?? "");

                con.Open();
                cmd.ExecuteNonQuery();
            }
        }

        private void ApplyPricing(Transaction model)
        {
            var pricing = GetLeadPricing(model.LeadId);
            if (pricing != null)
            {
                model.ProductPrice = pricing.BasePrice;
                model.DiscountPercent = pricing.DiscountPercent;
                model.CgstAmount = pricing.CgstAmount;
                model.SgstAmount = pricing.SgstAmount;
                model.IgstAmount = pricing.IgstAmount;
                model.TaxAmount = pricing.TaxAmount;
                model.TotalPayable = pricing.TotalPayable;
                model.GstRate = pricing.GstRate;
                model.SacCode = pricing.SacCode;
                return;
            }

            var company = CompanySettingsHelper.GetCurrent();
            string companyState = company?.State ?? "";
            string leadState = GetLeadState(model.LeadId);

            decimal basePrice = model.ProductPrice > 0 ? model.ProductPrice : GetProductPrice(model.ProductId);
            model.ProductPrice = basePrice;

            if (model.DiscountPercent < 0m) model.DiscountPercent = 0m;
            if (model.DiscountPercent > 100m) model.DiscountPercent = 100m;

            decimal discountMultiplier = 1m - (model.DiscountPercent / 100m);
            decimal taxableBase = Math.Round(basePrice * discountMultiplier, 2);

            bool isIntraState = !string.IsNullOrWhiteSpace(companyState)
                && !string.IsNullOrWhiteSpace(leadState)
                && companyState.Equals(leadState, StringComparison.OrdinalIgnoreCase);

            if (isIntraState)
            {
                model.CgstAmount = Math.Round(taxableBase * CgstRate, 2);
                model.SgstAmount = Math.Round(taxableBase * SgstRate, 2);
                model.IgstAmount = 0m;
            }
            else
            {
                model.CgstAmount = 0m;
                model.SgstAmount = 0m;
                model.IgstAmount = Math.Round(taxableBase * TaxRate, 2);
            }

            model.TaxAmount = model.CgstAmount + model.SgstAmount + model.IgstAmount;
            model.TotalPayable = taxableBase + model.TaxAmount;
            model.GstRate = 18m;
            model.SacCode = string.IsNullOrWhiteSpace(model.SacCode) ? DefaultSacCode : model.SacCode;
        }

        private string GetLatestLeadStatus(int leadId)
        {
            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = @"
                    SELECT CurrentStatus
                    FROM Leads
                    WHERE LeadId = @LeadId AND IsActive = 1";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@LeadId", leadId);
                con.Open();
                object result = cmd.ExecuteScalar();
                return result == null || result == DBNull.Value || string.IsNullOrWhiteSpace(result.ToString())
                    ? "New"
                    : result.ToString();
            }
        }

        private bool IsTransactionAllowed(int leadId)
        {
            string status = GetLatestLeadStatus(leadId);
            return AllowedTransactionStatuses.Contains(status);
        }

        private (string State, string Gstin) GetLeadTaxInfo(int leadId)
        {
            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                SqlCommand cmd = new SqlCommand(
                    "SELECT State, GSTIN FROM Leads WHERE LeadId = @LeadId AND IsActive = 1", con);
                cmd.Parameters.AddWithValue("@LeadId", leadId);
                con.Open();
                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    if (dr.Read())
                    {
                        string state = dr["State"] == DBNull.Value ? "" : dr["State"].ToString();
                        string gstin = dr["GSTIN"] == DBNull.Value ? "" : dr["GSTIN"].ToString();
                        return (state, gstin);
                    }
                }
            }

            return ("", "");
        }

        private bool CanDealerAccessLead(int leadId)
        {
            if (CurrentRole != 3 && CurrentRole != 4) return true;

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = @"
                    SELECT COUNT(1)
                    FROM Leads L
                    WHERE L.LeadId = @LeadId
                      AND L.IsActive = 1
                      AND (
                            L.CreatedBy = @UserId
                            OR EXISTS (
                                SELECT 1
                                FROM Activities A
                                WHERE A.LeadId = L.LeadId
                                  AND A.IsActive = 1
                                  AND (
                                        A.CreatedBy = @UserId
                                        OR EXISTS (
                                            SELECT 1
                                            FROM ActivityUsers AU
                                            WHERE AU.ActivityId = A.ActivityId
                                              AND AU.UserId = @UserId
                                        )
                                      )
                            )
                      )";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@LeadId", leadId);
                cmd.Parameters.AddWithValue("@UserId", CurrentUserId);
                con.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        // GET: Transaction
        public ActionResult Index(int? leadId)
        {
            if (Session["UserId"] == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (leadId == null)
            {
                return RedirectToAction("Index", "Lead");
            }

            if (!CanDealerAccessLead(leadId.Value))
            {
                return RedirectToAction("Index", "Home");
            }

            List<Transaction> list = new List<Transaction>();

            ViewBag.IsTransactionAllowed = IsTransactionAllowed(leadId.Value);
            ViewBag.TransactionStatus = GetLatestLeadStatus(leadId.Value);

            int leadProductId = GetLeadProductId(leadId.Value);
            decimal productPrice = GetProductPrice(leadProductId);
            var pricing = GetLeadPricing(leadId.Value);
            decimal discountPercent = pricing?.DiscountPercent ?? 0m;
            decimal taxableBase = Math.Round(productPrice * (1m - (discountPercent / 100m)), 2);
            decimal taxAmount = Math.Round(taxableBase * TaxRate, 2);
            decimal totalPayable = pricing?.TotalPayable ?? (taxableBase + taxAmount);
            decimal totalPaid = GetTotalPaid(leadId.Value);

            ViewBag.TotalPayable = totalPayable;
            ViewBag.TotalPaid = totalPaid;
            ViewBag.BalanceAmount = totalPayable - totalPaid;

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = @"
                    SELECT T.*, 
                           L.LeadName, 
                           P.ProductName
                    FROM Transactions T
                    JOIN Leads L ON T.LeadId = L.LeadId
                    JOIN Products P ON T.ProductId = P.ProductId
                    WHERE T.LeadId = @LeadId AND T.IsActive = 1
                    ORDER BY T.TransactionDate DESC";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@LeadId", leadId);

                con.Open();
                SqlDataReader dr = cmd.ExecuteReader();

                while (dr.Read())
                {
                    list.Add(new Transaction
                    {
                        TransactionId = Convert.ToInt32(dr["TransactionId"]),
                        LeadId = Convert.ToInt32(dr["LeadId"]),
                        ProductId = Convert.ToInt32(dr["ProductId"]),
                        LeadName = dr["LeadName"].ToString(),
                        ProductName = dr["ProductName"].ToString(),
                        InvoiceNumber = dr["InvoiceNumber"]?.ToString(),
                        TransactionDate = Convert.ToDateTime(dr["TransactionDate"]),
                        ProductPrice = dr["ProductPrice"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["ProductPrice"]),
                        TaxAmount = dr["TaxAmount"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["TaxAmount"]),
                        CgstAmount = dr["CgstAmount"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["CgstAmount"]),
                        SgstAmount = dr["SgstAmount"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["SgstAmount"]),
                        IgstAmount = dr["IgstAmount"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["IgstAmount"]),
                        GstRate = dr["GstRate"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["GstRate"]),
                        SacCode = dr["SacCode"] == DBNull.Value ? "" : dr["SacCode"].ToString(),
                        DocumentType = dr["DocumentType"] == DBNull.Value ? "" : dr["DocumentType"].ToString(),
                        DocumentNumber = dr["DocumentNumber"] == DBNull.Value ? "" : dr["DocumentNumber"].ToString(),
                        TotalPayable = dr["TotalPayable"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["TotalPayable"]),
                        ProductSerialNumber = dr["ProductSerialNumber"]?.ToString(),
                        AdvancePaid = dr["AdvancePaid"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["AdvancePaid"]),
                        PaymentType = dr["PaymentType"]?.ToString(),
                        PaymentMode = dr["PaymentMode"]?.ToString(),
                        PaymentReferenceNumber = dr["PaymentReferenceNumber"]?.ToString(),
                        Remarks = dr["Remarks"]?.ToString(),
                        CreatedDate = Convert.ToDateTime(dr["CreatedDate"]),
                        IsActive = dr["IsActive"] == DBNull.Value ? true : Convert.ToBoolean(dr["IsActive"])
                    });
                }
            }

            ViewBag.LeadId = leadId;
            return View(list);

        }

        // CREATE TRANSACTION – GET
        public ActionResult Create(int? leadId, bool lockLead = false)
        {
            if (Session["UserId"] == null)
            {
                return RedirectToAction("Login", "Account");
            }
            int role = (int)Session["UserType"];
            if (role != 1 && role != 2 && role != 3 && role != 4)
            {
                return RedirectToAction("Index", "Home");
            }

            if (leadId.HasValue && !CanDealerAccessLead(leadId.Value))
            {
                return RedirectToAction("Index", "Home");
            }

            ViewBag.LockLead = lockLead;

            if (leadId.HasValue && !IsTransactionAllowed(leadId.Value))
            {
                ViewBag.TransactionNotAllowed = true;
                ViewBag.TransactionError = "Transactions are available after the lead is marked Won or Implemented.";
            }

            if (leadId.HasValue && IsTransactionAllowed(leadId.Value))
            {
                var taxInfo = GetLeadTaxInfo(leadId.Value);
                if (string.IsNullOrWhiteSpace(taxInfo.State) || string.IsNullOrWhiteSpace(taxInfo.Gstin))
                {
                    ViewBag.LeadTaxIncomplete = true;
                    ViewBag.LeadTaxError = "State and GSTIN are required before recording a transaction.";
                    ViewBag.LeadEditUrl = Url.Action("Edit", "Lead", new { id = leadId.Value });
                }
            }

            Transaction model = new Transaction
            {
                TransactionDate = DateTime.Today
            };

            if (leadId.HasValue)
            {
                using (SqlConnection con = DbHelper.GetConnectionString())
                {
                    SqlCommand cmd = new SqlCommand(
                        "SELECT LeadId, ProductId FROM Leads WHERE LeadId = @LeadId AND IsActive = 1", con);
                    cmd.Parameters.AddWithValue("@LeadId", leadId.Value);
                    con.Open();
                    SqlDataReader dr = cmd.ExecuteReader();
                    if (dr.Read())
                    {
                        model.LeadId = Convert.ToInt32(dr["LeadId"]);
                        model.ProductId = Convert.ToInt32(dr["ProductId"]);
                    }
                }

                var pricing = GetLeadPricing(leadId.Value);
                decimal totalPaid = GetTotalPaid(leadId.Value);
                
                // Only lock pricing if there are active transactions (totalPaid > 0)
                if (pricing != null && totalPaid > 0)
                {
                    ViewBag.IsPricingLocked = true;
                }
                else
                {
                    ViewBag.IsPricingLocked = false;
                }

                ApplyPricing(model);
                ViewBag.TotalPaid = totalPaid;
                ViewBag.RemainingBalance = model.TotalPayable - totalPaid;
                ViewBag.TaxMode = model.IgstAmount > 0 ? "igst" : "cgst";
                ViewBag.LeadId = leadId.Value;
            }

            LoadLeads();
            LoadProducts();
            return View(model);
        }

        // CREATE TRANSACTION – POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Transaction model, bool lockLead = false)
        {
            int role = (int)Session["UserType"];
            if (role != 1 && role != 2 && role != 3 && role != 4)
            {
                return RedirectToAction("Index", "Home");
            }

            if (!CanDealerAccessLead(model.LeadId))
            {
                return RedirectToAction("Index", "Home");
            }

            ViewBag.LockLead = lockLead;

            if (!IsTransactionAllowed(model.LeadId))
            {
                ViewBag.TransactionNotAllowed = true;
                ViewBag.TransactionError = "Transactions are available after the lead is marked Won or Implemented.";
                ModelState.AddModelError("", "Transactions are available after the lead is marked Won or Implemented.");
            }

            if (IsTransactionAllowed(model.LeadId))
            {
                var taxInfo = GetLeadTaxInfo(model.LeadId);
                if (string.IsNullOrWhiteSpace(taxInfo.State) || string.IsNullOrWhiteSpace(taxInfo.Gstin))
                {
                    ViewBag.LeadTaxIncomplete = true;
                    ViewBag.LeadTaxError = "State and GSTIN are required before recording a transaction.";
                    ViewBag.LeadEditUrl = Url.Action("Edit", "Lead", new { id = model.LeadId });
                    ModelState.AddModelError("", "State and GSTIN are required before recording a transaction.");
                }
            }

            ApplyPricing(model);

            if (GetLeadPricing(model.LeadId) == null)
            {
                string taxMode = model.IgstAmount > 0 ? "IGST" : "CGST_SGST";
                CreateLeadPricing(model.LeadId, model.ProductId, model.ProductPrice, model.DiscountPercent,
                    model.CgstAmount, model.SgstAmount, model.IgstAmount, model.TaxAmount, model.TotalPayable,
                    model.GstRate, model.SacCode, taxMode);
            }

            LeadDeliveryHelper.GetOrCreateSerial(model.LeadId, model.ProductId);

            model.DocumentNumber = DocumentSequenceHelper.GetNextDocumentNumber(model.DocumentType, model.TransactionDate);

            decimal totalPaid = GetTotalPaid(model.LeadId);
            decimal remainingBalance = model.TotalPayable - totalPaid;

            if (remainingBalance <= 0)
            {
                ModelState.AddModelError("", "Lead is fully paid. Further transactions are not allowed.");
            }
            else if (model.AdvancePaid > remainingBalance)
            {
                ModelState.AddModelError("AdvancePaid", "Payment amount cannot exceed remaining balance.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.TotalPaid = totalPaid;
                ViewBag.RemainingBalance = remainingBalance;
                ViewBag.TaxMode = model.IgstAmount > 0 ? "igst" : "cgst";
                LoadLeads();
                LoadProducts();
                return View(model);
            }

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = @"
                    INSERT INTO Transactions
                    (LeadId, ProductId, InvoiceNumber, TransactionDate,
                     ProductPrice, TaxAmount, CgstAmount, SgstAmount, IgstAmount, GstRate, SacCode, DocumentType, DocumentNumber, TotalPayable,
                     ProductSerialNumber, AdvancePaid, DiscountPercent, PaymentType, PaymentMode, PaymentReferenceNumber, Remarks, CreatedDate, IsActive)
                    VALUES
                    (@LeadId, @ProductId, @InvoiceNumber, @TransactionDate,
                     @ProductPrice, @TaxAmount, @CgstAmount, @SgstAmount, @IgstAmount, @GstRate, @SacCode, @DocumentType, @DocumentNumber, @TotalPayable,
                     @ProductSerialNumber, @AdvancePaid, @DiscountPercent, @PaymentType, @PaymentMode, @PaymentReferenceNumber, @Remarks, GETDATE(), 1)";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@LeadId", model.LeadId);
                cmd.Parameters.AddWithValue("@ProductId", model.ProductId);
                cmd.Parameters.AddWithValue("@InvoiceNumber",
                    string.IsNullOrWhiteSpace(model.InvoiceNumber) ? (object)DBNull.Value : model.InvoiceNumber);
                cmd.Parameters.AddWithValue("@TransactionDate", model.TransactionDate);
                cmd.Parameters.AddWithValue("@ProductPrice", model.ProductPrice);
                cmd.Parameters.AddWithValue("@TaxAmount", model.TaxAmount);
                cmd.Parameters.AddWithValue("@CgstAmount", model.CgstAmount);
                cmd.Parameters.AddWithValue("@SgstAmount", model.SgstAmount);
                cmd.Parameters.AddWithValue("@IgstAmount", model.IgstAmount);
                cmd.Parameters.AddWithValue("@GstRate", model.GstRate);
                cmd.Parameters.AddWithValue("@SacCode", model.SacCode ?? "");
                cmd.Parameters.AddWithValue("@DocumentType", model.DocumentType ?? "");
                cmd.Parameters.AddWithValue("@DocumentNumber", model.DocumentNumber ?? "");
                cmd.Parameters.AddWithValue("@TotalPayable", model.TotalPayable);
                cmd.Parameters.AddWithValue("@ProductSerialNumber", model.ProductSerialNumber ?? "");
                cmd.Parameters.AddWithValue("@AdvancePaid", model.AdvancePaid);
                cmd.Parameters.AddWithValue("@DiscountPercent", model.DiscountPercent);
                cmd.Parameters.AddWithValue("@PaymentType", model.PaymentType ?? "");
                cmd.Parameters.AddWithValue("@PaymentMode", model.PaymentMode ?? "");
                cmd.Parameters.AddWithValue("@PaymentReferenceNumber", model.PaymentReferenceNumber ?? "");
                cmd.Parameters.AddWithValue("@Remarks", model.Remarks ?? "");

                con.Open();
                cmd.ExecuteNonQuery();
            }

            UserLogHelper.Log(
                (int)Session["UserId"],
                Session["UserName"].ToString(),
                "Add",
                $"Transaction created successfully; LeadId={model.LeadId}; Amount={model.TotalPayable}"
            );

            return RedirectToAction("Index", new { leadId = model.LeadId });
        }

        // EDIT TRANSACTION – GET
        public ActionResult Edit(int? id, int? leadId)
        {
            if (Session["UserId"] == null)
            {
                return RedirectToAction("Login", "Account");
            }
            int role = (int)Session["UserType"];
            if (role != 1 && role != 2 && role != 3 && role != 4)
            {
                return RedirectToAction("Index", "Home");
            }

            if (!id.HasValue)
            {
                return RedirectToAction("Index", new { leadId = leadId });
            }

            Transaction model = new Transaction();

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = "SELECT * FROM Transactions WHERE TransactionId = @TransactionId AND IsActive = 1";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@TransactionId", id.Value);

                con.Open();
                SqlDataReader dr = cmd.ExecuteReader();

                if (dr.Read())
                {
                    model.TransactionId = Convert.ToInt32(dr["TransactionId"]);
                    model.LeadId = Convert.ToInt32(dr["LeadId"]);
                    model.ProductId = Convert.ToInt32(dr["ProductId"]);
                    model.InvoiceNumber = dr["InvoiceNumber"]?.ToString();
                    model.TransactionDate = Convert.ToDateTime(dr["TransactionDate"]);
                    model.ProductPrice = dr["ProductPrice"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["ProductPrice"]);
                    model.TaxAmount = dr["TaxAmount"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["TaxAmount"]);
                    model.CgstAmount = dr["CgstAmount"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["CgstAmount"]);
                    model.SgstAmount = dr["SgstAmount"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["SgstAmount"]);
                    model.IgstAmount = dr["IgstAmount"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["IgstAmount"]);
                    model.GstRate = dr["GstRate"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["GstRate"]);
                    model.SacCode = dr["SacCode"] == DBNull.Value ? "" : dr["SacCode"].ToString();
                    model.DocumentType = dr["DocumentType"] == DBNull.Value ? "" : dr["DocumentType"].ToString();
                    model.DocumentNumber = dr["DocumentNumber"] == DBNull.Value ? "" : dr["DocumentNumber"].ToString();
                    model.TotalPayable = dr["TotalPayable"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["TotalPayable"]);
                    model.ProductSerialNumber = dr["ProductSerialNumber"]?.ToString();
                    model.AdvancePaid = dr["AdvancePaid"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["AdvancePaid"]);
                    model.DiscountPercent = dr["DiscountPercent"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["DiscountPercent"]);
                    model.PaymentType = dr["PaymentType"]?.ToString();
                    model.PaymentMode = dr["PaymentMode"]?.ToString();
                    model.PaymentReferenceNumber = dr["PaymentReferenceNumber"]?.ToString();
                    model.Remarks = dr["Remarks"]?.ToString();
                }
                else
                {
                    return RedirectToAction("Index", new { leadId = leadId });
                }
            }

            if (!CanDealerAccessLead(model.LeadId))
            {
                return RedirectToAction("Index", "Home");
            }

            ApplyPricing(model);
            ViewBag.TaxMode = model.IgstAmount > 0 ? "igst" : "cgst";

            if (leadId.HasValue)
            {
                ViewBag.LeadId = leadId.Value;
            }

            LoadLeads();
            LoadProducts();
            return View(model);
        }

        // EDIT TRANSACTION – POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(Transaction model, int? leadId)
        {
            int role = (int)Session["UserType"];
            if (role != 1 && role != 2 && role != 3 && role != 4)
            {
                return RedirectToAction("Index", "Home");
            }

            if (!CanDealerAccessLead(model.LeadId))
            {
                return RedirectToAction("Index", "Home");
            }

            ApplyPricing(model);

            decimal totalPaid = GetTotalPaid(model.LeadId, model.TransactionId);
            decimal remainingBalance = model.TotalPayable - totalPaid;

            if (remainingBalance < 0)
            {
                remainingBalance = 0;
            }

            if (remainingBalance == 0 && model.AdvancePaid > 0)
            {
                ModelState.AddModelError("", "Lead is fully paid. Further transactions are not allowed.");
            }
            else if (model.AdvancePaid > remainingBalance)
            {
                ModelState.AddModelError("AdvancePaid", "Payment amount cannot exceed remaining balance.");
            }

            if (!ModelState.IsValid)
            {
                LoadLeads();
                LoadProducts();
                return View(model);
            }

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = @"
                    UPDATE Transactions SET
                        LeadId=@LeadId,
                        ProductId=@ProductId,
                        InvoiceNumber=@InvoiceNumber,
                        TransactionDate=@TransactionDate,
                        ProductPrice=@ProductPrice,
                        TaxAmount=@TaxAmount,
                        CgstAmount=@CgstAmount,
                        SgstAmount=@SgstAmount,
                        IgstAmount=@IgstAmount,
                        GstRate=@GstRate,
                        SacCode=@SacCode,
                        DocumentType=@DocumentType,
                        DocumentNumber=@DocumentNumber,
                        TotalPayable=@TotalPayable,
                        ProductSerialNumber=@ProductSerialNumber,
                        AdvancePaid=@AdvancePaid,
                        DiscountPercent=@DiscountPercent,
                        PaymentType=@PaymentType,
                        PaymentMode=@PaymentMode,
                        PaymentReferenceNumber=@PaymentReferenceNumber,
                        Remarks=@Remarks
                    WHERE TransactionId=@TransactionId";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@TransactionId", model.TransactionId);
                cmd.Parameters.AddWithValue("@LeadId", model.LeadId);
                cmd.Parameters.AddWithValue("@ProductId", model.ProductId);
                cmd.Parameters.AddWithValue("@InvoiceNumber",
                    string.IsNullOrWhiteSpace(model.InvoiceNumber) ? (object)DBNull.Value : model.InvoiceNumber);
                cmd.Parameters.AddWithValue("@TransactionDate", model.TransactionDate);
                cmd.Parameters.AddWithValue("@ProductPrice", model.ProductPrice);
                cmd.Parameters.AddWithValue("@TaxAmount", model.TaxAmount);
                cmd.Parameters.AddWithValue("@CgstAmount", model.CgstAmount);
                cmd.Parameters.AddWithValue("@SgstAmount", model.SgstAmount);
                cmd.Parameters.AddWithValue("@IgstAmount", model.IgstAmount);
                cmd.Parameters.AddWithValue("@GstRate", model.GstRate);
                cmd.Parameters.AddWithValue("@SacCode", model.SacCode ?? "");
                cmd.Parameters.AddWithValue("@DocumentType", model.DocumentType ?? "");
                cmd.Parameters.AddWithValue("@DocumentNumber", model.DocumentNumber ?? "");
                cmd.Parameters.AddWithValue("@TotalPayable", model.TotalPayable);
                cmd.Parameters.AddWithValue("@ProductSerialNumber", model.ProductSerialNumber ?? "");
                cmd.Parameters.AddWithValue("@AdvancePaid", model.AdvancePaid);
                cmd.Parameters.AddWithValue("@DiscountPercent", model.DiscountPercent);
                cmd.Parameters.AddWithValue("@PaymentType", model.PaymentType ?? "");
                cmd.Parameters.AddWithValue("@PaymentMode", model.PaymentMode ?? "");
                cmd.Parameters.AddWithValue("@PaymentReferenceNumber", model.PaymentReferenceNumber ?? "");
                cmd.Parameters.AddWithValue("@Remarks", model.Remarks ?? "");

                con.Open();
                cmd.ExecuteNonQuery();
            }

            UserLogHelper.Log(
                (int)Session["UserId"],
                Session["UserName"].ToString(),
                "Edit",
                $"Transaction updated successfully; TransactionId={model.TransactionId}; LeadId={model.LeadId}"
            );

            return RedirectToAction("Index", new { leadId = leadId ?? model.LeadId });
        }

        // DELETE TRANSACTION
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id, int leadId)
        {
            int role = (int)Session["UserType"];
            if (role != 1 && role != 2)
            {
                return RedirectToAction("Index", "Home");
            }

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                SqlCommand cmd = new SqlCommand(
                    "UPDATE Transactions SET IsActive = 0 WHERE TransactionId = @TransactionId", con);

                cmd.Parameters.AddWithValue("@TransactionId", id);
                con.Open();
                cmd.ExecuteNonQuery();
            }

            UserLogHelper.Log(
                (int)Session["UserId"],
                Session["UserName"].ToString(),
                "Delete",
                $"Transaction deleted; TransactionId={id}; LeadId={leadId}"
            );

            return RedirectToAction("Index", new { leadId = leadId });
        }

        // LOAD LEADS (FOR DROPDOWN)
        private void LoadLeads()
        {
            List<SelectListItem> leads = new List<SelectListItem>();

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = "SELECT LeadId, LeadName FROM Leads WHERE IsActive = 1";

                if (CurrentRole == 3 || CurrentRole == 4)
                {
                    query += @"
                        AND (
                            CreatedBy = @UserId
                            OR EXISTS (
                                SELECT 1
                                FROM Activities AX
                                WHERE AX.LeadId = Leads.LeadId
                                  AND AX.IsActive = 1
                                  AND (
                                        AX.CreatedBy = @UserId
                                        OR EXISTS (
                                            SELECT 1
                                            FROM ActivityUsers AU
                                            WHERE AU.ActivityId = AX.ActivityId
                                              AND AU.UserId = @UserId
                                        )
                                      )
                            )
                        )";
                }

                SqlCommand cmd = new SqlCommand(query, con);
                if (CurrentRole == 3 || CurrentRole == 4)
                {
                    cmd.Parameters.AddWithValue("@UserId", CurrentUserId);
                }

                con.Open();
                SqlDataReader dr = cmd.ExecuteReader();

                while (dr.Read())
                {
                    leads.Add(new SelectListItem
                    {
                        Value = dr["LeadId"].ToString(),
                        Text = dr["LeadName"].ToString()
                    });
                }
            }

            ViewBag.Leads = leads;
        }

        private void LoadProducts()
        {
            List<SelectListItem> products = new List<SelectListItem>();

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                SqlCommand cmd = new SqlCommand(
                    "SELECT ProductId, ProductName FROM Products WHERE IsActive = 1",
                    con);

                con.Open();
                SqlDataReader dr = cmd.ExecuteReader();

                while (dr.Read())
                {
                    products.Add(new SelectListItem
                    {
                        Value = dr["ProductId"].ToString(),
                        Text = dr["ProductName"].ToString()
                    });
                }
            }

            ViewBag.Products = products;
        }

        private class ReceiptData
        {
            public Transaction Transaction { get; set; }
            public string LeadName { get; set; }
            public string LeadState { get; set; }
            public string LeadGSTIN { get; set; }
            public string LeadAddress { get; set; }
            public string ContactPerson { get; set; }
            public string MobileNumber { get; set; }
            public string ProductName { get; set; }
            public string SerialNumber { get; set; }
        }

        public ActionResult DownloadReceipt(int id)
        {
            if (Session["UserId"] == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var company = CompanySettingsHelper.GetCurrent();
            if (company == null)
            {
                return new HttpStatusCodeResult(500, "Company settings not configured.");
            }

            var data = GetReceiptData(id);
            if (data == null)
            {
                return HttpNotFound();
            }

            if (!CanDealerAccessLead(data.Transaction.LeadId))
            {
                return RedirectToAction("Index", "Home");
            }

            decimal totalPaid = GetTotalPaid(data.Transaction.LeadId);
            decimal remainingBalance = data.Transaction.TotalPayable - totalPaid;
            if (remainingBalance < 0) remainingBalance = 0;

            if (string.IsNullOrWhiteSpace(data.Transaction.DocumentType))
            {
                data.Transaction.DocumentType = GetDocumentType(data.Transaction.PaymentType);
            }

            if (string.IsNullOrWhiteSpace(data.Transaction.DocumentNumber))
            {
                data.Transaction.DocumentNumber = DocumentSequenceHelper.GetNextDocumentNumber(
                    data.Transaction.DocumentType, data.Transaction.TransactionDate);
                UpdateDocumentInfo(id, data.Transaction.DocumentType, data.Transaction.DocumentNumber);
            }

            string receiptsDir = Server.MapPath("~/App_Data/Receipts");
            Directory.CreateDirectory(receiptsDir);
            string safeDocNumber = data.Transaction.DocumentNumber.Replace("/", "-");
            string fileName = $"{safeDocNumber}.pdf";
            string filePath = Path.Combine(receiptsDir, fileName);

            if (!System.IO.File.Exists(filePath))
            {
                GenerateReceiptPdf(filePath, data, company, totalPaid, remainingBalance);
            }

            return File(filePath, "application/pdf", fileName);
        }

        private ReceiptData GetReceiptData(int transactionId)
        {
            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = @"
                    SELECT T.*, L.LeadName, L.State, L.GSTIN, L.CompanyAddress, L.ContactPerson, L.MobileNumber,
                           P.ProductName, LD.SerialNumber
                    FROM Transactions T
                    JOIN Leads L ON T.LeadId = L.LeadId
                    JOIN Products P ON T.ProductId = P.ProductId
                    LEFT JOIN LeadDelivery LD ON LD.LeadId = T.LeadId AND LD.ProductId = T.ProductId
                    WHERE T.TransactionId = @TransactionId";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@TransactionId", transactionId);
                con.Open();
                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    if (!dr.Read())
                    {
                        return null;
                    }

                    return new ReceiptData
                    {
                        Transaction = new Transaction
                        {
                            TransactionId = Convert.ToInt32(dr["TransactionId"]),
                            LeadId = Convert.ToInt32(dr["LeadId"]),
                            ProductId = Convert.ToInt32(dr["ProductId"]),
                            InvoiceNumber = dr["InvoiceNumber"]?.ToString(),
                            TransactionDate = Convert.ToDateTime(dr["TransactionDate"]),
                            ProductPrice = dr["ProductPrice"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["ProductPrice"]),
                            TaxAmount = dr["TaxAmount"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["TaxAmount"]),
                            CgstAmount = dr["CgstAmount"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["CgstAmount"]),
                            SgstAmount = dr["SgstAmount"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["SgstAmount"]),
                            IgstAmount = dr["IgstAmount"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["IgstAmount"]),
                            GstRate = dr["GstRate"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["GstRate"]),
                            SacCode = dr["SacCode"] == DBNull.Value ? "" : dr["SacCode"].ToString(),
                            DocumentType = dr["DocumentType"] == DBNull.Value ? "" : dr["DocumentType"].ToString(),
                            DocumentNumber = dr["DocumentNumber"] == DBNull.Value ? "" : dr["DocumentNumber"].ToString(),
                            TotalPayable = dr["TotalPayable"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["TotalPayable"]),
                            AdvancePaid = dr["AdvancePaid"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["AdvancePaid"]),
                            DiscountPercent = dr["DiscountPercent"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["DiscountPercent"]),
                            PaymentType = dr["PaymentType"]?.ToString(),
                            PaymentMode = dr["PaymentMode"]?.ToString(),
                            PaymentReferenceNumber = dr["PaymentReferenceNumber"]?.ToString(),
                            Remarks = dr["Remarks"]?.ToString()
                        },
                        LeadName = dr["LeadName"].ToString(),
                        LeadState = dr["State"] == DBNull.Value ? "" : dr["State"].ToString(),
                        LeadGSTIN = dr["GSTIN"] == DBNull.Value ? "" : dr["GSTIN"].ToString(),
                        LeadAddress = dr["CompanyAddress"] == DBNull.Value ? "" : dr["CompanyAddress"].ToString(),
                        ContactPerson = dr["ContactPerson"] == DBNull.Value ? "" : dr["ContactPerson"].ToString(),
                        MobileNumber = dr["MobileNumber"] == DBNull.Value ? "" : dr["MobileNumber"].ToString(),
                        ProductName = dr["ProductName"].ToString(),
                        SerialNumber = dr["SerialNumber"] == DBNull.Value ? "" : dr["SerialNumber"].ToString()
                    };
                }
            }
        }

        private void UpdateDocumentInfo(int transactionId, string documentType, string documentNumber)
        {
            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = @"
                    UPDATE Transactions
                    SET DocumentType = @DocumentType, DocumentNumber = @DocumentNumber
                    WHERE TransactionId = @TransactionId";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@DocumentType", documentType ?? "");
                cmd.Parameters.AddWithValue("@DocumentNumber", documentNumber ?? "");
                cmd.Parameters.AddWithValue("@TransactionId", transactionId);

                con.Open();
                cmd.ExecuteNonQuery();
            }
        }

        private void GenerateReceiptPdf(string filePath, ReceiptData data, CompanySettings company, decimal totalPaid, decimal remainingBalance)
        {
            var doc = new Document(PageSize.A4, 40, 40, 50, 50);
            using (var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write))
            {
                PdfWriter writer = PdfWriter.GetInstance(doc, fs);
                doc.Open();

                // Define colors
                BaseColor navyBlue = new BaseColor(25, 55, 109);
                BaseColor lightGray = new BaseColor(240, 240, 240);
                
                // Define fonts
                var titleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 18, BaseColor.WHITE);
                var companyFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14, BaseColor.BLACK);
                var labelFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9, BaseColor.BLACK);
                var textFont = FontFactory.GetFont(FontFactory.HELVETICA, 9, BaseColor.BLACK);
                var smallFont = FontFactory.GetFont(FontFactory.HELVETICA, 8, BaseColor.GRAY);
                var headerFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10, BaseColor.WHITE);

                // HEADER SECTION
                PdfPTable headerTable = new PdfPTable(2) { WidthPercentage = 100 };
                headerTable.SetWidths(new float[] { 1f, 1f });

                PdfPCell titleCell = new PdfPCell(new Phrase("TAX INVOICE", titleFont))
                {
                    BackgroundColor = navyBlue,
                    HorizontalAlignment = Element.ALIGN_CENTER,
                    VerticalAlignment = Element.ALIGN_MIDDLE,
                    Border = Rectangle.NO_BORDER,
                    Padding = 10
                };
                headerTable.AddCell(titleCell);

                PdfPCell invoiceInfoCell = new PdfPCell();
                invoiceInfoCell.BackgroundColor = navyBlue;
                invoiceInfoCell.Border = Rectangle.NO_BORDER;
                invoiceInfoCell.Padding = 10;
                invoiceInfoCell.HorizontalAlignment = Element.ALIGN_RIGHT;
                Paragraph invInfo = new Paragraph();
                invInfo.Add(new Chunk($"INVOICE NO: {data.Transaction.DocumentNumber}\n", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9, BaseColor.WHITE)));
                invInfo.Add(new Chunk($"DATE: {data.Transaction.TransactionDate:dd-MM-yyyy}", FontFactory.GetFont(FontFactory.HELVETICA, 8, BaseColor.WHITE)));
                invoiceInfoCell.AddElement(invInfo);
                headerTable.AddCell(invoiceInfoCell);
                
                doc.Add(headerTable);

                // COMPANY INFO
                Paragraph companyName = new Paragraph(company.CompanyName, companyFont) { Alignment = Element.ALIGN_CENTER, SpacingAfter = 5 };
                doc.Add(companyName);

                Paragraph companyDetails = new Paragraph();
                companyDetails.Alignment = Element.ALIGN_CENTER;
                companyDetails.Add(new Chunk($"{company.Address}\n", smallFont));
                companyDetails.Add(new Chunk($"GSTIN: {company.GSTIN}\n", smallFont));
                companyDetails.Add(new Chunk($"Email ID: info@company.com\n", smallFont));
                companyDetails.Add(new Chunk($"PAN NO: {company.GSTIN.Substring(2, 10)}", smallFont));
                companyDetails.SpacingAfter = 15;
                doc.Add(companyDetails);

                // BILL TO SECTION
                PdfPTable billToTable = new PdfPTable(2) { WidthPercentage = 100, SpacingAfter = 10 };
                billToTable.SetWidths(new float[] { 1f, 1f });

                PdfPCell billToCell = new PdfPCell();
                billToCell.Border = Rectangle.BOX;
                billToCell.Padding = 8;
                billToCell.BorderWidth = 1;
                Paragraph billToPara = new Paragraph();
                billToPara.Add(new Chunk("Bill To:\n", labelFont));
                billToPara.Add(new Chunk($"{data.LeadName}\n", textFont));
                billToPara.Add(new Chunk($"{data.LeadAddress}\n", textFont));
                billToPara.Add(new Chunk($"Email ID: {data.ContactPerson}@company.com\n", textFont));
                billToPara.Add(new Chunk($"GSTIN: {data.LeadGSTIN}", textFont));
                billToCell.AddElement(billToPara);
                billToTable.AddCell(billToCell);

                PdfPCell paymentCell = new PdfPCell();
                paymentCell.Border = Rectangle.BOX;
                paymentCell.Padding = 8;
                paymentCell.BorderWidth = 1;
                Paragraph paymentPara = new Paragraph();
                paymentPara.Add(new Chunk("Payment Due Date\n", labelFont));
                paymentPara.Add(new Chunk($"Payment Terms: {data.Transaction.PaymentMode}\n\n\n\n", textFont));
                paymentCell.AddElement(paymentPara);
                billToTable.AddCell(paymentCell);

                doc.Add(billToTable);

                // ITEMS TABLE
                PdfPTable itemsTable = new PdfPTable(5) { WidthPercentage = 100, SpacingAfter = 0 };
                itemsTable.SetWidths(new float[] { 3f, 1.5f, 1f, 1f, 1.5f });

                // Table Header
                string[] headers = { "Description", "HSN Code", "Qty", "Rate", "Amount" };
                foreach (string header in headers)
                {
                    PdfPCell headerCell = new PdfPCell(new Phrase(header, headerFont))
                    {
                        BackgroundColor = navyBlue,
                        HorizontalAlignment = Element.ALIGN_CENTER,
                        Padding = 8,
                        Border = Rectangle.BOX
                    };
                    itemsTable.AddCell(headerCell);
                }

                // Product Row - Show base price WITHOUT discount
                decimal basePrice = data.Transaction.ProductPrice;
                decimal taxableBase = Math.Round(basePrice * (1m - (data.Transaction.DiscountPercent / 100m)), 2);
                
                itemsTable.AddCell(new PdfPCell(new Phrase(data.ProductName, textFont)) { Padding = 40, MinimumHeight = 150, VerticalAlignment = Element.ALIGN_TOP, Border = Rectangle.BOX });
                itemsTable.AddCell(new PdfPCell(new Phrase(data.Transaction.SacCode, textFont)) { Padding = 8, MinimumHeight = 150, VerticalAlignment = Element.ALIGN_TOP, HorizontalAlignment = Element.ALIGN_CENTER, Border = Rectangle.BOX });
                itemsTable.AddCell(new PdfPCell(new Phrase("1", textFont)) { Padding = 8, MinimumHeight = 150, VerticalAlignment = Element.ALIGN_TOP, HorizontalAlignment = Element.ALIGN_CENTER, Border = Rectangle.BOX });
                itemsTable.AddCell(new PdfPCell(new Phrase(basePrice.ToString("N2"), textFont)) { Padding = 8, MinimumHeight = 150, VerticalAlignment = Element.ALIGN_TOP, HorizontalAlignment = Element.ALIGN_RIGHT, Border = Rectangle.BOX });
                itemsTable.AddCell(new PdfPCell(new Phrase(basePrice.ToString("N2"), textFont)) { Padding = 8, MinimumHeight = 150, VerticalAlignment = Element.ALIGN_TOP, HorizontalAlignment = Element.ALIGN_RIGHT, Border = Rectangle.BOX });

                doc.Add(itemsTable);

                // TOTALS SECTION
                PdfPTable totalsTable = new PdfPTable(2) { WidthPercentage = 100 };
                totalsTable.SetWidths(new float[] { 1.2f, 1f });

                // Terms column
                PdfPCell termsCell = new PdfPCell();
                termsCell.Border = Rectangle.BOX;
                termsCell.Padding = 8;
                Paragraph termsPara = new Paragraph("Terms & conditions\n", labelFont);
                termsPara.Add(new Chunk("1.\n2.\n3.\n4.\n5.\n6.", textFont));
                termsCell.AddElement(termsPara);
                totalsTable.AddCell(termsCell);

                // Amounts column
                PdfPCell amountsCell = new PdfPCell();
                amountsCell.Border = Rectangle.NO_BORDER;
                amountsCell.Padding = 0;

                PdfPTable amountsInnerTable = new PdfPTable(2) { WidthPercentage = 100 };
                amountsInnerTable.SetWidths(new float[] { 1f, 1f });

                void AddAmountRow(string label, string value, bool isBold = false, BaseColor bgColor = null)
                {
                    Font lblFont = isBold ? labelFont : textFont;
                    Font valFont = isBold ? labelFont : textFont;
                    
                    PdfPCell lbl = new PdfPCell(new Phrase(label, lblFont)) { Border = Rectangle.BOX, Padding = 5, HorizontalAlignment = Element.ALIGN_LEFT };
                    PdfPCell val = new PdfPCell(new Phrase(value, valFont)) { Border = Rectangle.BOX, Padding = 5, HorizontalAlignment = Element.ALIGN_RIGHT };
                    
                    if (bgColor != null)
                    {
                        lbl.BackgroundColor = bgColor;
                        val.BackgroundColor = bgColor;
                        lbl.Phrase = new Phrase(label, headerFont);
                        val.Phrase = new Phrase(value, headerFont);
                    }
                    
                    amountsInnerTable.AddCell(lbl);
                    amountsInnerTable.AddCell(val);
                }

                // Show subtotal (base price)
                AddAmountRow("Sub Total", basePrice.ToString("N2"));
                
                // Show discount if applicable
                if (data.Transaction.DiscountPercent > 0)
                {
                    decimal discountAmount = basePrice - taxableBase;
                    AddAmountRow($"Less : Discount @{data.Transaction.DiscountPercent}%", discountAmount.ToString("N2"));
                    AddAmountRow("Taxable Amount", taxableBase.ToString("N2"));
                }
                
                // Show GST
                if (data.Transaction.CgstAmount > 0)
                {
                    AddAmountRow($"Add : CGST @{data.Transaction.GstRate/2}%", data.Transaction.CgstAmount.ToString("N2"));
                    AddAmountRow($"Add : SGST @{data.Transaction.GstRate/2}%", data.Transaction.SgstAmount.ToString("N2"));
                }
                else
                {
                    AddAmountRow($"Add : IGST @{data.Transaction.GstRate}%", data.Transaction.IgstAmount.ToString("N2"));
                }
                
                AddAmountRow("Balance Received :", data.Transaction.AdvancePaid.ToString("N2"));
                AddAmountRow("Balance Due :", remainingBalance.ToString("N2"));
                AddAmountRow("Grand Total", data.Transaction.TotalPayable.ToString("N2"), true, navyBlue);

                amountsCell.AddElement(amountsInnerTable);
                totalsTable.AddCell(amountsCell);

                doc.Add(totalsTable);

                // Total in words
                Paragraph totalWords = new Paragraph($"\nTotal Amount (₹ - In Words) :\n", labelFont) { SpacingAfter = 15, SpacingBefore = 10 };
                doc.Add(totalWords);

                // Footer section
                PdfPTable footerTable = new PdfPTable(1) { WidthPercentage = 100, SpacingBefore = 15 };
                PdfPCell footerCell = new PdfPCell(new Phrase($"For : {company.CompanyName}", labelFont))
                {
                    Border = Rectangle.NO_BORDER,
                    HorizontalAlignment = Element.ALIGN_RIGHT,
                    MinimumHeight = 60
                };
                footerTable.AddCell(footerCell);
                
                PdfPCell signCell = new PdfPCell(new Phrase("Authorised Signatory", textFont))
                {
                    Border = Rectangle.NO_BORDER,
                    HorizontalAlignment = Element.ALIGN_RIGHT
                };
                footerTable.AddCell(signCell);
                
                doc.Add(footerTable);

                doc.Close();
            }
        }
    }
}