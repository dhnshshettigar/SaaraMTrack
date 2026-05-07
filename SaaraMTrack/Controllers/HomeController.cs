using SaaraMTrack.DAL;
using SaaraMTrack.Models;
using SaaraMTrack.Helpers;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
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

            int role = Session["UserType"] != null ? (int)Session["UserType"] : 0;
            int userId = Session["UserId"] != null ? (int)Session["UserId"] : 0;

            DashboardViewModel model = new DashboardViewModel
            {
                RecentLeads = new List<RecentLeadViewModel>(),
                LeadStatusSummary = new List<LeadStatusSummary>(),
                MonthlyPayments = new List<MonthlyPaymentSummary>(),
                RecentNextActivities = new List<RecentNextActivityViewModel>()
            };

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                con.Open();

                string dealerLeadFilter = (role == 3 || role == 4)
                    ? @" AND (
                            L.CreatedBy = @UserId
                            OR EXISTS (
                                SELECT 1
                                FROM Activities A2
                                WHERE A2.LeadId = L.LeadId
                                  AND A2.IsActive = 1
                                  AND (
                                        A2.CreatedBy = @UserId
                                        OR EXISTS (
                                            SELECT 1
                                            FROM ActivityUsers AU
                                            WHERE AU.ActivityId = A2.ActivityId
                                              AND AU.UserId = @UserId
                                        )
                                      )
                            )
                        )"
                    : "";

                // Total Leads
                var totalLeadsCmd = new SqlCommand("SELECT COUNT(*) FROM Leads L WHERE L.IsActive=1" + dealerLeadFilter, con);
                if (role == 3 || role == 4) totalLeadsCmd.Parameters.AddWithValue("@UserId", userId);
                model.TotalLeads = Convert.ToInt32(totalLeadsCmd.ExecuteScalar());

                // Total Activities
                string totalActivitiesQuery = (role == 3 || role == 4)
                    ? @"SELECT COUNT(*)
                       FROM Activities A
                       JOIN Leads L ON L.LeadId = A.LeadId
                       WHERE A.IsActive = 1 AND L.IsActive = 1" + dealerLeadFilter
                    : "SELECT COUNT(*) FROM Activities WHERE IsActive=1";
                var totalActivitiesCmd = new SqlCommand(totalActivitiesQuery, con);
                if (role == 3 || role == 4) totalActivitiesCmd.Parameters.AddWithValue("@UserId", userId);
                model.TotalActivities = Convert.ToInt32(totalActivitiesCmd.ExecuteScalar());

                // Total Transactions
                string totalTransactionsQuery = (role == 3 || role == 4)
                    ? @"SELECT COUNT(*)
                       FROM Transactions T
                       JOIN Leads L ON L.LeadId = T.LeadId
                       WHERE T.IsActive=1 AND L.IsActive=1" + dealerLeadFilter
                    : "SELECT COUNT(*) FROM Transactions WHERE IsActive=1";
                var totalTransactionsCmd = new SqlCommand(totalTransactionsQuery, con);
                if (role == 3 || role == 4) totalTransactionsCmd.Parameters.AddWithValue("@UserId", userId);
                model.TotalTransactions = Convert.ToInt32(totalTransactionsCmd.ExecuteScalar());

                // Payment summary
                string totalPaidQuery = (role == 3 || role == 4)
                    ? @"SELECT ISNULL(SUM(T.AdvancePaid), 0)
                       FROM Transactions T
                       JOIN Leads L ON L.LeadId = T.LeadId
                       WHERE T.IsActive=1 AND L.IsActive=1" + dealerLeadFilter
                    : "SELECT ISNULL(SUM(AdvancePaid), 0) FROM Transactions WHERE IsActive=1";
                var totalPaidCmd = new SqlCommand(totalPaidQuery, con);
                if (role == 3 || role == 4) totalPaidCmd.Parameters.AddWithValue("@UserId", userId);
                model.TotalPaid = Convert.ToDecimal(totalPaidCmd.ExecuteScalar());

                string outstandingQuery = (role == 3 || role == 4)
                    ? @"
                        SELECT ISNULL(SUM(CASE WHEN LP.TotalPayable - ISNULL(TP.TotalPaid, 0) > 0
                                               THEN LP.TotalPayable - ISNULL(TP.TotalPaid, 0)
                                               ELSE 0 END), 0)
                        FROM LeadPricing LP
                        JOIN Leads L ON L.LeadId = LP.LeadId
                        LEFT JOIN (
                            SELECT LeadId, SUM(AdvancePaid) AS TotalPaid
                            FROM Transactions
                            WHERE IsActive = 1
                            GROUP BY LeadId
                        ) TP ON LP.LeadId = TP.LeadId
                        WHERE L.IsActive = 1" + dealerLeadFilter
                    : @"
                        SELECT ISNULL(SUM(CASE WHEN LP.TotalPayable - ISNULL(TP.TotalPaid, 0) > 0
                                               THEN LP.TotalPayable - ISNULL(TP.TotalPaid, 0)
                                               ELSE 0 END), 0)
                        FROM LeadPricing LP
                        LEFT JOIN (
                            SELECT LeadId, SUM(AdvancePaid) AS TotalPaid
                            FROM Transactions
                            WHERE IsActive = 1
                            GROUP BY LeadId
                        ) TP ON LP.LeadId = TP.LeadId";

                var outstandingCmd = new SqlCommand(outstandingQuery, con);
                if (role == 3 || role == 4) outstandingCmd.Parameters.AddWithValue("@UserId", userId);
                model.TotalOutstanding = Convert.ToDecimal(outstandingCmd.ExecuteScalar());

                // Recent 5 Leads with latest status
                string query = @"
                    SELECT TOP 5 
                        L.LeadId,
                        L.LeadName,
                        A.AreaName,
                        ISNULL(NULLIF(L.CurrentStatus, ''), 'New') AS LeadStatus
                    FROM Leads L
                    JOIN Areas A ON L.AreaId = A.AreaId
                    WHERE L.IsActive = 1" + dealerLeadFilter + @"
                    ORDER BY L.CreatedDate DESC";

                SqlCommand cmd = new SqlCommand(query, con);
                if (role == 3 || role == 4) cmd.Parameters.AddWithValue("@UserId", userId);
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

                dr.Close();

                // Recent Next Activities (upcoming + overdue)
                string nextActivitiesQuery = @"
                    SELECT TOP 8
                        A.ActivityId,
                        A.LeadId,
                        L.LeadName,
                        A.NextAction,
                        A.NextActionDate,
                        ISNULL(NULLIF(L.CurrentStatus, ''), 'New') AS LeadStatus,
                        U.UserName AS CreatedByName
                    FROM Activities A
                    JOIN Leads L ON A.LeadId = L.LeadId
                    JOIN Users U ON A.CreatedBy = U.UserId
                    WHERE A.IsActive = 1
                      AND L.IsActive = 1
                      AND A.NextActionDate IS NOT NULL
                      AND ISNULL(LTRIM(RTRIM(A.NextAction)), '') <> ''" + dealerLeadFilter + @"
                    ORDER BY
                        CASE
                            WHEN CAST(A.NextActionDate AS DATE) < CAST(GETDATE() AS DATE) THEN 0
                            WHEN CAST(A.NextActionDate AS DATE) = CAST(GETDATE() AS DATE) THEN 1
                            ELSE 2
                        END,
                        A.NextActionDate ASC,
                        A.CreatedDate DESC";

                SqlCommand nextActivitiesCmd = new SqlCommand(nextActivitiesQuery, con);
                if (role == 3 || role == 4) nextActivitiesCmd.Parameters.AddWithValue("@UserId", userId);
                SqlDataReader nextActivitiesReader = nextActivitiesCmd.ExecuteReader();

                while (nextActivitiesReader.Read())
                {
                    model.RecentNextActivities.Add(new RecentNextActivityViewModel
                    {
                        ActivityId = Convert.ToInt32(nextActivitiesReader["ActivityId"]),
                        LeadId = Convert.ToInt32(nextActivitiesReader["LeadId"]),
                        LeadName = nextActivitiesReader["LeadName"].ToString(),
                        NextAction = nextActivitiesReader["NextAction"].ToString(),
                        NextActionDate = Convert.ToDateTime(nextActivitiesReader["NextActionDate"]),
                        LeadStatus = nextActivitiesReader["LeadStatus"].ToString(),
                        CreatedByName = nextActivitiesReader["CreatedByName"].ToString()
                    });
                }

                nextActivitiesReader.Close();

                // Lead status summary
                var statusCounts = LeadStatusHelper.GetStatuses()
                    .ToDictionary(status => status, status => 0, StringComparer.OrdinalIgnoreCase);

                string statusQuery = @"
                    SELECT ISNULL(NULLIF(L.CurrentStatus, ''), 'New') AS LeadStatus
                    FROM Leads L
                    WHERE L.IsActive = 1" + dealerLeadFilter;

                SqlCommand statusCmd = new SqlCommand(statusQuery, con);
                if (role == 3 || role == 4) statusCmd.Parameters.AddWithValue("@UserId", userId);
                SqlDataReader statusReader = statusCmd.ExecuteReader();

                while (statusReader.Read())
                {
                    string status = statusReader["LeadStatus"].ToString();
                    if (!statusCounts.ContainsKey(status))
                    {
                        status = "New";
                    }

                    statusCounts[status] = statusCounts[status] + 1;
                }

                statusReader.Close();

                model.LeadStatusSummary.Add(new LeadStatusSummary { Status = "New", Count = statusCounts["New"], Color = "#94a3b8" });
                model.LeadStatusSummary.Add(new LeadStatusSummary { Status = "Qualified", Count = statusCounts["Qualified"], Color = "#0ea5e9" });
                model.LeadStatusSummary.Add(new LeadStatusSummary { Status = "Demo Scheduled", Count = statusCounts["Demo Scheduled"], Color = "#f59e0b" });
                model.LeadStatusSummary.Add(new LeadStatusSummary { Status = "Demo Completed", Count = statusCounts["Demo Completed"], Color = "#a855f7" });
                model.LeadStatusSummary.Add(new LeadStatusSummary { Status = "Proposal Sent", Count = statusCounts["Proposal Sent"], Color = "#22c55e" });
                model.LeadStatusSummary.Add(new LeadStatusSummary { Status = "Negotiation", Count = statusCounts["Negotiation"], Color = "#f97316" });
                model.LeadStatusSummary.Add(new LeadStatusSummary { Status = "Won", Count = statusCounts["Won"], Color = "#10b981" });
                model.LeadStatusSummary.Add(new LeadStatusSummary { Status = "Lost", Count = statusCounts["Lost"], Color = "#ef4444" });
                model.LeadStatusSummary.Add(new LeadStatusSummary { Status = "Implemented", Count = statusCounts["Implemented"], Color = "#6366f1" });
                model.LeadStatusSummary.Add(new LeadStatusSummary { Status = "Paid", Count = statusCounts["Paid"], Color = "#14b8a6" });

                // Monthly paid & outstanding (last 12 months)
                var startMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-11);
                var months = Enumerable.Range(0, 12)
                    .Select(i => startMonth.AddMonths(i))
                    .ToList();

                var paidByMonth = months.ToDictionary(m => m, m => 0m);
                var payableByMonth = months.ToDictionary(m => m, m => 0m);
                var outstandingByMonth = months.ToDictionary(m => m, m => 0m);

                // Paid per transaction month
                string paidQuery = @"
                    SELECT T.TransactionDate, T.AdvancePaid
                    FROM Transactions T
                    JOIN Leads L ON L.LeadId = T.LeadId
                    WHERE T.IsActive = 1
                      AND T.TransactionDate >= @StartDate
                      AND L.IsActive = 1" + dealerLeadFilter;

                SqlCommand paidCmd = new SqlCommand(paidQuery, con);
                paidCmd.Parameters.AddWithValue("@StartDate", startMonth);
                if (role == 3 || role == 4) paidCmd.Parameters.AddWithValue("@UserId", userId);
                SqlDataReader paidReader = paidCmd.ExecuteReader();

                while (paidReader.Read())
                {
                    var date = Convert.ToDateTime(paidReader["TransactionDate"]);
                    var monthKey = new DateTime(date.Year, date.Month, 1);
                    if (paidByMonth.ContainsKey(monthKey))
                    {
                        paidByMonth[monthKey] += paidReader["AdvancePaid"] == DBNull.Value
                            ? 0m
                            : Convert.ToDecimal(paidReader["AdvancePaid"]);
                    }
                }

                paidReader.Close();

                // Payable per lead based on first transaction date
                string leadTotalsQuery = @"
                    SELECT T.LeadId,
                           MIN(T.TransactionDate) AS FirstTranDate,
                           SUM(T.AdvancePaid) AS TotalPaid
                    FROM Transactions T
                    JOIN Leads L ON L.LeadId = T.LeadId
                    WHERE T.IsActive = 1
                      AND L.IsActive = 1" + dealerLeadFilter + @"
                    GROUP BY T.LeadId";

                SqlCommand leadTotalsCmd = new SqlCommand(leadTotalsQuery, con);
                if (role == 3 || role == 4) leadTotalsCmd.Parameters.AddWithValue("@UserId", userId);
                SqlDataReader leadTotalsReader = leadTotalsCmd.ExecuteReader();

                var leadTotals = new Dictionary<int, (DateTime FirstDate, decimal TotalPaid)>();
                while (leadTotalsReader.Read())
                {
                    int leadId = Convert.ToInt32(leadTotalsReader["LeadId"]);
                    DateTime firstDate = Convert.ToDateTime(leadTotalsReader["FirstTranDate"]);
                    decimal totalPaid = leadTotalsReader["TotalPaid"] == DBNull.Value ? 0m : Convert.ToDecimal(leadTotalsReader["TotalPaid"]);
                    leadTotals[leadId] = (firstDate, totalPaid);
                }

                leadTotalsReader.Close();

                string pricingQuery = "SELECT LP.LeadId, LP.TotalPayable FROM LeadPricing LP JOIN Leads L ON L.LeadId = LP.LeadId WHERE L.IsActive = 1" + dealerLeadFilter;
                SqlCommand pricingCmd = new SqlCommand(pricingQuery, con);
                if (role == 3 || role == 4) pricingCmd.Parameters.AddWithValue("@UserId", userId);
                SqlDataReader pricingReader = pricingCmd.ExecuteReader();

                while (pricingReader.Read())
                {
                    int leadId = Convert.ToInt32(pricingReader["LeadId"]);
                    if (!leadTotals.ContainsKey(leadId))
                        continue;

                    var leadInfo = leadTotals[leadId];
                    var monthKey = new DateTime(leadInfo.FirstDate.Year, leadInfo.FirstDate.Month, 1);
                    if (!payableByMonth.ContainsKey(monthKey))
                        continue;

                    decimal totalPayable = pricingReader["TotalPayable"] == DBNull.Value ? 0m : Convert.ToDecimal(pricingReader["TotalPayable"]);
                    payableByMonth[monthKey] += totalPayable;

                    decimal remaining = totalPayable - leadInfo.TotalPaid;
                    if (remaining < 0) remaining = 0;
                    outstandingByMonth[monthKey] += remaining;
                }

                pricingReader.Close();

                foreach (var month in months)
                {
                    model.MonthlyPayments.Add(new MonthlyPaymentSummary
                    {
                        MonthLabel = month.ToString("MMM"),
                        Paid = paidByMonth[month],
                        Outstanding = outstandingByMonth[month],
                        TotalPayable = payableByMonth[month]
                    });
                }
            }

            return View(model);
        }
    }
}
