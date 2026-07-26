using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PearlShop.Api.Application.Interfaces;
using PearlShop.Api.Application.Services;
using PearlShop.Api.Application.Services.Pricing;
using PearlShop.Api.Domain.Interfaces;
using PearlShop.Api.Infrastructure.Data;
using PearlShop.Api.Infrastructure.Repositories;
using PearlShop.Api.Infrastructure.Services;
using PearlShop.Api.Middleware;

var builder = WebApplication.CreateBuilder(args);

// --- DATABASE (SQLite for local dev; swap connection string for MSSQL in production) ---
builder.Services.AddDbContext<ShopDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")
        ?? "Data Source=pearlshop.db"));

// --- DEPENDENCY INJECTION (IoC Container) — see docs/03-patterns-and-solid.md ---
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IPricingStrategy, StandardPricingStrategy>();

// --- JWT AUTHENTICATION ---
var jwtKey = builder.Configuration["Jwt:Key"] ?? "PearlShop-Super-Secret-Key-For-Interview-Prep-2026!";
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "PearlShop",
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "PearlShopUsers",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization();

// --- CORS for React dev server ---
builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactDev", policy =>
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

// --- MIDDLEWARE PIPELINE (order matters!) ---
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("ReactDev");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Seed database on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
    await DbSeeder.SeedAsync(db);
}

app.Run();
