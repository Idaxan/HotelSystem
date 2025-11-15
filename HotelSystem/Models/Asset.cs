using System;
using System.Collections.Generic;

namespace HotelSystem.Models;

public partial class Asset
{
    public int AssetId { get; set; }

    public int? RoomId { get; set; }

    public int? AssetTypeId { get; set; }

    public string? AssetCondition { get; set; }

    public int? Quantity { get; set; }

    public decimal? Price { get; set; }

    public virtual AssetType? AssetType { get; set; }

    public virtual Room? Room { get; set; }
}
