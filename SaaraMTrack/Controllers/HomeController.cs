using SaaraMTrack.DAL;
using SaaraMTrack.Models;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Web.Mvc;

namespace SaaraMTrack.Controllers
{
    public class HomeController : Controller
    {
        public ActionResult Index()
        {
            if (Session["UserId"] == null)
            {
                return RedirectToAction("Login", "Account");
            }

            DashboardViewModel model = new DashboardViewModel
            {
                RecentLeads = new List<RecentLeadViewModel>()
            };

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                con.Open();

                // Total Leads
                model.TotalLeads = Convert.ToInt32(
                    new SqlCommand("SELECT COUNT(*) FROM Leads WHERE IsActive=1", con)
                        .ExecuteScalar());

                // Total Activities
                model.TotalActivities = Convert.ToInt32(
                    new SqlCommand("SELECT COUNT(*) FROM Activities WHERE IsActive=1", con)
                        .ExecuteScalar());

                // Total Transactions
                model.TotalTransactions = Convert.ToInt32(
                    new SqlCommand("SELECT COUNT(*) FROM Transactions", con)
                        .ExecuteScalar());

                // Recent 5 Leads with latest status
                string query = @"
                    SELECT TOP 5 
                        L.LeadId,
                        L.LeadName,
                        A.AreaName,
                        ISNULL(ACT.LeadStatus, 'Open') AS LeadStatus
                    FROM Leads L
                    JOIN Areas A ON L.AreaId = A.AreaId
                    OUTER APPLY (
                        SELECT TOP 1 LeadStatus
                        FROM Activities
                        WHERE LeadId = L.LeadId AND IsActive = 1
                        ORDER BY ActivityDate DESC
                    ) ACT
                    WHERE L.IsActive = 1
                    ORDER BY L.CreatedDate DESC";

                SqlCommand cmd = new SqlCommand(query, con);
                SqlDataReader dr = cmd.ExecuteReader();

                while (dr.Read())
                {
                    model.RecentLeads.Add(new RecentLeadViewModel
                    {
                        LeadId = Convert.ToInt32(dr["LeadId"]),
                        LeadName = dr["LeadName"].ToString(),
                        AreaName = dr["AreaName"].ToString(),
                        LeadStatus = dr["LeadStatus"].ToString()
                    });
                }
            }

            return View(model);
        }
    }
}
