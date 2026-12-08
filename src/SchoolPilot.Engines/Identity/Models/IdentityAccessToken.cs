
namespace SchoolPilot.Engines.Identity.Models
{
    public class IdentityAccessToken
    {
        public string Token { get; set; }
        public string TokenType { get; set; }

        public override string ToString()
        {
            return TokenType + " " + Token;
        }
    }
}
