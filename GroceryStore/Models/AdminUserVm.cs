using System.Collections.Generic;

namespace GroceryStore.Models
{
    public sealed class AdminUserVm
    {
        public string Id { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? FullName { get; set; }

        
        public List<string> Roles { get; set; } = new();

       
        public bool IsAdmin => Roles.Contains("Admin");
        public bool IsUser => Roles.Contains("User");
    }
}
