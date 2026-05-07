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
    public class AreaController : Controller
    {
        //private readonly string connStr = ConfigurationManager.ConnectionStrings["SaaraMTrackDB"].ConnectionString;

        // GET: Area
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

            var model = new PagedResult<Area>
            {
                CurrentPage = page,
                PageSize = pageSize
            };

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string countQuery = "select count(*) from Areas where IsActive = 1";
                SqlCommand countCmd = new SqlCommand(countQuery, con);
                con.Open();
                model.TotalRecords = Convert.ToInt32(countCmd.ExecuteScalar());

                string query = "select * from Areas where IsActive =1 ORDER BY AreaName OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@Offset", (page - 1) * pageSize);
                cmd.Parameters.AddWithValue("@PageSize", pageSize);
                SqlDataReader reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    model.Items.Add(new Area
                    {
                        AreaId = (int)reader["AreaId"],
                        AreaName = reader["AreaName"].ToString(),
                        PinCode = reader["PinCode"] == DBNull.Value ? "" : reader["PinCode"].ToString(),
                        IsActive = (bool)reader["IsActive"]
                    });
                }
            }
            return View(model);
        }

        // GET: Area/Create
        public ActionResult Create()
        {
            if (Session["UserType"] == null || ((int)Session["UserType"] != 1 && (int)Session["UserType"] != 2 && (int)Session["UserType"] != 3))
            {
                return RedirectToAction("Index", "Home");
            }

            return View();
        }

        // POST: Area/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Area area)
        {
            if (Session["UserType"] == null || ((int)Session["UserType"] != 1 && (int)Session["UserType"] != 2 && (int)Session["UserType"] != 3))
            {
                return RedirectToAction("Index", "Home");
            }

            if (!ModelState.IsValid)
            {
                return View(area);
            }
            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = "insert into Areas (AreaName, PinCode, IsActive) values (@AreaName, @PinCode, 1)";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@AreaName", area.AreaName);
                cmd.Parameters.AddWithValue("@PinCode", area.PinCode ?? "");
                con.Open();
                cmd.ExecuteNonQuery();
            }
            return RedirectToAction("Index");
        }

        // EDIT - GET: Area/Edit/5
        public ActionResult Edit(int id)
        {
            if (Session["UserType"] == null || ((int)Session["UserType"] != 1 && (int)Session["UserType"] != 2))
            {
                return RedirectToAction("Index", "Home");
            }

            Area area = null;
            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = "select * from Areas where AreaId = @AreaId";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@AreaId", id);
                con.Open();
                SqlDataReader reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    area = new Area
                    {
                        AreaId = (int)reader["AreaId"],
                        AreaName = reader["AreaName"].ToString(),
                        PinCode = reader["PinCode"] == DBNull.Value ? "" : reader["PinCode"].ToString()
                    };
                }
            }
            return View(area);
        }

        // EDIT - POST: Area/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(Area area)
        {
            if (Session["UserType"] == null || ((int)Session["UserType"] != 1 && (int)Session["UserType"] != 2))
            {
                return RedirectToAction("Index", "Home");
            }

            if (!ModelState.IsValid)
            {
                return View(area);
            }
            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = "update Areas set AreaName = @AreaName, PinCode = @PinCode where AreaId = @AreaId";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@AreaName", area.AreaName);
                cmd.Parameters.AddWithValue("@PinCode", area.PinCode ?? "");
                cmd.Parameters.AddWithValue("@AreaId", area.AreaId);
                con.Open();
                cmd.ExecuteNonQuery();
            }
            return RedirectToAction("Index");
        }

        //DELETE (SOFT DELETE) - GET: Area/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id) {
            if (Session["UserType"] == null || ((int)Session["UserType"] != 1 && (int)Session["UserType"] != 2))
            {
                return RedirectToAction("Index", "Home");
            }

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = "update Areas set IsActive = 0 where AreaId = @AreaId";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@AreaId", id);
                con.Open();
                cmd.ExecuteNonQuery();
            }
            return RedirectToAction("Index");
        }

        // QUICK CREATE - POST: Area/QuickCreate
        [HttpPost]
        public JsonResult QuickCreate(string areaName, string pinCode)
        {
            if (Session["UserType"] == null || ((int)Session["UserType"] != 1 && (int)Session["UserType"] != 2 && (int)Session["UserType"] != 3))
            {
                return Json(new { success = false, message = "Unauthorized" });
            }

            if (string.IsNullOrWhiteSpace(areaName))
            {
                return Json(new { success = false, message = "Area name is required." });
            }

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = @"
                    INSERT INTO Areas (AreaName, PinCode, IsActive)
                    VALUES (@AreaName, @PinCode, 1);
                    SELECT SCOPE_IDENTITY();";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@AreaName", areaName.Trim());
                cmd.Parameters.AddWithValue("@PinCode", string.IsNullOrWhiteSpace(pinCode) ? (object)DBNull.Value : pinCode.Trim());

                con.Open();
                int newId = Convert.ToInt32(cmd.ExecuteScalar());
                return Json(new { success = true, id = newId, name = areaName.Trim() });
            }
        }

    }
}