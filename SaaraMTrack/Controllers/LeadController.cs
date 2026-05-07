using SaaraMTrack.DAL;
using SaaraMTrack.Helpers;
using SaaraMTrack.Models;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace SaaraMTrack.Controllers
{  
    public class LeadController : Controller
    {
        private int CurrentUserId => Session["UserId"] == null ? 0 : Convert.ToInt32(Session["UserId"]);
        private int CurrentRole => Session["UserType"] == null ? 0 : Convert.ToInt32(Session["UserType"]);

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

        // GET: Lead
        public ActionResult Index(String view, int page = 1, int pageSize = 10)
        {
            if (Session["UserId"] == null)
            {
                return RedirectToAction("Login", "Account");
            }

            ViewBag.ViewMode = view;

            var model = new PagedResult<Lead>
            {
                CurrentPage = page,
                PageSize = pageSize
            };

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                con.Open();

                string dealerFilter = (CurrentRole == 3 || CurrentRole == 4)
                    ? @" AND (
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
                        )"
                    : "";

                string countQuery = "SELECT COUNT(*) FROM Leads L WHERE L.IsActive=1" + dealerFilter;
                SqlCommand countCmd = new SqlCommand(countQuery, con);
                if (CurrentRole == 3 || CurrentRole == 4)
                {
                    countCmd.Parameters.AddWithValue("@UserId", CurrentUserId);
                }
                model.TotalRecords = Convert.ToInt32(countCmd.ExecuteScalar());

                string query = @"Select L.* , A.AreaName, P.ProductName,
                                L.State AS LeadState, L.GSTIN AS LeadGSTIN,
                                L.CurrentStatus AS CurrentStatus,
                                LA.ActivityDate AS LastActivityDate
                                from Leads L 
                                join Areas A on L.AreaId = A.AreaId
                                join Products P on L.ProductId = P.ProductId
                                OUTER APPLY (
                                    SELECT TOP 1 ActivityDate
                                    FROM Activities
                                    WHERE LeadId = L.LeadId AND IsActive = 1
                                    ORDER BY CreatedDate DESC
                                ) LA
                                where L.IsActive=1" + dealerFilter + @"
                                ORDER BY L.CreatedDate DESC
                                OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@Offset", (page - 1) * pageSize);
                cmd.Parameters.AddWithValue("@PageSize", pageSize);
                if (CurrentRole == 3 || CurrentRole == 4)
                {
                    cmd.Parameters.AddWithValue("@UserId", CurrentUserId);
                }
                SqlDataReader dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    model.Items.Add(new Lead {
                        LeadId = Convert.ToInt32(dr["LeadId"]),
                        LeadName = dr["LeadName"].ToString(),

                        AreaName = dr["AreaName"].ToString(),
                        ProductName = dr["ProductName"].ToString(),

                        CompanyAddress = dr["CompanyAddress"] == DBNull.Value ? "" : dr["CompanyAddress"].ToString(),
                        State = dr["LeadState"] == DBNull.Value ? "" : dr["LeadState"].ToString(),
                        GSTIN = dr["LeadGSTIN"] == DBNull.Value ? "" : dr["LeadGSTIN"].ToString(),
                        ContactPerson = dr["ContactPerson"] == DBNull.Value ? "" : dr["ContactPerson"].ToString(),

                        MobileNumber = dr["MobileNumber"] == DBNull.Value ? "" : dr["MobileNumber"].ToString(),
                        AlternateMobileNumber = dr["AlternateMobileNumber"] == DBNull.Value ? "" : dr["AlternateMobileNumber"].ToString(),
                        EmailId = dr["EmailId"] == DBNull.Value ? "" : dr["EmailId"].ToString(),

                        StartDate = Convert.ToDateTime(dr["StartDate"]),
                        CurrentStatus = dr["CurrentStatus"] == DBNull.Value ? "New" : dr["CurrentStatus"].ToString(),
                        LastActivityDate = dr["LastActivityDate"] == DBNull.Value
                            ? (DateTime?)null
                            : Convert.ToDateTime(dr["LastActivityDate"])

                        });
                }
            }
            return View(model);
        }

        // CREATE - GET
        public ActionResult Create()
        {
            if (Session["UserId"] == null)
            {
                return RedirectToAction("Login", "Account");
            }

            LoadAreas();
            LoadProducts();
            LoadStates();
            return View();
        }

        // CREATE - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Lead model)
        {
            if (Session["UserId"] == null)
            {
                return RedirectToAction("Login", "Account");
            }

            model.State = model.State?.Trim();
            model.GSTIN = string.IsNullOrWhiteSpace(model.GSTIN) ? null : model.GSTIN.Trim().ToUpperInvariant();

            if (!ModelState.IsValid)
            {
                LoadAreas();
                LoadProducts();
                LoadStates();
                return View(model);
            }

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = @"
                    INSERT INTO Leads
                    (LeadName, AreaId, ProductId, StartDate,
                     CompanyAddress, State, GSTIN,
                     ContactPerson, MobileNumber, AlternateMobileNumber, EmailId,
                     CurrentStatus, CreatedBy, CreatedDate, IsActive)
                    VALUES
                    (@LeadName, @AreaId, @ProductId, @StartDate,
                     @CompanyAddress, @State, @GSTIN,
                     @ContactPerson, @MobileNumber, @AlternateMobileNumber, @EmailId,
                     @CurrentStatus, @CreatedBy, GETDATE(), 1)";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@LeadName", model.LeadName);
                cmd.Parameters.AddWithValue("@AreaId", model.AreaId);
                cmd.Parameters.AddWithValue("@ProductId", model.ProductId);
                cmd.Parameters.AddWithValue("@StartDate", model.StartDate);
                cmd.Parameters.AddWithValue("@CompanyAddress", model.CompanyAddress ?? "");
                cmd.Parameters.AddWithValue("@State", model.State);
                cmd.Parameters.AddWithValue("@GSTIN", model.GSTIN ?? "");
                cmd.Parameters.AddWithValue("@ContactPerson", model.ContactPerson ?? "");
                cmd.Parameters.AddWithValue("@MobileNumber", model.MobileNumber ?? "");
                cmd.Parameters.AddWithValue("@AlternateMobileNumber", model.AlternateMobileNumber ?? "");
                cmd.Parameters.AddWithValue("@EmailId", model.EmailId ?? "");
                cmd.Parameters.AddWithValue("@CurrentStatus", "New");
                cmd.Parameters.AddWithValue("@CreatedBy", Convert.ToInt32(Session["UserId"]));

                con.Open();
                cmd.ExecuteNonQuery();
            }
            UserLogHelper.Log(
                (int)Session["UserId"],
                Session["UserName"].ToString(),
                "Add",
                $"Lead created successfully; LeadName={model.LeadName}"
            );


            return RedirectToAction("Index");
        }

        // HELPERS
        private void LoadAreas()
        {
            List<SelectListItem> list = new List<SelectListItem>();

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                SqlCommand cmd = new SqlCommand("SELECT AreaId, AreaName FROM Areas WHERE IsActive=1", con);
                con.Open();
                SqlDataReader dr = cmd.ExecuteReader();

                while (dr.Read())
                {
                    list.Add(new SelectListItem
                    {
                        Value = dr["AreaId"].ToString(),
                        Text = dr["AreaName"].ToString()
                    });
                }
            }

            ViewBag.Areas = list;
        }

        private void LoadProducts()
        {
            List<SelectListItem> list = new List<SelectListItem>();

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                SqlCommand cmd = new SqlCommand("SELECT ProductId, ProductName FROM Products WHERE IsActive=1", con);
                con.Open();
                SqlDataReader dr = cmd.ExecuteReader();

                while (dr.Read())
                {
                    list.Add(new SelectListItem
                    {
                        Value = dr["ProductId"].ToString(),
                        Text = dr["ProductName"].ToString()
                    });
                }
            }

            ViewBag.Products = list;
        }

        private void LoadStates()
        {
            var states = new List<SelectListItem>
            {
                new SelectListItem{ Text = "Andhra Pradesh", Value = "Andhra Pradesh" },
                new SelectListItem{ Text = "Arunachal Pradesh", Value = "Arunachal Pradesh" },
                new SelectListItem{ Text = "Assam", Value = "Assam" },
                new SelectListItem{ Text = "Bihar", Value = "Bihar" },
                new SelectListItem{ Text = "Chhattisgarh", Value = "Chhattisgarh" },
                new SelectListItem{ Text = "Goa", Value = "Goa" },
                new SelectListItem{ Text = "Gujarat", Value = "Gujarat" },
                new SelectListItem{ Text = "Haryana", Value = "Haryana" },
                new SelectListItem{ Text = "Himachal Pradesh", Value = "Himachal Pradesh" },
                new SelectListItem{ Text = "Jharkhand", Value = "Jharkhand" },
                new SelectListItem{ Text = "Karnataka", Value = "Karnataka" },
                new SelectListItem{ Text = "Kerala", Value = "Kerala" },
                new SelectListItem{ Text = "Madhya Pradesh", Value = "Madhya Pradesh" },
                new SelectListItem{ Text = "Maharashtra", Value = "Maharashtra" },
                new SelectListItem{ Text = "Manipur", Value = "Manipur" },
                new SelectListItem{ Text = "Meghalaya", Value = "Meghalaya" },
                new SelectListItem{ Text = "Mizoram", Value = "Mizoram" },
                new SelectListItem{ Text = "Nagaland", Value = "Nagaland" },
                new SelectListItem{ Text = "Odisha", Value = "Odisha" },
                new SelectListItem{ Text = "Punjab", Value = "Punjab" },
                new SelectListItem{ Text = "Rajasthan", Value = "Rajasthan" },
                new SelectListItem{ Text = "Sikkim", Value = "Sikkim" },
                new SelectListItem{ Text = "Tamil Nadu", Value = "Tamil Nadu" },
                new SelectListItem{ Text = "Telangana", Value = "Telangana" },
                new SelectListItem{ Text = "Tripura", Value = "Tripura" },
                new SelectListItem{ Text = "Uttar Pradesh", Value = "Uttar Pradesh" },
                new SelectListItem{ Text = "Uttarakhand", Value = "Uttarakhand" },
                new SelectListItem{ Text = "West Bengal", Value = "West Bengal" },
                new SelectListItem{ Text = "Andaman and Nicobar Islands", Value = "Andaman and Nicobar Islands" },
                new SelectListItem{ Text = "Chandigarh", Value = "Chandigarh" },
                new SelectListItem{ Text = "Dadra and Nagar Haveli and Daman and Diu", Value = "Dadra and Nagar Haveli and Daman and Diu" },
                new SelectListItem{ Text = "Delhi", Value = "Delhi" },
                new SelectListItem{ Text = "Jammu and Kashmir", Value = "Jammu and Kashmir" },
                new SelectListItem{ Text = "Ladakh", Value = "Ladakh" },
                new SelectListItem{ Text = "Lakshadweep", Value = "Lakshadweep" },
                new SelectListItem{ Text = "Puducherry", Value = "Puducherry" }
            };

            ViewBag.States = states;
        }

        //Edit - get
        public ActionResult Edit(int? id)
        {
            if (Session["UserId"] == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (!id.HasValue)
            {
                return RedirectToAction("Index");
            }

            if (!CanDealerAccessLead(id.Value))
            {
                return RedirectToAction("Index", "Home");
            }

            Lead model = new Lead();

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = "SELECT * FROM Leads WHERE LeadId=@LeadId";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@LeadId", id.Value);

                con.Open();
                SqlDataReader dr = cmd.ExecuteReader();

                if (dr.Read())
                {
                    model.LeadId = Convert.ToInt32(dr["LeadId"]);
                    model.LeadName = dr["LeadName"].ToString();
                    model.AreaId = Convert.ToInt32(dr["AreaId"]);
                    model.ProductId = Convert.ToInt32(dr["ProductId"]);
                    model.StartDate = Convert.ToDateTime(dr["StartDate"]);
                    model.CompanyAddress = dr["CompanyAddress"]?.ToString();
                    model.State = dr["State"]?.ToString();
                    model.GSTIN = dr["GSTIN"]?.ToString();
                    model.ContactPerson = dr["ContactPerson"]?.ToString();
                    model.MobileNumber = dr["MobileNumber"]?.ToString();
                    model.AlternateMobileNumber = dr["AlternateMobileNumber"]?.ToString();
                    model.EmailId = dr["EmailId"]?.ToString();
                }
                else
                {
                    return RedirectToAction("Index");
                }
            }

            LoadAreas();
            LoadProducts();
            LoadStates();

            return View(model);
        }

        //Edit - post
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(Lead model)
        {
            if (Session["UserId"] == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (!CanDealerAccessLead(model.LeadId))
            {
                return RedirectToAction("Index", "Home");
            }

            model.State = model.State?.Trim();
            model.GSTIN = string.IsNullOrWhiteSpace(model.GSTIN) ? null : model.GSTIN.Trim().ToUpperInvariant();

            if (!ModelState.IsValid)
            {
                LoadAreas();
                LoadProducts();
                LoadStates();
                return View(model);
            }

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = @"
            UPDATE Leads SET
                LeadName=@LeadName,
                AreaId=@AreaId,
                ProductId=@ProductId,
                StartDate=@StartDate,
                CompanyAddress=@CompanyAddress,
                State=@State,
                GSTIN=@GSTIN,
                ContactPerson=@ContactPerson,
                MobileNumber=@MobileNumber,
                AlternateMobileNumber=@AlternateMobileNumber,
                EmailId=@EmailId
            WHERE LeadId=@LeadId";

                SqlCommand cmd = new SqlCommand(query, con);

                cmd.Parameters.AddWithValue("@LeadId", model.LeadId);
                cmd.Parameters.AddWithValue("@LeadName", model.LeadName);
                cmd.Parameters.AddWithValue("@AreaId", model.AreaId);
                cmd.Parameters.AddWithValue("@ProductId", model.ProductId);
                cmd.Parameters.AddWithValue("@StartDate", model.StartDate);
                cmd.Parameters.AddWithValue("@CompanyAddress", model.CompanyAddress ?? "");
                cmd.Parameters.AddWithValue("@State", model.State);
                cmd.Parameters.AddWithValue("@GSTIN", model.GSTIN ?? "");
                cmd.Parameters.AddWithValue("@ContactPerson", model.ContactPerson ?? "");
                cmd.Parameters.AddWithValue("@MobileNumber", model.MobileNumber);
                cmd.Parameters.AddWithValue("@AlternateMobileNumber", model.AlternateMobileNumber ?? "");
                cmd.Parameters.AddWithValue("@EmailId", model.EmailId);

                con.Open();
                cmd.ExecuteNonQuery();
            }

            UserLogHelper.Log(
                (int)Session["UserId"],
                Session["UserName"].ToString(),
                "Edit",
                $"Lead updated successfully; LeadId={model.LeadId}; LeadName={model.LeadName}"
            );


            return RedirectToAction("Index");
        }

        [HttpPost]
        public JsonResult SuggestNextAction(int leadId)
        {
            if (Session["UserId"] == null)
            {
                return Json(new { success = false, message = "Unauthorized" });
            }

            if (!CanDealerAccessLead(leadId))
            {
                return Json(new { success = false, message = "Access denied" });
            }

            string prompt = BuildLeadAiPrompt(leadId);
            if (string.IsNullOrWhiteSpace(prompt))
            {
                return Json(new { success = false, message = "Lead context not found" });
            }

            string suggestion = OllamaAiHelper.Suggest(prompt);

            UserLogHelper.Log(
                (int)Session["UserId"],
                Session["UserName"].ToString(),
                "AI Suggest",
                $"AI next-action suggestion generated; LeadId={leadId}"
            );

            return Json(new { success = true, text = suggestion });
        }

        private string BuildLeadAiPrompt(int leadId)
        {
            string leadName = "";
            string currentStatus = "New";
            string areaName = "";
            string lastActions = "";
            decimal totalPaid = 0m;
            decimal totalPayable = 0m;

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                con.Open();

                string leadQuery = @"
                    SELECT L.LeadName, A.AreaName,
                           ISNULL(NULLIF(L.CurrentStatus, ''), 'New') AS CurrentStatus
                    FROM Leads L
                    LEFT JOIN Areas A ON L.AreaId = A.AreaId
                    WHERE L.LeadId = @LeadId AND L.IsActive = 1";

                SqlCommand leadCmd = new SqlCommand(leadQuery, con);
                leadCmd.Parameters.AddWithValue("@LeadId", leadId);
                using (SqlDataReader dr = leadCmd.ExecuteReader())
                {
                    if (!dr.Read()) return null;
                    leadName = dr["LeadName"].ToString();
                    areaName = dr["AreaName"] == DBNull.Value ? "" : dr["AreaName"].ToString();
                    currentStatus = dr["CurrentStatus"] == DBNull.Value ? "New" : dr["CurrentStatus"].ToString();
                }

                string actionsQuery = @"
                    SELECT TOP 3
                        ISNULL(CONVERT(VARCHAR(10), ActivityDate, 120), '') AS ActivityDate,
                        ISNULL(NextAction, '') AS NextAction,
                        ISNULL(LeadStatus, '') AS LeadStatus
                    FROM Activities
                    WHERE LeadId = @LeadId AND IsActive = 1
                    ORDER BY CreatedDate DESC";

                SqlCommand actionsCmd = new SqlCommand(actionsQuery, con);
                actionsCmd.Parameters.AddWithValue("@LeadId", leadId);
                using (SqlDataReader dr = actionsCmd.ExecuteReader())
                {
                    var lines = new List<string>();
                    while (dr.Read())
                    {
                        lines.Add($"- {dr["ActivityDate"]}: Status={dr["LeadStatus"]}, NextAction={dr["NextAction"]}");
                    }
                    lastActions = lines.Any() ? string.Join("\n", lines) : "- No activities yet";
                }

                string paidQuery = "SELECT ISNULL(SUM(AdvancePaid),0) FROM Transactions WHERE LeadId=@LeadId AND IsActive=1";
                SqlCommand paidCmd = new SqlCommand(paidQuery, con);
                paidCmd.Parameters.AddWithValue("@LeadId", leadId);
                totalPaid = Convert.ToDecimal(paidCmd.ExecuteScalar());

                string payableQuery = "SELECT ISNULL(TotalPayable,0) FROM LeadPricing WHERE LeadId=@LeadId";
                SqlCommand payableCmd = new SqlCommand(payableQuery, con);
                payableCmd.Parameters.AddWithValue("@LeadId", leadId);
                object payableObj = payableCmd.ExecuteScalar();
                totalPayable = payableObj == null || payableObj == DBNull.Value ? 0m : Convert.ToDecimal(payableObj);
            }

            decimal balance = totalPayable - totalPaid;
            if (balance < 0) balance = 0;

            return $@"You are a sales assistant.
Generate exactly 3 concise next-action suggestions for this lead.
Each point should be practical and specific.

Lead: {leadName}
Area: {areaName}
Current Status: {currentStatus}
Total Payable: {totalPayable:0.00}
Total Paid: {totalPaid:0.00}
Pending Balance: {balance:0.00}
Recent Activities:
{lastActions}

Output format:
1) ...
2) ...
3) ...";
        }

        // Delete 
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            if (Session["UserId"] == null)
            {
                return RedirectToAction("Login", "Account");
            }

            int role = CurrentRole;
            if (role != 1 && role != 2)
            {
                return RedirectToAction("Index", "Home");
            }

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = "UPDATE Leads SET IsActive=0 WHERE LeadId=@LeadId";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@LeadId", id);

                con.Open();
                cmd.ExecuteNonQuery();
            }
            UserLogHelper.Log(
                (int)Session["UserId"],
                Session["UserName"].ToString(),
                "Delete",
                $"Lead deactivated; LeadId={id}"
            );

            return RedirectToAction("Index");
        }

    }
}