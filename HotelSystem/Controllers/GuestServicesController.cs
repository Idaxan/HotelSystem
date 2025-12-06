using HotelSystem.Models; // <--- This line enables the controller to see the ViewModelsusing System;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace HotelSystem.Controllers
{
    [Authorize]
    public class GuestServicesController : Controller
    {
        private readonly HotelSystemContext _context;

        public GuestServicesController(HotelSystemContext context)
        {
            _context = context;
        }

        // ==========================================
        // FEATURE 1: ADD SERVICE (e.g. Laundry, Spa)
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> AddService(int bookingId)
        {
            var services = await _context.Services
                .Select(s => new SelectListItem
                {
                    Value = s.ServiceId.ToString(),
                    Text = $"{s.ServiceName} - ${s.StandardCost}"
                }).ToListAsync();

            var vm = new AddServiceViewModel
            {
                BookingId = bookingId,
                AvailableServices = services
            };

            return View(vm);
        }

        //// POST: Save Service
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmService(int bookingId, int serviceId, string notes)
        {
            // 1. Security: Ensure user owns this booking
            if (!await IsBookingOwner(bookingId)) return RedirectToAction("AccessDenied", "Account");

            // 2. DUPLICATE CHECK
            bool alreadyExists = await _context.BookingServices
                .AnyAsync(bs => bs.BookingId == bookingId && bs.ServiceId == serviceId);

            if (alreadyExists)
            {
                TempData["ErrorMessage"] = "You have already added this service to your booking.";
                return RedirectToAction("BookingDetails", "Guest", new { id = bookingId });
            }

            // 3. If not duplicate, proceed to add
            var service = await _context.Services.FindAsync(serviceId);
            if (service == null) return NotFound();

            var bookingService = new BookingService
            {
                BookingId = bookingId,
                ServiceId = serviceId,
                CostAtBooking = service.StandardCost, // Lock price
                Notes = notes
            };

            _context.BookingServices.Add(bookingService);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Service added successfully!";

            // --- SMART REDIRECT FIX ---
            if (User.IsInRole("Admin"))
            {
                // Send Admin back to the Dashboard view
                return RedirectToAction("Details", "Bookings", new { id = bookingId });
            }
            else
            {
                // Send Guest back to their My Bookings view
                return RedirectToAction("BookingDetails", "Guest", new { id = bookingId });
            }
        }

        // POST: Save Service
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddService(int bookingId, int serviceId, string notes)
        {
            // 1. Security: Ensure user owns this booking
            if (!await IsBookingOwner(bookingId)) return RedirectToAction("AccessDenied", "Account");

            // 2. DUPLICATE CHECK (The Fix)
            // Ask the DB: "Does this Booking already have this Service?"
            bool alreadyExists = await _context.BookingServices
                .AnyAsync(bs => bs.BookingId == bookingId && bs.ServiceId == serviceId);

            if (alreadyExists)
            {
                // Don't crash. Just tell the user and go back.
                TempData["ErrorMessage"] = "You have already added this service to your booking.";
                return RedirectToAction("BookingDetails", "Guest", new { id = bookingId });
            }

            // 3. If not duplicate, proceed to add
            var service = await _context.Services.FindAsync(serviceId);
            if (service == null) return NotFound();

            var bookingService = new BookingService
            {
                BookingId = bookingId,
                ServiceId = serviceId,
                CostAtBooking = service.StandardCost, // Lock price
                Notes = notes
            };

            _context.BookingServices.Add(bookingService);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Service added successfully!";

            if (User.IsInRole("Admin"))
            {
                return RedirectToAction("Details", "Bookings", new { id = bookingId });
            }
            else
            {
                return RedirectToAction("BookingDetails", "Guest", new { id = bookingId });
            }
        }

        // ==========================================
        // FEATURE 2: ADD AMENITY (e.g. Extra Bed)
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> AddAmenity(int bookingId)
        {
            // Logic: RoomId is null means it's in storage. [cite_start]Status 'Available' means it's not in use. [cite: 14]
            var amenities = await _context.Amenities
                .Include(a => a.AmenityType)
                .Where(a => a.RoomId == null && a.Status == "Available")
                .Select(a => new SelectListItem
                {
                    Value = a.AmenityId.ToString(),
                    Text = $"{a.AmenityType.AmenityTypeName} ({a.AmenityType.Model}) - ${a.CurrentPrice}"
                }).ToListAsync();

            var vm = new AddAmenityViewModel
            {
                BookingId = bookingId,
                AvailableAmenities = amenities
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddAmenity(AddAmenityViewModel vm)
        {
            var amenity = await _context.Amenities.FindAsync(vm.AmenityId);

            if (amenity != null && amenity.Status == "Available")
            {
                // 1. Link Amenity to Booking
                var bookingAmenity = new BookingAmenity
                {
                    BookingId = vm.BookingId,
                    AmenityId = vm.AmenityId,
                    CostAtBooking = amenity.CurrentPrice ?? 0,
                    Quantity = 1,
                    Notes = "Requested by guest"
                };

                // 2. Mark the physical item as 'InUse' so no one else can take it
                amenity.Status = "InUse";

                _context.BookingAmenities.Add(bookingAmenity);
                _context.Amenities.Update(amenity);

                await _context.SaveChangesAsync();
            }

            if (User.IsInRole("Admin"))
            {
                return RedirectToAction("Details", "Bookings", new { id = vm.BookingId });
            }
            else
            {
                return RedirectToAction("BookingDetails", "Guest", new { id = vm.BookingId });
            }
        }

        // ==========================================
        // 2. ORDER FOOD (The part you need)
        // ==========================================

        // GET: Show the Menu
        public async Task<IActionResult> OrderFood(int bookingId, string category)
        {
            if (!await IsBookingOwner(bookingId)) return RedirectToAction("AccessDenied", "Account");

            ViewBag.BookingId = bookingId;
            ViewBag.CurrentCategory = category;
            ViewBag.Categories = await _context.FoodMenus.Select(m => m.Category).Distinct().ToListAsync();

            var menu = _context.FoodMenus.AsQueryable();
            if (!string.IsNullOrEmpty(category)) menu = menu.Where(m => m.Category == category);

            return View(await menu.ToListAsync());
        }

        // POST: Create the Order in the Database
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceFoodOrder(int bookingId, int menuId, int quantity)
        {
            // 1. Security Check
            if (!await IsBookingOwner(bookingId)) return RedirectToAction("AccessDenied", "Account");

            // 2. Get Menu Item Info
            var menuItem = await _context.FoodMenus.FindAsync(menuId);
            if (menuItem == null) return NotFound();
            if (menuItem.Price == null)
            {
                TempData["ErrorMessage"] = "Menu item price is not set.";
                return RedirectToAction("BookingDetails", "Guest", new { id = bookingId });
            }
            decimal totalLineCost = menuItem.Price.Value * quantity;

            // 3. CREATE THE "TICKET" (food_orders table)
            var order = new FoodOrder
            {
                BookingId = bookingId,
                CreatedAt = DateTime.Now,
                CostAtBooking = totalLineCost // Total cost of this specific order event
            };
            _context.FoodOrders.Add(order);
            await _context.SaveChangesAsync(); // <--- CRITICAL: Saves to DB so we get the FoodOrderId

            // 4. CREATE THE "ITEM" (food_order_items table)
            // Now we use the order.FoodOrderId we just generated
            var orderItem = new FoodOrderItem
            {
                FoodOrderId = order.FoodOrderId, // Link to the ticket above
                MenuId = menuId,
                Quantity = quantity,
                CurrentCost = menuItem.Price
            };
            _context.FoodOrderItems.Add(orderItem);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Order sent to kitchen!";
            if (User.IsInRole("Admin"))
            {
                return RedirectToAction("Details", "Bookings", new { id = bookingId });
            }
            else
            {
                return RedirectToAction("BookingDetails", "Guest", new { id = bookingId });
            }
        }

        // Helper: Ensures User can only modify their own bookings
        private async Task<bool> IsBookingOwner(int bookingId)
        {
            // 1. IF ADMIN: Always allow access
            if (User.IsInRole("Admin")) return true;

            var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userIdString)) return false;

            int userId = int.Parse(userIdString);
            return await _context.Bookings.AnyAsync(b => b.BookingId == bookingId && b.UserId == userId);
        }
    }
}