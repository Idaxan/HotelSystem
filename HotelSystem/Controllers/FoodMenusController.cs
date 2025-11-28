using HotelSystem.Models;
using Microsoft.AspNetCore.Hosting; // For file saving
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization; // <--- 1. Ensure this using exists

namespace HotelSystem.Controllers
{
    [Authorize(Roles = "Admin")] // <--- THIS LOCKS THE ENTIRE CONTROLLER

    public class FoodMenusController : Controller
    {
        private readonly HotelSystemContext _context;
        private readonly IWebHostEnvironment _hostEnvironment;

        public FoodMenusController(HotelSystemContext context, IWebHostEnvironment hostEnvironment)
        {
            _context = context;
            _hostEnvironment = hostEnvironment;
        }

        // GET: FoodMenus
        public async Task<IActionResult> Index(string category)
        {
            // 1. Get all categories for the filter bar
            ViewBag.Categories = await _context.FoodMenus
                .Select(m => m.Category)
                .Distinct()
                .ToListAsync();

            // 2. Query items
            var query = _context.FoodMenus.AsQueryable();

            if (!string.IsNullOrEmpty(category))
            {
                query = query.Where(x => x.Category == category);
            }

            ViewBag.CurrentCategory = category;
            return View(await query.ToListAsync());
        }

        // GET: FoodMenus/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: FoodMenus/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("MenuId,FoodName,FoodDescription,Price,Category,ImageFile")] FoodMenu foodMenu)
        {
            if (ModelState.IsValid)
            {
                if (foodMenu.ImageFile != null)
                {
                    foodMenu.ImageUrl = await SaveImage(foodMenu.ImageFile);
                }

                _context.Add(foodMenu);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(foodMenu);
        }

        // GET: FoodMenus/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var foodMenu = await _context.FoodMenus.FindAsync(id);
            if (foodMenu == null) return NotFound();
            return View(foodMenu);
        }

        // POST: FoodMenus/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("MenuId,FoodName,FoodDescription,Price,Category,ImageFile,ImageUrl")] FoodMenu foodMenu)
        {
            if (id != foodMenu.MenuId) return NotFound();

            ModelState.Remove("ImageFile"); // Ignore validation for file

            if (ModelState.IsValid)
            {
                if (foodMenu.ImageFile != null)
                {
                    foodMenu.ImageUrl = await SaveImage(foodMenu.ImageFile);
                }

                _context.Update(foodMenu);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(foodMenu);
        }

        // Helper for images
        private async Task<string> SaveImage(IFormFile imageFile)
        {
            string wwwRootPath = _hostEnvironment.WebRootPath;
            string uniqueFileName = Guid.NewGuid().ToString() + "_" + imageFile.FileName;
            string path = Path.Combine(wwwRootPath + "/images/food/");

            if (!Directory.Exists(path)) Directory.CreateDirectory(path);

            using (var fileStream = new FileStream(Path.Combine(path, uniqueFileName), FileMode.Create))
            {
                await imageFile.CopyToAsync(fileStream);
            }

            return "/images/food/" + uniqueFileName;
        }

        // GET: FoodMenus/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var food = await _context.FoodMenus.FindAsync(id);
            if (food == null) return NotFound();
            return View(food);
        }

        // POST: FoodMenus/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var food = await _context.FoodMenus.FindAsync(id);
            if (food != null)
            {
                _context.FoodMenus.Remove(food);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}