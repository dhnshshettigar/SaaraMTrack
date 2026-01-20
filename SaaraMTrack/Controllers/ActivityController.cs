using SaaraMTrack.DAL;
using SaaraMTrack.Helpers;
using SaaraMTrack.Models;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Web.Mvc;

namespace SaaraMTrack.Controllers
{
    public class ActivityController : Controller
    {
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
            List<Activity> list = new List<Activity>();

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = @"
                    SELECT A.*, L.LeadName, U.UserName AS CreatedByName
                    FROM Activities A
                    JOIN Leads L ON A.LeadId = L.LeadId
                    JOIN Users U ON A.CreatedBy = U.UserId
                    WHERE A.IsActive = 1 AND A.LeadId = @LeadId
                    ORDER BY A.ActivityDate DESC";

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
            if (Session["UserType"] == null || (int)Session["UserType"] == 3)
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
                model.LeadId = leadId.Value;
            }

            LoadUsers();
            LoadLeads();   // 🔴 NEW

            return View(model);
        }

        // CREATE - POST
        [HttpPost]
        public ActionResult Create(Activity model)
        {
            if (Session["UserType"] == null || (int)Session["UserType"] == 3)
            {
                return RedirectToAction("Index", "Home");
            }

            if (!ModelState.IsValid)
            {
                LoadUsers();
                LoadLeads();
                return View(model);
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
                         LeadStatus, CreatedBy, CreatedDate, IsActive)
                        OUTPUT INSERTED.ActivityId
                        VALUES
                        (@LeadId, @ActivityDate, @Details, @NextAction, @NextActionDate,
                         @LeadStatus, @CreatedBy, GETDATE(), 1)";

                    SqlCommand insertCmd = new SqlCommand(insertQuery, con, tran);
                    insertCmd.Parameters.AddWithValue("@LeadId", model.LeadId);
                    insertCmd.Parameters.AddWithValue("@ActivityDate", model.ActivityDate);
                    insertCmd.Parameters.AddWithValue("@Details", model.Details ?? "");
                    insertCmd.Parameters.AddWithValue("@NextAction", model.NextAction ?? "");
                    insertCmd.Parameters.AddWithValue("@NextActionDate",
                        model.NextActionDate.HasValue ? (object)model.NextActionDate.Value : DBNull.Value);
                    insertCmd.Parameters.AddWithValue("@LeadStatus", model.LeadStatus);
                    insertCmd.Parameters.AddWithValue("@CreatedBy", 1); 

                    activityId = (int)insertCmd.ExecuteScalar();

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

        // DELETE (SOFT DELETE)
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
                    SELECT L.LeadId, L.LeadName, L.CompanyName, A.AreaName
                    FROM Leads L
                    LEFT JOIN Areas A ON L.AreaId = A.AreaId";

                SqlCommand cmd = new SqlCommand(query, con);
                con.Open();
                SqlDataReader reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    leads.Add(new SelectListItem
                    {
                        Value = reader["LeadId"].ToString(),
                        Text = $"{reader["LeadName"]} | {reader["CompanyName"]} | {reader["AreaName"]}"
                    });
                }
            }

            ViewBag.Leads = leads;
        }
    }
}
