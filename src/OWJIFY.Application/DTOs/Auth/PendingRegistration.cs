using OWJIFY.Domain.Enums;

namespace OWJIFY.Application.DTOs.Auth
{
    public class PendingRegistration
    {
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public UserRole AccountType { get; set; }
        public string VerificationCode { get; set; } = string.Empty;
    }
}
