using Application.Repositories;
using Application.Services;
using Microsoft.EntityFrameworkCore;

namespace project.Services
{
    /*
     * фоновый сервис - singletone. AppDbContext - Scoped. Фоновый сервис создает Scope, в нем достать AppDbContext,
     * провести манипуляции с объектами Booking из БД, уничтожить AppDbContext при закрытии Scope.
     * получает периодически из БД все Bookings , которые имеют статус pending.
     * обновляет их статус на confirmed , если событие существует в БД.
     * обновляет статус на rejected, если события нет в БД. 
     * сохранить объект бронирования с новым статусом в БД.
     * если приложение закрылось,OperationCancelledExceptio, то без reject и отката (это возврат места одного места в событие)
     * другие ошибки приводят к reject и откату бронирования.
     */
    public class BookingBackgroundService: BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory; // производитель скоупов.
        private readonly ILogger<BookingBackgroundService> _logger;
        private static readonly TimeSpan TimePause = TimeSpan.FromSeconds(30);// время задержки перед следующей итерацией цикла в методе ExecuteAsync

        public BookingBackgroundService (IServiceScopeFactory scopeFactory, ILogger<BookingBackgroundService> logge )
        {
            _scopeFactory = scopeFactory;
            _logger= logge;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Фоновый воркер обработки бронирований запущен.");
            while (!stoppingToken.IsCancellationRequested) 
            {
                try
                {
                    await ProcessBookingsAsync(stoppingToken);//
                    await Task.Delay(TimePause, stoppingToken);

                }
                catch (OperationCanceledException)
                {
                    _logger.LogInformation("Фоновый воркер штатно завершает свою работу.");
                    break;
                }
                catch (Exception ex) 
                {
                    _logger.LogError(ex, "Глобальный сбой при обработке бронирований. Повторная попытка через {Delay} сек.", TimePause.TotalSeconds);
                }
               

            }


        }



        //асинхронный метод обработки всех бронирований 
        /*
        допущение: приложение работает в единственном экземпляре на сервере, асинхронно обрабатывает запросы клиентов
        CreateBooking создает объект бронирования в БД со статусом pending, если на момент создания есть места на ивент
        Сейчас в БД хранятся объекты букинг со статусом пендинг
        Фоновый сервис обрабатывает объекты букинг со статусов пендинг

         */
        private async Task ProcessBookingsAsync(CancellationToken ct)
        {
            //получаем все pending бронирования из БД
            List<Guid> pendingBookingIds = new List<Guid>();
            using (var scope = _scopeFactory.CreateScope()) 
            {
                var bookingRepository = scope.ServiceProvider.GetRequiredService<IBookingRepository>();
        
                pendingBookingIds = await bookingRepository.GetPendingBookingIds(ct);
            }
            if (!pendingBookingIds.Any())
                return;


            //параллельная обработка всех pending бронирований
            var parallelOptions = new ParallelOptions
            {
                MaxDegreeOfParallelism = 10, // Защита от перегрузки БД
                CancellationToken = ct
            };
            await Parallel.ForEachAsync(pendingBookingIds, parallelOptions, async (bookingId, ct) => 
            {
                //создаем scope и получаем booking repository
                using (var scope = _scopeFactory.CreateScope()) 
                {

                   var bookingService = scope.ServiceProvider.GetRequiredService<IBookingService>();
                   await bookingService.ProcessBookingAsync(bookingId, ct);
                }


            } ); 
            
        }

       

    }
}





