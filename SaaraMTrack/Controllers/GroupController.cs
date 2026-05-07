using SaaraMTrack.DAL;
using SaaraMTrack.Models;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Mvc;
using Group = SaaraMTrack.Models.Group;

namespace SaaraMTrack.Controllers
{
    public class GroupController : Controller
    {
        // GET: Group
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

            var model = new PagedResult<Group>
            {
                CurrentPage = page,
                PageSize = pageSize
            };

            using (SqlConnection con = DbHelper.GetConnectionString()) {
                string countQuery = "select count(*) from Groups where IsActive=1";
                SqlCommand countCmd = new SqlCommand(countQuery, con);
                con.Open();
                model.TotalRecords = Convert.ToInt32(countCmd.ExecuteScalar());

                string query = "select * from Groups where IsActive=1 ORDER BY GroupName OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@Offset", (page - 1) * pageSize);
                cmd.Parameters.AddWithValue("@PageSize", pageSize);
                SqlDataReader reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    model.Items.Add(new Group
                    {
                        GroupId = (int)reader["GroupId"],
                        GroupName = reader["GroupName"].ToString(),
                        IsActive = (bool)reader["IsActive"]
                    });
                }
            }
            return View(model);
        }

        // GET: Group/Create
        public ActionResult Create()
        {
            if (Session["UserType"] == null || ((int)Session["UserType"] != 1 && (int)Session["UserType"] != 2))
            {
                return RedirectToAction("Index", "Home");
            }

            return View();
        }

        // POST: Group/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Group group) {
            if (Session["UserType"] == null || ((int)Session["UserType"] != 1 && (int)Session["UserType"] != 2))
            {
                return RedirectToAction("Index", "Home");
            }

            if (!ModelState.IsValid) { 
                return View(group);
            }

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = "insert into Groups (GroupName , IsActive) values (@GroupName,1)";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@GroupName", group.GroupName);
                con.Open();
                cmd.ExecuteNonQuery();
            }
            return RedirectToAction("Index");
        }

        // Edit - GET: Group/Edit/5
        public ActionResult Edit(int id)
        {
            if (Session["UserType"] == null || ((int)Session["UserType"] != 1 && (int)Session["UserType"] != 2))
            {
                return RedirectToAction("Index", "Home");
            }

            Group group = new Group();

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = "select * from Groups where GroupId=@GroupId";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@GroupId", id);
                con.Open();
                SqlDataReader reader = cmd.ExecuteReader();
                if (reader.Read())
                {   
                    group.GroupId = (int)reader["GroupId"];
                    group.GroupName = reader["GroupName"].ToString();
                }
            }
            return View(group);
        }

        // Edit - POST: Group/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(Group group)
        {
            if (Session["UserType"] == null || ((int)Session["UserType"] != 1 && (int)Session["UserType"] != 2))
            {
                return RedirectToAction("Index", "Home");
            }

            if (!ModelState.IsValid)
                return View(group);

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = "update Groups set GroupName=@GroupName where GroupId=@GroupId";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@GroupName", group.GroupName);
                cmd.Parameters.AddWithValue("@GroupId", group.GroupId);
                con.Open();
                cmd.ExecuteNonQuery();
            }
            return RedirectToAction("Index");
        }

        //DELETE: Group/Delete/5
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
                string query = "update Groups set IsActive=0 where GroupId = @GroupId";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@GroupId", id);
                con.Open();
                cmd.ExecuteNonQuery();
            }
            return RedirectToAction("Index");
        }
    }
}