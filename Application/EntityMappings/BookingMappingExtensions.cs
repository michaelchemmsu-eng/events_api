using Application.DTOs.BookingDTOs;
using Domain.Entities;

namespace Application.EntityMappings
{
    public static class BookingMappingExtensions
    {
        public static BookingResponse ToBookingResponse(this Booking b) => new()
        {
            BookingId = b.Id,
            EventId = b.EventId,
            Status = b.Status
        };
    }
}
