using HotelSystem.Models;
using HotelSystem.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

[Authorize(Roles = "Admin")] // <--- THIS LOCKS THE ENTIRE CONTROLLER
public class HomeController : Controller
{
    private readonly HotelSystemContext _context;

    public HomeController(HotelSystemContext context)
    {
        _context = context;
    }


public async Task<IActionResult> Index(int? hotelId)
{
    // 1. Prepare the Dropdown List
    var hotels = await _context.Hotels.ToListAsync();

    var hotelList = hotels.Select(h => new SelectListItem
    {
        Value = h.HotelId.ToString(),
        Text = h.HotelName,
        Selected = h.HotelId == hotelId
    }).ToList();

    // Add a default "All Hotels" option at the top
    hotelList.Insert(0, new SelectListItem { Value = "", Text = "All Hotels" });

    // 2. Start building the queries (Queryable allows us to add 'Where' clauses dynamically)
    // Note: We include Floor so we can check the HotelId
    IQueryable<Room> roomQuery = _context.Rooms.Include(r => r.Floor);

        IQueryable<Booking> bookingQuery = _context.Bookings
            .Include(b => b.User)
            .Include(b => b.Room)
            .ThenInclude(r => r.Floor) // Need Floor to find the Hotel
            .ThenInclude(f => f.Hotel);

    // 3. Apply Filter if a Hotel is selected
    if (hotelId.HasValue)
    {
        roomQuery = roomQuery.Where(r => r.Floor.HotelId == hotelId);
        bookingQuery = bookingQuery.Where(b => b.Room.Floor.HotelId == hotelId);
    }

    // 4. Fetch the data
    var rooms = await roomQuery.ToListAsync();

    // Filter bookings for Today
    var todayBookings = await bookingQuery
        .Where(b => b.CheckIn.HasValue && b.CheckIn.Value.Date == DateTime.Today)
        .ToListAsync();

    // 5. Fill the ViewModel
    var viewModel = new DashboardViewModel
    {
        TotalRooms = rooms.Count,
        AvailableRooms = rooms.Count(r => r.RoomStatus == "Available"),
        OccupiedRooms = rooms.Count(r => r.RoomStatus == "Occupied"),
        TodayCheckIns = todayBookings.Count,
        RecentBookings = todayBookings.Take(5).ToList(),

        // Pass filter data back to view
        SelectedHotelId = hotelId,
        SelectedHotelName = hotelId.HasValue
            ? hotels.FirstOrDefault(h => h.HotelId == hotelId)?.HotelName
            : "All Hotels",
        HotelList = hotelList
    };

    return View(viewModel);
}
}