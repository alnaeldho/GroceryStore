
using System.ComponentModel.DataAnnotations;

namespace GroceryStore.Models
{
    public enum ProductCategory
    {
        Vegetables,
        Fruits,
        Drinks,
        Meat,
        Eggs,
        Bakery,
        Dairy,
        Snacks,
        Other
    }

    public class Product
    {
        public int ProductId { get; set; }

        [Required, StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required, StringLength(500)]
        public string Description { get; set; } = string.Empty;

        [Required]
        public ProductCategory Category { get; set; } = ProductCategory.Other;

        public string? ImageUrl { get; set; }

        [Range(0.01, 10000)]
        public decimal Price { get; set; }

        [Range(0, 1000)]
        public int QuantityAvailable { get; set; }

       
        public bool IsDeleted { get; set; } = false;

        
        public ICollection<CartItem>? CartItems { get; set; }
        public ICollection<OrderItem>? OrderItems { get; set; }
    }
}
