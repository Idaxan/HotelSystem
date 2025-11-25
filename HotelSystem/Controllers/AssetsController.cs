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
    public class AssetsController : Controller
    {
        private readonly HotelSystemContext _context;

        public AssetsController(HotelSystemContext context)
        {
            _context = context;
        }

        // GET: Assets
        public async Task<IActionResult> Index()
        {
            var assets = _context.Assets
                .Include(a => a.AssetType) // Get "TV", "Bed"
                .Include(a => a.Room)      // Get Room info
                    .ThenInclude(r => r.Floor)
                        .ThenInclude(f => f.Hotel); // Get Hotel info for the smart code "SUN-101"

            return View(await assets.ToListAsync());
        }

        // GET: Assets/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var asset = await _context.Assets
                .Include(a => a.AssetType)
                .Include(a => a.Room).ThenInclude(r => r.Floor).ThenInclude(f => f.Hotel)
                .FirstOrDefaultAsync(m => m.AssetId == id);

            if (asset == null) return NotFound();

            return View(asset);
        }

        // GET: Assets/Create
        public IActionResult Create()
        {
            ViewData["AssetTypeId"] = new SelectList(_context.AssetTypes, "AssetTypeId", "AssetTypeId");
            ViewData["RoomId"] = new SelectList(_context.Rooms, "RoomId", "RoomId");
            return View();
        }

        // POST: Assets/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("AssetId,RoomId,AssetTypeId,AssetCondition,Quantity,Price")] Asset asset)
        {
            if (ModelState.IsValid)
            {
                _context.Add(asset);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["AssetTypeId"] = new SelectList(_context.AssetTypes, "AssetTypeId", "AssetTypeId", asset.AssetTypeId);
            ViewData["RoomId"] = new SelectList(_context.Rooms, "RoomId", "RoomId", asset.RoomId);
            return View(asset);
        }

        // POST: Assets/CreateFromRoom
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateFromRoom([Bind("AssetId,RoomId,AssetTypeId,AssetCondition,Quantity,Price")] Asset asset)
        {
            if (ModelState.IsValid)
            {
                _context.Add(asset);
                await _context.SaveChangesAsync();

                // Redirect BACK to the Room Details page
                return RedirectToAction("Details", "Rooms", new { id = asset.RoomId });
            }

            // If invalid, just go back to the room (a quick fail-safe)
            return RedirectToAction("Details", "Rooms", new { id = asset.RoomId });
        }

        // GET: Assets/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var asset = await _context.Assets.FindAsync(id);
            if (asset == null) return NotFound();

            // Dropdowns for Foreign Keys
            ViewData["AssetTypeId"] = new SelectList(_context.AssetTypes, "AssetTypeId", "AssetTypeName", asset.AssetTypeId);
            ViewData["RoomId"] = new SelectList(_context.Rooms, "RoomId", "RoomNumber", asset.RoomId); // Or use Formatted Code if available

            return View(asset);
        }

        // POST: Assets/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("AssetId,RoomId,AssetTypeId,AssetCondition,Quantity,Price")] Asset asset)
        {
            if (id != asset.AssetId) return NotFound();

            if (ModelState.IsValid)
            {
                _context.Update(asset);
                await _context.SaveChangesAsync();

                // Smart Redirect: Go back to the Details page we just came from
                return RedirectToAction(nameof(Details), new { id = asset.AssetId });
            }

            // Reload Dropdowns if error
            ViewData["AssetTypeId"] = new SelectList(_context.AssetTypes, "AssetTypeId", "AssetTypeName", asset.AssetTypeId);
            ViewData["RoomId"] = new SelectList(_context.Rooms, "RoomId", "RoomNumber", asset.RoomId);
            return View(asset);
        }

        // GET: Assets/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var asset = await _context.Assets
                .Include(a => a.AssetType)
                .Include(a => a.Room)
                .FirstOrDefaultAsync(m => m.AssetId == id);

            if (asset == null) return NotFound();

            return View(asset);
        }

        // POST: Assets/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var asset = await _context.Assets.FindAsync(id);
            if (asset != null)
            {
                // Store RoomId so we can go back to the Room after deleting the asset
                int roomId = asset.RoomId ?? 0;

                _context.Assets.Remove(asset);
                await _context.SaveChangesAsync();

                if (roomId > 0) return RedirectToAction("Details", "Rooms", new { id = roomId });
            }
            return RedirectToAction("Index", "Rooms");
        }

        private bool AssetExists(int id)
        {
            return _context.Assets.Any(e => e.AssetId == id);
        }
    }
}
