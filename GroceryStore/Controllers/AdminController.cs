using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GroceryStore.Data;
using GroceryStore.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GroceryStore.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        private static readonly HashSet<string> AllowedExtensions =
            new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp", ".jfif" };
        private const long MaxUploadBytes = 5 * 1024 * 1024; // 5MB

        public AdminController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var products = await _context.Products
                .AsNoTracking()
                .Where(p => !p.IsDeleted)          
                .OrderBy(p => p.Name)
                .ToListAsync();

            return View(products);
        }

        // ------------------- CREATE -------------------
        [HttpGet]
        public IActionResult Create() => View(new Product());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Product product, IFormFile? imageFile)
        {
            if (!ModelState.IsValid) return View(product);

            if (imageFile is { Length: > 0 })
            {
                var save = await SaveImageAsync(imageFile);
                if (!save.ok)
                {
                    ModelState.AddModelError(string.Empty, save.error!);
                    return View(product);
                }
                product.ImageUrl = save.relativeUrl!;
            }

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Product created successfully.";
            return RedirectToAction(nameof(Index));
        }

        // ------------------- EDIT -------------------
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            // Only edit active products
            var product = await _context.Products.FirstOrDefaultAsync(p => p.ProductId == id && !p.IsDeleted);
            if (product == null) return NotFound();
            return View(product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Product formModel, IFormFile? imageFile)
        {
            if (id != formModel.ProductId) return NotFound();
            if (!ModelState.IsValid) return View(formModel);

            var product = await _context.Products.FirstOrDefaultAsync(p => p.ProductId == id && !p.IsDeleted);
            if (product == null) return NotFound();

            product.Name = formModel.Name;
            product.Description = formModel.Description;
            product.Price = formModel.Price;
            product.QuantityAvailable = formModel.QuantityAvailable;
            product.Category = formModel.Category;

            if (imageFile is { Length: > 0 })
            {
                var save = await SaveImageAsync(imageFile);
                if (!save.ok)
                {
                    ModelState.AddModelError(string.Empty, save.error!);
                    return View(formModel);
                }

                
                if (!string.IsNullOrWhiteSpace(product.ImageUrl) &&
                    product.ImageUrl.Replace('\\', '/')
                        .StartsWith("/images/products/", StringComparison.OrdinalIgnoreCase))
                {
                    var oldPath = Path.Combine(
                        _env.WebRootPath,
                        product.ImageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                    if (System.IO.File.Exists(oldPath))
                        System.IO.File.Delete(oldPath);
                }

                product.ImageUrl = save.relativeUrl!;
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Product updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        // ------------------- DELETE -------------------
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            
            var product = await _context.Products.FirstOrDefaultAsync(p => p.ProductId == id && !p.IsDeleted);
            if (product == null) return NotFound();
            return View(product);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            
            var product = await _context.Products
                .IgnoreQueryFilters()
                .Include(p => p.CartItems)
                .FirstOrDefaultAsync(p => p.ProductId == id);

            if (product == null) return NotFound();

            
            product.IsDeleted = true;

            
            if (product.CartItems != null)
            {
                foreach (var cartItem in product.CartItems)
                    cartItem.IsOutOfStock = true;
            }


            if (!string.IsNullOrWhiteSpace(product.ImageUrl) &&
                product.ImageUrl.Replace('\\', '/').StartsWith("/images/products/", StringComparison.OrdinalIgnoreCase))
            {
                var oldPath = Path.Combine(_env.WebRootPath, product.ImageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
                product.ImageUrl = null; 
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Product '{product.Name}' has been deleted (soft).";
            return RedirectToAction(nameof(Index));
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(int id)
        {
            var product = await _context.Products
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(p => p.ProductId == id);

            if (product == null) return NotFound();

            if (!product.IsDeleted)
            {
                TempData["Success"] = "Product is already active.";
                return RedirectToAction(nameof(Index));
            }

            product.IsDeleted = false;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Product '{product.Name}' has been restored.";
            return RedirectToAction(nameof(Index));
        }

        
        private async Task<(bool ok, string? relativeUrl, string? error)> SaveImageAsync(IFormFile file)
        {
            var ext = Path.GetExtension(file.FileName);
            if (!AllowedExtensions.Contains(ext))
                return (false, null, "Only JPG, PNG, WEBP, or JFIF images are allowed.");

            if (file.Length > MaxUploadBytes)
                return (false, null, "Image is too large. Max 5MB.");

            var uploads = Path.Combine(_env.WebRootPath, "images", "products");
            Directory.CreateDirectory(uploads);

            var fileName = $"{Guid.NewGuid()}{ext}";
            var physicalPath = Path.Combine(uploads, fileName);

            await using var stream = System.IO.File.Create(physicalPath);
            await file.CopyToAsync(stream);

            var relative = $"/images/products/{fileName}";
            return (true, relative, null);
        }
    }
}
