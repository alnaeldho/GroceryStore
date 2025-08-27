using GroceryStore.Data;
using GroceryStore.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GroceryStore.Controllers
{
    [Authorize]
    public class CheckoutController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public CheckoutController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return Challenge();

            var items = await _context.CartItems
                .Include(ci => ci.Product)
                .Where(ci => ci.UserId == userId)
                .ToListAsync();

            var user = await _userManager.FindByIdAsync(userId);

            var model = new CheckoutViewModel
            {
                CartItems = items,
                ShippingFullName = user?.FullName ?? string.Empty,
                Country = "Canada"
            };

            return View(model);
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(CheckoutViewModel model)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return Challenge();

           
            model.CartItems = await _context.CartItems
                .Include(ci => ci.Product)
                .Where(ci => ci.UserId == userId)
                .ToListAsync();

            
            var changed = false;
            foreach (var ci in model.CartItems.ToList())
            {
                var p = ci.Product;
                if (p == null || p.IsDeleted || p.QuantityAvailable <= 0)
                {
                    _context.CartItems.Remove(ci);
                    model.CartItems.Remove(ci);
                    changed = true;
                    continue;
                }

                if (ci.Quantity > p.QuantityAvailable)
                {
                    ci.Quantity = p.QuantityAvailable;
                    changed = true;
                }
            }
            if (changed) await _context.SaveChangesAsync();

            if (!model.CartItems.Any())
            {
                ModelState.AddModelError(string.Empty, "Your cart is empty.");
            }

            
            if (ModelState.IsValid)
            {
                var now = DateTime.UtcNow;
                
                var expMonth = model.ExpMonth is >= 1 and <= 12 ? model.ExpMonth : 1;
                var expYear = model.ExpYear > 0 ? model.ExpYear : now.Year;

                var lastOfMonth = new DateTime(expYear, expMonth, 1).AddMonths(1).AddDays(-1);
                if (lastOfMonth < now.Date)
                    ModelState.AddModelError(nameof(model.ExpYear), "Card has expired.");
            }

            if (!ModelState.IsValid)
                return View(model);

            
            string shippingAddress =
                $"{model.ShippingFullName ?? string.Empty}\n{model.Address1 ?? string.Empty}" +
                (string.IsNullOrWhiteSpace(model.Address2) ? "" : $", {model.Address2}") +
                $"\n{model.City ?? string.Empty}{(string.IsNullOrWhiteSpace(model.State) ? "" : ", " + model.State)} {model.PostalCode ?? string.Empty}\n{model.Country ?? string.Empty}\nPhone: {model.Phone ?? string.Empty}";

       
            string digits = new string((model.CardNumber ?? string.Empty).Where(char.IsDigit).ToArray());
            string last4 = digits.Length >= 4 ? digits[^4..] : digits;
            string paymentSummary = $"{model.CardName ?? string.Empty} •••• {last4} exp {(model.ExpMonth):D2}/{model.ExpYear}";

            var user = await _userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("User not found.");

            var order = new Order
            {
                UserId = userId,
                User = user,
                OrderDate = DateTime.UtcNow,
                ShippingAddress = shippingAddress,
                PaymentDetails = paymentSummary,
                Status = "Processing"
            };

           
            foreach (var ci in model.CartItems)
            {
                var p = ci.Product;
                if (p == null || p.IsDeleted) continue; 

                var qty = Math.Min(ci.Quantity, p.QuantityAvailable);
                if (qty <= 0) continue;

                order.OrderItems.Add(new OrderItem
                {
                    ProductId = ci.ProductId,
                    Product = p,
                    Quantity = qty,
                    PriceAtPurchase = p.Price
                });

                p.QuantityAvailable -= qty;
            }

            if (!order.OrderItems.Any())
            {
                ModelState.AddModelError(string.Empty, "Nothing to place. Items are out of stock.");
                return View(model);
            }

            _context.Orders.Add(order);

            // Clear cart
            _context.CartItems.RemoveRange(model.CartItems);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(OrderConfirmation), new { id = order.OrderId });
        }

        
        [HttpGet]
        public async Task<IActionResult> OrderConfirmation(int id)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return Challenge();

            var order = await _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.OrderId == id && o.UserId == userId);

            if (order == null) return NotFound();

            return View(order);
        }
    }
}
