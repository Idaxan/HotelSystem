using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization; // Required for security
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using HotelSystem.Models;
using HotelSystem.Models.ViewModels; // Required for BookingCreateViewModel

namespace HotelSystem.Controllers
{
    // LOCK: Only Administrators can access this controller
    [Authorize(Roles = "Admin")]
    public class BookingsController : Controller
    {
        private readonly HotelSystemContext _context;

        public BookingsController(HotelSystemContext context)
        {
            _context = context;
        }

        // ==========================================
        // 1. LIST & FILTER RESERVATIONS
        // ==========================================
        // GET: Bookings
        public async Task<IActionResult> Index(string status, int? hotelId, string guestName)
        {
            var query = _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Room).ThenInclude(r => r.Floor).ThenInclude(f => f.Hotel)
                .Include(b => b.BookingStatus)
                .AsQueryable();

            // --- FILTERS ---
            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(b => b.BookingStatus.StatusName == status);
            }

            if (hotelId.HasValue)
            {
                query = query.Where(b => b.Room.Floor.HotelId == hotelId);
            }

            if (!string.IsNullOrEmpty(guestName))
            {
                query = query.Where(b => b.User.FirstName.Contains(guestName) ||
                                         b.User.LastName.Contains(guestName));
            }

            // Order by Newest Arrival
            query = query.OrderByDescending(b => b.StartDay);

            // Populate Dropdowns for Filter Bar
            ViewData["HotelId"] = new SelectList(_context.Hotels, "HotelId", "HotelName", hotelId);
            ViewData["Status"] = new SelectList(_context.BookingStatusTypes, "StatusName", "StatusName", status);
            ViewData["CurrentGuest"] = guestName;

            return View(await query.ToListAsync());
        }

        // ==========================================
        // 2. VIEW BOOKING DETAILS (The "Front Desk" View)
        // ==========================================
        // GET: Bookings/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var booking = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Room).ThenInclude(r => r.Floor).ThenInclude(f => f.Hotel)
                .Include(b => b.Room).ThenInclude(r => r.RoomType)
                .Include(b => b.BookingStatus)
                .Include(b => b.Payments) // <--- CRITICAL: Load Payments to calculate balance
                                          // Include Services & Food for full invoice view
                .Include(b => b.BookingServices).ThenInclude(bs => bs.Service)
                .Include(b => b.BookingAmenities).ThenInclude(ba => ba.Amenity)
                .Include(b => b.FoodOrders).ThenInclude(fo => fo.FoodOrderItems).ThenInclude(fi => fi.Menu)
                .FirstOrDefaultAsync(m => m.BookingId == id);

            if (booking == null) return NotFound();

            return View(booking);
        }

        // ==========================================
        // 3. CREATE NEW RESERVATION (The Wizard)
        // ==========================================
        // GET: Bookings/Create
        public IActionResult Create()
        {
            var viewModel = new BookingCreateViewModel
            {
                CheckIn = DateTime.Today,
                CheckOut = DateTime.Today.AddDays(1),

                // Populate Guest List (Name + Email for easier searching)
                GuestList = _context.Users
                    .Select(u => new SelectListItem
                    {
                        Value = u.UserId.ToString(),
                        Text = $"{u.FirstName} {u.LastName} ({u.Email})"
                    }).ToList(),

                // Populate Room List (Code + Type + Price)
                RoomList = _context.Rooms
                    .Include(r => r.Floor).ThenInclude(f => f.Hotel)
                    .Include(r => r.RoomType)
                    .Where(r => r.RoomStatus == "Available") // Only show free rooms
                    .ToList()
                    .Select(r => new SelectListItem
                    {
                        Value = r.RoomId.ToString(),
                        Text = $"{r.FormattedRoomCode} - {r.RoomType?.RoomType1} (${r.Price:0})"
                    }).ToList()
            };

            return View(viewModel);
        }

        // POST: Bookings/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(BookingCreateViewModel model)
        {
            if (ModelState.IsValid)
            {
                if (model.CheckIn >= model.CheckOut)
                {
                    ModelState.AddModelError("CheckOut", "Check-out must be after Check-in.");
                }
                else
                {
                    var booking = new Booking
                    {
                        UserId = model.UserId,
                        RoomId = model.RoomId,
                        // Set Planned Dates
                        StartDay = DateOnly.FromDateTime(model.CheckIn),
                        EndDay = DateOnly.FromDateTime(model.CheckOut),
                        // Ensure Actual Events are NULL initially
                        CheckIn = null,
                        CheckOut = null,

                        BookingStatusId = 1, // 1 = Pending
                        PaymentStatus = "Pending",
                        RoomDiscount = 0
                    };

                    _context.Add(booking);

                    // Optional: You could mark room as Reserved here, but we usually wait for CheckIn
                    // var room = await _context.Rooms.FindAsync(model.RoomId);
                    // if(room != null) { room.RoomStatus = "Occupied"; _context.Update(room); }

                    await _context.SaveChangesAsync();

                    // Redirect to the new booking's details page
                    return RedirectToAction(nameof(Details), new { id = booking.BookingId });
                }
            }

            // Reload Lists on Failure
            model.GuestList = _context.Users.Select(u => new SelectListItem { Value = u.UserId.ToString(), Text = u.Username }).ToList();
            model.RoomList = _context.Rooms.Select(r => new SelectListItem { Value = r.RoomId.ToString(), Text = r.FormattedRoomCode }).ToList();

            return View(model);
        }

        // ==========================================
        // 4. LIFECYCLE ACTIONS (Check In/Out/Pay)
        // ==========================================

        // POST: Bookings/CheckIn/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckIn(int id)
        {
            var booking = await _context.Bookings.Include(b => b.Room).FirstOrDefaultAsync(b => b.BookingId == id);
            if (booking == null) return NotFound();

            // 1. Update Booking Status (2 = CheckedIn)
            booking.BookingStatusId = 2;
            booking.CheckIn = DateTime.Now; // Set Actual Arrival Time

            // 2. Lock the Room
            if (booking.Room != null)
            {
                booking.Room.RoomStatus = "Occupied";
                _context.Update(booking.Room);
            }

            _context.Update(booking);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: Bookings/CheckOut/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckOut(int id)
        {
            // 1. Get the Booking
            var booking = await _context.Bookings
                .Include(b => b.Room)
                .FirstOrDefaultAsync(b => b.BookingId == id);

            if (booking == null) return NotFound();

            // 2. Update Booking Status
            booking.BookingStatusId = 3; // Completed
            booking.CheckOut = DateTime.Now;

            // 3. LOGIC: Free the Room & Move Amenities
            if (booking.Room != null)
            {
                // A. Mark Room Available
                booking.Room.RoomStatus = "Available"; // Or "Maintenance" for cleaning
                _context.Update(booking.Room);

                // B. MOVE AMENITIES TO STORAGE
                // Find all physical items currently in this room
                var amenitiesInRoom = await _context.Amenities
                    .Where(a => a.RoomId == booking.RoomId)
                    .ToListAsync();

                foreach (var item in amenitiesInRoom)
                {
                    // OPTIONAL: You might want to skip "Permanent" items like TVs.
                    // You can filter them by name or type if needed. 
                    // For now, we move EVERYTHING as requested.

                    item.RoomId = null;        // Send to Storage
                    item.Status = "Available"; // Ready for next guest
                                               // item.HotelId remains unchanged (It stays in the same hotel's storage)

                    _context.Update(item);
                }
            }

            _context.Update(booking);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: Bookings/AddPayment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddPayment(int bookingId, decimal amount, string method)
        {
            var booking = await _context.Bookings.FindAsync(bookingId);
            if (booking == null) return NotFound();

            // 1. Create Payment Record
            var payment = new Payment
            {
                BookingId = bookingId,
                Amount = amount,
                Method = method,
                PaymentStatus = "Completed",
                PaidAt = DateTime.Now
            };
            _context.Add(payment);

            // 2. Update Booking Payment Status
            // (Simple logic: mark as paid if a payment is made)
            booking.PaymentStatus = "Paid";
            _context.Update(booking);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id = bookingId });
        }

        // ==========================================
        // 5. CANCELLATION LOGIC
        // ==========================================

        // GET: Bookings/Cancel/5
        public async Task<IActionResult> Cancel(int? id)
        {
            if (id == null) return NotFound();

            var booking = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Room).ThenInclude(r => r.Floor).ThenInclude(f => f.Hotel)
                .Include(b => b.BookingStatus)
                .FirstOrDefaultAsync(m => m.BookingId == id);

            if (booking == null) return NotFound();

            // Validation: Cannot cancel if Active/Completed
            if (booking.BookingStatusId == 2 || booking.BookingStatusId == 3)
            {
                TempData["ErrorMessage"] = "Cannot cancel a booking that is currently Active or Completed.";
                return RedirectToAction(nameof(Index));
            }

            return View(booking);
        }

        // POST: Bookings/Cancel/5
        [HttpPost, ActionName("Cancel")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelConfirmed(int id)
        {
            var booking = await _context.Bookings.FindAsync(id);
            if (booking != null)
            {
                // 4 = Cancelled
                booking.BookingStatusId = 4;
                _context.Update(booking);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // 6. STANDARD EDIT/DELETE (For corrections)
        // ==========================================

        // GET: Bookings/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null) return NotFound();

            // 1. Formatted User List
            var users = _context.Users.Select(u => new {
                u.UserId,
                FullName = $"{u.FirstName} {u.LastName} ({u.Email})"
            }).ToList();
            ViewData["UserId"] = new SelectList(users, "UserId", "FullName", booking.UserId);

            // 2. Formatted Room List
            // We fetch data first, then format in memory to use the 'FormattedRoomCode' logic
            var rooms = _context.Rooms
                .Include(r => r.Floor).ThenInclude(f => f.Hotel)
                .Include(r => r.RoomType)
                .ToList()
                .Select(r => new {
                    r.RoomId,
                    DisplayText = $"{r.FormattedRoomCode} - {r.RoomType?.RoomType1}"
                }).OrderBy(r => r.DisplayText);
            ViewData["RoomId"] = new SelectList(rooms, "RoomId", "DisplayText", booking.RoomId);

            // 3. Status List
            ViewData["BookingStatusId"] = new SelectList(_context.BookingStatusTypes, "BookingStatusId", "StatusName", booking.BookingStatusId);

            return View(booking);
        }

        // POST: Bookings/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("BookingId,RoomId,StartDay,EndDay")] Booking booking)
        {
            if (id != booking.BookingId) return NotFound();

            if (ModelState.IsValid)
            {
                // Conflict Check: Is room taken?
                bool isOccupied = await _context.Bookings.AnyAsync(b =>
                    b.RoomId == booking.RoomId &&
                    b.BookingId != booking.BookingId && // Ignore self
                    b.BookingStatusId != 4 && // Ignore cancelled
                    b.StartDay < booking.EndDay && booking.StartDay < b.EndDay); // Overlap logic

                if (isOccupied)
                {
                    ModelState.AddModelError("", "The room is unavailable for these new dates.");
                    return View(booking);
                }

                try
                {
                    _context.Attach(booking);
                    _context.Entry(booking).Property(x => x.StartDay).IsModified = true;
                    _context.Entry(booking).Property(x => x.EndDay).IsModified = true;
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!BookingExists(booking.BookingId)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Details), new { id = booking.BookingId });
            }
            return View(booking);
        }

        // GET: Bookings/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var booking = await _context.Bookings
                .Include(b => b.Room)
                .Include(b => b.User)
                .FirstOrDefaultAsync(m => m.BookingId == id);
            if (booking == null) return NotFound();
            return View(booking);
        }

        // POST: Bookings/Delete/5x`
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var booking = await _context.Bookings.FindAsync(id);
            if (booking != null)
            {
                _context.Bookings.Remove(booking);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        private bool BookingExists(int id)
        {
            return _context.Bookings.Any(e => e.BookingId == id);
        }
    }
}