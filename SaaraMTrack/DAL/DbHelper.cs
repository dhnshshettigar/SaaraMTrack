using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Web;

namespace SaaraMTrack.DAL
{
    public class DbHelper
    {
        public static SqlConnection GetConnectionString()
        {
            string cs = ConfigurationManager.ConnectionStrings["SaaraMTrackDb"].ConnectionString;
            return new SqlConnection(cs);
        }
    }
}