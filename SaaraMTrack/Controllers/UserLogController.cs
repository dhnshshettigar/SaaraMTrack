using SaaraMTrack.DAL;
using SaaraMTrack.Models;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Web.Mvc;

namespace SaaraMTrack.Controllers
{
    public class UserLogController : Controller
    {
        public ActionResult Index(
            int? userId,
            string actionType,
            DateTime? fromDate,
            DateTime? toDate,
            int page = 1,
            int pageSize = 10)
        {
            
            int role = Session["UserType"] != null ? (int)Session["UserType"] : 0;
            if (role != 1 && role != 2)
                return RedirectToAction("Index", "Home");

            UserLogReportViewModel model = new UserLogReportViewModel
            {
                Logs = new List<UserLogViewModel>(),
                CurrentPage = page,
                PageSize = pageSize,
                UserId = userId,
                ActionType = actionType,
                FromDate = fromDate,
                ToDate = toDate
            };

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                con.Open();

                // 1️⃣ TOTAL COUNT (for pagination)
                string countQuery = @"
                    SELECT COUNT(*)
                    FROM UserLogs
                    WHERE IsActive = 1
                      AND (@UserId IS NULL OR UserId = @UserId)
                      AND (@ActionType IS NULL OR ActionType = @ActionType)
                      AND (@FromDate IS NULL OR TranDate >= @FromDate)
                      AND (@ToDate IS NULL OR TranDate <= @ToDate)";

                SqlCommand countCmd = new SqlCommand(countQuery, con);
                countCmd.Parameters.AddWithValue("@UserId", (object)userId ?? DBNull.Value);
                countCmd.Parameters.AddWithValue("@ActionType", string.IsNullOrEmpty(actionType) ? (object)DBNull.Value : actionType);
                countCmd.Parameters.AddWithValue("@FromDate", (object)fromDate ?? DBNull.Value);
                countCmd.Parameters.AddWithValue("@ToDate", (object)toDate ?? DBNull.Value);

                model.TotalRecords = Convert.ToInt32(countCmd.ExecuteScalar());

                // 2️⃣ DATA QUERY (paged)
                string dataQuery = @"
                    SELECT *
                    FROM UserLogs
                    WHERE IsActive = 1
                      AND (@UserId IS NULL OR UserId = @UserId)
                      AND (@ActionType IS NULL OR ActionType = @ActionType)
                      AND (@FromDate IS NULL OR TranDate >= @FromDate)
                      AND (@ToDate IS NULL OR TranDate <= @ToDate)
                    ORDER BY EditDate DESC
                    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

                SqlCommand cmd = new SqlCommand(dataQuery, con);
                cmd.Parameters.AddWithValue("@UserId", (object)userId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@ActionType", string.IsNullOrEmpty(actionType) ? (object)DBNull.Value : actionType);
                cmd.Parameters.AddWithValue("@FromDate", (object)fromDate ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@ToDate", (object)toDate ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Offset", (page - 1) * pageSize);
                cmd.Parameters.AddWithValue("@PageSize", pageSize);

                SqlDataReader dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    model.Logs.Add(new UserLogViewModel
                    {
                        LogId = Convert.ToInt32(dr["LogId"]),
                        UserName = dr["UserName"].ToString(),
                        ActionType = dr["ActionType"].ToString(),
                        ActionDetail = dr["ActionDetail"].ToString(),
                        TranDate = Convert.ToDateTime(dr["TranDate"]),
                        EditDate = Convert.ToDateTime(dr["EditDate"]),
                        IPAddress = dr["IPAddress"]?.ToString()
                    });
                }
            }

            LoadUsers();

            return View(model);
        }

        private void LoadUsers()
        {
            List<SelectListItem> users = new List<SelectListItem>
            {
                new SelectListItem { Text = "All", Value = "" }
            };

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                SqlCommand cmd = new SqlCommand(
                    "SELECT UserId, UserName FROM Users WHERE IsActive = 1",
                    con);

                con.Open();
                SqlDataReader dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    users.Add(new SelectListItem
                    {
                        Value = dr["UserId"].ToString(),
                        Text = dr["UserName"].ToString()
                    });
                }
            }

            ViewBag.Users = users;
        }
    }
}
