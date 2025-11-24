using System.ComponentModel.DataAnnotations.Schema;

namespace HotelSystem.Models
{
    public partial class Room
    {
        // This property is NOT stored in the DB, it is calculated on the fly
        [NotMapped]
        public string FormattedRoomCode
        {
            get
            {
                // 1. Get Hotel Name (e.g., "Sunrise Hotel")
                // We use ?. to prevent crashes if data is missing
                string hotelName = Floor?.Hotel?.HotelName ?? "HTL";

                // 2. Extract first 3 letters (e.g., "SUN")
                string prefix = hotelName.Length >= 3
                    ? hotelName.Substring(0, 3).ToUpper()
                    : hotelName.ToUpper();

                // 3. Return format: SUN-101
                // If RoomNumber is missing, fallback to ID
                return $"{prefix}-{(string.IsNullOrEmpty(RoomNumber) ? RoomId.ToString() : RoomNumber)}";
            }
        }
    }
}