using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System;
using System.Collections.Generic;

namespace HotelSystem.Models;

public partial class Room
{
    public int RoomId { get; set; }

    public int FloorId { get; set; }

    public string? RoomNumber { get; set; }
    public int? RoomTypeId { get; set; }

    public string? RoomStatus { get; set; }

    public decimal? Price { get; set; }

    public virtual ICollection<Amenity> Amenities { get; set; } = new List<Amenity>();

    public virtual ICollection<Asset> Assets { get; set; } = new List<Asset>();

    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();

    [ValidateNever] // Add this attribute
    public virtual Floor Floor { get; set; } = null!;

    [ValidateNever] // Add this attribute
    public virtual RoomType? RoomType { get; set; }
}
