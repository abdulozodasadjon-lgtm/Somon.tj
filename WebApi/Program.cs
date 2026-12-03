using Application.Interfaces;
using Application.Services;
using Domain.Interfaces;
using Infrastructure.Data;
using Infrastructure.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Domain.Entities;

var builder = WebApplication.CreateBuilder(args);

var jwtIssuer = builder.Configuration["Authentication:Jwt:Issuer"]
    ?? throw new InvalidOperationException("Authentication:Jwt:Issuer is required.");
var jwtAudience = builder.Configuration["Authentication:Jwt:Audience"]
    ?? throw new InvalidOperationException("Authentication:Jwt:Audience is required.");
var jwtSecret = builder.Configuration["Authentication:Jwt:Secret"]
    ?? throw new InvalidOperationException("Authentication:Jwt:Secret is required.");
if (Encoding.UTF8.GetByteCount(jwtSecret) < 32)
{
    throw new InvalidOperationException("Authentication:Jwt:Secret must be at least 32 bytes.");
}

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = options.DefaultPolicy;
});

builder.Services.AddScoped<IProductRepo, ProductRepository>();
builder.Services.AddScoped<ICategoryRepo, CategoryRepository>();
builder.Services.AddScoped<IFavoriteRepo, FavoriteRepository>();
builder.Services.AddScoped<IReviewRepo, ReviewRepository>();
builder.Services.AddScoped<IUserRepo, UserRepository>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IFavoriteService, FavoriteService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<IUserService, UserService>();

builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await AppDbInitializer.InitializeAsync(db);

    var adminEmail = builder.Configuration["AdminBootstrap:Email"]?.Trim().ToLowerInvariant();
    var adminPassword = builder.Configuration["AdminBootstrap:Password"];
    if (string.IsNullOrEmpty(adminEmail) != string.IsNullOrEmpty(adminPassword))
    {
        throw new InvalidOperationException(
            "AdminBootstrap:Email and AdminBootstrap:Password must both be configured.");
    }

    if (!string.IsNullOrEmpty(adminPassword) && adminPassword.Length < 12)
    {
        throw new InvalidOperationException(
            "AdminBootstrap:Password must be at least 12 characters.");
    }

    if (!string.IsNullOrEmpty(adminEmail))
    {
        var existingAdmin = await db.Users.SingleOrDefaultAsync(user => user.Email == adminEmail);
        if (existingAdmin is null)
        {
            var admin = new User { Email = adminEmail, Role = "Admin" };
            admin.PasswordHash = scope.ServiceProvider
                .GetRequiredService<IPasswordHasher<User>>()
                .HashPassword(admin, adminPassword!);
            db.Users.Add(admin);
            await db.SaveChangesAsync();
        }
        else if (existingAdmin.Role != "Admin")
        {
            throw new InvalidOperationException(
                "The configured AdminBootstrap:Email belongs to a non-admin account.");
        }
    }
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }))
   .WithName("Health")
   .AllowAnonymous();

app.Run();
