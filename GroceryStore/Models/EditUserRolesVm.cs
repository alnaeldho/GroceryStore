namespace GroceryStore.Models
{
    public class UserDetailsVm
    {
        public string UserId { get; set; } = "";
        public string Email { get; set; } = "";
        public string? FullName { get; set; }
        public string? PhoneNumber { get; set; }
        public DateTime? CreatedOn { get; set; }

        public bool IsAdmin { get; set; }
        public bool IsUser { get; set; }

        public List<string> Roles { get; set; } = new List<string>();
    }
}
