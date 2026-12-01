using Microsoft.AspNetCore.Identity;
using University_Application.Interfaces;
using University_Domain.Entities;
using University_Domain.Enums;
using University_Infrastructure.Options;

namespace University_Infrastructure.Services
{
    public static class AdminSeeder
    {
        public static async Task SeedAsync(
            IUnitOfWork unitOfWork,
            IPasswordHasher<ApplicationUser> passwordHasher,
            AdminSeedOptions options,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(options.Email)
                || string.IsNullOrWhiteSpace(options.Password))
            {
                return;
            }

            bool adminExists = await unitOfWork.Users.ExistsAsync(
                u => u.Role == UserRole.Admin, ct);

            if (adminExists)
            {
                return;
            }

            string email = options.Email.Trim().ToLowerInvariant();

            bool emailExists = await unitOfWork.Users.ExistsAsync(
                u => u.Email == email, ct);

            if (emailExists)
            {
                return;
            }

            var admin = new ApplicationUser
            {
                FullName = options.FullName.Trim(),
                Email = email,
                Role = UserRole.Admin,
                IsActive = true
            };

            admin.PasswordHash = passwordHasher.HashPassword(
                admin, options.Password);

            await unitOfWork.Users.AddAsync(admin, ct);

            await unitOfWork.SaveChangesAsync(ct);
        }
    }
}
