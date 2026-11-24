using System.Linq.Expressions;
using University_Application.Interfaces;
using University_Domain.Entities;

namespace University_Infrastructure.Services
{
    internal static class ProfileLookupExtensions
    {
        public static async Task<DoctorProfile?> GetDoctorByUserIdAsync(
            this IUnitOfWork unitOfWork,
            int userId,
            CancellationToken ct)
        {
            var matches = await unitOfWork.DoctorProfiles.FindAsync(
                d => d.UserId == userId,
                includes: new Expression<Func<DoctorProfile, object>>[]
                {
                    d => d.User
                },
                cancellationToken: ct);

            return matches.SingleOrDefault();
        }

        public static async Task<StudentProfile?> GetStudentByUserIdAsync(
            this IUnitOfWork unitOfWork,
            int userId,
            CancellationToken ct)
        {
            var matches = await unitOfWork.StudentProfiles.FindAsync(
                s => s.UserId == userId,
                cancellationToken: ct);

            return matches.SingleOrDefault();
        }
    }
}
