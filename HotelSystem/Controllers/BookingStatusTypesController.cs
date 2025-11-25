using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using HotelSystem.Models;
using Microsoft.AspNetCore.Authorization;

namespace HotelSystem.Controllers
{
    [Authorize(Roles = "Admin")] // <--- THIS LOCKS THE ENTIRE CONTROLLER
    public class BookingStatusTypesController : Controller
    {
        private readonly HotelSystemContext _context;

        public BookingStatusTypesController(HotelSystemContext context)
        {
            _context = context;
        }

        // GET: BookingStatusTypes
        public async Task<IActionResult> Index()
        {
            return View(await _context.BookingStatusTypes.ToListAsync());
        }

        // GET: BookingStatusTypes/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var bookingStatusType = await _context.BookingStatusTypes
                .FirstOrDefaultAsync(m => m.BookingStatusId == id);
            if (bookingStatusType == null)
            {
                return NotFound();
            }

            return View(bookingStatusType);
        }

        // GET: BookingStatusTypes/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: BookingStatusTypes/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("BookingStatusId,StatusName,Description")] BookingStatusType bookingStatusType)
        {
            if (ModelState.IsValid)
            {
                _context.Add(bookingStatusType);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(bookingStatusType);
        }

        // GET: BookingStatusTypes/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var bookingStatusType = await _context.BookingStatusTypes.FindAsync(id);
            if (bookingStatusType == null)
            {
                return NotFound();
            }
            return View(bookingStatusType);
        }

        // POST: BookingStatusTypes/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("BookingStatusId,StatusName,Description")] BookingStatusType bookingStatusType)
        {
            if (id != bookingStatusType.BookingStatusId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(bookingStatusType);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!BookingStatusTypeExists(bookingStatusType.BookingStatusId))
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
            return View(bookingStatusType);
        }

        // GET: BookingStatusTypes/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var bookingStatusType = await _context.BookingStatusTypes
                .FirstOrDefaultAsync(m => m.BookingStatusId == id);
            if (bookingStatusType == null)
            {
                return NotFound();
            }

            return View(bookingStatusType);
        }

        // POST: BookingStatusTypes/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var bookingStatusType = await _context.BookingStatusTypes.FindAsync(id);
            if (bookingStatusType != null)
            {
                _context.BookingStatusTypes.Remove(bookingStatusType);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool BookingStatusTypeExists(int id)
        {
            return _context.BookingStatusTypes.Any(e => e.BookingStatusId == id);
        }
    }
}
