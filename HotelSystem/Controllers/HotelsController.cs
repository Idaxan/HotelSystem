using HotelSystem.Models;
using Microsoft.AspNetCore.Hosting; // Required for file handling
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;

namespace HotelSystem.Controllers
{
    [Authorize(Roles = "Admin")] // <--- THIS LOCKS THE ENTIRE CONTROLLER
    public class HotelsController : Controller
    {
        private readonly HotelSystemContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment; // Inject this

        public HotelsController(HotelSystemContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }

        // GET: Hotels    
        public async Task<IActionResult> Index()
        {
            return View(await _context.Hotels.ToListAsync());
        }

        // GET: Hotels/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var hotel = await _context.Hotels
                .Include(h => h.Floors)          // Load Floors
                .ThenInclude(f => f.Rooms)       // Load Rooms just to count them (optional)
                .FirstOrDefaultAsync(m => m.HotelId == id);

            if (hotel == null) return NotFound();

            return View(hotel);
        }

        // GET: Hotels/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Hotels/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Hotel model)
        {
            // validate the inputs
            if (ModelState.IsValid)
            {
                // 1. Upload the file and get the string path
                string imagePath = UploadFile(model);

                // 2. Map ViewModel to the actual Entity
                // We transfer data from the "Form Model" to the "Database Model"
                Hotel hotel = new Hotel
                {
                    HotelName = model.HotelName,
                    Location = model.Location,
                    Address = model.Address,
                    ImageUrl = imagePath // Save the path string we just created
                };

                // 3. Save to Database
                _context.Add(hotel);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            // If validation fails, return the same view with the data so user doesn't lose input
            return View(model);
        }

        // GET: Hotels/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var hotel = await _context.Hotels.FindAsync(id);
            if (hotel == null)
            {
                return NotFound();
            }
            return View(hotel);
        }

        // POST: Hotels/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("HotelId,HotelName,Location,Address,ImageUrl,ImageFile")] Hotel hotel)
        {
            if (id != hotel.HotelId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // 1. Check if a NEW image was uploaded
                    if (hotel.ImageFile != null)
                    {
                        // Generate unique filename
                        string fileName = Guid.NewGuid().ToString() + Path.GetExtension(hotel.ImageFile.FileName);
                        string uploadPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/hotels");

                        if (!Directory.Exists(uploadPath)) Directory.CreateDirectory(uploadPath);

                        string filePath = Path.Combine(uploadPath, fileName);
                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await hotel.ImageFile.CopyToAsync(stream);
                        }

                        // Update the URL path
                        hotel.ImageUrl = "/images/hotels/" + fileName;
                    }
                    // ELSE: If hotel.ImageFile is null, the hotel.ImageUrl (from the hidden input) remains unchanged.

                    _context.Update(hotel);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!HotelExists(hotel.HotelId))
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
            return View(hotel);
        }

        // GET: Hotels/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var hotel = await _context.Hotels
                .FirstOrDefaultAsync(m => m.HotelId == id);
            if (hotel == null)
            {
                return NotFound();
            }

            return View(hotel);
        }

        // POST: Hotels/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var hotel = await _context.Hotels.FindAsync(id);
            if (hotel != null)
            {
                _context.Hotels.Remove(hotel);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool HotelExists(int id)
        {
            return _context.Hotels.Any(e => e.HotelId == id);
        }

        private string UploadFile(Hotel model)
        {
            string fileName = null;
            if (model.ImageFile != null)
            {
                string uploadDir = Path.Combine(_webHostEnvironment.WebRootPath, "images", "hotels");

                fileName = Guid.NewGuid().ToString() + "-" + model.ImageFile.FileName;

                string filePath = Path.Combine(uploadDir, fileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    model.ImageFile.CopyTo(fileStream);
                }
                fileName = "/images/hotels/" + fileName;
            }
            return fileName;
        }
    }
}
