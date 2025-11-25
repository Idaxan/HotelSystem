using HotelSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HotelSystem.Controllers
{
    [Authorize(Roles = "Admin")] // <--- THIS LOCKS THE ENTIRE CONTROLLER
    public class RoomsController : Controller
    {
        private readonly HotelSystemContext _context;

        public RoomsController(HotelSystemContext context)
        {
            _context = context;
        }

        // GET: Rooms
        // GET: Rooms
        public async Task<IActionResult> Index(int? hotelId, int? roomTypeId, string status)
        {
            // 1. Start with the base query including all relationships
            var query = _context.Rooms
                .Include(r => r.Floor).ThenInclude(f => f.Hotel)
                .Include(r => r.RoomType) // So we can see "Deluxe", "Single"
                .AsQueryable();

            // 2. Apply Filters if they are selected
            if (hotelId.HasValue)
            {
                query = query.Where(r => r.Floor.HotelId == hotelId);
            }

            if (roomTypeId.HasValue)
                query = query.Where(r => r.RoomTypeId == roomTypeId);

            if (!string.IsNullOrEmpty(status))
                query = query.Where(r => r.RoomStatus == status);

            // --- ADD THIS SORTING LOGIC ---
            // 1. Group by Hotel Name first
            // 2. Then by Floor Name (or use FloorId if you created them in order)
            // 3. Finally by your new smart RoomNumber
            query = query.OrderBy(r => r.Floor.Hotel.HotelName)
                         .ThenBy(r => r.Floor.FloorName)
                         .ThenBy(r => r.RoomNumber);

            // 3. Populate the Dropdowns for the View
            // We add specific "All" options in the View, so we just pass the raw data here
            ViewData["HotelId"] = new SelectList(_context.Hotels, "HotelId", "HotelName", hotelId);
            ViewData["RoomTypeId"] = new SelectList(_context.RoomTypes, "RoomTypeId", "RoomType1", roomTypeId);

            // Hardcoded statuses matching your Database Enum
            var statuses = new List<string> { "Available", "Occupied", "Maintenance", "Unavailable" };
            ViewData["Status"] = new SelectList(statuses, status);

            // 4. Pass the current filters back to View (so the dropdowns stay selected)
            ViewData["CurrentHotel"] = hotelId;
            ViewData["CurrentType"] = roomTypeId;
            ViewData["CurrentStatus"] = status;

            return View(await query.ToListAsync());
        }

        // GET: Rooms/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var room = await _context.Rooms
                .Include(r => r.Floor)
                    .ThenInclude(f => f.Hotel) // To show "Hotel California - Floor 1"
                .Include(r => r.RoomType)      // To show "Deluxe Suite"
                .Include(r => r.Assets)        // LOAD THE ASSETS
                    .ThenInclude(a => a.AssetType) // Load the name like "TV", "Bed"
                .FirstOrDefaultAsync(m => m.RoomId == id);

            if (room == null) return NotFound();

            ViewData["AssetTypeId"] = new SelectList(_context.AssetTypes, "AssetTypeId", "AssetTypeName");

            return View(room);
        }

        // GET: Rooms/Create
        public IActionResult Create(int? floorId)
        {
            // 1. Create a formatted list for Floors: "Hotel Name - Floor Name"
            // This makes it easy to pick the right location.
            var floorList = _context.Floors
                .Include(f => f.Hotel)
                .OrderBy(f => f.Hotel.HotelName)
                .ThenBy(f => f.FloorName)
                .Select(f => new
                {
                    FloorId = f.FloorId,
                    DisplayText = $"{f.Hotel.HotelName} | {f.FloorName}"
                })
                .ToList();

            // 2. Create the SelectList, selecting the 'floorId' if passed in URL
            ViewData["FloorId"] = new SelectList(floorList, "FloorId", "DisplayText", floorId);

            // 3. Room Types (e.g., "Single", "Deluxe")
            ViewData["RoomTypeId"] = new SelectList(_context.RoomTypes, "RoomTypeId", "RoomType1");

            // 4. Set default values for the view
            var room = new Room
            {
                Price = 0,             // Default price
                RoomStatus = "Available" // Default status
            };

            // Store pre-selection state for the view to use
            ViewBag.SelectedFloorId = floorId;

            return View(room);
        }

        // POST: Rooms/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("RoomId,FloorId,RoomTypeId,RoomStatus,Price")] Room room)
        {
            // Note: We REMOVED 'RoomNumber' from the [Bind] list above because 
            // we want the SYSTEM to generate it, not the user.

            if (ModelState.IsValid)
            {
                // 1. GET FLOOR INFO
                // We need to know which floor this is to grab the "1" from "Floor 1"
                var floor = await _context.Floors.FindAsync(room.FloorId);

                // Extract the number from the floor name (e.g., "Floor 2" -> "2")
                // If no number is found, fallback to the FloorID.
                string floorNum = new string(floor.FloorName.Where(char.IsDigit).ToArray());
                if (string.IsNullOrEmpty(floorNum)) floorNum = floor.FloorId.ToString();

                // 2. COUNT EXISTING ROOMS
                // Check how many rooms already exist on this specific floor
                int existingRoomsCount = await _context.Rooms
                                               .Where(r => r.FloorId == room.FloorId)
                                               .CountAsync();

                // 3. GENERATE THE CODE
                // Example: Count is 3. Next is 4.
                // Format "D2" makes it "04" (two digits).
                int nextSequence = existingRoomsCount + 1;

                // Combine: Floor "1" + Sequence "04" = "104"
                room.RoomNumber = $"{floorNum}{nextSequence:D2}";

                // 4. SAVE TO DB
                _context.Add(room);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            ViewData["FloorId"] = new SelectList(_context.Floors, "FloorId", "FloorName", room.FloorId);
            ViewData["RoomTypeId"] = new SelectList(_context.RoomTypes, "RoomTypeId", "RoomType1", room.RoomTypeId);
            return View(room);
        }

        // GET: Rooms/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var room = await _context.Rooms.FindAsync(id);
            if (room == null) return NotFound();

            // CORRECT WAY: Select 'RoomType1' (the name) as the text property
            ViewData["RoomTypeId"] = new SelectList(_context.RoomTypes, "RoomTypeId", "RoomType1", room.RoomTypeId);

            // CORRECT WAY: Select 'FloorName' as the text property
            ViewData["FloorId"] = new SelectList(_context.Floors, "FloorId", "FloorName", room.FloorId);

            return View(room);
        }

        // POST: Rooms/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("RoomId,FloorId,RoomNumber,RoomTypeId,RoomStatus,Price")] Room room)
        {
            if (id != room.RoomId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(room);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException ex)
                {
                    // Add a user-friendly error message
                    ModelState.AddModelError(string.Empty, "An error occurred while saving changes. Please check the price value and try again.");
                }
                finally
                {
                    // Optional: code here runs whether or not an exception occurred
                }
            }
            ViewData["FloorId"] = new SelectList(_context.Floors, "FloorId", "FloorId", room.FloorId);
            ViewData["RoomTypeId"] = new SelectList(_context.RoomTypes, "RoomTypeId", "RoomTypeId", room.RoomTypeId);
            return View(room);
        }

        // GET: Rooms/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var room = await _context.Rooms
                .Include(r => r.Floor).ThenInclude(f => f.Hotel) // ADD THIS
                .FirstOrDefaultAsync(m => m.RoomId == id);

            if (room == null) return NotFound();

            return View(room);
        }

        // POST: Rooms/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var room = await _context.Rooms.FindAsync(id);
            if (room != null)
            {
                _context.Rooms.Remove(room);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool RoomExists(int id)
        {
            return _context.Rooms.Any(e => e.RoomId == id);
        }
    }
}
