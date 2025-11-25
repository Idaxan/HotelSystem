using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HotelSystem.Models.ViewModels
{
    public class BookingCreateViewModel
    {
        [Display(Name = "Select Guest")]
        [Required(ErrorMessage = "Please select a guest.")]
        public int UserId { get; set; }

        [Display(Name = "Select Room")]
        [Required(ErrorMessage = "Please select a room.")]
        public int RoomId { get; set; }

        [Display(Name = "Check-In Date")]
        [DataType(DataType.Date)]
        [Required]
        public DateTime CheckIn { get; set; } = DateTime.Today;

        [Display(Name = "Check-Out Date")]
        [DataType(DataType.Date)]
        [Required]
        public DateTime CheckOut { get; set; } = DateTime.Today.AddDays(1);

        public List<SelectListItem>? GuestList { get; set; }
        public List<SelectListItem>? RoomList { get; set; }
    }
}