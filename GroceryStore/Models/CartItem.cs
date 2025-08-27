
namespace GroceryStore.Models
{
    public class CartItem
    {
        public int CartItemId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public bool IsOutOfStock { get; set; } = false; 
        public ApplicationUser? User { get; set; }
        public Product? Product { get; set; }
    }
}
