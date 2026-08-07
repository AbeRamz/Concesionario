namespace Concesionario.Models
{
    public class LoginResponse
    {
        public bool requiereMfa { get; set; }
        public string token { get; set; }
        public string refreshToken { get; set; }
        public string userId { get; set; }
    }
}
