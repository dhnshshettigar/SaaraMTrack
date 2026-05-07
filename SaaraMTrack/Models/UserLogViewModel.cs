using System;

namespace SaaraMTrack.Models
{
    public class UserLogViewModel
    {
        public int LogId { get; set; }
        public string UserName { get; set; }
        public string ActionType { get; set; }
        public string ActionDetail { get; set; }
        public DateTime TranDate { get; set; }
        public DateTime EditDate { get; set; }
        public string IPAddress { get; set; }
    }
}
