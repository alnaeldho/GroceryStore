using GroceryStore.Data;
using GroceryStore.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GroceryStore.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminOrdersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminOrdersController(ApplicationDbContext context)
        {
            _context = context;
        }

       
        [HttpGet]
        public async Task<IActionResult> Index(string? status = null)
        {
            var q = _context.Orders
                .IgnoreQueryFilters()                   
                .Include(o => o.User)
                .Include(o => o.OrderItems).ThenInclude(oi => oi.Product)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status))
                q = q.Where(o => o.Status == status);

            var orders = await q
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            ViewBag.SelectedStatus = status;
            return View(orders);
        }

        
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var order = await _context.Orders
                .IgnoreQueryFilters()
                .Include(o => o.User)
                .Include(o => o.OrderItems).ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.OrderId == id);

            if (order == null) return NotFound();
            return View(order);
        }

     
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            var allowed = new[] { "Processing", "Shipped", "Delivered", "Cancelled" };
            if (!allowed.Contains(status))
            {
                TempData["Error"] = "Invalid status.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var order = await _context.Orders
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(o => o.OrderId == id);

            if (order == null)
            {
                TempData["Error"] = "Order not found.";
                return RedirectToAction(nameof(Index));
            }

           
            if (order.IsCancelledByUser
                || (string.Equals(order.Status, "Cancelled", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(status, "Cancelled", StringComparison.OrdinalIgnoreCase)))
            {
                TempData["Error"] = "This order is cancelled and its status cannot be changed.";
                return RedirectToAction(nameof(Details), new { id });
            }

   
            if (string.Equals(order.Status, status, StringComparison.OrdinalIgnoreCase))
            {
                TempData["Success"] = "Status unchanged.";
                return RedirectToAction(nameof(Details), new { id });
            }

            order.Status = status;

            try
            {
                await _context.SaveChangesAsync();
                TempData["Success"] = "Order status updated.";
            }
            catch (DbUpdateConcurrencyException)
            {
                TempData["Error"] = "Failed to update due to a concurrency conflict. Please try again.";
            }

            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
