
using Application;
using Application.Services;
using Infrastructure.DataAccess;
using Infrastructure.DIRegistration;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using project.Middlewares;
using project.Services;
using System.Reflection;
using System.Text.Json.Serialization;


namespace project
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            //public static IMvcBuilder AddJsonOptions(this IMvcBuilder builder, Action<JsonOptions> configure);
            builder.Services.AddControllers().AddJsonOptions(options =>//JsonOptions
            {
                // Глобально конвертирует все enum в строки вместо чисел
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
            })
            //настроим автоматическую валидацию входных данных в контроллерах
            //public static IMvcBuilder ConfigureApiBehaviorOptions(this IMvcBuilder builder, Action<ApiBehaviorOptions> setupAction);
            //то есть этим Action мы настраиваем ApiBehaviorOptions
            //лядмбда хочет на вход ApiBehaviorOptions и библиотека сама создаст его и передаст в лямбду
            .ConfigureApiBehaviorOptions(option => //ApiBehaviorOptions 
            {
                //Delegate invoked on actions annotated with ApiControllerAttribute to convert invalid ModelStateDictionary into an IActionResult
                option.InvalidModelStateResponseFactory = context => 
                {
                    var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<Program>>();
                    var path = context.HttpContext.Request.Path;//путь запроса
                    var actionName = context.ActionDescriptor.DisplayName;//

                    //получим ошибки валидации
                    var errors = context.ModelState
                    .Where(keyVal => keyVal.Value?.Errors.Count > 0)
                                        .ToDictionary(keyVal => keyVal.Key
                                                     ,keyVal => keyVal.Value!.Errors.Select(e => e.ErrorMessage));

                    //залоггируем ошбику валидации
                    logger.LogWarning("Vallidation Error:{0}, {1}", path, actionName);

                    var problemDetails = new ValidationProblemDetails(context.ModelState)
                    {
                        Title = "Validation Error occurred",
                        Status = StatusCodes.Status400BadRequest,
                        Instance = path
                    };
                    var result = new BadRequestObjectResult(problemDetails);
                    return result;

                };
            });


            // регистрация контекста
            string connectionString = builder.Configuration.GetConnectionString("Default");
            builder.Services.AddInfrastructureServices(connectionString);


            builder.Services.AddApplicationServices();

            //eoпр

       
       
            builder.Services.AddHostedService<BookingBackgroundService>();

       


            builder.Services.AddProblemDetails(); 



            builder.Services.AddEndpointsApiExplorer(); 
            builder.Services.AddSwaggerGen(options =>
            {
                // Путь к XML-файлу с документацией
                var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
                var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
                options.IncludeXmlComments(xmlPath);
            });




            var app = builder.Build();
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                db.Database.Migrate();
            }

            app.UseMiddleware<ExceptionHandlingMiddleware>();
            app.UseSwagger();
            app.UseSwaggerUI();
            app.UseHttpsRedirection();
            app.MapControllers();
            app.Run();
        }
    }
}
