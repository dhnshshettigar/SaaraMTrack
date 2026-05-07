using SaaraMTrack.DAL;
using SaaraMTrack.Helpers;
using SaaraMTrack.Models;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Web;
using System.Web.Mvc;

namespace SaaraMTrack.Controllers
{
    public class UserController : Controller
    {
        // GET: User
        public ActionResult Index(int page = 1, int pageSize = 10)
        {
            if (Session["UserId"] == null)
            {
                return RedirectToAction("Login", "Account");
            }
            if (Session["UserType"] == null || (int)Session["UserType"] != 1)
            {
                return RedirectToAction("Index", "Home");
            }

            var model = new PagedResult<User>
            {
                CurrentPage = page,
                PageSize = pageSize
            };

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string countQuery = "select count(*) from Users where IsActive = 1";
                SqlCommand countCmd = new SqlCommand(countQuery, con);
                con.Open();
                model.TotalRecords = Convert.ToInt32(countCmd.ExecuteScalar());

                string query = "select u.* , g.GroupName from Users u left join Groups g on u.GroupId = g.GroupId where u.IsActive = 1 ORDER BY u.UserName OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@Offset", (page - 1) * pageSize);
                cmd.Parameters.AddWithValue("@PageSize", pageSize);
                SqlDataReader reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    model.Items.Add(new Models.User
                    {
                        UserId = (int)reader["UserId"],
                        UserName = reader["UserName"].ToString(),
                        GroupName = reader["GroupName"]?.ToString(),
                        Designation = reader["Designation"]?.ToString(),
                        UserTypeName = GetUserTypeName(Convert.ToInt32(reader["UserType"]))
                    });
                }
            }
            return View(model);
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
        [ValidateAntiForgeryToken]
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
        [ValidateAntiForgeryToken]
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

        [HttpPost]
        [ValidateAntiForgeryToken]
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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ResetPassword(int id)
        {
            if (Session["UserType"] == null || (int)Session["UserType"] != 1)
            {
                return RedirectToAction("Index", "Home");
            }

            string tempPassword = GenerateTemporaryPassword(8);
            string salt = PasswordHelper.GenerateSalt();
            string hash = PasswordHelper.Hash(tempPassword, salt);

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = "UPDATE Users SET PasswordHash=@Hash, PasswordSalt=@Salt WHERE UserId=@UserId";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@Hash", hash);
                cmd.Parameters.AddWithValue("@Salt", salt);
                cmd.Parameters.AddWithValue("@UserId", id);
                con.Open();
                cmd.ExecuteNonQuery();
            }

            UserLogHelper.Log(
                (int)Session["UserId"],
                Session["UserName"].ToString(),
                "ResetPassword",
                $"Password reset by admin for UserId={id}"
            );

            TempData["ResetPasswordInfo"] = tempPassword;
            TempData["ResetPasswordUserId"] = id;
            return RedirectToAction("Index");
        }

        private string GenerateTemporaryPassword(int length)
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789@#";
            char[] result = new char[length];
            using (var rng = RandomNumberGenerator.Create())
            {
                byte[] data = new byte[length];
                rng.GetBytes(data);
                for (int i = 0; i < length; i++)
                {
                    result[i] = chars[data[i] % chars.Length];
                }
            }
            return new string(result);
        }
    }

}