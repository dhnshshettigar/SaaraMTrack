using SaaraMTrack.DAL;
using SaaraMTrack.Models;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Web;
using System.Web.Mvc;
using System.Web.UI.WebControls.WebParts;

namespace SaaraMTrack.Controllers
{
    public class ProductFamilyController : Controller
    {
       // string connStr = ConfigurationManager.ConnectionStrings["SaaraMTrackDb"].ConnectionString
        // GET: ProductFamily
        public ActionResult Index(int page = 1, int pageSize = 10)
        {

            if (Session["UserId"] == null)
            {
                return RedirectToAction("Login", "Account");
            }
            if (Session["UserType"] == null || ((int)Session["UserType"] != 1 && (int)Session["UserType"] != 2))
            {
                return RedirectToAction("Index", "Home");
            }

            var model = new PagedResult<ProductFamily>
            {
                CurrentPage = page,
                PageSize = pageSize
            };

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                con.Open();
                string countQuery = "Select COUNT(*) from ProductFamilies where IsActive=1";
                SqlCommand countCmd = new SqlCommand(countQuery, con);
                model.TotalRecords = Convert.ToInt32(countCmd.ExecuteScalar());

                string query = "Select * from ProductFamilies where IsActive=1 ORDER BY ProductFamilyName OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@Offset", (page - 1) * pageSize);
                cmd.Parameters.AddWithValue("@PageSize", pageSize);
                SqlDataReader reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    model.Items.Add(new ProductFamily
                    {
                        ProductFamilyId = (int)reader["ProductFamilyId"],
                        ProductFamilyName = reader["ProductFamilyName"].ToString()
                    });
                }
            }
                return View(model);
        }
        
        //Get - Create
        public ActionResult Create()
        {
            if (Session["UserType"] == null || ((int)Session["UserType"] != 1 && (int)Session["UserType"] != 2))
            {
                return RedirectToAction("Index", "Home");
            }

            return View();
        }

        //Post - Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(ProductFamily model)
        {
            if (Session["UserType"] == null || ((int)Session["UserType"] != 1 && (int)Session["UserType"] != 2))
            {
                return RedirectToAction("Index", "Home");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            using (SqlConnection con = DbHelper.GetConnectionString()) { 
                con.Open();
                string query = "Insert into ProductFamilies (ProductFamilyName, IsActive) values (@Name, 1)";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@Name", model.ProductFamilyName);
                cmd.ExecuteNonQuery();
            }

                return RedirectToAction("Index");
        }

        //Post - edit
        public ActionResult Edit(int id) {
            if (Session["UserType"] == null || ((int)Session["UserType"] != 1 && (int)Session["UserType"] != 2))
            {
                return RedirectToAction("Index", "Home");
            }

            ProductFamily model = new ProductFamily();

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                con.Open();
                string query = "Select * from ProductFamilies where ProductFamilyId=@id";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@id", id);

                SqlDataReader reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    model.ProductFamilyId = (int)reader["ProductFamilyId"];
                    model.ProductFamilyName = reader["ProductFamilyName"].ToString();
                }
            }
            return View(model);
        }

        //Post - edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(ProductFamily model) {
            if (Session["UserType"] == null || ((int)Session["UserType"] != 1 && (int)Session["UserType"] != 2))
            {
                return RedirectToAction("Index", "Home");
            }

            if (!ModelState.IsValid)
                { return View(model); }

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                con.Open();
                string query = "update ProductFamilies set ProductFamilyName=@Name where ProductFamilyId=@Id";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@Name", model.ProductFamilyName);
                cmd.Parameters.AddWithValue("@Id", model.ProductFamilyId);
                cmd.ExecuteNonQuery();

            }
                return RedirectToAction("Index");
        }

        //Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            if (Session["UserType"] == null || ((int)Session["UserType"] != 1 && (int)Session["UserType"] != 2))
            {
                return RedirectToAction("Index", "Home");
            }

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                con.Open();
                string query = "Update ProductFamilies set IsActive=0 where ProductFamilyId=@id";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
            return RedirectToAction("Index");
        }
    }
}