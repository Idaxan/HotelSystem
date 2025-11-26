using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using HotelSystem.Models; // <--- This line enables the controller to see the ViewModelsusing System;
using System.Linq;
using System.Threading.Tasks;

namespace HotelSystem.Controllers
{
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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddService(AddServiceViewModel vm)
        {
            // Fetch the service to get the current price [cite: 119]
            var service = await _context.Services.FindAsync(vm.ServiceId);

            if (service != null)
            {
                var bookingService = new BookingService
                {
                    BookingId = vm.BookingId,
                    ServiceId = vm.ServiceId,
                    // Lock in the price at the moment of booking
                    CostAtBooking = service.StandardCost ?? 0,
                    Notes = "Added via Guest Portal"
                };

                _context.BookingServices.Add(bookingService);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Details", "Bookings", new { id = vm.BookingId });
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

            return RedirectToAction("Details", "Bookings", new { id = vm.BookingId });
        }

        // ==========================================
        // FEATURE 3: ORDER FOOD (Complex Transaction)
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> OrderFood(int bookingId)
        {
            var menuItems = await _context.FoodMenus
                .Select(m => new FoodItemSelection
                {
                    MenuId = m.MenuId,
                    FoodName = m.FoodName,
                    Price = m.Price ?? 0,
                    Quantity = 0 // Default quantity is 0
                }).ToListAsync();

            var vm = new OrderFoodViewModel
            {
                BookingId = bookingId,
                MenuItems = menuItems
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> OrderFood(OrderFoodViewModel vm)
        {
            // Filter: Only process items where the user entered a quantity > 0
            var selectedItems = vm.MenuItems.Where(x => x.Quantity > 0).ToList();

            if (selectedItems.Any())
            {
                using var transaction = await _context.Database.BeginTransactionAsync();

                try
                {
                    // Step 1: Create the "Receipt Header"
                    var order = new FoodOrder
                    {
                        BookingId = vm.BookingId,
                        CreatedAt = DateTime.Now,
                        // Fetch the total cost at the time of booking
                        CostAtBooking = selectedItems.Sum(x => x.Price * x.Quantity) // [cite: 97]
                    };

                    _context.FoodOrders.Add(order);
                    await _context.SaveChangesAsync(); // Save now to generate the FoodOrderId

                    // Step 2: Create the "Receipt Lines"
                    foreach (var item in selectedItems)
                    {
                        var orderItem = new FoodOrderItem
                        {
                            FoodOrderId = order.FoodOrderId, // Generated in Step 1
                            MenuId = item.MenuId,
                            Quantity = item.Quantity,
                            CurrentCost = item.Price // [cite: 102]
                        };
                        _context.FoodOrderItems.Add(orderItem);
                    }

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                }
                catch (Exception)
                {
                    await transaction.RollbackAsync();
                    ModelState.AddModelError("", "Something went wrong processing your order.");
                    return View(vm);
                }
            }

            return RedirectToAction("Details", "Bookings", new { id = vm.BookingId });
        }
    }
}