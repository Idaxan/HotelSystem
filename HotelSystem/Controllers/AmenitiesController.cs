using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using HotelSystem.Models;

namespace HotelSystem.Controllers
{
    [Authorize(Roles = "Admin")] // Locked to Admins
    public class AmenitiesController : Controller
    {
        private readonly HotelSystemContext _context;

        public AmenitiesController(HotelSystemContext context)
        {
            _context = context;
        }

        // GET: Amenities/GetRoomsByHotel
        [HttpGet]
        public JsonResult GetRoomsByHotel(int hotelId)
        {
            var rooms = _context.Rooms
                .Where(r => r.Floor.HotelId == hotelId)
                .Select(r => new {
                    id = r.RoomId,
                    text = $"{r.FormattedRoomCode} ({r.RoomType.RoomType1})"
                })
                .OrderBy(r => r.text)
                .ToList();

            return Json(rooms);
        }

        // GET: Amenities
        public async Task<IActionResult> Index(int? typeId, string location)
        {
            var query = _context.Amenities
                .Include(a => a.AmenityType)
                .Include(a => a.Room).ThenInclude(r => r.Floor).ThenInclude(f => f.Hotel)
        .AsQueryable();

            // 1. Filter by Type
            if (typeId.HasValue)
            {
                query = query.Where(a => a.AmenityTypeId == typeId);
            }

            // 2. Filter by Location (Storage vs In-Room)
            if (!string.IsNullOrEmpty(location))
            {
                if (location == "Storage") query = query.Where(a => a.RoomId == null);
                else if (location == "InRoom") query = query.Where(a => a.RoomId != null);
            }

            // Prepare Dropdowns
            ViewData["TypeFilter"] = new SelectList(_context.AmenityTypes, "AmenityTypeId", "AmenityTypeName", typeId);
            ViewBag.CurrentLocation = location;

            return View(await query.ToListAsync());
        }

        // GET: Amenities/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var amenity = await _context.Amenities
                .Include(a => a.AmenityType)         // Get the Name (e.g. Extra Bed)
                .Include(a => a.Hotel)               // Get the Hotel (Storage location)
                .Include(a => a.Room)                // Get the Room (if assigned)
                    .ThenInclude(r => r.Floor)       // (Optional: for context)
                .FirstOrDefaultAsync(m => m.AmenityId == id);

            if (amenity == null) return NotFound();

            return View(amenity);
        }

        // GET: Amenities/Create
        public IActionResult Create()
        {
            ViewData["AmenityTypeId"] = new SelectList(_context.AmenityTypes, "AmenityTypeId", "AmenityTypeName");
            // Send Hotel List for the Filter Dropdown
            ViewData["HotelList"] = new SelectList(_context.Hotels, "HotelId", "HotelName");

            // Smart Room List (SUN-101)
            var rooms = _context.Rooms
                .Include(r => r.Floor).ThenInclude(f => f.Hotel)
                .Select(r => new {
                    r.RoomId,
                    Text = $"{r.FormattedRoomCode} ({r.RoomType.RoomType1})"
                }).ToList();

            ViewData["RoomId"] = new SelectList(rooms, "RoomId", "Text");
            return View();
        }

        // POST: Amenities/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("AmenityId,AmenityTypeId,RoomId,Notes,CurrentPrice,StandardCost,Status")] Amenity amenity)
        {
            // 1. If Room is selected, find the Hotel it belongs to
            if (amenity.RoomId != null)
            {
                var room = await _context.Rooms
                    .Include(r => r.Floor)
                    .FirstOrDefaultAsync(r => r.RoomId == amenity.RoomId);

                if (room != null)
                {
                    amenity.HotelId = room.Floor.HotelId; // <--- FIX: Set the required HotelId
                }
            }
            else
            {
                // If "Storage" (null RoomId) is selected, we have a problem.
                // Where is this item physically stored?
                // Option A: Assign it to the first hotel by default (if you only have one main hotel)
                // Option B: Add a 'HotelId' dropdown to the form if Room is null.

                // For now, let's grab the first hotel ID just to pass validation (Quick Fix)
                var firstHotel = await _context.Hotels.FirstOrDefaultAsync();
                amenity.HotelId = firstHotel?.HotelId ?? 1;
            }

            // 2. Clear Model State error for "HotelId" since we just set it manually
            ModelState.Remove("HotelId");
            ModelState.Remove("Hotel"); // Also remove navigation property validation

            if (ModelState.IsValid)
            {
                _context.Add(amenity);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            // ... (rest of your reload logic)

            // --- DEBUGGING: If we get here, something failed ---
            // This will show the error summary at the top of the form
            var errors = ModelState.Values.SelectMany(v => v.Errors);
            foreach (var error in errors)
            {
                // You can breakpoint here or just rely on the validation summary in the view
            }

            // Reload dropdowns so the form doesn't look broken
            ViewData["AmenityTypeId"] = new SelectList(_context.AmenityTypes, "AmenityTypeId", "AmenityTypeName", amenity.AmenityTypeId);

            // Re-load the Smart Room List
            var rooms = _context.Rooms
                .Include(r => r.Floor).ThenInclude(f => f.Hotel)
                .Select(r => new { r.RoomId, Text = r.FormattedRoomCode }).ToList();

            ViewData["RoomId"] = new SelectList(rooms, "RoomId", "Text", amenity.RoomId);

            return View(amenity);
        }

        // GET: Amenities/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var amenity = await _context.Amenities.FindAsync(id);
            if (amenity == null) return NotFound();

            // --- LOGIC TO FIND CURRENT HOTEL ---
            int? currentHotelId = null;
            IQueryable<Room> roomQuery = _context.Rooms.Include(r => r.Floor).ThenInclude(f => f.Hotel);

            // If assigned to a room, find which hotel that room belongs to
            if (amenity.RoomId != null)
            {
                var currentRoom = await _context.Rooms
                    .Include(r => r.Floor)
                    .FirstOrDefaultAsync(r => r.RoomId == amenity.RoomId);

                if (currentRoom != null)
                {
                    currentHotelId = currentRoom.Floor.HotelId;
                    // Filter list to show ONLY rooms from this hotel initially
                    roomQuery = roomQuery.Where(r => r.Floor.HotelId == currentHotelId);
                }
            }
            else
            {
                // If in Storage, don't load any rooms initially (or load all, but empty is cleaner)
                roomQuery = roomQuery.Where(r => r.RoomId == -1); // Empty list
            }

            // 1. Hotel Dropdown (Pre-select current hotel)
            ViewData["HotelList"] = new SelectList(_context.Hotels, "HotelId", "HotelName", currentHotelId);

            // 2. Room Dropdown (Pre-filled with rooms from current hotel)
            var roomList = await roomQuery
                .Select(r => new { r.RoomId, Text = $"{r.FormattedRoomCode} ({r.RoomType.RoomType1})" })
                .ToListAsync();

            ViewData["RoomId"] = new SelectList(roomList, "RoomId", "Text", amenity.RoomId);

            // 3. Type Dropdown
            ViewData["AmenityTypeId"] = new SelectList(_context.AmenityTypes, "AmenityTypeId", "AmenityTypeName", amenity.AmenityTypeId);

            return View(amenity);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Amenity amenity)
        {
            if (id != amenity.AmenityId) return NotFound();

            // 1. Set HotelId based on RoomId
            if (amenity.RoomId != null)
            {
                var room = await _context.Rooms
                    .Include(r => r.Floor)
                    .FirstOrDefaultAsync(r => r.RoomId == amenity.RoomId);

                if (room != null)
                {
                    amenity.HotelId = room.Floor.HotelId;
                }
            }
            else
            {
                // If RoomId is null, assign a default or selected HotelId
                var firstHotel = await _context.Hotels.FirstOrDefaultAsync();
                amenity.HotelId = firstHotel?.HotelId ?? 1;
            }

            // 2. Clear Model State error for "HotelId" since we just set it manually
            ModelState.Remove("HotelId");
            ModelState.Remove("Hotel");

            // 3. Save
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(amenity);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Amenities.Any(e => e.AmenityId == amenity.AmenityId)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }

            // 4. Reload Dropdowns if it failed
            ViewData["AmenityTypeId"] = new SelectList(_context.AmenityTypes, "AmenityTypeId", "AmenityTypeName", amenity.AmenityTypeId);

            // Reload Room List with Names
            var rooms = _context.Rooms.Include(r => r.Floor).ThenInclude(f => f.Hotel)
                .Select(r => new { r.RoomId, Text = $"{r.FormattedRoomCode}" }).ToList();

            ViewData["RoomId"] = new SelectList(rooms, "RoomId", "Text", amenity.RoomId);

            // Reload Hotel List (for the filter script)
            int? currentHotelId = null;
            if (amenity.RoomId != null)
            {
                var r = await _context.Rooms.Include(x => x.Floor).FirstOrDefaultAsync(x => x.RoomId == amenity.RoomId);
                currentHotelId = r?.Floor?.HotelId;
            }
            ViewData["HotelList"] = new SelectList(_context.Hotels, "HotelId", "HotelName", currentHotelId);

            return View(amenity);
        }

        // GET: Amenities/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var amenity = await _context.Amenities.Include(a => a.AmenityType).FirstOrDefaultAsync(m => m.AmenityId == id);
            if (amenity == null) return NotFound();
            return View(amenity);
        }

        // POST: Amenities/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var amenity = await _context.Amenities.FindAsync(id);
            if (amenity != null) { _context.Amenities.Remove(amenity); await _context.SaveChangesAsync(); }
            return RedirectToAction(nameof(Index));
        }
    }
}