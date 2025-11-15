using System;
using System.Collections.Generic;

namespace HotelSystem.Models;

public partial class FoodOrderItem
{
    public int? FoodOrderId { get; set; }

    public int ItemId { get; set; }

    public int? MenuId { get; set; }

    public int? Quantity { get; set; }

    public decimal? CurrentCost { get; set; }

    public virtual FoodOrder? FoodOrder { get; set; }

    public virtual FoodMenu? Menu { get; set; }
}
