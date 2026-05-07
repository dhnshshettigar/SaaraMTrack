using SaaraMTrack.DAL;
using SaaraMTrack.Helpers;
using SaaraMTrack.Models;
using System;
using System.Data.SqlClient;
using System.Web.Mvc;

namespace SaaraMTrack.Controllers
{
    public class AccountController : Controller
    {
        
        
        // GET: Login
        public ActionResult Login()
        {
            return View();
        }

        // POST: Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = @"
             SELECT UserId, UserName, PasswordHash, PasswordSalt, UserType, ProfilePicture
            FROM Users
            WHERE UserName = @UserName
              AND IsActive = 1";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@UserName", model.UserName);

                con.Open();
                SqlDataReader reader = cmd.ExecuteReader();

                if (!reader.Read())
                {
                    ViewBag.Error = "Invalid username or password.";
                    return View(model);
                }

                int userId = Convert.ToInt32(reader["UserId"]);
                string userName = reader["UserName"].ToString();
                int userType = Convert.ToInt32(reader["UserType"]);
                string dbPassword = reader["PasswordHash"].ToString();
                string dbSalt = reader["PasswordSalt"] == DBNull.Value
                                ? null
                                : reader["PasswordSalt"].ToString();
                string profilePicture = reader["ProfilePicture"] == DBNull.Value
                                ? null
                                : reader["ProfilePicture"].ToString();

                bool isValid = false;

                // OLD USER (PLAIN PASSWORD)
                if (string.IsNullOrEmpty(dbSalt))
                {
                    if (model.Password == dbPassword)
                    {
                        // Auto-upgrade
                        string newSalt = PasswordHelper.GenerateSalt();
                        string newHash = PasswordHelper.Hash(model.Password, newSalt);

                        reader.Close();

                        SqlCommand updateCmd = new SqlCommand(
                            "UPDATE Users SET PasswordHash=@Hash, PasswordSalt=@Salt WHERE UserId=@UserId",
                            con);

                        updateCmd.Parameters.AddWithValue("@Hash", newHash);
                        updateCmd.Parameters.AddWithValue("@Salt", newSalt);
                        updateCmd.Parameters.AddWithValue("@UserId", userId);
                        updateCmd.ExecuteNonQuery();

                        isValid = true;
                    }
                }
                // NEW USER (HASHED PASSWORD)
                else
                {
                    reader.Close();
                    isValid = PasswordHelper.Verify(model.Password, dbPassword, dbSalt);
                }

                if (!isValid)
                {
                    ViewBag.Error = "Invalid username or password.";
                    return View(model);
                }

                // Update LastLogin
                SqlCommand loginCmd = new SqlCommand("UPDATE Users SET LastLogin = GETDATE() WHERE UserId = @UserId", con);
                loginCmd.Parameters.AddWithValue("@UserId", userId);
                loginCmd.ExecuteNonQuery();

                // LOGIN SUCCESS
                Session["UserId"] = userId;
                Session["UserName"] = userName;
                Session["UserType"] = userType;
                Session["ProfilePicture"] = profilePicture;

                //UserLog
                Helpers.UserLogHelper.Log(
                    (int)Session["UserId"],
                    Session["UserName"].ToString(),
                    "Login",
                    $"User {Session["UserName"]} logged in successfully"
                );
                return RedirectToAction("Index", "Home");
            }
        }


        public ActionResult Logout()
        {
            if (Session["UserId"] != null)
            {
                Helpers.UserLogHelper.Log(
                    (int)Session["UserId"],
                    Session["UserName"].ToString(),
                    "Logout",
                    $"User {Session["UserName"]} logged out"
                );
            }

            Session.Clear();
            Session.Abandon();
            return RedirectToAction("Login");
        }

        public ActionResult ForgotPassword()
        {
            int role = Session["UserType"] != null ? (int)Session["UserType"] : 0;
            if (role != 1)   // Admin only
                return RedirectToAction("Index", "Home");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ForgotPassword(ForgotPasswordViewModel model)
        {
            int role = Session["UserType"] != null ? (int)Session["UserType"] : 0;
            if (role != 1)
                return RedirectToAction("Index", "Home");

            if (!ModelState.IsValid)
                return View(model);

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = "SELECT UserId FROM Users WHERE UserName=@U AND IsActive=1";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@U", model.UserName);

                con.Open();
                object result = cmd.ExecuteScalar();

                if (result == null)
                {
                    ViewBag.Error = "User not found";
                    return View(model);
                }

                int userId = Convert.ToInt32(result);

                string salt = PasswordHelper.GenerateSalt();
                string hash = PasswordHelper.Hash(model.NewPassword, salt);

                SqlCommand update = new SqlCommand(
                    "UPDATE Users SET PasswordHash=@H, PasswordSalt=@S WHERE UserId=@I", con);

                update.Parameters.AddWithValue("@H", hash);
                update.Parameters.AddWithValue("@S", salt);
                update.Parameters.AddWithValue("@I", userId);
                update.ExecuteNonQuery();
            }

            TempData["Success"] = "Password reset successfully. Please login.";
            return RedirectToAction("Login");
        }

        public ActionResult ChangePassword()
        {
            if (Session["UserId"] == null)
            {
                return RedirectToAction("Login");
            }

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ChangePassword(ChangePasswordViewModel model)
        {
            if (Session["UserId"] == null)
            {
                return RedirectToAction("Login");
            }

            if (!ModelState.IsValid)
            {
                TempData["ResetError"] = "Please fill all fields correctly.";
                return RedirectToAction("Index", "Home");
            }

            int userId = (int)Session["UserId"];

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = "SELECT PasswordHash, PasswordSalt FROM Users WHERE UserId=@UserId AND IsActive=1";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@UserId", userId);

                con.Open();
                SqlDataReader reader = cmd.ExecuteReader();

                if (!reader.Read())
                {
                    TempData["ResetError"] = "User not found.";
                    return RedirectToAction("Index", "Home");
                }

                string dbPassword = reader["PasswordHash"].ToString();
                string dbSalt = reader["PasswordSalt"] == DBNull.Value ? null : reader["PasswordSalt"].ToString();

                bool isValid;

                if (string.IsNullOrEmpty(dbSalt))
                {
                    isValid = model.OldPassword == dbPassword;
                }
                else
                {
                    isValid = PasswordHelper.Verify(model.OldPassword, dbPassword, dbSalt);
                }

                if (!isValid)
                {
                    TempData["ResetError"] = "Old password is incorrect.";
                    return RedirectToAction("Index", "Home");
                }

                string newSalt = PasswordHelper.GenerateSalt();
                string newHash = PasswordHelper.Hash(model.NewPassword, newSalt);

                reader.Close();

                SqlCommand updateCmd = new SqlCommand(
                    "UPDATE Users SET PasswordHash=@Hash, PasswordSalt=@Salt WHERE UserId=@UserId", con);
                updateCmd.Parameters.AddWithValue("@Hash", newHash);
                updateCmd.Parameters.AddWithValue("@Salt", newSalt);
                updateCmd.Parameters.AddWithValue("@UserId", userId);
                updateCmd.ExecuteNonQuery();
            }

            UserLogHelper.Log(
                (int)Session["UserId"],
                Session["UserName"].ToString(),
                "ChangePassword",
                "User changed own password"
            );

            TempData["ResetSuccess"] = "Password updated successfully.";
            return RedirectToAction("Index", "Home");
        }
    }
}