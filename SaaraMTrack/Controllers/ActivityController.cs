using SaaraMTrack.DAL;
using SaaraMTrack.Helpers;
using SaaraMTrack.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace SaaraMTrack.Controllers
{
    public class ActivityController : Controller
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

        // LIST ACTIVITIES FOR A LEAD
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

            int id = leadId.Value;

            if (!CanDealerAccessLead(id))
            {
                return RedirectToAction("Index", "Home");
            }

            List<Activity> list = new List<Activity>();

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = @"
                    SELECT A.*, L.LeadName, U.UserName AS CreatedByName
                    FROM Activities A
                    JOIN Leads L ON A.LeadId = L.LeadId
                    JOIN Users U ON A.CreatedBy = U.UserId
                    WHERE A.IsActive = 1 AND A.LeadId = @LeadId
                    ORDER BY A.CreatedDate DESC";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@LeadId", id);

                con.Open();
                SqlDataReader reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    list.Add(new Activity
                    {
                        ActivityId = Convert.ToInt32(reader["ActivityId"]),
                        LeadId = Convert.ToInt32(reader["LeadId"]),
                        LeadName = reader["LeadName"].ToString(),
                        ActivityDate = Convert.ToDateTime(reader["ActivityDate"]),
                        Details = reader["Details"]?.ToString(),
                        NextAction = reader["NextAction"]?.ToString(),
                        NextActionDate = reader["NextActionDate"] == DBNull.Value
                            ? (DateTime?)null
                            : Convert.ToDateTime(reader["NextActionDate"]),
                        LeadStatus = reader["LeadStatus"].ToString(),
                        Images = reader["Images"] == DBNull.Value ? null : reader["Images"].ToString(),
                        CreatedByName = reader["CreatedByName"].ToString()
                    });
                }
            }

            ViewBag.LeadId = id;
            return View(list);
        }

        // CREATE - GET (Dashboard + Lead both supported)
        public ActionResult Create(int? leadId)
        {
            if (Session["UserType"] == null)
            {
                return RedirectToAction("Index", "Home");
            }

            Activity model = new Activity
            {
                ActivityDate = DateTime.Today,
                OtherUserIds = new List<int>()

            };

            if (leadId.HasValue)
            {
                if (!CanDealerAccessLead(leadId.Value))
                {
                    return RedirectToAction("Index", "Home");
                }

                model.LeadId = leadId.Value;
            }

            LoadUsers();
            LoadLeads();   // 🔴 NEW
            LoadLeadStatuses();

            return View(model);
        }

        // CREATE - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Activity model, HttpPostedFileBase[] ImageFiles)
        {
            if (Session["UserType"] == null)
            {
                return RedirectToAction("Index", "Home");
            }

            if (!CanDealerAccessLead(model.LeadId))
            {
                return RedirectToAction("Index", "Home");
            }

            if (!ModelState.IsValid)
            {
                LoadUsers();
                LoadLeads();
                LoadLeadStatuses();
                return View(model);
            }

            string imagePaths = null;

            // Handle image uploads
            if (ImageFiles != null && ImageFiles.Length > 0)
            {
                var allowedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    ".jpg", ".jpeg", ".png", ".gif", ".pdf", ".doc", ".docx"
                };
                const int maxFileSizeBytes = 5 * 1024 * 1024;
                List<string> fileNames = new List<string>();
                string uploadPath = Server.MapPath("~/Uploads/ActivityImages/");

                // Create directory if it doesn't exist
                if (!Directory.Exists(uploadPath))
                {
                    Directory.CreateDirectory(uploadPath);
                }

                foreach (var file in ImageFiles)
                {
                    if (file != null && file.ContentLength > 0)
                    {
                        string extension = Path.GetExtension(file.FileName);
                        if (string.IsNullOrWhiteSpace(extension) || !allowedExtensions.Contains(extension))
                        {
                            ModelState.AddModelError("", "Invalid file type. Allowed: jpg, jpeg, png, gif, pdf, doc, docx.");
                            LoadUsers();
                            LoadLeads();
                            return View(model);
                        }

                        if (file.ContentLength > maxFileSizeBytes)
                        {
                            ModelState.AddModelError("", "Each file must be 5MB or smaller.");
                            LoadUsers();
                            LoadLeads();
                            return View(model);
                        }

                        string fileName = $"{Guid.NewGuid()}{extension}";
                        string filePath = Path.Combine(uploadPath, fileName);

                        file.SaveAs(filePath);
                        fileNames.Add(fileName);
                    }
                }

                if (fileNames.Count > 0)
                {
                    imagePaths = string.Join(",", fileNames);
                }
            }

            int activityId;

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                con.Open();
                SqlTransaction tran = con.BeginTransaction();

                try
                {
                    // INSERT ACTIVITY
                    string insertQuery = @"
                        INSERT INTO Activities
                        (LeadId, ActivityDate, Details, NextAction, NextActionDate,
                         LeadStatus, Images, CreatedBy, CreatedDate, IsActive)
                        OUTPUT INSERTED.ActivityId
                        VALUES
                        (@LeadId, @ActivityDate, @Details, @NextAction, @NextActionDate,
                         @LeadStatus, @Images, @CreatedBy, GETDATE(), 1)";

                    SqlCommand insertCmd = new SqlCommand(insertQuery, con, tran);
                    insertCmd.Parameters.AddWithValue("@LeadId", model.LeadId);
                    insertCmd.Parameters.AddWithValue("@ActivityDate", model.ActivityDate);
                    insertCmd.Parameters.AddWithValue("@Details", model.Details ?? "");
                    insertCmd.Parameters.AddWithValue("@NextAction", model.NextAction ?? "");
                    insertCmd.Parameters.AddWithValue("@NextActionDate",
                        model.NextActionDate.HasValue ? (object)model.NextActionDate.Value : DBNull.Value);
                    insertCmd.Parameters.AddWithValue("@LeadStatus", model.LeadStatus);
                    insertCmd.Parameters.AddWithValue("@Images", (object)imagePaths ?? DBNull.Value);
                    insertCmd.Parameters.AddWithValue("@CreatedBy", CurrentUserId);

                    activityId = (int)insertCmd.ExecuteScalar();

                    SqlCommand statusCmd = new SqlCommand(
                        "UPDATE Leads SET CurrentStatus = @LeadStatus WHERE LeadId = @LeadId", con, tran);
                    statusCmd.Parameters.AddWithValue("@LeadStatus", model.LeadStatus);
                    statusCmd.Parameters.AddWithValue("@LeadId", model.LeadId);
                    statusCmd.ExecuteNonQuery();

                    // INSERT OTHER USERS
                    if (model.OtherUserIds != null)
                    {
                        foreach (int userId in model.OtherUserIds)
                        {
                            SqlCommand userCmd = new SqlCommand(
                                "INSERT INTO ActivityUsers (ActivityId, UserId) VALUES (@ActivityId, @UserId)",
                                con, tran);

                            userCmd.Parameters.AddWithValue("@ActivityId", activityId);
                            userCmd.Parameters.AddWithValue("@UserId", userId);
                            userCmd.ExecuteNonQuery();
                        }
                    }


                    tran.Commit();
                    UserLogHelper.Log(
                        (int)Session["UserId"],
                        Session["UserName"].ToString(),
                        "Add",
                        $"Activity added successfully; LeadId={model.LeadId}; Status={model.LeadStatus}"
                    );

                }
                catch
                {
                    tran.Rollback();
                    throw;
                }
            }

            // 🔴 REDIRECT TO ACTIVITY LIST OF SELECTED LEAD
            return RedirectToAction("Index", new { leadId = model.LeadId });
        }

        // EDIT - GET
        public ActionResult Edit(int? id, int? leadId)
        {
            if (Session["UserType"] == null)
            {
                return RedirectToAction("Index", "Home");
            }

            if (!id.HasValue)
            {
                return RedirectToAction("Index", new { leadId = leadId });
            }

            Activity model = new Activity
            {
                OtherUserIds = new List<int>()
            };

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = @"
                    SELECT * FROM Activities WHERE ActivityId = @ActivityId AND IsActive = 1";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@ActivityId", id.Value);
                con.Open();
                SqlDataReader reader = cmd.ExecuteReader();

                if (reader.Read())
                {
                    model.ActivityId = Convert.ToInt32(reader["ActivityId"]);
                    model.LeadId = Convert.ToInt32(reader["LeadId"]);
                    model.ActivityDate = Convert.ToDateTime(reader["ActivityDate"]);
                    model.Details = reader["Details"]?.ToString();
                    model.NextAction = reader["NextAction"]?.ToString();
                    model.NextActionDate = reader["NextActionDate"] == DBNull.Value
                        ? (DateTime?)null
                        : Convert.ToDateTime(reader["NextActionDate"]);
                    model.LeadStatus = reader["LeadStatus"].ToString();
                    model.Images = reader["Images"] == DBNull.Value ? null : reader["Images"].ToString();
                }
            }

            if (!CanDealerAccessLead(model.LeadId))
            {
                return RedirectToAction("Index", "Home");
            }

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                SqlCommand cmd = new SqlCommand(
                    "SELECT UserId FROM ActivityUsers WHERE ActivityId = @ActivityId", con);
                cmd.Parameters.AddWithValue("@ActivityId", id.Value);

                con.Open();
                SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    model.OtherUserIds.Add(Convert.ToInt32(reader["UserId"]));
                }
            }

            if (leadId.HasValue)
            {
                ViewBag.LeadId = leadId.Value;
            }

            LoadUsers();
            LoadLeads();
            LoadLeadStatuses();

            return View(model);
        }

        // EDIT - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(Activity model, int? leadId, HttpPostedFileBase[] ImageFiles, string DeletedImages)
        {
            if (Session["UserType"] == null)
            {
                return RedirectToAction("Index", "Home");
            }

            if (!CanDealerAccessLead(model.LeadId))
            {
                return RedirectToAction("Index", "Home");
            }

            if (!ModelState.IsValid)
            {
                LoadUsers();
                LoadLeads();
                LoadLeadStatuses();
                return View(model);
            }

            // Handle deleted images
            if (!string.IsNullOrEmpty(DeletedImages))
            {
                string uploadPath = Server.MapPath("~/Uploads/ActivityImages/");
                var deletedImageArray = DeletedImages.Split(',');
                
                foreach (var deletedImage in deletedImageArray)
                {
                    if (!string.IsNullOrWhiteSpace(deletedImage))
                    {
                        // Remove from model.Images string
                        if (!string.IsNullOrEmpty(model.Images))
                        {
                            var imageList = model.Images.Split(',').ToList();
                            imageList.RemoveAll(img => img.Trim() == deletedImage.Trim());
                            model.Images = string.Join(",", imageList);
                        }
                        
                        // Delete physical file
                        string filePath = Path.Combine(uploadPath, deletedImage.Trim());
                        if (System.IO.File.Exists(filePath))
                        {
                            try
                            {
                                System.IO.File.Delete(filePath);
                            }
                            catch
                            {
                                // Log error if needed, but continue processing
                            }
                        }
                    }
                }
            }

            // Handle new image uploads
            if (ImageFiles != null && ImageFiles.Length > 0)
            {
                var allowedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    ".jpg", ".jpeg", ".png", ".gif", ".pdf", ".doc", ".docx"
                };
                const int maxFileSizeBytes = 5 * 1024 * 1024;
                List<string> fileNames = new List<string>();
                string uploadPath = Server.MapPath("~/Uploads/ActivityImages/");

                // Create directory if it doesn't exist
                if (!Directory.Exists(uploadPath))
                {
                    Directory.CreateDirectory(uploadPath);
                }

                foreach (var file in ImageFiles)
                {
                    if (file != null && file.ContentLength > 0)
                    {
                        string extension = Path.GetExtension(file.FileName);
                        if (string.IsNullOrWhiteSpace(extension) || !allowedExtensions.Contains(extension))
                        {
                            ModelState.AddModelError("", "Invalid file type. Allowed: jpg, jpeg, png, gif, pdf, doc, docx.");
                            LoadUsers();
                            LoadLeads();
                            return View(model);
                        }

                        if (file.ContentLength > maxFileSizeBytes)
                        {
                            ModelState.AddModelError("", "Each file must be 5MB or smaller.");
                            LoadUsers();
                            LoadLeads();
                            return View(model);
                        }

                        string fileName = $"{Guid.NewGuid()}{extension}";
                        string filePath = Path.Combine(uploadPath, fileName);

                        file.SaveAs(filePath);
                        fileNames.Add(fileName);
                    }
                }

                if (fileNames.Count > 0)
                {
                    // Append new images to existing ones
                    if (!string.IsNullOrEmpty(model.Images))
                    {
                        model.Images += "," + string.Join(",", fileNames);
                    }
                    else
                    {
                        model.Images = string.Join(",", fileNames);
                    }
                }
            }

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                con.Open();
                SqlTransaction tran = con.BeginTransaction();

                try
                {
                    string updateQuery = @"
                        UPDATE Activities SET
                            LeadId=@LeadId,
                            ActivityDate=@ActivityDate,
                            Details=@Details,
                            NextAction=@NextAction,
                            NextActionDate=@NextActionDate,
                            LeadStatus=@LeadStatus,
                            Images=@Images
                        WHERE ActivityId=@ActivityId";

                    SqlCommand updateCmd = new SqlCommand(updateQuery, con, tran);
                    updateCmd.Parameters.AddWithValue("@ActivityId", model.ActivityId);
                    updateCmd.Parameters.AddWithValue("@LeadId", model.LeadId);
                    updateCmd.Parameters.AddWithValue("@ActivityDate", model.ActivityDate);
                    updateCmd.Parameters.AddWithValue("@Details", model.Details ?? "");
                    updateCmd.Parameters.AddWithValue("@NextAction", model.NextAction ?? "");
                    updateCmd.Parameters.AddWithValue("@NextActionDate",
                        model.NextActionDate.HasValue ? (object)model.NextActionDate.Value : DBNull.Value);
                    updateCmd.Parameters.AddWithValue("@LeadStatus", model.LeadStatus);
                    updateCmd.Parameters.AddWithValue("@Images", (object)model.Images ?? DBNull.Value);
                    updateCmd.ExecuteNonQuery();

                    SqlCommand statusCmd = new SqlCommand(
                        "UPDATE Leads SET CurrentStatus = @LeadStatus WHERE LeadId = @LeadId", con, tran);
                    statusCmd.Parameters.AddWithValue("@LeadStatus", model.LeadStatus);
                    statusCmd.Parameters.AddWithValue("@LeadId", model.LeadId);
                    statusCmd.ExecuteNonQuery();

                    SqlCommand deleteUsersCmd = new SqlCommand(
                        "DELETE FROM ActivityUsers WHERE ActivityId = @ActivityId", con, tran);
                    deleteUsersCmd.Parameters.AddWithValue("@ActivityId", model.ActivityId);
                    deleteUsersCmd.ExecuteNonQuery();

                    if (model.OtherUserIds != null)
                    {
                        foreach (int userId in model.OtherUserIds)
                        {
                            SqlCommand userCmd = new SqlCommand(
                                "INSERT INTO ActivityUsers (ActivityId, UserId) VALUES (@ActivityId, @UserId)",
                                con, tran);
                            userCmd.Parameters.AddWithValue("@ActivityId", model.ActivityId);
                            userCmd.Parameters.AddWithValue("@UserId", userId);
                            userCmd.ExecuteNonQuery();
                        }
                    }

                    tran.Commit();
                    UserLogHelper.Log(
                        (int)Session["UserId"],
                        Session["UserName"].ToString(),
                        "Edit",
                        $"Activity updated successfully; ActivityId={model.ActivityId}; LeadId={model.LeadId}"
                    );
                }
                catch
                {
                    tran.Rollback();
                    throw;
                }
            }

            return RedirectToAction("Index", new { leadId = leadId ?? model.LeadId });
        }

        // DELETE (SOFT DELETE)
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
                    "UPDATE Activities SET IsActive = 0 WHERE ActivityId = @ActivityId", con);

                cmd.Parameters.AddWithValue("@ActivityId", id);
                con.Open();
                cmd.ExecuteNonQuery();
            }
            UserLogHelper.Log(
                (int)Session["UserId"],
                Session["UserName"].ToString(),
                "Delete",
                $"Activity deleted; ActivityId={id}; LeadId={leadId}"
            );


            return RedirectToAction("Index", new { leadId = leadId });
        }

        // LOAD USERS
        private void LoadUsers()
        {
            List<SelectListItem> users = new List<SelectListItem>();

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                SqlCommand cmd = new SqlCommand(
                    "SELECT UserId, UserName FROM Users WHERE IsActive = 1", con);

                con.Open();
                SqlDataReader reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    users.Add(new SelectListItem
                    {
                        Value = reader["UserId"].ToString(),
                        Text = reader["UserName"].ToString()
                    });
                }
            }

            ViewBag.Users = users;
        }

        // 🔴 LOAD ALL LEADS (NEW)
        private void LoadLeads()
        {
            List<SelectListItem> leads = new List<SelectListItem>();

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = @"
                    SELECT L.LeadId, L.LeadName, A.AreaName
                    FROM Leads L
                    LEFT JOIN Areas A ON L.AreaId = A.AreaId
                    WHERE L.IsActive = 1";

                if (CurrentRole == 3 || CurrentRole == 4)
                {
                    query += @"
                      AND (
                            L.CreatedBy = @UserId
                            OR EXISTS (
                                SELECT 1
                                FROM Activities AX
                                WHERE AX.LeadId = L.LeadId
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
                SqlDataReader reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    leads.Add(new SelectListItem
                    {
                        Value = reader["LeadId"].ToString(),
                        Text = $"{reader["LeadName"]} | {reader["AreaName"]}"
                    });
                }
            }

            ViewBag.Leads = leads;
        }

        private void LoadLeadStatuses()
        {
            ViewBag.LeadStatuses = LeadStatusHelper.GetLeadStatusSelectList();
        }

        // EXPORT TO EXCEL
        public ActionResult ExportToExcel(int? leadId)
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

            // Fetch data
            DataTable dt = new DataTable("Activities");
            dt.Columns.Add("Activity ID", typeof(int));
            dt.Columns.Add("Lead Name", typeof(string));
            dt.Columns.Add("Activity Date", typeof(string));
            dt.Columns.Add("Lead Status", typeof(string));
            dt.Columns.Add("Details", typeof(string));
            dt.Columns.Add("Next Action", typeof(string));
            dt.Columns.Add("Next Action Date", typeof(string));
            dt.Columns.Add("Created By", typeof(string));
            dt.Columns.Add("Created Date", typeof(string));

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = @"
                    SELECT A.*, L.LeadName, U.UserName AS CreatedByName
                    FROM Activities A
                    JOIN Leads L ON A.LeadId = L.LeadId
                    JOIN Users U ON A.CreatedBy = U.UserId
                    WHERE A.IsActive = 1 AND A.LeadId = @LeadId
                    ORDER BY A.CreatedDate DESC";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@LeadId", leadId);

                con.Open();
                SqlDataReader reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    DataRow row = dt.NewRow();
                    row["Activity ID"] = reader["ActivityId"];
                    row["Lead Name"] = reader["LeadName"].ToString();
                    row["Activity Date"] = Convert.ToDateTime(reader["ActivityDate"]).ToString("dd-MMM-yyyy");
                    row["Lead Status"] = reader["LeadStatus"].ToString();
                    row["Details"] = reader["Details"] == DBNull.Value ? "" : reader["Details"].ToString();
                    row["Next Action"] = reader["NextAction"] == DBNull.Value ? "" : reader["NextAction"].ToString();
                    row["Next Action Date"] = reader["NextActionDate"] == DBNull.Value 
                        ? "" 
                        : Convert.ToDateTime(reader["NextActionDate"]).ToString("dd-MMM-yyyy");
                    row["Created By"] = reader["CreatedByName"].ToString();
                    row["Created Date"] = Convert.ToDateTime(reader["CreatedDate"]).ToString("dd-MMM-yyyy HH:mm");
                    dt.Rows.Add(row);
                }
            }

            // Create Excel file using GridView export method
            var grid = new GridView();
            grid.DataSource = dt;
            grid.DataBind();

            // Apply styling
            grid.HeaderRow.Style.Add("background-color", "#4472C4");
            grid.HeaderRow.Style.Add("color", "#FFFFFF");
            grid.HeaderRow.Style.Add("font-weight", "bold");

            foreach (GridViewRow row in grid.Rows)
            {
                row.BackColor = System.Drawing.Color.White;
                row.Style.Add("text-align", "left");
            }

            Response.Clear();
            Response.Buffer = true;
            Response.ContentType = "application/vnd.ms-excel";
            
            string leadName = dt.Rows.Count > 0 ? dt.Rows[0]["Lead Name"].ToString() : "Activities";
            string fileName = $"Activities_{leadName}_{DateTime.Now:yyyyMMdd_HHmmss}.xls";
            Response.AddHeader("content-disposition", $"attachment;filename={fileName}");
            Response.Charset = "";

            using (StringWriter sw = new StringWriter())
            {
                using (HtmlTextWriter htw = new HtmlTextWriter(sw))
                {
                    grid.RenderControl(htw);
                    Response.Output.Write(sw.ToString());
                    Response.Flush();
                    Response.End();
                }
            }

            return null;
        }
    }
}
