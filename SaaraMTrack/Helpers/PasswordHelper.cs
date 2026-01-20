using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace SaaraMTrack.Helpers
{
    public class PasswordHelper
    {
        public static string GenerateSalt()
        {
            return Guid.NewGuid().ToString("N");
        }
        public static string Hash(string password, string salt)
        {
            using(SHA256 sha = SHA256.Create())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(password + salt);
                byte[] hash = sha.ComputeHash(bytes);
                return Convert.ToBase64String(hash);
            }

        }
        public static bool Verify(string enteredPassword, string storedHash, string salt)
        {
            string hash = Hash(enteredPassword, salt);
            return hash == storedHash;
        }
    }
}