using SaaraMTrack.DAL;
using SaaraMTrack.Models;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace SaaraMTrack.Controllers
{
    public class TransactionController : Controller
    {
        // GET: Transaction
        public ActionResult Index(int? leadId)
        {
            if (Session["UserId"] == null)
            {
                return RedirectToAction("Login", "Account");
            }
            int role = (int)Session["UserType"];
            if (role != 1 && role != 2 && role != 3)
            {
                return RedirectToAction("Index", "Home");
            }


            if (leadId == null)
            {
                return RedirectToAction("Index", "Lead");
            }
            List<Transaction> list = new List<Transaction>();

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = @"
                    SELECT T.*, 
                           L.LeadName, 
                           P.ProductName
                    FROM Transactions T
                    JOIN Leads L ON T.LeadId = L.LeadId
                    JOIN Products P ON T.ProductId = P.ProductId
                    WHERE T.LeadId = @LeadId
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
                        InvoiceAmountBT = dr["InvoiceAmountBT"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["InvoiceAmountBT"]),
                        InvoiceAmountAT = dr["InvoiceAmountAT"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["InvoiceAmountAT"]),
                        NetAmount = dr["NetAmount"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["NetAmount"]),
                        ProductSerialNumber = dr["ProductSerialNumber"]?.ToString(),
                        PaidAmount = dr["PaidAmount"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["PaidAmount"]),
                        CreatedDate = Convert.ToDateTime(dr["CreatedDate"])
                    });
                }
            }

            ViewBag.LeadId = leadId;
            return View(list);

        }

        // CREATE TRANSACTION – GET
        public ActionResult Create()
        {
            if (Session["UserId"] == null)
            {
                return RedirectToAction("Login", "Account");
            }
            int role = (int)Session["UserType"];
            if (role != 1 && role != 2)
            {
                return RedirectToAction("Index", "Home");
            }

            Transaction model = new Transaction
            {
                TransactionDate = DateTime.Today
            };
            LoadLeads();
            LoadProducts();
            return View(model);
        }

        // CREATE TRANSACTION – POST
        [HttpPost]
        public ActionResult Create(Transaction model)
        {
            int role = (int)Session["UserType"];
            if (role != 1 && role != 2)
            {
                return RedirectToAction("Index", "Home");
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
                    INSERT INTO Transactions
                    (LeadId, ProductId, InvoiceNumber, TransactionDate,
                     InvoiceAmountBT, InvoiceAmountAT, NetAmount,
                     ProductSerialNumber, PaidAmount, CreatedDate)
                    VALUES
                    (@LeadId, @ProductId, @InvoiceNumber, @TransactionDate,
                     @InvoiceAmountBT, @InvoiceAmountAT, @NetAmount,
                     @ProductSerialNumber, @PaidAmount, GETDATE())";

                SqlCommand cmd = new SqlCommand(query, con);

                cmd.Parameters.AddWithValue("@LeadId", model.LeadId);
                cmd.Parameters.AddWithValue("@ProductId", model.ProductId);
                cmd.Parameters.AddWithValue("@InvoiceNumber", model.InvoiceNumber ?? "");
                cmd.Parameters.AddWithValue("@TransactionDate", model.TransactionDate);
                cmd.Parameters.AddWithValue("@InvoiceAmountBT", model.InvoiceAmountBT);
                cmd.Parameters.AddWithValue("@InvoiceAmountAT", model.InvoiceAmountAT);
                cmd.Parameters.AddWithValue("@NetAmount", model.NetAmount);
                cmd.Parameters.AddWithValue("@ProductSerialNumber", model.ProductSerialNumber ?? "");
                cmd.Parameters.AddWithValue("@PaidAmount", model.PaidAmount);

                con.Open();
                cmd.ExecuteNonQuery();
            }

            return RedirectToAction("Index", new { leadId = model.LeadId });
        }
        // LOAD LEADS (FOR DROPDOWN)
        private void LoadLeads()
        {
            List<SelectListItem> leads = new List<SelectListItem>();

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = "SELECT LeadId, LeadName, CompanyName FROM Leads WHERE IsActive = 1";
                SqlCommand cmd = new SqlCommand(query, con);
                con.Open();
                SqlDataReader dr = cmd.ExecuteReader();

                while (dr.Read())
                {
                    leads.Add(new SelectListItem
                    {
                        Value = dr["LeadId"].ToString(),
                        Text = dr["LeadName"].ToString() + " - " + dr["CompanyName"].ToString()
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

    }
}