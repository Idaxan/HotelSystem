using Microsoft.AspNetCore.Http; // Required for IFormFile
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelSystem.Models;

public partial class AssetType
{
    public int AssetTypeId { get; set; }

    public string AssetTypeName { get; set; } = null!;

    public string? Model { get; set; }

    public string? Description { get; set; }

    public decimal? DefaultPrice { get; set; }

    public string? ImageUrl { get; set; }
    [NotMapped]
    public IFormFile? ImageFile { get; set; } // Handles the actual upload

    public virtual ICollection<Asset> Assets { get; set; } = new List<Asset>();
}
