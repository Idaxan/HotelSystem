using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelSystem.Models;

public partial class Hotel
{
    public int HotelId { get; set; }
    public string HotelName { get; set; } = null!;
    public string? Location { get; set; }
    public string? Address { get; set; }
    public string? ImageUrl { get; set; }

    // ADD [NotMapped] HERE. 
    // This tells the DB: "Don't create a column for this, it's just for the Form."
    [NotMapped]
    public IFormFile? ImageFile { get; set; }

    public virtual ICollection<Floor> Floors { get; set; } = new List<Floor>();
}