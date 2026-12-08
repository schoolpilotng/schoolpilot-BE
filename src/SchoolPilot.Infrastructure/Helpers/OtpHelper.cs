
using System.Security.Cryptography;
using System.Text;

namespace SchoolPilot.Infrastructure.Helpers
{
    public interface IOtpHelper
    {
        string GenerateCode();

        string Hash(string code, string secret);

        bool Verify(string code, string storedHash, string secret);
    }

    public class OtpHelper : IOtpHelper
    {
        public string GenerateCode()
        {
            var value = RandomNumberGenerator.GetInt32(100000, 1_000_000);
            return value.ToString();
        }

        public string Hash(string code, string secret)
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(code));
            return Convert.ToBase64String(hash);
        }

        public bool Verify(string code, string storedHash, string secret)
        {
            var computed = Hash(code, secret);
            var a = Encoding.UTF8.GetBytes(computed);
            var b = Encoding.UTF8.GetBytes(storedHash);
            if (a.Length != b.Length) return false;
            return CryptographicOperations.FixedTimeEquals(a, b);
        }
    }
}
