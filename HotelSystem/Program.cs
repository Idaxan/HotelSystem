using Microsoft.EntityFrameworkCore;
using HotelSystem.Models;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();


// Connection
var connectionString = builder.Configuration.GetConnectionString("DefaultConnectionMySQL");

builder.Services.AddDbContext<HotelSystemContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));

// --- 1. ADD AUTHENTICATION SERVICE ---
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";  // Where to go if not logged in
        options.AccessDeniedPath = "/Account/AccessDenied"; // Where to go if wrong role
        options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
    });
// -------------------------------------

var app = builder.Build();  


// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// --- 2. ENABLE MIDDLEWARE (Order Matters!) ---
app.UseAuthentication(); // Who are you?
app.UseAuthorization();  // Are you allowed here?
// ---------------------------------------------

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Guest}/{action=Index}/{id?}"); // Default to Guest Page


app.Run();
