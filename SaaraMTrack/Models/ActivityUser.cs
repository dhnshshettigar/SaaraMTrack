using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace SaaraMTrack.Models
{
    public class ActivityUser
    {
        public int ActivityUserId { get; set; }
        public int ActivityId { get; set; }
        public int UserId { get; set; }
    }
}