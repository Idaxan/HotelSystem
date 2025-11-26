using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;

namespace HotelSystem.Models // This namespace must match the error message
{
    // --- ViewModel for Adding a Service ---
    public class AddServiceViewModel
    {
        public int BookingId { get; set; }
        public int ServiceId { get; set; }
        public List<SelectListItem>? AvailableServices { get; set; }
    }

    // --- ViewModel for Adding an Amenity ---
    public class AddAmenityViewModel
    {
        public int BookingId { get; set; }
        public int AmenityId { get; set; }
        public List<SelectListItem>? AvailableAmenities { get; set; }
    }

    // --- ViewModels for Ordering Food ---
    public class OrderFoodViewModel
    {
        public int BookingId { get; set; }
        public List<FoodItemSelection> MenuItems { get; set; } = new List<FoodItemSelection>();
    }

    public class FoodItemSelection
    {
        public int MenuId { get; set; }
        public string FoodName { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
    }
}