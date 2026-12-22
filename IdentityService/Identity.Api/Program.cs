
using ApiAuth.Api.Middles;
using Common.Jwt;
using Domain.SharedKernel.Interfaces;
using FluentValidation;
using Identity.Api.ActionFilter;
using Identity.Api.Contracts.Dtos.Response;
using Identity.Api.Contracts.Mapping;
using Identity.Api.Controllers;
using Identity.Api.Helper;
using Identity.Api.MiddleWares;
using Identity.Infrastructure;
using Identity.Infrastructure.EventHandler;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OAuthService;
using Serilog;
using System.Reflection;
using System.Text.Json.Serialization;

namespace Identity.Api
{
    public partial class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);


            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowAll", policy =>
                {
                    policy.AllowAnyOrigin()
                          .AllowAnyHeader()
                          .AllowAnyMethod();
                });
            });

            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();
            builder.Services.AddJWTAuthentication(builder.Configuration);

            builder.Services.AddHttpContextAccessor();

            builder.Services.AddMediatR(cfg =>
            {
                //  cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly());


                cfg.RegisterServicesFromAssemblies(
                    typeof(LoginFailEventHandler).Assembly,  // Application
                    typeof(UserController).Assembly     // 如果有 Domain Event
                );
            });

            //  builder.Services.AddValidatorsFromAssemblyContaining<LoginRequestDtoValidator>();


            builder.Services.AddIdentityInfrastructure(builder.Configuration);
            builder.Services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());
            builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
            builder.Services.AddScoped<UnitOfWorkActionFilter>();
            builder.Services.AddScoped<LoginHelper>();
            builder.Services.AddAllMapper();
            builder.Services.AddControllers(options =>
            {
                options.Filters.AddService<UnitOfWorkActionFilter>();
            }).ConfigureApiBehaviorOptions(options =>
            {
                options.InvalidModelStateResponseFactory = context =>

                     new BadRequestObjectResult(ApiResponse<BaseResponse>.Fail("param error"));
            }).AddJsonOptions(options =>
            {
                //configure json options,long type bug
                options.JsonSerializerOptions.NumberHandling =
                    System.Text.Json.Serialization.JsonNumberHandling.WriteAsString
                    | System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString;
                // 忽略循环引用（防止对象环导致异常）
                options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
                //枚举类型
                //  options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
            });

            /*     Log.Logger = new LoggerConfiguration()
                         .MinimumLevel.Debug()
       .WriteTo.Console()
       .WriteTo.File("logs/app-.log", rollingInterval: RollingInterval.Day)
       .CreateLogger();*/


            //builder.Host.UseSerilog();
            builder.Host.UseSerilog((context, services, loggerConfig) =>
            {
                loggerConfig.ReadFrom.Configuration(context.Configuration);
            });

            var app = builder.Build();
            app.UseRouting();
            app.UseCors("AllowAll");
            app.UseMiddleware<CustomerExceptionMiddleware>();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
                app.Urls.Add($"http://*:5016");
            }

            app.UseAuthentication(); // need to confirm if needed
            app.UseAuthorization();
            /*   else
               {
                   var port = Environment.GetEnvironmentVariable("PORT") ?? "5000";
                   app.Urls.Add($"http://*:{port}");

               }*/

            app.UseMiddleware<CustomJwtAuthMiddleware>();
            app.MapGet("/", [AllowAnonymous] () => "Hello from DotnetCore!");
            //    app.UseHttpsRedirection();



            app.MapControllers();
            app.Run();
        }
    }
}
