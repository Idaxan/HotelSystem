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
    public class FloorsController : Controller
    {
        private readonly HotelSystemContext _context;

        public FloorsController(HotelSystemContext context)
        {
            _context = context;
        }

        // GET: Floors
        public async Task<IActionResult> Index()
        {
            // Include Hotel so we can show "Sunrise Hotel" instead of "1"
            var hotelSystemContext = _context.Floors.Include(f => f.Hotel);
            return View(await hotelSystemContext.ToListAsync());
        }

        // GET: Floors/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var floor = await _context.Floors
                .Include(f => f.Hotel)              // Get Hotel Name
                .Include(f => f.Rooms)              // Get Rooms on this floor
                    .ThenInclude(r => r.RoomType)   // Get "Single/Double"
                .FirstOrDefaultAsync(m => m.FloorId == id);

            if (floor == null) return NotFound();

            return View(floor);
        }

        // GET: Floors/Create
        public IActionResult Create(int? hotelId)
        {
            // If a hotelId was passed, select it. If not, select nothing.
            ViewData["HotelId"] = new SelectList(_context.Hotels, "HotelId", "HotelName", hotelId);

            // Pass the ID to the view so we can lock the dropdown if needed
            ViewBag.PreSelectedHotelId = hotelId;

            return View();
        }

        // POST: Floors/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("FloorId,HotelId,FloorName")] Floor floor)
        {
            if (ModelState.IsValid)
            {
                _context.Add(floor);
                await _context.SaveChangesAsync();

                // Redirect back to the Hotel Details page for a smoother workflow
                return RedirectToAction("Details", "Hotels", new { id = floor.HotelId });
            }

            ViewData["HotelId"] = new SelectList(_context.Hotels, "HotelId", "HotelName", floor.HotelId);
            return View(floor);
        }

        // GET: Floors/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var floor = await _context.Floors.FindAsync(id);
            if (floor == null)
            {
                return NotFound();
            }
            ViewData["HotelId"] = new SelectList(_context.Hotels, "HotelId", "HotelId", floor.HotelId);
            return View(floor);
        }

        // POST: Floors/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("FloorId,HotelId,FloorName")] Floor floor)
        {
            if (id != floor.FloorId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(floor);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!FloorExists(floor.FloorId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["HotelId"] = new SelectList(_context.Hotels, "HotelId", "HotelId", floor.HotelId);
            return View(floor);
        }

        // GET: Floors/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var floor = await _context.Floors
                .Include(f => f.Hotel)
                .FirstOrDefaultAsync(m => m.FloorId == id);
            if (floor == null)
            {
                return NotFound();
            }

            return View(floor);
        }

        // POST: Floors/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var floor = await _context.Floors.FindAsync(id);
            if (floor != null)
            {
                _context.Floors.Remove(floor);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool FloorExists(int id)
        {
            return _context.Floors.Any(e => e.FloorId == id);
        }
    }
}
