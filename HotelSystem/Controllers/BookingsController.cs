using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using HotelSystem.Models;
using HotelSystem.Models.ViewModels;

namespace HotelSystem.Controllers
{
    public class BookingsController : Controller
    {
        private readonly HotelSystemContext _context;

        public BookingsController(HotelSystemContext context)
        {
            _context = context;
        }

        // GET: Bookings
        // Includes filtering by Status (Pending, Confirmed, etc.)
        public async Task<IActionResult> Index(string status)
        {
            var query = _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Room).ThenInclude(r => r.Floor).ThenInclude(f => f.Hotel)
                .Include(b => b.BookingStatus)
                .OrderByDescending(b => b.CheckIn) // Show newest reservations first
                .AsQueryable();

            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(b => b.BookingStatus.StatusName == status);
            }

            // Populate filter dropdown in the view
            ViewBag.Statuses = await _context.BookingStatusTypes.ToListAsync();
            ViewBag.CurrentFilter = status;

            return View(await query.ToListAsync());
        }

        // GET: Bookings/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var booking = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Room).ThenInclude(r => r.Floor).ThenInclude(f => f.Hotel)
                .Include(b => b.Room).ThenInclude(r => r.RoomType)
                .Include(b => b.BookingStatus)
                .Include(b => b.Payments) // IMPORTANT: Load payments for the history table
                .FirstOrDefaultAsync(m => m.BookingId == id);

            if (booking == null) return NotFound();

            return View(booking);
        }

        // GET: Bookings/Create
        public IActionResult Create()
        {
            var viewModel = new BookingCreateViewModel
            {
                CheckIn = DateTime.Today,
                CheckOut = DateTime.Today.AddDays(1),

                // 1. Guest Dropdown
                GuestList = _context.Users
                    .Select(u => new SelectListItem
                    {
                        Value = u.UserId.ToString(),
                        Text = $"{u.FirstName} {u.LastName} ({u.Username})"
                    }).ToList(),

                // 2. Room Dropdown (Formatted nicely: "SUN-101 - Single ($45)")
                RoomList = _context.Rooms
                    .Include(r => r.Floor).ThenInclude(f => f.Hotel)
                    .Include(r => r.RoomType)
                    .Where(r => r.RoomStatus == "Available") // Only show rooms we can actually book
                    .ToList() // Execute query before formatting strings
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
                    // Create the Booking Record
                    var booking = new Booking
                    {
                        UserId = model.UserId,
                        RoomId = model.RoomId,
                        CheckIn = model.CheckIn,
                        CheckOut = model.CheckOut,

                        // Map to DateOnly if your DB requires it, otherwise keep as DateTime
                        StartDay = DateOnly.FromDateTime(model.CheckIn),
                        EndDay = DateOnly.FromDateTime(model.CheckOut),

                        BookingStatusId = 1, // Default: 1 = Pending
                        PaymentStatus = "Pending",
                        RoomDiscount = 0
                    };

                    _context.Add(booking);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
            }

            // Reload dropdowns if validation fails
            model.GuestList = _context.Users.Select(u => new SelectListItem { Value = u.UserId.ToString(), Text = $"{u.FirstName} {u.LastName}" }).ToList();
            model.RoomList = _context.Rooms.Include(r => r.Floor).ThenInclude(f => f.Hotel).Where(r => r.RoomStatus == "Available").ToList()
                .Select(r => new SelectListItem { Value = r.RoomId.ToString(), Text = $"{r.FormattedRoomCode} (${r.Price:0})" }).ToList();

            return View(model);
        }

        // ---------------------------------------------------------
        // LIFECYCLE ACTIONS (Check In, Check Out, Payment)
        // ---------------------------------------------------------

        // POST: Bookings/CheckIn/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckIn(int id)
        {
            var booking = await _context.Bookings.Include(b => b.Room).FirstOrDefaultAsync(b => b.BookingId == id);
            if (booking == null) return NotFound();

            // 1. Update Status (2 = CheckedIn)
            booking.BookingStatusId = 2;
            booking.CheckIn = DateTime.Now; // Update to exact arrival time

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
            var booking = await _context.Bookings.Include(b => b.Room).FirstOrDefaultAsync(b => b.BookingId == id);
            if (booking == null) return NotFound();

            // 1. Update Status (3 = Completed)
            booking.BookingStatusId = 3;
            booking.CheckOut = DateTime.Now; // Update to exact departure time

            // 2. Free the Room
            if (booking.Room != null)
            {
                booking.Room.RoomStatus = "Available"; // Room is ready for next guest
                _context.Update(booking.Room);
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

            // 1. Create Payment
            var payment = new Payment
            {
                BookingId = bookingId,
                Amount = amount,
                Method = method,
                PaymentStatus = "Completed",
                PaidAt = DateTime.Now
            };
            _context.Add(payment);

            // 2. Update Booking Payment Status (Simple logic)
            booking.PaymentStatus = "Paid";
            _context.Update(booking);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id = bookingId });
        }

        // GET: Bookings/Edit/5 (Standard Scaffold)
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null) return NotFound();
            ViewData["RoomId"] = new SelectList(_context.Rooms, "RoomId", "RoomId", booking.RoomId);
            ViewData["UserId"] = new SelectList(_context.Users, "UserId", "UserId", booking.UserId);
            ViewData["BookingStatusId"] = new SelectList(_context.BookingStatusTypes, "BookingStatusId", "StatusName", booking.BookingStatusId);
            return View(booking);
        }

        // POST: Bookings/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("BookingId,RoomId,UserId,BookingStatusId,PaymentStatus,StartDay,EndDay,CheckIn,CheckOut")] Booking booking)
        {
            if (id != booking.BookingId) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(booking);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!BookingExists(booking.BookingId)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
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
                .Include(b => b.BookingStatus)
                .FirstOrDefaultAsync(m => m.BookingId == id);
            if (booking == null) return NotFound();

            return View(booking);
        }

        // POST: Bookings/Delete/5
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