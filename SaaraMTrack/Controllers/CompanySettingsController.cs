using SaaraMTrack.DAL;
using SaaraMTrack.Models;
using SaaraMTrack.Helpers;
using System;
using System.Data.SqlClient;
using System.Web.Mvc;

namespace SaaraMTrack.Controllers
{
    public class CompanySettingsController : Controller
    {
        // GET: CompanySettings
        [ChildActionOnly]
        public ActionResult SettingsModal()
        {
            int role = Session["UserType"] != null ? (int)Session["UserType"] : 0;
            if (role != 1) return new EmptyResult(); // Only Admin should see this modal

            var model = CompanySettingsHelper.GetCurrent() ?? new CompanySettings();
            return PartialView("_SettingsModal", model);
        }

        // POST: CompanySettings/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(CompanySettings model)
        {
            int role = Session["UserType"] != null ? (int)Session["UserType"] : 0;
            if (role != 1) return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                TempData["SettingsError"] = "Please fill all required fields correctly.";
                if (Request.UrlReferrer != null) return Redirect(Request.UrlReferrer.ToString());
                return RedirectToAction("Index", "Home");
            }

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                con.Open();
                
                // Check if any record exists
                SqlCommand checkCmd = new SqlCommand("SELECT COUNT(*) FROM CompanySettings", con);
                int count = (int)checkCmd.ExecuteScalar();

                if (count > 0)
                {
                    // Always update the existing single row (no WHERE clause needed if there's only supposed to be 1 record, 
                    // or update top 1 based on recentness)
                    string updateQ = @"
                        UPDATE CompanySettings 
                        SET CompanyName = @CompanyName, 
                            GSTIN = @GSTIN, 
                            State = @State, 
                            Address = @Address,
                            ContactEmail = @ContactEmail, 
                            PhoneNumber = @PhoneNumber, 
                            UpdatedAt = GETDATE()
                        WHERE CompanySettingsId = (SELECT TOP 1 CompanySettingsId FROM CompanySettings ORDER BY UpdatedAt DESC)";
                        
                    SqlCommand cmd = new SqlCommand(updateQ, con);
                    cmd.Parameters.AddWithValue("@CompanyName", (object)model.CompanyName ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@GSTIN", (object)model.GSTIN ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@State", (object)model.State ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Address", (object)model.Address ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@ContactEmail", (object)model.ContactEmail ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@PhoneNumber", (object)model.PhoneNumber ?? DBNull.Value);
                    cmd.ExecuteNonQuery();
                }
                else
                {
                    // Create the initial record if the table was absolutely empty
                    string insertQ = @"
                        INSERT INTO CompanySettings (CompanyName, GSTIN, State, Address, ContactEmail, PhoneNumber, UpdatedAt)
                        VALUES (@CompanyName, @GSTIN, @State, @Address, @ContactEmail, @PhoneNumber, GETDATE())";
                        
                    SqlCommand cmd = new SqlCommand(insertQ, con);
                    cmd.Parameters.AddWithValue("@CompanyName", (object)model.CompanyName ?? "");
                    cmd.Parameters.AddWithValue("@GSTIN", (object)model.GSTIN ?? "");
                    cmd.Parameters.AddWithValue("@State", (object)model.State ?? "");
                    cmd.Parameters.AddWithValue("@Address", (object)model.Address ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@ContactEmail", (object)model.ContactEmail ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@PhoneNumber", (object)model.PhoneNumber ?? DBNull.Value);
                    cmd.ExecuteNonQuery();
                }
            }

            TempData["SettingsSuccess"] = "Company configurations updated successfully.";
            
            if (Request.UrlReferrer != null)
                return Redirect(Request.UrlReferrer.ToString());
                
            return RedirectToAction("Index", "Home");
        }
    }
}