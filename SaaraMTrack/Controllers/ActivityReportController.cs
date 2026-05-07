using SaaraMTrack.DAL;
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
using SaaraMTrack.Models;
using SaaraMTrack.Helpers;
using iTextSharp.text;
using iTextSharp.text.pdf;

namespace SaaraMTrack.Controllers
{
    public class ActivityReportController : Controller
    {
        // GET: ActivityReport
        public ActionResult Index(
            int? areaId,
            int? userId,
            int? groupId,
            string leadStatus,
            DateTime? tranDateFrom,
            DateTime? tranDateTo,
            DateTime? nextActionDateFrom,
            DateTime? nextActionDateTo,
            string leadName,
            int page = 1,
            int pageSize = 10)
        {
            if (Session["UserId"] == null)
            {
                return RedirectToAction("Login", "Account");
            }
            int role = (int)Session["UserType"];
            int currentUserId = (int)Session["UserId"];
            if (role != 1 && role != 2 && role != 3 && role != 4)
            {
                return RedirectToAction("Index", "Home");
            }

            ActivityReportViewModel model = new ActivityReportViewModel
            {
                Reports = new List<ActivityReport>(),
                CurrentPage = page,
                PageSize = pageSize,
                AreaId = areaId,
                UserId = userId,
                GroupId = groupId,
                LeadStatus = leadStatus,
                TranDateFrom = tranDateFrom,
                TranDateTo = tranDateTo,
                NextActionDateFrom = nextActionDateFrom,
                NextActionDateTo = nextActionDateTo,
                LeadName = leadName
            };

            string dealerFilter = (role == 3 || role == 4)
                ? @" AND (
                        L.CreatedBy = @CurrentUserId
                        OR EXISTS (
                            SELECT 1
                            FROM Activities AX
                            WHERE AX.LeadId = L.LeadId
                              AND AX.IsActive = 1
                              AND (
                                    AX.CreatedBy = @CurrentUserId
                                    OR EXISTS (
                                        SELECT 1
                                        FROM ActivityUsers AU2
                                        WHERE AU2.ActivityId = AX.ActivityId
                                          AND AU2.UserId = @CurrentUserId
                                    )
                                  )
                        )
                    )"
                : "";

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                con.Open();

                string countQuery = @"
                SELECT COUNT(*)
                FROM Activities A
                JOIN Leads L ON A.LeadId = L.LeadId
                JOIN Areas AR ON L.AreaId = AR.AreaId
                JOIN Users U ON A.CreatedBy = U.UserId
                JOIN Groups G ON U.GroupId = G.GroupId
                WHERE A.IsActive = 1
                  AND (@AreaId IS NULL OR AR.AreaId = @AreaId)
                  AND (@UserId IS NULL OR U.UserId = @UserId)
                  AND (@GroupId IS NULL OR G.GroupId = @GroupId)
                  AND (@LeadStatus IS NULL OR A.LeadStatus = @LeadStatus)
                  AND (@TranDateFrom IS NULL OR A.ActivityDate >= @TranDateFrom)
                  AND (@TranDateTo IS NULL OR A.ActivityDate <= @TranDateTo)
                  AND (@NextFrom IS NULL OR A.NextActionDate >= @NextFrom)
                  AND (@NextTo IS NULL OR A.NextActionDate <= @NextTo)
                  AND (@LeadName IS NULL OR L.LeadName LIKE '%' + @LeadName + '%')" + dealerFilter;

                SqlCommand countCmd = new SqlCommand(countQuery, con);
                countCmd.Parameters.AddWithValue("@AreaId", (object)areaId ?? DBNull.Value);
                countCmd.Parameters.AddWithValue("@UserId", (object)userId ?? DBNull.Value);
                countCmd.Parameters.AddWithValue("@GroupId", (object)groupId ?? DBNull.Value);
                countCmd.Parameters.AddWithValue("@LeadStatus", string.IsNullOrEmpty(leadStatus) ? (object)DBNull.Value : leadStatus);
                countCmd.Parameters.AddWithValue("@TranDateFrom", (object)tranDateFrom ?? DBNull.Value);
                countCmd.Parameters.AddWithValue("@TranDateTo", (object)tranDateTo ?? DBNull.Value);
                countCmd.Parameters.AddWithValue("@NextFrom", (object)nextActionDateFrom ?? DBNull.Value);
                countCmd.Parameters.AddWithValue("@NextTo", (object)nextActionDateTo ?? DBNull.Value);
                countCmd.Parameters.AddWithValue("@LeadName", string.IsNullOrEmpty(leadName) ? (object)DBNull.Value : leadName);
                if (role == 3 || role == 4) countCmd.Parameters.AddWithValue("@CurrentUserId", currentUserId);

                model.TotalRecords = Convert.ToInt32(countCmd.ExecuteScalar());

                string query = @"
                SELECT 
                    U.UserName,
                    G.GroupName,
                    AR.AreaName,
                    L.LeadName,
                    A.ActivityDate,
                    A.NextActionDate,
                    A.NextAction,
                    A.CreatedDate,
                    A.LeadStatus,
                    A.Details,
                    STUFF((
                        SELECT ', ' + U2.UserName
                        FROM ActivityUsers AU
                        JOIN Users U2 ON AU.UserId = U2.UserId
                        WHERE AU.ActivityId = A.ActivityId
                        FOR XML PATH(''), TYPE).value('.', 'NVARCHAR(MAX)'), 1, 2, '') AS OtherUsers
                FROM Activities A
                JOIN Leads L ON A.LeadId = L.LeadId
                JOIN Areas AR ON L.AreaId = AR.AreaId
                JOIN Users U ON A.CreatedBy = U.UserId
                JOIN Groups G ON U.GroupId = G.GroupId
                WHERE A.IsActive = 1
                  AND (@AreaId IS NULL OR AR.AreaId = @AreaId)
                  AND (@UserId IS NULL OR U.UserId = @UserId)
                  AND (@GroupId IS NULL OR G.GroupId = @GroupId)
                  AND (@LeadStatus IS NULL OR A.LeadStatus = @LeadStatus)
                  AND (@TranDateFrom IS NULL OR A.ActivityDate >= @TranDateFrom)
                  AND (@TranDateTo IS NULL OR A.ActivityDate <= @TranDateTo)
                  AND (@NextFrom IS NULL OR A.NextActionDate >= @NextFrom)
                  AND (@NextTo IS NULL OR A.NextActionDate <= @NextTo)
                  AND (@LeadName IS NULL OR L.LeadName LIKE '%' + @LeadName + '%')" + dealerFilter + @"
                ORDER BY A.ActivityDate DESC
                OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@AreaId", (object)areaId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@UserId", (object)userId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@GroupId", (object)groupId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@LeadStatus", string.IsNullOrEmpty(leadStatus) ? (object)DBNull.Value : leadStatus);
                cmd.Parameters.AddWithValue("@TranDateFrom", (object)tranDateFrom ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@TranDateTo", (object)tranDateTo ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@NextFrom", (object)nextActionDateFrom ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@NextTo", (object)nextActionDateTo ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@LeadName", string.IsNullOrEmpty(leadName) ? (object)DBNull.Value : leadName);
                cmd.Parameters.AddWithValue("@Offset", (page - 1) * pageSize);
                cmd.Parameters.AddWithValue("@PageSize", pageSize);
                if (role == 3 || role == 4) cmd.Parameters.AddWithValue("@CurrentUserId", currentUserId);

                SqlDataReader dr = cmd.ExecuteReader();

                while (dr.Read())
                {
                    model.Reports.Add(new ActivityReport
                    {
                        UserName = dr["UserName"].ToString(),
                        GroupName = dr["GroupName"].ToString(),
                        AreaName = dr["AreaName"].ToString(),
                        LeadName = dr["LeadName"].ToString(),
                        ActivityDate = Convert.ToDateTime(dr["ActivityDate"]),
                        NextActionDate = dr["NextActionDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(dr["NextActionDate"]),
                        NextAction = dr["NextAction"].ToString(),
                        CreatedDate = Convert.ToDateTime(dr["CreatedDate"]),
                        OtherUsers = dr["OtherUsers"] == DBNull.Value ? "" : dr["OtherUsers"].ToString(),
                        LeadStatus = dr["LeadStatus"].ToString(),
                        Remarks = dr["Details"].ToString()
                    });
                }
            }

            LoadFilters();
            return View(model);
            
        }

        public ActionResult DownloadPdf(
            int? areaId,
            int? userId,
            int? groupId,
            string leadStatus,
            DateTime? tranDateFrom,
            DateTime? tranDateTo,
            DateTime? nextActionDateFrom,
            DateTime? nextActionDateTo,
            string leadName)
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

            var report = GetReportData(areaId, userId, groupId, leadStatus, tranDateFrom, tranDateTo, nextActionDateFrom, nextActionDateTo, leadName);

            using (var ms = new MemoryStream())
            {
                var doc = new Document(PageSize.A4.Rotate(), 24, 24, 24, 24);
                PdfWriter.GetInstance(doc, ms);
                doc.Open();

                var titleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14);
                var headerFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9);
                var textFont = FontFactory.GetFont(FontFactory.HELVETICA, 9);

                doc.Add(new Paragraph("Activity Report", titleFont));
                doc.Add(new Paragraph($"Generated: {DateTime.Now:dd-MM-yyyy HH:mm}", textFont));
                doc.Add(new Paragraph(" "));

                PdfPTable table = new PdfPTable(9) { WidthPercentage = 100 };
                table.SetWidths(new float[] { 1.2f, 1.2f, 1.5f, 1.1f, 1.1f, 1.5f, 1.1f, 1.1f, 2f });

                table.AddCell(new PdfPCell(new Phrase("User", headerFont)));
                table.AddCell(new PdfPCell(new Phrase("Group", headerFont)));
                table.AddCell(new PdfPCell(new Phrase("Lead", headerFont)));
                table.AddCell(new PdfPCell(new Phrase("Tran Date", headerFont)));
                table.AddCell(new PdfPCell(new Phrase("Next Action Date", headerFont)));
                table.AddCell(new PdfPCell(new Phrase("Next Action", headerFont)));
                table.AddCell(new PdfPCell(new Phrase("Status", headerFont)));
                table.AddCell(new PdfPCell(new Phrase("Area", headerFont)));
                table.AddCell(new PdfPCell(new Phrase("Remarks", headerFont)));

                foreach (var r in report)
                {
                    table.AddCell(new PdfPCell(new Phrase(r.UserName, textFont)));
                    table.AddCell(new PdfPCell(new Phrase(r.GroupName, textFont)));
                    table.AddCell(new PdfPCell(new Phrase(r.LeadName, textFont)));
                    table.AddCell(new PdfPCell(new Phrase(r.ActivityDate.ToString("dd-MM-yyyy"), textFont)));
                    table.AddCell(new PdfPCell(new Phrase(r.NextActionDate.HasValue ? r.NextActionDate.Value.ToString("dd-MM-yyyy") : "-", textFont)));
                    table.AddCell(new PdfPCell(new Phrase(r.NextAction, textFont)));
                    table.AddCell(new PdfPCell(new Phrase(r.LeadStatus, textFont)));
                    table.AddCell(new PdfPCell(new Phrase(r.AreaName, textFont)));
                    table.AddCell(new PdfPCell(new Phrase(r.Remarks ?? "", textFont)));
                }

                doc.Add(table);
                doc.Close();

                return File(ms.ToArray(), "application/pdf", "ActivityReport.pdf");
            }
        }

        // EXPORT TO EXCEL
        public ActionResult ExportToExcel(
            int? areaId,
            int? userId,
            int? groupId,
            string leadStatus,
            DateTime? tranDateFrom,
            DateTime? tranDateTo,
            DateTime? nextActionDateFrom,
            DateTime? nextActionDateTo,
            string leadName)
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

            var report = GetReportData(areaId, userId, groupId, leadStatus, tranDateFrom, tranDateTo, nextActionDateFrom, nextActionDateTo, leadName);

            // Create DataTable
            DataTable dt = new DataTable("ActivityReport");
            dt.Columns.Add("User Name", typeof(string));
            dt.Columns.Add("Group Name", typeof(string));
            dt.Columns.Add("Area Name", typeof(string));
            dt.Columns.Add("Lead Name", typeof(string));
            dt.Columns.Add("Activity Date", typeof(string));
            dt.Columns.Add("Next Action Date", typeof(string));
            dt.Columns.Add("Next Action", typeof(string));
            dt.Columns.Add("Lead Status", typeof(string));
            dt.Columns.Add("Other Users", typeof(string));
            dt.Columns.Add("Remarks", typeof(string));
            dt.Columns.Add("Created Date", typeof(string));

            foreach (var r in report)
            {
                DataRow row = dt.NewRow();
                row["User Name"] = r.UserName;
                row["Group Name"] = r.GroupName;
                row["Area Name"] = r.AreaName;
                row["Lead Name"] = r.LeadName;
                row["Activity Date"] = r.ActivityDate.ToString("dd-MMM-yyyy");
                row["Next Action Date"] = r.NextActionDate.HasValue ? r.NextActionDate.Value.ToString("dd-MMM-yyyy") : "-";
                row["Next Action"] = r.NextAction ?? "";
                row["Lead Status"] = r.LeadStatus;
                row["Other Users"] = r.OtherUsers ?? "";
                row["Remarks"] = r.Remarks ?? "";
                row["Created Date"] = r.CreatedDate.ToString("dd-MMM-yyyy HH:mm");
                dt.Rows.Add(row);
            }

            // Create GridView for export
            var grid = new GridView();
            grid.DataSource = dt;
            grid.DataBind();

            // Apply styling
            grid.HeaderRow.Style.Add("background-color", "#4472C4");
            grid.HeaderRow.Style.Add("color", "#FFFFFF");
            grid.HeaderRow.Style.Add("font-weight", "bold");
            grid.HeaderRow.Style.Add("text-align", "center");

            foreach (GridViewRow row in grid.Rows)
            {
                row.BackColor = System.Drawing.Color.White;
                row.Style.Add("text-align", "left");
                
                // Alternate row color
                if (row.RowIndex % 2 != 0)
                {
                    row.BackColor = System.Drawing.Color.FromArgb(240, 240, 240);
                }
            }

            // Generate filename
            string filterInfo = "";
            if (tranDateFrom.HasValue || tranDateTo.HasValue)
            {
                filterInfo = $"_{tranDateFrom?.ToString("yyyyMMdd") ?? ""}_{tranDateTo?.ToString("yyyyMMdd") ?? ""}";
            }
            
            string fileName = $"ActivityReport{filterInfo}_{DateTime.Now:yyyyMMdd_HHmmss}.xls";

            // Export to Excel
            Response.Clear();
            Response.Buffer = true;
            Response.ContentType = "application/vnd.ms-excel";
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

        private List<ActivityReport> GetReportData(
            int? areaId,
            int? userId,
            int? groupId,
            string leadStatus,
            DateTime? tranDateFrom,
            DateTime? tranDateTo,
            DateTime? nextActionDateFrom,
            DateTime? nextActionDateTo,
            string leadName)
        {
            List<ActivityReport> report = new List<ActivityReport>();
            int role = (int)Session["UserType"];
            int currentUserId = (int)Session["UserId"];

            string dealerFilter = (role == 3 || role == 4)
                ? @" AND (
                        L.CreatedBy = @CurrentUserId
                        OR EXISTS (
                            SELECT 1
                            FROM Activities AX
                            WHERE AX.LeadId = L.LeadId
                              AND AX.IsActive = 1
                              AND (
                                    AX.CreatedBy = @CurrentUserId
                                    OR EXISTS (
                                        SELECT 1
                                        FROM ActivityUsers AU2
                                        WHERE AU2.ActivityId = AX.ActivityId
                                          AND AU2.UserId = @CurrentUserId
                                    )
                                  )
                        )
                    )"
                : "";

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = @"
                SELECT 
                    U.UserName,
                    G.GroupName,
                    AR.AreaName,
                    L.LeadName,
                    A.ActivityDate,
                    A.NextActionDate,
                    A.NextAction,
                    A.CreatedDate,
                    A.LeadStatus,
                    A.Details,
                    STUFF((
                        SELECT ', ' + U2.UserName
                        FROM ActivityUsers AU
                        JOIN Users U2 ON AU.UserId = U2.UserId
                        WHERE AU.ActivityId = A.ActivityId
                        FOR XML PATH(''), TYPE).value('.', 'NVARCHAR(MAX)'), 1, 2, '') AS OtherUsers
                FROM Activities A
                JOIN Leads L ON A.LeadId = L.LeadId
                JOIN Areas AR ON L.AreaId = AR.AreaId
                JOIN Users U ON A.CreatedBy = U.UserId
                JOIN Groups G ON U.GroupId = G.GroupId
                WHERE A.IsActive = 1
                  AND (@AreaId IS NULL OR AR.AreaId = @AreaId)
                  AND (@UserId IS NULL OR U.UserId = @UserId)
                  AND (@GroupId IS NULL OR G.GroupId = @GroupId)
                  AND (@LeadStatus IS NULL OR A.LeadStatus = @LeadStatus)
                  AND (@TranDateFrom IS NULL OR A.ActivityDate >= @TranDateFrom)
                  AND (@TranDateTo IS NULL OR A.ActivityDate <= @TranDateTo)
                  AND (@NextFrom IS NULL OR A.NextActionDate >= @NextFrom)
                  AND (@NextTo IS NULL OR A.NextActionDate <= @NextTo)
                  AND (@LeadName IS NULL OR L.LeadName LIKE '%' + @LeadName + '%')" + dealerFilter + @"
                ORDER BY A.ActivityDate DESC";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@AreaId", (object)areaId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@UserId", (object)userId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@GroupId", (object)groupId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@LeadStatus", string.IsNullOrEmpty(leadStatus) ? (object)DBNull.Value : leadStatus);
                cmd.Parameters.AddWithValue("@TranDateFrom", (object)tranDateFrom ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@TranDateTo", (object)tranDateTo ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@NextFrom", (object)nextActionDateFrom ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@NextTo", (object)nextActionDateTo ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@LeadName", string.IsNullOrEmpty(leadName) ? (object)DBNull.Value : leadName);
                if (role == 3 || role == 4) cmd.Parameters.AddWithValue("@CurrentUserId", currentUserId);

                con.Open();
                SqlDataReader dr = cmd.ExecuteReader();

                while (dr.Read())
                {
                    report.Add(new ActivityReport
                    {
                        UserName = dr["UserName"].ToString(),
                        GroupName = dr["GroupName"].ToString(),
                        AreaName = dr["AreaName"].ToString(),
                        LeadName = dr["LeadName"].ToString(),
                        ActivityDate = Convert.ToDateTime(dr["ActivityDate"]),
                        NextActionDate = dr["NextActionDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(dr["NextActionDate"]),
                        NextAction = dr["NextAction"].ToString(),
                        CreatedDate = Convert.ToDateTime(dr["CreatedDate"]),
                        OtherUsers = dr["OtherUsers"] == DBNull.Value ? "" : dr["OtherUsers"].ToString(),
                        LeadStatus = dr["LeadStatus"].ToString(),
                        Remarks = dr["Details"].ToString()
                    });
                }
            }

            return report;
        }

        private void LoadFilters()
        {
            ViewBag.Areas = LoadAreas();
            ViewBag.Users = LoadUsers();
            ViewBag.Groups = LoadGroups();

            ViewBag.LeadStatuses = LeadStatusHelper.GetLeadStatusSelectList(includeAll: true);
        }
        private List<SelectListItem> LoadAreas()
        {
            List<SelectListItem> list = new List<SelectListItem>();
            list.Add(new SelectListItem { Text = "(All)", Value = "" });

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                SqlCommand cmd = new SqlCommand(
                    "SELECT AreaId, AreaName FROM Areas WHERE IsActive=1", con);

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
            return list;
        }
        private List<SelectListItem> LoadUsers()
        {
            List<SelectListItem> list = new List<SelectListItem>();
            list.Add(new SelectListItem { Text = "(All)", Value = "" });

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                SqlCommand cmd = new SqlCommand(
                    "SELECT UserId, UserName FROM Users WHERE IsActive=1", con);

                con.Open();
                SqlDataReader dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    list.Add(new SelectListItem
                    {
                        Value = dr["UserId"].ToString(),
                        Text = dr["UserName"].ToString()
                    });
                }
            }
            return list;
        }
        private List<SelectListItem> LoadGroups()
        {
            List<SelectListItem> list = new List<SelectListItem>();
            list.Add(new SelectListItem { Text = "(All)", Value = "" });

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                SqlCommand cmd = new SqlCommand(
                    "SELECT GroupId, GroupName FROM Groups WHERE IsActive=1", con);

                con.Open();
                SqlDataReader dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    list.Add(new SelectListItem
                    {
                        Value = dr["GroupId"].ToString(),
                        Text = dr["GroupName"].ToString()
                    });
                }
            }
            return list;
        }

    }
}