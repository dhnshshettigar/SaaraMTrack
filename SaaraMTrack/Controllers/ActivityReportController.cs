using SaaraMTrack.DAL;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using SaaraMTrack.Models;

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
            string leadName)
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


            List<ActivityReport> report = new List<ActivityReport>();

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
                  AND (@LeadName IS NULL OR L.LeadName LIKE '%' + @LeadName + '%')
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

            LoadFilters();
            return View(report);
            
        }
        private void LoadFilters()
        {
            ViewBag.Areas = LoadAreas();
            ViewBag.Users = LoadUsers();
            ViewBag.Groups = LoadGroups();

            ViewBag.LeadStatuses = new List<SelectListItem>
            {
                new SelectListItem{ Text="(All)", Value="" },
                new SelectListItem{ Text="Lead - Cold", Value="Lead - Cold" },
                new SelectListItem{ Text="Lead - Warm", Value="Lead - Warm" },
                new SelectListItem{ Text="Lead - Hot (Demo Pending)", Value="Lead - Hot (Demo Pending)" },
                new SelectListItem{ Text="Demo Over", Value="Demo Over" },
                new SelectListItem{ Text="Order", Value="Order" },
                new SelectListItem{ Text="Implemented", Value="Implemented" },
                new SelectListItem{ Text="Training", Value="Training" },
                new SelectListItem{ Text="Will Pay", Value="Will Pay" }
            };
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