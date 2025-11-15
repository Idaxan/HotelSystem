using System;
using System.Collections.Generic;

namespace HotelSystem.Models;

public partial class RoomType
{
    public int RoomTypeId { get; set; }

    public string? RoomType1 { get; set; }

    public string? RoomDescription { get; set; }

    public virtual ICollection<Room> Rooms { get; set; } = new List<Room>();
}
