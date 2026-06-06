using System;
using System.Collections.Generic;

namespace Identity.Host.Application.Dtos
{
    public class CreateUserDto
    {
        public string Account { get; set; } = null!;
        public string Username { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string Password { get; set; } = null!;
    }

    public class UpdateUserDto
    {
        public string Username { get; set; } = null!;
        public string Email { get; set; } = null!;
        public OrganizationDto? Organization { get; set; }
    }

    public class OrganizationDto
    {
        public string? OrganizationName { get; set; }
        public string? Country { get; set; }
        public string? Province { get; set; }
        public string? City { get; set; }
        public string? Region { get; set; }
        public string? PostalCode { get; set; }
        public string? Address { get; set; }
    }

    public class UserDto
    {
        public Guid Id { get; set; }
        public string Account { get; set; } = null!;
        public string Username { get; set; } = null!;
        public string Email { get; set; } = null!;
        public bool IsActive { get; set; }
        public OrganizationDto? Organization { get; set; }
    }

    public class PagedResult<T>
    {
        public int TotalCount { get; set; }
        public List<T> Items { get; set; } = new List<T>();
    }
}