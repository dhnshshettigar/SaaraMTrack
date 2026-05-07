using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace SaaraMTrack.Models
{
    public class UserLogReportViewModel
    {
        public List<UserLogViewModel> Logs { get; set; }

        public int CurrentPage { get; set; }
        public int PageSize { get; set; }
        public int TotalRecords { get; set; }

        public int TotalPages => (int) Math.Ceiling((double)TotalRecords / PageSize);

        public int? UserId { get; set; }
        public string ActionType { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }
}