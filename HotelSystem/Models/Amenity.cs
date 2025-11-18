using System;
using System.Collections.Generic;

namespace HotelSystem.Models;

public partial class Amenity
{
    public int AmenityId { get; set; }

    public int? AmenityTypeId { get; set; }

    public int? RoomId { get; set; }

    public string? Notes { get; set; }

    public decimal? CurrentPrice { get; set; }

    public decimal? StandardCost { get; set; }

    public string? Status { get; set; }

    public int HotelId { get; set; }

    public virtual AmenityType? AmenityType { get; set; }

    public virtual ICollection<BookingAmenity> BookingAmenities { get; set; } = new List<BookingAmenity>();

    public virtual Hotel Hotel { get; set; } = null!;

    public virtual Room? Room { get; set; }
}
