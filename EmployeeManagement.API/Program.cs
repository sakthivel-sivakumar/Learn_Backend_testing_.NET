
using System.Text;

using EmployeeManagement.API.Data;
using EmployeeManagement.API.Services;
using EmployeeManagement.API.Validators;

using FluentValidation;
using FluentValidation.AspNetCore;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

using Microsoft.AspNetCore.Identity;
using EmployeeManagement.API.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();

// 1. Controllers
builder.Services.AddControllers();

// 2. FluentValidation
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<CreateEmployeeDtoValidator>();

// 3. Swagger
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "EmployeeManagement API",
        Version = "v1"
    });
});

// 4. Database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// 5. Dependency Injection
builder.Services.AddScoped<IEmployeeService, EmployeeService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

// 6. JWT Authentication
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("JWT Key is missing.");

var key = new SymmetricSecurityKey(
    Encoding.UTF8.GetBytes(jwtKey));

builder.Services.AddAuthentication(
    JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = key,

            ClockSkew = TimeSpan.Zero
        };
    });

// 7. Authorization
builder.Services.AddAuthorization();



// 8. Build application
var app = builder.Build();

app.UseExceptionHandler();



// 9. Database initialization
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    db.Database.EnsureCreated();

    var passwordHasher = scope.ServiceProvider
        .GetRequiredService<IPasswordHasher<User>>();

    var defaultUsers = new[]
    {
        new { Username = "admin", Password = "admin123", Role = "Admin" },
        new { Username = "user", Password = "user123", Role = "User" }
    };

    foreach (var item in defaultUsers)
    {
        var existingUser = db.Users
            .FirstOrDefault(u => u.Username == item.Username);

        if (existingUser == null)
        {
            var newUser = new User
            {
                Username = item.Username,
                Role = item.Role
            };

            newUser.PasswordHash = passwordHasher.HashPassword(
                newUser, item.Password);

            db.Users.Add(newUser);
        }
        else if (existingUser.PasswordHash == item.Password)
        {
            // Upgrade existing plain-text seeded password
            existingUser.PasswordHash = passwordHasher.HashPassword(
                existingUser, item.Password);
        }
    }

    db.SaveChanges();
}
// 10. Middleware pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// Required for WebApplicationFactory integration tests
public partial class Program { }
