using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using AuctionApi.Endpoints;
using AuctionApi.Models;
using AuctionApi.Repositories;
using AuctionApi.Repositories.Interfaces;
using AuctionApi.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IAuctionRepository, AuctionRepository>();
builder.Services.AddScoped<IBidRepository, BidRepository>();
builder.Services.AddScoped<IAdminRepository, AdminRepository>();
builder.Services.AddScoped<AdminService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<AuctionService>();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<IPasswordHasher<Admin>, PasswordHasher<Admin>>();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = "AuctionApi.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    options.IdleTimeout = TimeSpan.FromMinutes(30);
});
builder.Services.AddProblemDetails();
// Enums skickas som text i JSON, t.ex. "status": "Ongoing" i stället för "status": 1.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
var app = builder.Build();
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = ex =>
    {
        if (ex is BadHttpRequestException badRequest)
        {
            return badRequest.StatusCode;
        }

        return 500;
    }
});
app.UseSession();
app.MapGet("/", () => Results.Ok(new { message = "Simple Auctions API" }));
app.MapGet("/health", () => Results.Ok());
app.MapUserEndpoints();
app.MapAdminEndpoints();
app.MapAuthEndpoints();
app.MapAuctionEndpoints();
app.MapBidEndpoints();
app.Run();
