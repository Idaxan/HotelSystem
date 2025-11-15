using System;
using System.Collections.Generic;

namespace HotelSystem.Models;

public partial class BookingAmenity
{
    public int BookingId { get; set; }

    public int AmenityId { get; set; }

    public int? Quantity { get; set; }

    public string? Notes { get; set; }

    public decimal? CostAtBooking { get; set; }

    public decimal? Discount { get; set; }

    public virtual Amenity Amenity { get; set; } = null!;

    public virtual Booking Booking { get; set; } = null!;
}
