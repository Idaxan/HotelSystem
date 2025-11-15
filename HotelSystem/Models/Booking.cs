using System;
using System.Collections.Generic;

namespace HotelSystem.Models;

public partial class Booking
{
    public int BookingId { get; set; }

    public int RoomId { get; set; }

    public int UserId { get; set; }

    public int? BookingStatusId { get; set; }

    public string? PaymentStatus { get; set; }

    public DateOnly? StartDay { get; set; }

    public DateOnly? EndDay { get; set; }

    public DateTime? CheckIn { get; set; }

    public DateTime? CheckOut { get; set; }

    public decimal? RoomDiscount { get; set; }

    public DateOnly? PaymentCompleted { get; set; }

    public virtual ICollection<BookingAmenity> BookingAmenities { get; set; } = new List<BookingAmenity>();

    public virtual ICollection<BookingService> BookingServices { get; set; } = new List<BookingService>();

    public virtual BookingStatusType? BookingStatus { get; set; }

    public virtual ICollection<FoodOrder> FoodOrders { get; set; } = new List<FoodOrder>();

    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();

    public virtual Room Room { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
