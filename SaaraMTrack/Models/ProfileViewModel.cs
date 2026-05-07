using System;
using System.ComponentModel.DataAnnotations;
using System.Web;

namespace SaaraMTrack.Models
{
    public class ProfileViewModel
    {
        public int UserId { get; set; }
        
        [Display(Name = "User Name")]
        public string UserName { get; set; }
        
        public string Designation { get; set; }
        public string GroupName { get; set; }
        public string RoleName { get; set; }

        [EmailAddress(ErrorMessage = "Invalid Email Address")]
        [Display(Name = "Email Address")]
        public string Email { get; set; }

        [Phone(ErrorMessage = "Invalid Phone Number")]
        [Display(Name = "Phone Number")]
        public string Phone { get; set; }
        
        public string ProfilePicture { get; set; }
        
        [Display(Name = "Last Login")]
        public DateTime? LastLogin { get; set; }

        public HttpPostedFileBase ProfileImageFile { get; set; }
    }
}