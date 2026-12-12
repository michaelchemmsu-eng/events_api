using Application.DTOs.BookingDTOs;
using Application.EntityMappings;
using Application.Repositories;
using Domain.CustomExceptions;
using Domain.Entities;
using Microsoft.Extensions.Logging;
using Application.Specifications;
namespace Application.Services
{

    public class BookingService: IBookingService
    {
 
        private readonly ILogger<BookingService> _logger;
        private readonly IEventService _eventService;
        private readonly IBookingRepository _bookingRepository;

        public async Task ProcessBookingAsync(Guid bookingId, CancellationToken ct = default) 
        {
            var booking = await _bookingRepository.GetBookingByIdAsync(bookingId, ct);
            //объект booking не существует в БД
            if (booking is null)
            {
                _logger.LogWarning("Бронирование {BookingId} уже не существует в БД (возможно, было удалено). Пропуск обработки.", bookingId);
                return;
            }
            Guid currentEventId = booking.EventId;

            try 
            {
                bool eventExists = await _eventService.IsExistInRepositoryAsync(currentEventId, ct);
                if (eventExists)
                {
                    booking!.Confirm();
                }
                else
                {
                    //потому что не существует в бд 
                    booking!.Reject();
                }
                //здесь другой поток потенциально может удалить Event. Но в БД Booking имеет FK ограничение, поэтому
                // либо Event не удалится, либо сработает каскадное удаление -- удалится booking, который ссылается на этот удаляющийся Event
                //допустим сработало каскадное удаление и объекта booking, который сейчас хранится в памяти, нет в БД
                // UPDATE Bookings Set Status = BookingsStatus.Confirmed Where Id = bookingId и EF Core выбросит ошибку
                await _bookingRepository.SaveChangesAsync(ct);

            }
            catch (OperationCanceledException)
            {

                throw;
            }
            catch (KeyNotFoundException)
            {
                _logger.LogWarning("Бронирование {BookingId} было удалено другим процессом до подтверждения.", bookingId);
            }
            catch (Exception)
            {
                _logger.LogError("Ошибка во время обработки бронирования с Id {BookingId}. Откат бронирования...", bookingId);
                try {
                    await _bookingRepository.RollBackBookingAsync(bookingId, currentEventId, ct);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Ошибка при откате бронирования с Id {BookingId}.", bookingId);
                }
            }
        }



        public BookingService(ILogger<BookingService> Logger, IEventService EventService, IBookingRepository BookingRepository) 
        {

            _logger = Logger;
            _eventService = EventService;
            _bookingRepository = BookingRepository;
           
        }

        /// <summary>
        /// Резервирование одного места для события. Id события передается в аргуемент метода.
        /// выбрасывает исключение KeyNotFoundException в случае отсутсвия события с переданным Id.
        /// Выбрасывает исключение NoAvailableSeatsException, если нет доступных мест для резервирования
        /// </summary>
        /// <param name="eventId"> Id события</param>
        /// <param name="ct"> токен отмены</param>
        /// <returns> BookingResponse </returns>
        /// <exception cref="NoAvailableSeatsException"></exception>
        public async Task<BookingResponse> CreateBookingAsync(Guid eventId, CancellationToken ct = default) 
        {
             
            try
            {
            
                var NewBookingObj = Booking.Create(eventId);
                await _bookingRepository.AddBookingAsync(NewBookingObj, ct);
                await _eventService.ReserveSeatsAsync(eventId, ct);//либо успешно резервирует, либо бросает исключение
                await _bookingRepository.SaveChangesAsync();
                return NewBookingObj.ToBookingResponse();
            }
            catch (KeyNotFoundException)
            {
                throw;
            }
            catch (NoAvailableSeatsException ex) 
            {
                _logger.LogInformation(ex, "Ошибка при создании бронирования для события {EventId}", eventId);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при создании бронирования для события {EventId}", eventId);
                throw;
            }


        }

        /// <summary>
        /// Асинхронный метод.
        /// метод возвращает информацию о бронировании по идентификатору бронирования.
        /// Генерирует исключение, если в БД нет информации о бронировании с переданным идентификатором,
        /// если пользователь отменил запрос, или произошла ошибка на стороне БД.
        /// </summary>
        /// <param name="bookingId">идентификатор бронирования</param>
        /// <param name="ct">токен отмены</param>
        /// <returns></returns>
        public async Task<BookingResponse> GetBookingByIdAsync(Guid bookingId, CancellationToken ct = default) 
        {
            try
            {
                var existingBooking = await _bookingRepository.GetBookingByIdAsync(bookingId, ct);
                if (existingBooking is not null)
                    return existingBooking!.ToBookingResponse();
                else 
                    throw new KeyNotFoundException($"Бронирование с идентификатором {bookingId} не найдено");
             
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Бронирование с идентификатором {BookingId} не найдено", bookingId);
                throw;
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Операция была отменена пользователем");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при получении бронирования с идентификатором {BookingId}", bookingId);
                throw;
            }

        }


        public async Task<List<BookingResponse>> GetAllBookingsAsync(
           string? title,
           DateTime? from,
           DateTime? to,
           int page,
           int pageSize,
           CancellationToken ct = default)
        {
            //создаем спецификацию для фильтрации
            var spec = new BookingSearchSpecification(title, from, to, page, pageSize);
            return await _bookingRepository.GetAllBookingsFilteredAsync(spec, ct);
        }
    }
}
