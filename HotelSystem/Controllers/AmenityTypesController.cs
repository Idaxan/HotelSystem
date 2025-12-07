using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HotelSystem.Models;
using Microsoft.AspNetCore.Hosting; // For file saving

namespace HotelSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AmenityTypeController : Controller
    {
        private readonly HotelSystemContext _context;
        private readonly IWebHostEnvironment _hostEnvironment;

        public AmenityTypeController(HotelSystemContext context, IWebHostEnvironment hostEnvironment)
        {
            _context = context;
            _hostEnvironment = hostEnvironment;
        }

        // GET: AmenityType
        public async Task<IActionResult> Index()
        {
            // Include 'Amenities' to count inventory
            return View(await _context.AmenityTypes.Include(t => t.Amenities).ToListAsync());
        }

        // GET: AmenityType/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var amenityType = await _context.AmenityTypes
                .Include(t => t.Amenities).ThenInclude(a => a.Room).ThenInclude(r => r.Floor).ThenInclude(f => f.Hotel)
                .FirstOrDefaultAsync(m => m.AmenityTypeId == id);

            if (amenityType == null) return NotFound();

            return View(amenityType);
        }

        // GET: AmenityType/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: AmenityType/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("AmenityTypeId,AmenityTypeName,Model,Description,DefaultPrice,ImageFile")] AmenityType amenityType)
        {
            if (ModelState.IsValid)
            {
                if (amenityType.ImageFile != null)
                {
                    amenityType.ImageUrl = await SaveImage(amenityType.ImageFile);
                }

                _context.Add(amenityType);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(amenityType);
        }

        // GET: AmenityType/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var amenityType = await _context.AmenityTypes.FindAsync(id);
            if (amenityType == null) return NotFound();
            return View(amenityType);
        }

        // POST: AmenityType/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("AmenityTypeId,AmenityTypeName,Model,Description,DefaultPrice,ImageFile,ImageUrl")] AmenityType amenityType)
        {
            if (id != amenityType.AmenityTypeId) return NotFound();

            ModelState.Remove("ImageFile"); // Ignore validation for file input

            if (ModelState.IsValid)
            {
                if (amenityType.ImageFile != null)
                {
                    amenityType.ImageUrl = await SaveImage(amenityType.ImageFile);
                }

                _context.Update(amenityType);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(amenityType);
        }

        // GET: AmenityType/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var amenityType = await _context.AmenityTypes.FirstOrDefaultAsync(m => m.AmenityTypeId == id);
            if (amenityType == null) return NotFound();
            return View(amenityType);
        }

        // POST: AmenityType/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var amenityType = await _context.AmenityTypes.FindAsync(id);
            if (amenityType != null) { _context.AmenityTypes.Remove(amenityType); await _context.SaveChangesAsync(); }
            return RedirectToAction(nameof(Index));
        }

        // Helper
        private async Task<string> SaveImage(IFormFile imageFile)
        {
            string wwwRootPath = _hostEnvironment.WebRootPath;
            string uniqueFileName = Guid.NewGuid().ToString() + "_" + imageFile.FileName;
            string path = Path.Combine(wwwRootPath + "/images/amenities/");
            if (!Directory.Exists(path)) Directory.CreateDirectory(path);

            using (var fileStream = new FileStream(Path.Combine(path, uniqueFileName), FileMode.Create))
            {
                await imageFile.CopyToAsync(fileStream);
            }
            return "/images/amenities/" + uniqueFileName;
        }
    }
}