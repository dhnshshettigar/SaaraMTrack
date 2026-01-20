using SaaraMTrack.DAL;
using SaaraMTrack.Helpers;
using SaaraMTrack.Models;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Reflection;
using System.Web;
using System.Web.Mvc;

namespace SaaraMTrack.Controllers
{
    public class UserController : Controller
    {
        // GET: User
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
                        UserTypeName = GetUserTypeName(Convert.ToInt32(reader["UserType"]))
                    });
                }
            }
            return View(users);
        }
        private string GetUserTypeName(int userType)
        {

            switch (userType)
            {
                case 1: return "Admin";
                case 2: return "Supervisor";
                case 3: return "Dealer";
                case 4: return "Normal";
                default: return "Unknown";
            }
        }


        // GET: User/Create
        public ActionResult Create()
        {
            if (Session["UserType"] == null || (int)Session["UserType"] != 1)
            {
                return RedirectToAction("Index", "Home");
            }

            LoadGroups();
            return View();
        }

        // POST: User/Create
        [HttpPost]
        public ActionResult Create(User user)
        {
            if (Session["UserType"] == null || (int)Session["UserType"] != 1)
            {
                return RedirectToAction("Index", "Home");
            }

            if (!ModelState.IsValid)
            {
                ModelState.Remove("UserName");
                ModelState.Remove("PasswordHash");
                LoadGroups();
                return View(new User());
            }

            //Password length validation
            if (string.IsNullOrEmpty(user.PasswordHash) || user.PasswordHash.Length < 6)
            {
                ModelState.AddModelError("PasswordHash", "Password must be at least 6 characters.");
                LoadGroups();
                return View(user);
            }

            //Confirm password match validation
            if (user.PasswordHash != user.ConfirmPassword)
            {
                ModelState.AddModelError("ConfirmPassword", "Passwords do not match.");
                LoadGroups();
                return View(user);
            }


            string salt = PasswordHelper.GenerateSalt();
            string hash = PasswordHelper.Hash(user.PasswordHash, salt);


            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = "Insert into users (UserName, PasswordHash, PasswordSalt, GroupId, Designation, UserType, IsActive) values (@UserName, @Password, @PasswordSalt, @GroupId, @Designation, @UserType, 1)";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@UserName", user.UserName);
                cmd.Parameters.AddWithValue("@Password", hash);
                cmd.Parameters.AddWithValue("@PasswordSalt", salt);
                cmd.Parameters.AddWithValue("@GroupId", user.GroupId);
                cmd.Parameters.AddWithValue("@Designation", user.Designation ?? "");
                cmd.Parameters.AddWithValue("@UserType", user.UserType);

                con.Open();
                cmd.ExecuteNonQuery();
            }
                return RedirectToAction("Index");
        }

        // Edit - get
        public ActionResult Edit(int id)
        {
            if (Session["UserType"] == null || (int)Session["UserType"] != 1)
            {
                return RedirectToAction("Index", "Home");
            }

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
                    user.UserTypeName = GetUserTypeName(Convert.ToInt32(reader["UserType"]));
                }
            }
            LoadGroups();
            return View(user);
        }

        // Edit - post
        [HttpPost]
        public ActionResult Edit(User user)
        {
            if (Session["UserType"] == null || (int)Session["UserType"] != 1)
            {
                return RedirectToAction("Index", "Home");
            }

            using (SqlConnection conn = DbHelper.GetConnectionString())
            {
                string query = @"update Users set UserName = @UserName, GroupId = @GroupId, Designation = @Designation, UserType = @UserType where UserId = @UserId";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@UserName", user.UserName);
                cmd.Parameters.AddWithValue("@GroupId", user.GroupId);
                cmd.Parameters.AddWithValue("@Designation", user.Designation ?? "");
                cmd.Parameters.AddWithValue("@UserType", user.UserType);
                cmd.Parameters.AddWithValue("@UserId", user.UserId);

                conn.Open();
                cmd.ExecuteNonQuery();
            }
            return RedirectToAction("Index");
        }

        public ActionResult Delete(int id)
        {
            if (Session["UserType"] == null || (int)Session["UserType"] != 1)
            {
                return RedirectToAction("Index", "Home");
            }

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