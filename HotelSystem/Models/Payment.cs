using System;
using System.Collections.Generic;

namespace HotelSystem.Models;

public partial class Payment
{
    public int BookingId { get; set; }

    public int PaymentId { get; set; }

    public decimal? Amount { get; set; }

    public string? Method { get; set; }

    public string? PaymentStatus { get; set; }

    public DateTime? PaidAt { get; set; }

    public virtual Booking Booking { get; set; } = null!;
}
