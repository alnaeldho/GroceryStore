using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace GroceryStore.Models
{
    public class CheckoutViewModel
    {
       
        public List<CartItem> CartItems { get; set; } = new();

        
        [Required, Display(Name = "Full name")]
        public string ShippingFullName { get; set; } = string.Empty;

        [Required, Display(Name = "Address line 1")]
        public string Address1 { get; set; } = string.Empty;

        [Display(Name = "Address line 2")]
        public string? Address2 { get; set; }

        [Required]
        public string City { get; set; } = string.Empty;

        [Display(Name = "State/Province")]
        public string? State { get; set; }

        [Required, Display(Name = "Pincode / Postal code")]
        [RegularExpression(@"^[0-9A-Za-z\- ]{4,10}$", ErrorMessage = "Enter a valid pincode/postal code.")]
        public string PostalCode { get; set; } = string.Empty;

        [Required]
        public string Country { get; set; } = "India";

        [Required, Phone, Display(Name = "Phone number")]
        public string Phone { get; set; } = string.Empty;

      
        [Required, Display(Name = "Cardholder name")]
        public string CardName { get; set; } = string.Empty;

        [Required, Display(Name = "Card number")]
        [RegularExpression(@"^\d{12}$", ErrorMessage = "Card number must be exactly 12 digits.")]
        public string CardNumber { get; set; } = string.Empty;

        [Required, Range(1, 12), Display(Name = "Expiry month")]
        public int ExpMonth { get; set; }

        [Required, Range(2024, 2050), Display(Name = "Expiry year")]
        public int ExpYear { get; set; }

        [Required, Display(Name = "CVC")]
        [RegularExpression(@"^\d{3}$", ErrorMessage = "CVC must be exactly 3 digits.")]
        public string Cvc { get; set; } = string.Empty;
    }
}
