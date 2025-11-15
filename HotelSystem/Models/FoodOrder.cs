using System;
using System.Collections.Generic;

namespace HotelSystem.Models;

public partial class FoodOrder
{
    public int? BookingId { get; set; }

    public int FoodOrderId { get; set; }

    public decimal? CostAtBooking { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual Booking? Booking { get; set; }

    public virtual ICollection<FoodOrderItem> FoodOrderItems { get; set; } = new List<FoodOrderItem>();
}
