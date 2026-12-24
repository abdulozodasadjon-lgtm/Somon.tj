using Application.Interfaces;
using Application.Services;
using Application.Validators;
using Domain.Interfaces;
using FluentValidation;
using Infrastructure.Data;
using Infrastructure.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Quartz;
using Serilog;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Domain.Entities;
using WebApi.Infrastructure;
using WebApi.Jobs;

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

builder.Services.AddSerilog((services, logger) => logger
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddValidatorsFromAssemblyContaining<ProductDtoValidator>();
builder.Services.AddControllers(options => options.Filters.Add<ValidationFilter>())
    // Product -> Category -> Products -> Product is a cycle once EF fixes up navigations.
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Paste the accessToken returned by /api/auth/login."
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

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
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<ICategoryService>(services => new CachedCategoryService(
    services.GetRequiredService<CategoryService>(),
    services.GetRequiredService<IDistributedCache>(),
    services.GetRequiredService<ILogger<CachedCategoryService>>()));
builder.Services.AddScoped<IFavoriteService, FavoriteService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<IUserService, UserService>();

// Redis when configured, otherwise an in-process cache so local runs need no extra services.
var redisConnection = builder.Configuration.GetConnectionString("Redis");
if (string.IsNullOrWhiteSpace(redisConnection))
{
    builder.Services.AddDistributedMemoryCache();
}
else
{
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration = redisConnection;
        options.InstanceName = "somontj:";
    });
}

var authPermitLimit = builder.Configuration.GetValue("RateLimiting:AuthPermitsPerMinute", 10);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = authPermitLimit,
            Window = TimeSpan.FromMinutes(1)
        }));
});

builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddOptions<ListingExpirationOptions>()
    .BindConfiguration(ListingExpirationOptions.SectionName)
    .Validate(options => options.LifetimeDays > 0, "ListingExpiration:LifetimeDays must be positive.")
    .ValidateOnStart();
var listingExpiration = builder.Configuration.GetSection(ListingExpirationOptions.SectionName)
    .Get<ListingExpirationOptions>() ?? new ListingExpirationOptions();
if (listingExpiration.Enabled)
{
    builder.Services.AddQuartz(quartz => quartz.ScheduleJob<ListingExpirationJob>(trigger => trigger
        .WithIdentity("listing-expiration")
        .WithCronSchedule(listingExpiration.Cron)));
    builder.Services.AddQuartzHostedService(options => options.WaitForJobsToComplete = true);
}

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

app.UseSerilogRequestLogging();
app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }))
   .WithName("Health")
   .AllowAnonymous();
app.MapHealthChecks("/health/ready").AllowAnonymous();

app.Run();
