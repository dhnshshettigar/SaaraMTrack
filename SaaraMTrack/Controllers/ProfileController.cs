using SaaraMTrack.DAL;
using SaaraMTrack.Models;
using System;
using System.Data.SqlClient;
using System.IO;
using System.Web.Mvc;

namespace SaaraMTrack.Controllers
{
    public class ProfileController : Controller
    {
        // GET: Profile
        [ChildActionOnly]
        public ActionResult ProfileModal()
        {
            if (Session["UserId"] == null)
                return new EmptyResult();

            int userId = (int)Session["UserId"];
            ProfileViewModel model = new ProfileViewModel();

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = @"
                    SELECT u.UserId, u.UserName, u.Designation, u.Email, u.Phone, u.ProfilePicture, u.LastLogin, u.UserType, 
                           g.GroupName 
                    FROM Users u 
                    LEFT JOIN Groups g ON u.GroupId = g.GroupId 
                    WHERE u.UserId = @UserId";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@UserId", userId);

                con.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        model.UserId = Convert.ToInt32(reader["UserId"]);
                        model.UserName = reader["UserName"].ToString();
                        model.Designation = reader["Designation"].ToString();
                        model.Email = reader["Email"] == DBNull.Value ? "" : reader["Email"].ToString();
                        model.Phone = reader["Phone"] == DBNull.Value ? "" : reader["Phone"].ToString();
                        model.ProfilePicture = reader["ProfilePicture"] == DBNull.Value ? "" : reader["ProfilePicture"].ToString();
                        model.LastLogin = reader["LastLogin"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["LastLogin"]);
                        model.GroupName = reader["GroupName"].ToString();
                        
                        int userType = Convert.ToInt32(reader["UserType"]);
                        switch (userType)
                        {
                            case 1: model.RoleName = "Admin"; break;
                            case 2: model.RoleName = "Supervisor"; break;
                            case 3: model.RoleName = "Dealer"; break;
                            case 4: model.RoleName = "Normal"; break;
                            default: model.RoleName = "Unknown"; break;
                        }
                    }
                }
            }

            return PartialView("_ProfileModal", model);
        }

        // POST: Profile/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(ProfileViewModel model)
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                TempData["ProfileError"] = "Please fill all required fields correctly.";
                if (Request.UrlReferrer != null) return Redirect(Request.UrlReferrer.ToString());
                return RedirectToAction("Index", "Home");
            }

            int userId = (int)Session["UserId"];
            string existingProfilePic = model.ProfilePicture;
            string newProfilePicPath = null;

            // Handle image upload
            if (model.ProfileImageFile != null && model.ProfileImageFile.ContentLength > 0)
            {
                try
                {
                    // Generate unique filename
                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(model.ProfileImageFile.FileName);
                    
                    // Create Uploads/Profile directory if it doesn't exist
                    string uploadsFolder = Server.MapPath("~/Content/Uploads/Profile/");
                    if (!Directory.Exists(uploadsFolder))
                    {
                        Directory.CreateDirectory(uploadsFolder);
                    }

                    string path = Path.Combine(uploadsFolder, fileName);
                    model.ProfileImageFile.SaveAs(path);
                    
                    newProfilePicPath = "/Content/Uploads/Profile/" + fileName;

                    // Update session so it reflects immediately in layout
                    Session["ProfilePicture"] = newProfilePicPath;
                }
                catch (Exception ex)
                {
                    TempData["ProfileError"] = "Error uploading image: " + ex.Message;
                    return RedirectToAction("Index");
                }
            }

            // Update database
            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = @"
                    UPDATE Users 
                    SET Email = @Email, 
                        Phone = @Phone 
                        " + (newProfilePicPath != null ? ", ProfilePicture = @ProfilePicture " : "") + @"
                    WHERE UserId = @UserId";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@Email", (object)model.Email ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Phone", (object)model.Phone ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@UserId", userId);

                if (newProfilePicPath != null)
                {
                    cmd.Parameters.AddWithValue("@ProfilePicture", newProfilePicPath);
                }

                con.Open();
                cmd.ExecuteNonQuery();
            }

            TempData["ProfileSuccess"] = "Profile updated successfully.";
            
            if (Request.UrlReferrer != null)
                return Redirect(Request.UrlReferrer.ToString());
                
            return RedirectToAction("Index", "Home");
        }
    }
}