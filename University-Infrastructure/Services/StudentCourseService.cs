using System.Linq.Expressions;
using University_Application.DTO;
using University_Application.Interfaces;
using University_Application.Interfaces.Iservice;
using University_Domain.Common;
using University_Domain.Entities;

namespace University_Infrastructure.Services
{
    public sealed class StudentCourseService(
        IUnitOfWork unitOfWork)
        : IStudentCourseService
    {
        private static readonly Expression<Func<CourseEnrollment, object>>[] CourseWithDoctor =
        {
            e => e.Course.Doctor.User
        };

        public async Task<Result<IReadOnlyList<CourseResponse>>> GetMyCoursesAsync(
            int userId,
            CancellationToken ct)
        {
            StudentProfile? student = await unitOfWork.GetStudentByUserIdAsync(
                userId, ct);

            if (student is null)
            {
                return Result<IReadOnlyList<CourseResponse>>.Failure(
                    "Student profile not found.");
            }

            var enrollments = (await unitOfWork.CourseEnrollments.FindAsync(
                e => e.StudentId == student.Id && e.Course.IsActive,
                includes: CourseWithDoctor,
                cancellationToken: ct)).ToList();

            var counts = await unitOfWork.Courses.GetStudentCountsAsync(
                enrollments.Select(e => e.CourseId), ct);

            List<CourseResponse> response = enrollments
                .OrderBy(e => e.Course.Name)
                .Select(e => CourseResponse.From(
                    e.Course,
                    e.Course.Doctor.User.FullName,
                    counts.GetValueOrDefault(e.CourseId)))
                .ToList();

            return Result<IReadOnlyList<CourseResponse>>.Success(response);
        }

        public async Task<Result<CourseResponse>> GetCourseAsync(
            int userId,
            int courseId,
            CancellationToken ct)
        {
            StudentProfile? student = await unitOfWork.GetStudentByUserIdAsync(
                userId, ct);

            if (student is null)
            {
                return Result<CourseResponse>.Failure(
                    "Student profile not found.");
            }

            var matches = await unitOfWork.CourseEnrollments.FindAsync(
                e => e.StudentId == student.Id
                     && e.CourseId == courseId
                     && e.Course.IsActive,
                includes: CourseWithDoctor,
                cancellationToken: ct);

            CourseEnrollment? enrollment = matches.SingleOrDefault();

            if (enrollment is null)
            {
                return Result<CourseResponse>.Failure(
                    "Course not found or not assigned to you.");
            }

            int studentsCount = await unitOfWork.Courses.GetStudentCountAsync(
                courseId, ct);

            return Result<CourseResponse>.Success(
                CourseResponse.From(
                    enrollment.Course,
                    enrollment.Course.Doctor.User.FullName,
                    studentsCount));
        }
    }
}
