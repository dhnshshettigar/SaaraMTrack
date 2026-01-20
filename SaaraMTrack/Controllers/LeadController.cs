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
        //string connStr = ConfigurationManager.ConnectionStrings["SaaraMTrackDb"].ConnectionString;
        // GET: Lead
        public ActionResult Index()
        {
            if (Session["UserId"] == null)
            {
                return RedirectToAction("Login", "Account");
            }

            List<Lead> leads = new List<Lead>();

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                con.Open();
                string query = @"Select L.* , A.AreaName, P.ProductName,
                                LA.LeadStatus AS CurrentStatus,
                                LA.ActivityDate AS LastActivityDate
                                from Leads L 
                                join Areas A on L.AreaId = A.AreaId
                                join Products P on L.ProductId = P.ProductId
                                OUTER APPLY (
                                    SELECT TOP 1 LeadStatus, ActivityDate
                                    FROM Activities
                                    WHERE LeadId = L.LeadId AND IsActive = 1
                                    ORDER BY ActivityDate DESC
                                ) LA
                                where L.IsActive=1";
                SqlCommand cmd = new SqlCommand(query, con);
                SqlDataReader dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    leads.Add(new Lead {
                        LeadId = Convert.ToInt32(dr["LeadId"]),
                        LeadName = dr["LeadName"].ToString(),

                        AreaName = dr["AreaName"].ToString(),
                        ProductName = dr["ProductName"].ToString(),

                        Business = dr["Business"] == DBNull.Value ? "" : dr["Business"].ToString(),
                        CompanyName = dr["CompanyName"] == DBNull.Value ? "" : dr["CompanyName"].ToString(),
                        CompanyAddress = dr["CompanyAddress"] == DBNull.Value ? "" : dr["CompanyAddress"].ToString(),
                        ContactDetails = dr["ContactDetails"] == DBNull.Value ? "" : dr["ContactDetails"].ToString(),
                        ContactPerson = dr["ContactPerson"] == DBNull.Value ? "" : dr["ContactPerson"].ToString(),

                        MobileNumber = dr["MobileNumber"] == DBNull.Value ? "" : dr["MobileNumber"].ToString(),
                        EmailId = dr["EmailId"] == DBNull.Value ? "" : dr["EmailId"].ToString(),

                        StartDate = Convert.ToDateTime(dr["StartDate"]),
                        CurrentStatus = dr["CurrentStatus"] == DBNull.Value ? "New" : dr["CurrentStatus"].ToString(),
                        LastActivityDate = dr["LastActivityDate"] == DBNull.Value
                            ? (DateTime?)null
                            : Convert.ToDateTime(dr["LastActivityDate"])

                        });
                }

            }
            return View(leads);
        }

        // CREATE - GET
        public ActionResult Create()
        {
            LoadAreas();
            LoadProducts();
            return View();
        }

        // CREATE - POST
        [HttpPost]
        public ActionResult Create(Lead model)
        {
            if (!ModelState.IsValid)
            {
                LoadAreas();
                LoadProducts();
                return View(model);
            }

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = @"
                    INSERT INTO Leads
                    (LeadName, AreaId, ProductId, StartDate, Business,
                     CompanyName, CompanyAddress, ContactDetails,
                     ContactPerson, MobileNumber, EmailId,
                     CreatedBy, CreatedDate, IsActive)
                    VALUES
                    (@LeadName, @AreaId, @ProductId, @StartDate, @Business,
                     @CompanyName, @CompanyAddress, @ContactDetails,
                     @ContactPerson, @MobileNumber, @EmailId,
                     @CreatedBy, GETDATE(), 1)";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@LeadName", model.LeadName);
                cmd.Parameters.AddWithValue("@AreaId", model.AreaId);
                cmd.Parameters.AddWithValue("@ProductId", model.ProductId);
                cmd.Parameters.AddWithValue("@StartDate", model.StartDate);
                cmd.Parameters.AddWithValue("@Business", model.Business ?? "");
                cmd.Parameters.AddWithValue("@CompanyName", model.CompanyName);
                cmd.Parameters.AddWithValue("@CompanyAddress", model.CompanyAddress ?? "");
                cmd.Parameters.AddWithValue("@ContactDetails", model.ContactDetails ?? "");
                cmd.Parameters.AddWithValue("@ContactPerson", model.ContactPerson ?? "");
                cmd.Parameters.AddWithValue("@MobileNumber", model.MobileNumber ?? "");
                cmd.Parameters.AddWithValue("@EmailId", model.EmailId ?? "");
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

        //Edit - get
        public ActionResult Edit(int id)
        {
            Lead model = new Lead();

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = "SELECT * FROM Leads WHERE LeadId=@LeadId";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@LeadId", id);

                con.Open();
                SqlDataReader dr = cmd.ExecuteReader();

                if (dr.Read())
                {
                    model.LeadId = Convert.ToInt32(dr["LeadId"]);
                    model.LeadName = dr["LeadName"].ToString();
                    model.AreaId = Convert.ToInt32(dr["AreaId"]);
                    model.ProductId = Convert.ToInt32(dr["ProductId"]);
                    model.StartDate = Convert.ToDateTime(dr["StartDate"]);
                    model.Business = dr["Business"]?.ToString();
                    model.CompanyName = dr["CompanyName"]?.ToString();
                    model.CompanyAddress = dr["CompanyAddress"]?.ToString();
                    model.ContactDetails = dr["ContactDetails"]?.ToString();
                    model.ContactPerson = dr["ContactPerson"]?.ToString();
                    model.MobileNumber = dr["MobileNumber"]?.ToString();
                    model.EmailId = dr["EmailId"]?.ToString();
                }
            }

            LoadAreas();
            LoadProducts();

            return View(model);
        }

        //Edit - post
        [HttpPost]
        public ActionResult Edit(Lead model)
        {
            if (!ModelState.IsValid)
            {
                LoadAreas();
                LoadProducts();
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
                Business=@Business,
                CompanyName=@CompanyName,
                CompanyAddress=@CompanyAddress,
                ContactDetails=@ContactDetails,
                ContactPerson=@ContactPerson,
                MobileNumber=@MobileNumber,
                EmailId=@EmailId
            WHERE LeadId=@LeadId";

                SqlCommand cmd = new SqlCommand(query, con);

                cmd.Parameters.AddWithValue("@LeadId", model.LeadId);
                cmd.Parameters.AddWithValue("@LeadName", model.LeadName);
                cmd.Parameters.AddWithValue("@AreaId", model.AreaId);
                cmd.Parameters.AddWithValue("@ProductId", model.ProductId);
                cmd.Parameters.AddWithValue("@StartDate", model.StartDate);
                cmd.Parameters.AddWithValue("@Business", model.Business ?? "");
                cmd.Parameters.AddWithValue("@CompanyName", model.CompanyName ?? "");
                cmd.Parameters.AddWithValue("@CompanyAddress", model.CompanyAddress ?? "");
                cmd.Parameters.AddWithValue("@ContactDetails", model.ContactDetails ?? "");
                cmd.Parameters.AddWithValue("@ContactPerson", model.ContactPerson ?? "");
                cmd.Parameters.AddWithValue("@MobileNumber", model.MobileNumber ?? "");
                cmd.Parameters.AddWithValue("@EmailId", model.EmailId ?? "");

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

        // Delete 
        public ActionResult Delete(int id)
        {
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