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
        public ActionResult Index()
        {
            if (Session["UserId"] == null)
            {
                return RedirectToAction("Login", "Account");
            }
            if (Session["UserType"] == null || (int)Session["UserType"] != 1)
            {
                return RedirectToAction("Index", "Home");
            }


            List<Area> areas = new List<Area>();

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = "select * from Areas where IsActive =1";
                SqlCommand cmd = new SqlCommand(query, con);
                con.Open();
                SqlDataReader reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    areas.Add(new Area
                    {
                        AreaId = (int)reader["AreaId"],
                        AreaName = reader["AreaName"].ToString(),
                        IsActive = (bool)reader["IsActive"]
                    });
                }
            }
            return View(areas);
        }

        // GET: Area/Create
        public ActionResult Create()
        {
            if (Session["UserType"] == null || (int)Session["UserType"] != 1)
            {
                return RedirectToAction("Index", "Home");
            }

            return View();
        }

        // POST: Area/Create
        [HttpPost]
        public ActionResult Create(Area area)
        {
            if (Session["UserType"] == null || (int)Session["UserType"] != 1)
            {
                return RedirectToAction("Index", "Home");
            }

            if (!ModelState.IsValid)
            {
                return View(area);
            }
            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = "insert into Areas (AreaName, IsActive) values (@AreaName, 1)";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@AreaName", area.AreaName);
                con.Open();
                cmd.ExecuteNonQuery();
            }
            return RedirectToAction("Index");
        }

        // EDIT - GET: Area/Edit/5
        public ActionResult Edit(int id)
        {
            if (Session["UserType"] == null || (int)Session["UserType"] != 1)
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
                    };
                }
            }
            return View(area);
        }

        // EDIT - POST: Area/Edit/5
        [HttpPost]
        public ActionResult Edit(Area area)
        {
            if (Session["UserType"] == null || (int)Session["UserType"] != 1)
            {
                return RedirectToAction("Index", "Home");
            }

            if (!ModelState.IsValid)
            {
                return View(area);
            }
            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = "update Areas set AreaName = @AreaName where AreaId = @AreaId";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@AreaName", area.AreaName);
                cmd.Parameters.AddWithValue("@AreaId", area.AreaId);
                con.Open();
                cmd.ExecuteNonQuery();
            }
            return RedirectToAction("Index");
        }

        //DELETE (SOFT DELETE) - GET: Area/Delete/5
        public ActionResult Delete(int id) {
            if (Session["UserType"] == null || (int)Session["UserType"] != 1)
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

    }
}