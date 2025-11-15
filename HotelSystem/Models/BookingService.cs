using System;
using System.Collections.Generic;

namespace HotelSystem.Models;

public partial class BookingService
{
    public int BookingId { get; set; }

    public int ServiceId { get; set; }

    public string? Notes { get; set; }

    public decimal? CostAtBooking { get; set; }

    public decimal? Discount { get; set; }

    public virtual Booking Booking { get; set; } = null!;

    public virtual Service Service { get; set; } = null!;
}
