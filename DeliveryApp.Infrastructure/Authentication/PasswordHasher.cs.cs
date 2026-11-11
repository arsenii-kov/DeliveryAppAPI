using DeliveryApp.Application.Interfaces;

namespace DeliveryApp.Infrastructure.Authentication
{
    public class PasswordHasher : IPasswordHasher
    {
        public string HashPassword(string password)
        {
            string hashedPasssword = BCrypt.Net.BCrypt.HashPassword(password);
            return hashedPasssword;
        }

        public bool VerifyPassword(string password, string passwordHash)
        {
            bool isVerified = BCrypt.Net.BCrypt.Verify(password, passwordHash);
            return isVerified;
        }
    }
}
