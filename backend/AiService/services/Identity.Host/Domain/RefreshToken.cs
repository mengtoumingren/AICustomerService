using System;

namespace Identity.Host.Domain
{
    public class RefreshToken
    {
        public Guid Id { get; private set; }
        public Guid UserId { get; private set; }
        public string Token { get; private set; } = null!;
        public DateTime ExpiryDate { get; private set; }
        public bool IsRevoked { get; private set; }
        public DateTime CreatedAt { get; private set; }

        protected RefreshToken() { } // For EF Core

        public RefreshToken(Guid userId, string token, DateTime expiryDate)
        {
            Id = Guid.NewGuid();
            UserId = userId;
            Token = token;
            ExpiryDate = expiryDate;
            IsRevoked = false;
            CreatedAt = DateTime.UtcNow;
        }
        
        public bool IsActive => !IsRevoked && ExpiryDate > DateTime.UtcNow;

        public void Revoke()
        {
            IsRevoked = true;
        }
    }
}