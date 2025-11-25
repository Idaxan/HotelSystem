using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Http;

namespace HotelSystem.Models;

public partial class FoodMenu
{
    public int MenuId { get; set; }

    public string? FoodName { get; set; }

    public string? FoodDescription { get; set; }

    public decimal? Price { get; set; }

    public string? Category { get; set; }

    public string? ImageUrl { get; set; }
    [NotMapped]
    public IFormFile? ImageFile { get; set; }

    public virtual ICollection<FoodOrderItem> FoodOrderItems { get; set; } = new List<FoodOrderItem>();
}
