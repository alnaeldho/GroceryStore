// Controllers/OrdersController.cs
using GroceryStore.Data;
using GroceryStore.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GroceryStore.Controllers
{
    [Authorize]
    public class OrdersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public OrdersController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // USER LIST: hide cancelled orders from the user’s view
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return Challenge();

            var orders = await _context.Orders
                .IgnoreQueryFilters() // still show soft-deleted products in items
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                .Where(o => o.UserId == userId && o.Status != "Cancelled")
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(orders);
        }

        // USER DETAILS: show order, even if products were later soft-deleted
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return Challenge();

            var order = await _context.Orders
                .IgnoreQueryFilters()
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                .Include(o => o.User)
                .FirstOrDefaultAsync(o => o.OrderId == id && o.UserId == userId);

            if (order == null) return NotFound();

            return View(order);
        }

        // USER CANCEL: instead of delete, mark as Cancelled and restore stock
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return Challenge();

            var order = await _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.OrderId == id && o.UserId == userId);

            if (order == null) return NotFound();

            // Only allow cancel while Processing
            if (order.Status == "Shipped" || order.Status == "Delivered")
            {
                TempData["Error"] = "Orders cannot be cancelled after they have been shipped.";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (order.Status == "Cancelled")
            {
                TempData["Success"] = "This order is already cancelled.";
                return RedirectToAction(nameof(Index));
            }

            // Mark cancelled
            order.Status = "Cancelled";

            // Restore inventory
            foreach (var item in order.OrderItems)
            {
                if (item.Product != null)
                {
                    item.Product.QuantityAvailable += item.Quantity;
                }
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Order cancelled.";
            return RedirectToAction(nameof(Index));
        }
    }
}
