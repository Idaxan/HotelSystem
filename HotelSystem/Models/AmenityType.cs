using System;
using System.Collections.Generic;

namespace HotelSystem.Models;

public partial class AmenityType
{
    public int AmenityTypeId { get; set; }

    public string? AmenityTypeName { get; set; }

    public string? Model { get; set; }

    public string? Description { get; set; }

    public decimal? DefaultPrice { get; set; }

    public string? ImageUrl { get; set; }

    public virtual ICollection<Amenity> Amenities { get; set; } = new List<Amenity>();
}
