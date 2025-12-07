using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Http;

namespace HotelSystem.Models
{
    public partial class AmenityType
    {
        public int AmenityTypeId { get; set; }
        public string AmenityTypeName { get; set; } = null!;
        public string? Model { get; set; }
        public string? Description { get; set; }
        public decimal? DefaultPrice { get; set; }

        public string? ImageUrl { get; set; }

        [NotMapped]
        public IFormFile? ImageFile { get; set; }

        public virtual ICollection<Amenity> Amenities { get; set; } = new List<Amenity>();
    }
}