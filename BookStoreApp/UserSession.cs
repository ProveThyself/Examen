using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BookStoreApp
{
    public static class UserSession
    {
        public static int UserID { get; set; }
        public static string FullName { get; set; }
        public static string Role { get; set; }
        public static bool IsGuest { get; set; }

        public static void SetUser(int userId, string fullName, string role)
        {
            UserID = userId;
            FullName = fullName;
            Role = role;
            IsGuest = false;
        }

        public static void SetGuest()
        {
            UserID = 0;
            FullName = "Гость";
            Role = "Guest";
            IsGuest = true;
        }

        public static void Clear()
        {
            UserID = 0;
            FullName = "";
            Role = "";
            IsGuest = false;
        }
    }
}