using System;

namespace Identity.Host.Domain
{
    public class UserOrganization
    {
        public Guid Id { get; private set; }
        public Guid UserId { get; private set; }
        
        public string? OrganizationName { get; private set; }
        public string? Country { get; private set; }
        public string? Province { get; private set; }
        public string? City { get; private set; }
        public string? Region { get; private set; }
        public string? PostalCode { get; private set; }
        public string? Address { get; private set; }

        protected UserOrganization() { } // For EF Core

        public UserOrganization(Guid userId, string? organizationName, string? country, string? province, string? city, string? region, string? postalCode, string? address)
        {
            Id = Guid.NewGuid();
            UserId = userId;
            OrganizationName = organizationName;
            Country = country;
            Province = province;
            City = city;
            Region = region;
            PostalCode = postalCode;
            Address = address;
        }

        public void Update(string? organizationName, string? country, string? province, string? city, string? region, string? postalCode, string? address)
        {
            OrganizationName = organizationName;
            Country = country;
            Province = province;
            City = city;
            Region = region;
            PostalCode = postalCode;
            Address = address;
        }
    }
}