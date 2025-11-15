using System;
using System.Collections.Generic;

namespace HotelSystem.Models;

public partial class BookingStatusType
{
    public int BookingStatusId { get; set; }

    public string? StatusName { get; set; }

    public string? Description { get; set; }

    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}
