using System;
using System.Collections.Generic;

namespace HotelSystem.Models;

public partial class Floor
{
    public int FloorId { get; set; }

    public int HotelId { get; set; }

    public string? FloorName { get; set; }

    public virtual Hotel Hotel { get; set; } = null!;

    public virtual ICollection<Room> Rooms { get; set; } = new List<Room>();
}
