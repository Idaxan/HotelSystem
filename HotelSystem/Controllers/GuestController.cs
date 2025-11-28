using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HotelSystem.Models;

namespace HotelSystem.Controllers
{
    public class GuestController : Controller
    {
        private readonly HotelSystemContext _context;

        public GuestController(HotelSystemContext context)
        {
            _context = context;
        }

        // GET: Guest/Index (The Landing Page)
        [AllowAnonymous]
        public async Task<IActionResult> Index(DateTime? checkIn, DateTime? checkOut, int? hotelId)
        {
            if (User.IsInRole("Admin"))
            {
                return RedirectToAction("Index", "Home"); // Send Admins to Dashboard
            }

            var start = checkIn ?? DateTime.Today;
            var end = checkOut ?? DateTime.Today.AddDays(1);

            var availableRooms = _context.Rooms
                .Include(r => r.RoomType)
                .Include(r => r.Floor).ThenInclude(f => f.Hotel)
                .Include(r => r.Assets).ThenInclude(a => a.AssetType)
                .Where(r => r.RoomStatus != "Maintenance" && r.RoomStatus != "Unavailable")
                .Where(r => !r.Bookings.Any(b =>
                    b.BookingStatus.StatusName != "Cancelled" &&
                    (start < b.CheckOut && end > b.CheckIn)
                ))
                .AsQueryable();

            if (hotelId.HasValue)
            {
                availableRooms = availableRooms.Where(r => r.Floor.HotelId == hotelId);
            }

            ViewBag.CheckIn = start;
            ViewBag.CheckOut = end;
            ViewBag.Hotels = await _context.Hotels.ToListAsync();

            return View(await availableRooms.ToListAsync());
        }

        // GET: Guest/Details/5
        [AllowAnonymous]
        public async Task<IActionResult> Details(int id, DateTime? checkIn, DateTime? checkOut)
        {
            var room = await _context.Rooms
                .Include(r => r.RoomType)
                .Include(r => r.Floor).ThenInclude(f => f.Hotel)
                .Include(r => r.Assets).ThenInclude(a => a.AssetType)
                .Include(r => r.Amenities).ThenInclude(a => a.AmenityType)
                .FirstOrDefaultAsync(m => m.RoomId == id);

            if (room == null) return NotFound();

            ViewBag.CheckIn = checkIn ?? DateTime.Today;
            ViewBag.CheckOut = checkOut ?? DateTime.Today.AddDays(1);

            return View(room);
        }

        // GET: Guest/Book (The Summary Page)
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Book(int roomId, DateTime checkIn, DateTime checkOut)
        {
            var room = await _context.Rooms
                .Include(r => r.RoomType)
                .Include(r => r.Floor).ThenInclude(f => f.Hotel)
                .FirstOrDefaultAsync(m => m.RoomId == roomId);

            if (room == null) return NotFound();

            ViewBag.CheckIn = checkIn;
            ViewBag.CheckOut = checkOut;
            ViewBag.Nights = (checkOut - checkIn).Days < 1 ? 1 : (checkOut - checkIn).Days;

            return View(room);
        }

        // POST: Guest/ConfirmBooking
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        // Added 'paymentTiming' parameter
        public async Task<IActionResult> ConfirmBooking(int roomId, DateTime checkIn, DateTime checkOut, string paymentMethod, string paymentTiming)
        {
            var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userIdString)) return RedirectToAction("Login", "Account");
            int userId = int.Parse(userIdString);

            // ... (Room Availability Check remains the same) ...

            var room = await _context.Rooms.FindAsync(roomId);
            if (room == null) return NotFound();

            int nights = (checkOut - checkIn).Days;
            if (nights < 1) nights = 1;
            decimal totalCost = (room.Price ?? 0) * nights;

            // 1. Determine Payment Status
            string payStatus = (paymentTiming == "Now") ? "Paid" : "Pending";

            // 2. Create Booking
            var booking = new Booking
            {
                UserId = userId,
                RoomId = roomId,
                CheckIn = null,
                CheckOut = null,
                StartDay = DateOnly.FromDateTime(checkIn),
                EndDay = DateOnly.FromDateTime(checkOut),
                BookingStatusId = 1, // Pending/Confirmed
                PaymentStatus = payStatus, // <--- DYNAMIC NOW
                RoomDiscount = 0
            };
            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            // 3. Create Payment Record ONLY if paying now
            if (paymentTiming == "Now")
            {
                var payment = new Payment
                {
                    BookingId = booking.BookingId,
                    Amount = totalCost,
                    Method = paymentMethod,
                    PaymentStatus = "Completed",
                    PaidAt = DateTime.Now
                };
                _context.Payments.Add(payment);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(MyBookings));
        }

        // GET: Guest/MyBookings
        [Authorize]
        public async Task<IActionResult> MyBookings()
        {
            var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userIdString)) return RedirectToAction("Login", "Account");
            int userId = int.Parse(userIdString);

            var bookings = _context.Bookings
                .Include(b => b.Room).ThenInclude(r => r.Floor).ThenInclude(f => f.Hotel)
                .Include(b => b.Room).ThenInclude(r => r.RoomType)
                .Include(b => b.BookingStatus)
                // --- NEW INCLUDES START ---
                .Include(b => b.BookingServices)
                .Include(b => b.BookingAmenities)
                .Include(b => b.FoodOrders).ThenInclude(fo => fo.FoodOrderItems)
                // --- NEW INCLUDES END ---
                .Where(b => b.UserId == userId)
                .OrderByDescending(b => b.StartDay);

            return View(await bookings.ToListAsync());
        }



        // GET: Guest/Dining
        [AllowAnonymous]
        public async Task<IActionResult> Dining(string category)
        {
            var query = _context.FoodMenus.AsQueryable();
            if (!string.IsNullOrEmpty(category))
            {
                query = query.Where(f => f.Category == category);
            }

            ViewBag.Categories = await _context.FoodMenus.Select(m => m.Category).Distinct().ToListAsync();
            ViewBag.CurrentCategory = category;

            return View(await query.ToListAsync());
        }

        // GET: Guest/BookingDetails/5
        [Authorize]
        public async Task<IActionResult> BookingDetails(int id)
        {
            var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userIdString)) return RedirectToAction("Login", "Account");
            int userId = int.Parse(userIdString);

            var booking = await _context.Bookings
                // 1. Basic Info
                .Include(b => b.Room).ThenInclude(r => r.Floor).ThenInclude(f => f.Hotel)
                .Include(b => b.Room).ThenInclude(r => r.RoomType)
                .Include(b => b.BookingStatus)
                .Include(b => b.Payments)

                // 2. Services (Spa, etc.)
                .Include(b => b.BookingServices).ThenInclude(bs => bs.Service)
                .Include(b => b.BookingAmenities).ThenInclude(ba => ba.Amenity).ThenInclude(a => a.AmenityType)

                // 3. FOOD ORDERS (THIS IS MISSING!)
                .Include(b => b.FoodOrders)
                    .ThenInclude(fo => fo.FoodOrderItems)
                        .ThenInclude(fi => fi.Menu)

                .Where(b => b.UserId == userId)
                .FirstOrDefaultAsync(m => m.BookingId == id);

            if (booking == null) return NotFound();

            return View(booking);
        }

        // GET: Guest/Cancel/5
        [Authorize]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

            var booking = await _context.Bookings
                .Include(b => b.Room).ThenInclude(r => r.Floor).ThenInclude(f => f.Hotel)
                .Include(b => b.BookingStatus)
                .FirstOrDefaultAsync(m => m.BookingId == id);

            if (booking == null) return NotFound();

            // SECURITY: Ensure this booking belongs to the logged-in user
            if (booking.UserId != userId)
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            // LOGIC: Can only cancel 'Pending' bookings (not CheckedIn or Completed)
            if (booking.BookingStatusId != 1)
            {
                TempData["ErrorMessage"] = "You cannot cancel a booking that is already active or completed.";
                return RedirectToAction(nameof(MyBookings));
            }

            return View(booking);
        }

        // POST: Guest/Cancel/5
        [HttpPost, ActionName("Cancel")]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> CancelConfirmed(int id)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
            var booking = await _context.Bookings.FindAsync(id);

            if (booking != null)
            {
                // SECURITY CHECK AGAIN
                if (booking.UserId != userId) return RedirectToAction("AccessDenied", "Account");

                // Update Status to Cancelled (4)
                booking.BookingStatusId = 4;
                _context.Update(booking);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Reservation cancelled successfully.";
            }
            return RedirectToAction(nameof(MyBookings));
        }
    }
}