
using Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Application
{
    //слой application
    //метод расширения для регистрации сервисов в контейнере зависимостей
    //
    public static class ServiceRegistration
    {
        public static IServiceCollection AddApplicationServices(this IServiceCollection services)
        {
            services.AddScoped<IEventService, EventService>();
            services.AddScoped<IBookingService, BookingService>();
            return services;
        }

    }
}
