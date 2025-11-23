using Microsoft.AspNetCore.Mvc.Rendering;
namespace HotelSystem.Models.ViewModels
{
    public class DashboardViewModel
    {
        // Existing Stats
        public int TotalRooms { get; set; }
        public int AvailableRooms { get; set; }
        public int OccupiedRooms { get; set; }
        public int TodayCheckIns { get; set; }
        public decimal TodayRevenue { get; set; }
        public List<Booking> RecentBookings { get; set; } = new List<Booking>();

        // --- NEW: Filter Properties ---
        public int? SelectedHotelId { get; set; }
        public string SelectedHotelName { get; set; }
        public List<SelectListItem> HotelList { get; set; }
    }
}