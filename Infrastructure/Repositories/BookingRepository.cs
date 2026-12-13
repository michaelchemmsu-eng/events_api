using Application.DTOs.BookingDTOs;
using Application.EntityMappings;
using Application.Repositories;
using Domain.CustomExceptions;
using Domain.Entities;
using Infrastructure.DataAccess;
using Infrastructure.SpecificationEvaluator;
using Microsoft.EntityFrameworkCore;
namespace Infrastructure.Repositories
{
    public class BookingRepository: IBookingRepository
    {
        private readonly AppDbContext _context;

        //откат pedding бронирования, если событие не существует в БД
        public async Task RollBackBookingAsync(Guid bookingId, Guid eventId, CancellationToken ct = default) 
        {
           
                using var transaction = await _context.Database.BeginTransactionAsync(ct);


                
                var updatedBookings = await _context.Bookings
                .Where(b => b.Id == bookingId && b.Status == BookingStatus.Pending)
                .ExecuteUpdateAsync(setter => setter
                    .SetProperty(b => b.Status, BookingStatus.Rejected)
                    .SetProperty(b => b.ProcessedAt, DateTime.UtcNow), ct);
                
            if (updatedBookings > 0)
                {
                    await _context.Events.Where(e => e.Id == eventId)
                        .ExecuteUpdateAsync(setter => setter.SetProperty(e => e.AvailableSeats, e => e.AvailableSeats + 1), ct);
                }


                await transaction.CommitAsync(ct);
          

        }

        public BookingRepository(AppDbContext context)
        {
            _context = context;
 
        }
        public async Task<Booking?> GetBookingByIdAsync(Guid id, CancellationToken ct = default)
        {
            return await _context.Bookings.FindAsync(new object[] { id }, ct);
        }
        public async Task AddBookingAsync(Booking booking, CancellationToken ct = default)
        {
            await _context.Bookings.AddAsync(booking, ct);
            //await _context.SaveChangesAsync(ct);
        }
        public void UpdateBooking(Booking booking)
        {
            _context.Bookings.Update(booking);
           // await _context.SaveChangesAsync(ct);
        }
        public async Task DeleteBookingAsync(Booking booking, CancellationToken ct = default)
        {
            _context.Bookings.Remove(booking);
           // await _context.SaveChangesAsync(ct);
        }
        public async Task<List<Booking>> GetBookingsAsync(Guid eventId, CancellationToken ct = default)
        {
            return await _context.Bookings
                .Where(b => b.EventId == eventId)
                .ToListAsync(ct);
        }



        public async Task<List<BookingResponse>> GetAllBookingsFilteredAsync(Specification<Booking> specification, CancellationToken ct = default)
        {
            var query = _context.Bookings.AsQueryable();
            query = Infrastructure.SpecificationEvaluator.SpecificationEvaluator.GetQuery(query, specification);
            return await query.Select(b=>b.ToBookingResponse()).ToListAsync(ct);
        }





        public async Task<List<Guid>> GetPendingBookingIds(CancellationToken ct = default) 
        {
            return await _context.Bookings.Where(b => b.Status == BookingStatus.Pending).Select(b => b.Id).ToListAsync(ct);
        }


        public async Task SaveChangesAsync(CancellationToken ct=default) 
        {
            try
            {
                await _context.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                //хотим проверить, что при сохранении сущность Booking еще существует в БД
                //выбираем упавшую сущность
                var entry = ex.Entries.FirstOrDefault(e => e.Entity is Booking);
                if (entry is not null) 
                {
                    //упавшая сущность -- Booking  
                    var entity = (Booking)entry.Entity;
                    var databaseBookingPropertyValues = await entry.GetDatabaseValuesAsync(ct);
                    if (databaseBookingPropertyValues is not null)
                        throw new NotFoundException("Бронирование было удалено параллельным процессом.");
                    
                }

                throw;
            }
        }
    }
}
