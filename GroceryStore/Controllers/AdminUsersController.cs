using GroceryStore.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GroceryStore.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminUsersController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminUsersController(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

     
        [HttpGet]
        public async Task<IActionResult> Index()
        {
           
            var users = await _userManager.Users
                .AsNoTracking()
                .OrderBy(u => u.FullName ?? u.Email)
                .ToListAsync();

            
            var list = new List<AdminUserVm>(users.Count);
            foreach (var u in users)
            {
                var roles = await _userManager.GetRolesAsync(u); 
                list.Add(new AdminUserVm
                {
                    Id = u.Id,
                    Email = u.Email ?? string.Empty,
                    FullName = u.FullName,
                    Roles = roles.ToList()
                });
            }

            return View(list);
        }

        
        [HttpGet]
        public async Task<IActionResult> ViewUser(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return NotFound();

            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            var roles = await _userManager.GetRolesAsync(user);

            var vm = new UserDetailsVm
            {
                UserId = user.Id,
                Email = user.Email ?? string.Empty,
                FullName = user.FullName,
                PhoneNumber = user.PhoneNumber,
                Roles = roles.ToList(),
                IsAdmin = roles.Contains("Admin"),
                IsUser = roles.Contains("User")
            };

            return View(vm);
        }
    }
}
