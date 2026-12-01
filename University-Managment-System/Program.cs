using CampusServices.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using University_Application.Interfaces.Iservice;
using University_Domain.Entities;
using University_Infrastructure.Options;
using University_Infrastructure.Services;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using University_Application.Interfaces;
using University_Infrastructure.Persistence.Repositories;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
    ));
builder.Services.Configure<JwtOptions>(
    builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.AddScoped<
    IPasswordHasher<ApplicationUser>,
    PasswordHasher<ApplicationUser>>();

// Add services to the container.
builder.Services.AddScoped<ITokenService, TokenService>();

builder.Services.AddScoped<IAuthService, AuthService>();

builder.Services.AddScoped<
    IAdminAccountService,
    AdminAccountService>();

builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// File storage (lecture materials and assignment submissions)
builder.Services.Configure<StorageOptions>(
    builder.Configuration.GetSection(StorageOptions.SectionName));
builder.Services.AddScoped<IFileStorageService, FileStorageService>();

// Courses and Lecturse management
builder.Services.AddScoped<IAdminCourseService, AdminCourseService>();
builder.Services.AddScoped<IDoctorCourseService, DoctorCourseService>();
builder.Services.AddScoped<IStudentCourseService, StudentCourseService>();
builder.Services.AddScoped<ILectureService, LectureService>();
builder.Services.AddScoped<ILectureMaterialService, LectureMaterialService>();

// Assignments
builder.Services.AddScoped<IDoctorAssignmentService, DoctorAssignmentService>();
builder.Services.AddScoped<IStudentAssignmentService, StudentAssignmentService>();

//  JWT authentication
var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()!;

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = jwt.Issuer,
        ValidateAudience = true,
        ValidAudience = jwt.Audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization();

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Admins cannot register, so the first admin is seeded from configuration.
try
{
    var adminSeed = app.Configuration
        .GetSection(AdminSeedOptions.SectionName)
        .Get<AdminSeedOptions>();

    if (adminSeed is not null)
    {
        using var scope = app.Services.CreateScope();

        await AdminSeeder.SeedAsync(
            scope.ServiceProvider.GetRequiredService<IUnitOfWork>(),
            scope.ServiceProvider.GetRequiredService<IPasswordHasher<ApplicationUser>>(),
            adminSeed);
    }
}
catch (Exception ex)
{
    app.Logger.LogWarning(ex, "Admin seeding was skipped. Make sure the database is migrated.");
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();
