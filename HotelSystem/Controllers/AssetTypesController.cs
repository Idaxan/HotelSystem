using HotelSystem.Models;
using Microsoft.AspNetCore.Hosting; // Add this using directive at the top
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;

namespace HotelSystem.Controllers
{
    [Authorize(Roles = "Admin")] // <--- THIS LOCKS THE ENTIRE CONTROLLER
    public class AssetTypesController : Controller
    {
        private readonly HotelSystemContext _context;
        private readonly IWebHostEnvironment _hostEnvironment; // Add this field

        public AssetTypesController(HotelSystemContext context, IWebHostEnvironment hostEnvironment) // Update constructor
        {
            _context = context;
            _hostEnvironment = hostEnvironment; // Assign the injected dependency
        }

        // GET: AssetTypes
        public async Task<IActionResult> Index()
        {
            // Include 'Assets' so we can count how many we have (e.g. "5 TVs")
            var assetTypes = _context.AssetTypes
                .Include(t => t.Assets)
                .AsQueryable();

            return View(await assetTypes.ToListAsync());
        }

        // GET: AssetTypes/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var assetType = await _context.AssetTypes
                .Include(t => t.Assets)                 // Get the list of items
                    .ThenInclude(a => a.Room)           // Get their location
                        .ThenInclude(r => r.Floor)      // Get floor info for "SUN-101" logic
                            .ThenInclude(f => f.Hotel)
                .FirstOrDefaultAsync(m => m.AssetTypeId == id);

            if (assetType == null) return NotFound();

            return View(assetType);
        }

        // GET: AssetTypes/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: AssetTypes/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("AssetTypeId,AssetTypeName,Model,Description,DefaultPrice,ImageFile")] AssetType assetType)
        {
            if (ModelState.IsValid)
            {
                if (assetType.ImageFile != null)
                {
                    assetType.ImageUrl = await SaveImage(assetType.ImageFile);
                }

                _context.Add(assetType);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(assetType);
        }

        // GET: AssetTypes/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var assetType = await _context.AssetTypes.FindAsync(id);
            if (assetType == null)
            {
                return NotFound();
            }
            return View(assetType);
        }

        // POST: AssetTypes/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("AssetTypeId,AssetTypeName,Model,Description,DefaultPrice,ImageFile,ImageUrl")] AssetType assetType)
        {
            if (id != assetType.AssetTypeId) return NotFound();

            // 1. Remove "ImageFile" from validation (prevents false errors)
            ModelState.Remove("ImageFile");

            if (ModelState.IsValid)
            {
                try
                {
                    // 2. Check if a NEW file was uploaded
                    if (assetType.ImageFile != null)
                    {
                        // Upload new image and update the URL property
                        assetType.ImageUrl = await SaveImage(assetType.ImageFile);
                    }
                    // If ImageFile is null, assetType.ImageUrl retains the value from the hidden input (the old image)

                    _context.Update(assetType);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!AssetTypeExists(assetType.AssetTypeId)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }

            // If we get here, something failed.
            return View(assetType);
        }

        // GET: AssetTypes/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var assetType = await _context.AssetTypes
                .FirstOrDefaultAsync(m => m.AssetTypeId == id);
            if (assetType == null)
            {
                return NotFound();
            }

            return View(assetType);
        }

        // POST: AssetTypes/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var assetType = await _context.AssetTypes.FindAsync(id);
            if (assetType != null)
            {
                _context.AssetTypes.Remove(assetType);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool AssetTypeExists(int id)
        {
            return _context.AssetTypes.Any(e => e.AssetTypeId == id);
        }
        private async Task<string> SaveImage(IFormFile imageFile)
        {
            // 1. Create unique filename to prevent overwrites
            string wwwRootPath = _hostEnvironment.WebRootPath; // Inject IWebHostEnvironment in constructor
            string fileName = Path.GetFileNameWithoutExtension(imageFile.FileName);
            string extension = Path.GetExtension(imageFile.FileName);
            string uniqueFileName = fileName + "_" + DateTime.Now.ToString("yymmssfff") + extension;

            // 2. Define path: wwwroot/images/assets/
            string path = Path.Combine(wwwRootPath + "/images/assets/");
            if (!Directory.Exists(path)) Directory.CreateDirectory(path);

            // 3. Save file
            string fullPath = Path.Combine(path, uniqueFileName);
            using (var fileStream = new FileStream(fullPath, FileMode.Create))
            {
                await imageFile.CopyToAsync(fileStream);
            }

            return "/images/assets/" + uniqueFileName;
        }
    }
}
