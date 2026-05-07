using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;


namespace SaaraMTrack.Models
{
    public class User
    {
        public int UserId { get; set; }
        [Required]
        public string UserName { get; set; }
        [Required]
        public string PasswordHash { get; set; }
        [Required]
        [DataType(DataType.Password)]
        [Compare("PasswordHash", ErrorMessage = "Passwords do not match")]
        public string ConfirmPassword { get; set; }
        public int GroupId { get; set; }
        public string GroupName { get; set; }
        public string Designation { get; set; }
        [Required]
        public int UserType { get; set; }
        public string UserTypeName { get; set; }

        public bool IsActive { get; set; }
        
        public string Email { get; set; }
        public string Phone { get; set; }
        public string ProfilePicture { get; set; }
        public DateTime? LastLogin { get; set; }

    }
}