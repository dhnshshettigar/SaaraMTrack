using SaaraMTrack.DAL;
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
    public class ProductController : Controller
    {
        // GET: Product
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

            var model = new PagedResult<Product>
            {
                CurrentPage = page,
                PageSize = pageSize
            };

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string countQuery = "SELECT COUNT(*) FROM Products WHERE IsActive = 1";
                SqlCommand countCmd = new SqlCommand(countQuery, con);
                con.Open();
                model.TotalRecords = Convert.ToInt32(countCmd.ExecuteScalar());

                string query = @"
            SELECT P.*, PF.ProductFamilyName
            FROM Products P
            JOIN ProductFamilies PF ON P.ProductFamilyId = PF.ProductFamilyId
            WHERE P.IsActive = 1
            ORDER BY P.ProductName
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@Offset", (page - 1) * pageSize);
                cmd.Parameters.AddWithValue("@PageSize", pageSize);
                SqlDataReader dr = cmd.ExecuteReader();

                while (dr.Read())
                {
                    model.Items.Add(new Product
                    {
                        ProductId = Convert.ToInt32(dr["ProductId"]),
                        ProductName = dr["ProductName"].ToString(),
                        ProductFamilyId = Convert.ToInt32(dr["ProductFamilyId"]),
                        ProductFamilyName = dr["ProductFamilyName"].ToString(),
                        Description = dr["Description"]?.ToString(),
                        DealerPriceBt = Convert.ToDecimal(dr["DealerPriceBt"]),
                        EndUserPriceBt = Convert.ToDecimal(dr["EndUserPriceBt"]),
                        BoxPriceBt = Convert.ToDecimal(dr["BoxPriceBt"])
                    });
                }
            }

            return View(model);
        }

        // CREATE - GET
        public ActionResult Create()
        {
            if (Session["UserType"] == null || ((int)Session["UserType"] != 1 && (int)Session["UserType"] != 2))
            {
                return RedirectToAction("Index", "Home");
            }

            LoadProductFamilies();
            return View();
        }

        //Create - post
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Product model)
        {
            if (Session["UserType"] == null || ((int)Session["UserType"] != 1 && (int)Session["UserType"] != 2))
            {
                return RedirectToAction("Index", "Home");
            }

            if (!ModelState.IsValid)
            {
                LoadProductFamilies();
                return View(model);
            }

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = @"
            INSERT INTO Products
            (ProductFamilyId, ProductName, Description,
             DealerPriceBt, EndUserPriceBt, BoxPriceBt, IsActive)
            VALUES
            (@FamilyId, @Name, @Desc,
             @Dealer, @EndUser, @Box, 1)";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@FamilyId", model.ProductFamilyId);
                cmd.Parameters.AddWithValue("@Name", model.ProductName);
                cmd.Parameters.AddWithValue("@Desc", model.Description ?? "");
                cmd.Parameters.AddWithValue("@Dealer", model.DealerPriceBt);
                cmd.Parameters.AddWithValue("@EndUser", model.EndUserPriceBt);
                cmd.Parameters.AddWithValue("@Box", model.BoxPriceBt);

                con.Open();
                cmd.ExecuteNonQuery();
            }

            return RedirectToAction("Index");
        }

        //Edit - Get
        public ActionResult Edit(int id)
        {
            if (Session["UserType"] == null || ((int)Session["UserType"] != 1 && (int)Session["UserType"] != 2))
            {
                return RedirectToAction("Index", "Home");
            }

            Product model = new Product();

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = "SELECT * FROM Products WHERE ProductId=@id";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@id", id);

                con.Open();
                SqlDataReader dr = cmd.ExecuteReader();

                if (dr.Read())
                {
                    model.ProductId = Convert.ToInt32(dr["ProductId"]);
                    model.ProductFamilyId = Convert.ToInt32(dr["ProductFamilyId"]);
                    model.ProductName = dr["ProductName"].ToString();
                    model.Description = dr["Description"]?.ToString();
                    model.DealerPriceBt = Convert.ToDecimal(dr["DealerPriceBt"]);
                    model.EndUserPriceBt = Convert.ToDecimal(dr["EndUserPriceBt"]);
                    model.BoxPriceBt = Convert.ToDecimal(dr["BoxPriceBt"]);
                }
            }

            LoadProductFamilies();
            return View(model);
        }

        //Edit - post
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(Product model)
        {
            if (Session["UserType"] == null || ((int)Session["UserType"] != 1 && (int)Session["UserType"] != 2))
            {
                return RedirectToAction("Index", "Home");
            }

            if (!ModelState.IsValid)
            {
                LoadProductFamilies();
                return View(model);
            }

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = @"
            UPDATE Products SET
            ProductFamilyId = @FamilyId,
            ProductName = @Name,
            Description = @Desc,
            DealerPriceBt = @Dealer,
            EndUserPriceBt = @EndUser,
            BoxPriceBt = @Box
            WHERE ProductId = @Id";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@FamilyId", model.ProductFamilyId);
                cmd.Parameters.AddWithValue("@Name", model.ProductName);
                cmd.Parameters.AddWithValue("@Desc", model.Description ?? "");
                cmd.Parameters.AddWithValue("@Dealer", model.DealerPriceBt);
                cmd.Parameters.AddWithValue("@EndUser", model.EndUserPriceBt);
                cmd.Parameters.AddWithValue("@Box", model.BoxPriceBt);
                cmd.Parameters.AddWithValue("@Id", model.ProductId);

                con.Open();
                cmd.ExecuteNonQuery();
            }

            return RedirectToAction("Index");
        }

        // DELETE (SOFT DELETE)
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
                string query = "UPDATE Products SET IsActive = 0 WHERE ProductId = @Id";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@Id", id);
                con.Open();
                cmd.ExecuteNonQuery();
            }

            return RedirectToAction("Index");
        }

        private void LoadProductFamilies()
        {

            List<SelectListItem> list = new List<SelectListItem>();

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = "SELECT ProductFamilyId, ProductFamilyName FROM ProductFamilies WHERE IsActive = 1";
                SqlCommand cmd = new SqlCommand(query, con);
                con.Open();
                SqlDataReader dr = cmd.ExecuteReader();

                while (dr.Read())
                {
                    list.Add(new SelectListItem
                    {
                        Value = dr["ProductFamilyId"].ToString(),
                        Text = dr["ProductFamilyName"].ToString()
                    });
                }
            }

            ViewBag.ProductFamilies = list;
        }


    }
}