using SaaraMTrack.DAL;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Web;

namespace SaaraMTrack.Helpers
{
    public class UserLogHelper
    {
        public static void Log
        (
            int userId,
            string username,
            string actionType,
            string actionDetail
        )
        {
            try
            {
                string ipAddress = HttpContext.Current?.Request?.UserHostAddress;
                using (SqlConnection con = DbHelper.GetConnectionString())
                {
                    string query = @"Insert into UserLogs (UserId,UserName, ActionType,ActionDetail, TranDate,EditDate,IPAddress,IsActive)
                    values(@UserId, @UserName, @ActionType, @ActionDetail, CAST(GETDATE() as DATE), GETDATE(), @IPAddress, 1)";
                    SqlCommand cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue("@UserId", userId);
                    cmd.Parameters.AddWithValue("@UserName", username);
                    cmd.Parameters.AddWithValue("@ActionType", actionType);
                    cmd.Parameters.AddWithValue("@ActionDetail", actionDetail);
                    cmd.Parameters.AddWithValue("@IPAddress", (object)ipAddress ?? DBNull.Value);

                    con.Open();
                    cmd.ExecuteNonQuery();
                }
            }
            catch
            {

            }
        }
    }
}