using SaaraMTrack.DAL;
using SaaraMTrack.Models;
using System;
using System.Data.SqlClient;

namespace SaaraMTrack.Helpers
{
    public static class CompanySettingsHelper
    {
        public static CompanySettings GetCurrent()
        {
            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                string query = @"
                    SELECT TOP 1 CompanySettingsId, CompanyName, GSTIN, State, Address, ContactEmail, PhoneNumber, UpdatedAt
                    FROM CompanySettings
                    ORDER BY UpdatedAt DESC";

                SqlCommand cmd = new SqlCommand(query, con);
                con.Open();
                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    if (dr.Read())
                    {
                        return new CompanySettings
                        {
                            CompanySettingsId = Convert.ToInt32(dr["CompanySettingsId"]),
                            CompanyName = dr["CompanyName"].ToString(),
                            GSTIN = dr["GSTIN"].ToString(),
                            State = dr["State"].ToString(),
                            Address = dr["Address"] == DBNull.Value ? "" : dr["Address"].ToString(),
                            ContactEmail = dr["ContactEmail"] == DBNull.Value ? "" : dr["ContactEmail"].ToString(),
                            PhoneNumber = dr["PhoneNumber"] == DBNull.Value ? "" : dr["PhoneNumber"].ToString(),
                            UpdatedAt = Convert.ToDateTime(dr["UpdatedAt"])
                        };
                    }
                }
            }

            return null;
        }
    }
}
