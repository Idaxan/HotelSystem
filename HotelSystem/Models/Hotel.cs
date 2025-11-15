using System;
using System.Collections.Generic;

namespace HotelSystem.Models;

public partial class Hotel
{
    public int HotelId { get; set; }

    public string HotelName { get; set; } = null!;

    public string? Location { get; set; }

    public string? Address { get; set; }

    public virtual ICollection<Floor> Floors { get; set; } = new List<Floor>();
}
