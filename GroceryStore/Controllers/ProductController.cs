// Controllers/ProductController.cs
using GroceryStore.Data;
using GroceryStore.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GroceryStore.Controllers
{
    public class ProductController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ProductController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }


        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Index(string? q = null, string? category = null)
        {
            var term = (q ?? string.Empty).Trim();
            var catRaw = (category ?? string.Empty).Trim();

            var query = _context.Products.AsNoTracking();

        
            if (!string.IsNullOrWhiteSpace(catRaw) &&
                Enum.TryParse<ProductCategory>(catRaw, ignoreCase: true, out var catEnum))
            {
                query = query.Where(p => p.Category == catEnum);
            }

          
            if (!string.IsNullOrWhiteSpace(term))
            {
                var pat = $"%{term}%";
                query = query.Where(p =>
                    EF.Functions.Like(p.Name, pat) ||
                    EF.Functions.Like(p.Description, pat));
            }

            var products = await query.OrderBy(p => p.Name).ToListAsync();

            ViewBag.SelectedCategory = catRaw;
            ViewBag.SearchTerm = term;

            return View(products);
        }

        // CART
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Cart()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return RedirectToAction("Login", "Account",
                    new { returnUrl = Url.Action(nameof(Cart), "Product") });

            var items = await _context.CartItems
                .Include(c => c.Product)
                .Where(c => c.UserId == userId)
                .ToListAsync();

            var changed = false;
            foreach (var item in items.ToList())
            {
                var p = item.Product;
                if (p == null || p.IsDeleted || p.QuantityAvailable <= 0)
                {
                    _context.CartItems.Remove(item);
                    changed = true;
                    continue;
                }

                if (item.Quantity > p.QuantityAvailable)
                {
                    item.Quantity = p.QuantityAvailable;
                    changed = true;
                }
            }
            if (changed) await _context.SaveChangesAsync();

        
            items = await _context.CartItems
                .Include(c => c.Product)
                .Where(c => c.UserId == userId)
                .ToListAsync();

            return View(items);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToCart(int productId, int quantity = 1)
        {
            if (quantity <= 0) quantity = 1;

            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return RedirectToAction("Login", "Account",
                    new { returnUrl = Url.Action(nameof(Index), "Product") });

            var product = await _context.Products.FindAsync(productId);
            if (product == null || product.IsDeleted)
            {
                TempData["Error"] = "This product is no longer available.";
                return RedirectToAction(nameof(Index));
            }

            if (product.QuantityAvailable <= 0)
            {
                TempData["Error"] = "This product is currently out of stock.";
                return RedirectToAction(nameof(Index));
            }

            if (quantity > product.QuantityAvailable)
            {
                TempData["Error"] = "Requested quantity exceeds available stock.";
                return RedirectToAction(nameof(Index));
            }

            var existing = await _context.CartItems
                .FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == productId);

            if (existing != null)
            {
                existing.Quantity = Math.Min(existing.Quantity + quantity, product.QuantityAvailable);
            }
            else
            {
                var user = await _userManager.FindByIdAsync(userId)
                           ?? throw new InvalidOperationException("User not found.");

                _context.CartItems.Add(new CartItem
                {
                    UserId = userId,
                    ProductId = productId,
                    Quantity = Math.Min(quantity, product.QuantityAvailable),
                    User = user,
                    Product = product
                });
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Added to cart.";
            return RedirectToAction(nameof(Cart));
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateCart(int cartItemId, int quantity)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return RedirectToAction("Login", "Account",
                    new { returnUrl = Url.Action(nameof(Cart), "Product") });

            var item = await _context.CartItems
                .Include(ci => ci.Product)
                .FirstOrDefaultAsync(ci => ci.CartItemId == cartItemId && ci.UserId == userId);

            if (item == null) return NotFound();

            var p = item.Product;
            if (p == null || p.IsDeleted || p.QuantityAvailable <= 0 || quantity <= 0)
            {
                _context.CartItems.Remove(item);
            }
            else
            {
                item.Quantity = Math.Min(quantity, p.QuantityAvailable);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Cart));
        }
    }
}
