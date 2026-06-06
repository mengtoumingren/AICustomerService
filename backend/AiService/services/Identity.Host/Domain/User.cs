using System;

namespace Identity.Host.Domain
{
    public class User
    {
        public Guid Id { get; private set; }
        public string Account { get; private set; } = null!;
        public string Username { get; private set; } = null!;
        public string Email { get; private set; } = null!;
        public string PasswordHash { get; private set; } = null!;
        public string PasswordSalt { get; private set; } = null!;
        public bool IsActive { get; private set; }
        public DateTime CreatedAt { get; private set; }
        
        public UserOrganization? Organization { get; private set; }

        protected User() { } // For EF Core

        public User(string account, string username, string email, string passwordHash, string passwordSalt)
        {
            Id = Guid.NewGuid();
            Account = account;
            Username = username;
            Email = email;
            PasswordHash = passwordHash;
            PasswordSalt = passwordSalt;
            IsActive = true;
            CreatedAt = DateTime.UtcNow;
        }

        public void SetOrganization(UserOrganization organization)
        {
            Organization = organization;
        }

        public void SetPassword(string passwordHash, string passwordSalt)
        {
            PasswordHash = passwordHash;
            PasswordSalt = passwordSalt;
        }

        public void Update(string username, string email)
        {
            Username = username;
            Email = email;
        }

        public void Enable()
        {
            IsActive = true;
        }

        public void Disable()
        {
            IsActive = false;
        }
    }
}