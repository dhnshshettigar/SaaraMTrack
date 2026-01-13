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
    public class UserController : Controller
    {
        //string connStr = ConfigurationManager.ConnectionStrings["SaaraMTrackDb"].ConnectionString;
        // GET: User
        public ActionResult Index()
        {
            List<User> users = new List<User>();

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = "select u.* , g.GroupName from Users u left join Groups g on u.GroupId = g.GroupId where u.IsActive = 1";
                SqlCommand cmd = new SqlCommand(query, con);
                con.Open();
                SqlDataReader reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    users.Add(new Models.User
                    {
                        UserId = (int)reader["UserId"],
                        UserName = reader["UserName"].ToString(),
                        GroupName = reader["GroupName"]?.ToString(),
                        Designation = reader["Designation"]?.ToString(),
                        UserType = reader["UserType"].ToString()
                    });
                }
            }
            return View(users);
        }

        // GET: User/Create
        public ActionResult Create()
        {
            LoadGroups();
            return View();
        }

        // POST: User/Create
        [HttpPost]
        public ActionResult Create(User user)
        {
            if (!ModelState.IsValid)
            {
                ModelState.Remove("UserName");
                ModelState.Remove("PasswordHash");
                LoadGroups();
                return View(new User());
            }

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = "Insert into users (UserName, PasswordHash, GroupId, Designation, UserType, IsActive) values (@UserName, @Password, @GroupId, @Designation, @UserType, 1)";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@UserName", user.UserName);
                cmd.Parameters.AddWithValue("@Password", user.PasswordHash);
                cmd.Parameters.AddWithValue("@GroupId", user.GroupId);
                cmd.Parameters.AddWithValue("@Designation", user.Designation);
                cmd.Parameters.AddWithValue("@UserType", user.UserType);

                con.Open();
                cmd.ExecuteNonQuery();
            }
                return RedirectToAction("Index");
        }

        // Edit - get
        public ActionResult Edit(int id)
        {
            User user = new User();

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = "select * from Users where UserId = @UserId";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@UserId", id);
                con.Open();
                SqlDataReader reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    user.UserId = (int)reader["UserId"];
                    user.UserName = reader["UserName"].ToString();
                    user.GroupId = reader["GroupId"] == DBNull.Value ? 0 : Convert.ToInt32(reader["GroupId"]);
                    user.Designation = reader["Designation"] == DBNull.Value ? "" : reader["Designation"].ToString();
                    user.UserType = reader["UserType"].ToString();
                }
            }
            LoadGroups();
            return View(user);
        }

        // Edit - post
        [HttpPost]
        public ActionResult Edit(User user)
        {
            using (SqlConnection conn = DbHelper.GetConnectionString())
            {
                string query = @"update Users set UserName = @UserName, GroupId = @GroupId, Designation = @Designation, UserType = @UserType where UserId = @UserId";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@UserName", user.UserName);
                cmd.Parameters.AddWithValue("@GroupId", user.GroupId);
                cmd.Parameters.AddWithValue("@Designation", user.Designation);
                cmd.Parameters.AddWithValue("@UserType", user.UserType);
                cmd.Parameters.AddWithValue("@UserId", user.UserId);

                conn.Open();
                cmd.ExecuteNonQuery();
            }
            return RedirectToAction("Index");
        }

        public ActionResult Delete(int id)
        {
            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = "update Users set IsActive = 0 where UserId = @UserId";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@UserId", id);
                con.Open();
                cmd.ExecuteNonQuery();
            }
            return RedirectToAction("Index");
        }

        public void LoadGroups()
        {
            List<SelectListItem> groups = new List<SelectListItem>();

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = "select * from Groups where IsActive = 1";
                SqlCommand cmd = new SqlCommand(query, con);
                con.Open();
                SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    groups.Add(new SelectListItem
                    {
                        Text = reader["GroupName"].ToString(),
                        Value = reader["GroupId"].ToString()
                    });
                }
            }

            ViewBag.Groups = groups;
        }
    }

}