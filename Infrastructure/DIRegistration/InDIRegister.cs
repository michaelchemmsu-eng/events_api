using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Application.Repositories;
using Infrastructure.DataAccess;
using Infrastructure.Repositories;


namespace Infrastructure.DIRegistration
{
    public static class InDIRegister
    {
        //метод расширения для регистрации репозиториев в контейнере зависимостей
        //нужен IServiceCollection
        //нужно так же регистрировать AppDbContext в этом слое
        public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, string connectionString) 
        {
            
            services.AddScoped<IEventRepository, EventRepository>();
            services.AddScoped<IBookingRepository, BookingRepository>();
            services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
            return services;
        }
    }
}
