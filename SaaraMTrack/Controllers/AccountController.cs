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
    public class AccountController : Controller
    {
        //private readonly string _conn = ConfigurationManager.ConnectionStrings["SaaraMTrackDB"].ConnectionString;
        
        // GET: Login
        public ActionResult Login()
        {
            return View();
        }

        // POST: Login
        [HttpPost]
        public ActionResult Login(LoginViewModel model) {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            using (SqlConnection con = DbHelper.GetConnectionString()){
                string query = @"select UserId, UserType from Users where UserName = @UserName and PasswordHash = @Password AND IsActive = 1";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@UserName", model.UserName);
                cmd.Parameters.AddWithValue("@Password", model.Password);

                con.Open();
                SqlDataReader reader = cmd.ExecuteReader();

                if (reader.Read()) {
                    Session["UserId"] = reader["UserId"];
                    Session["UserType"] = reader["UserType"];

                    return RedirectToAction("Index", "Home");
                }
            }
            ViewBag.Error = "Invalid username or password.";
            return View(model);
        }
        public ActionResult Logout()
        {
            Session.Clear();
            return RedirectToAction("Login");
        }
    }
}