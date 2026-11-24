using System.Linq.Expressions;
using University_Application.DTO;
using University_Application.Interfaces;
using University_Application.Interfaces.Iservice;
using University_Domain.Common;
using University_Domain.Entities;

namespace University_Infrastructure.Services
{
    public sealed class DoctorCourseService(
        IUnitOfWork unitOfWork)
        : IDoctorCourseService
    {
        private const string DoctorNotFoundMessage =
            "Doctor profile not found.";

        private const string CourseNotOwnedMessage =
            "Course not found or you do not teach it.";

        public async Task<Result<IReadOnlyList<CourseResponse>>> GetMyCoursesAsync(
            int userId,
            CancellationToken ct)
        {
            DoctorProfile? doctor = await unitOfWork.GetDoctorByUserIdAsync(
                userId, ct);

            if (doctor is null)
            {
                return Result<IReadOnlyList<CourseResponse>>.Failure(
                    DoctorNotFoundMessage);
            }

            var courses = (await unitOfWork.Courses.FindAsync(
                c => c.DoctorId == doctor.Id,
                cancellationToken: ct)).ToList();

            var counts = await unitOfWork.Courses.GetStudentCountsAsync(
                courses.Select(c => c.Id), ct);

            List<CourseResponse> response = courses
                .OrderBy(c => c.CourseCode)
                .Select(c => CourseResponse.From(
                    c,
                    doctor.User.FullName,
                    counts.GetValueOrDefault(c.Id)))
                .ToList();

            return Result<IReadOnlyList<CourseResponse>>.Success(response);
        }

        public async Task<Result<CourseResponse>> GetCourseAsync(
            int userId,
            int courseId,
            CancellationToken ct)
        {
            DoctorProfile? doctor = await unitOfWork.GetDoctorByUserIdAsync(
                userId, ct);

            if (doctor is null)
            {
                return Result<CourseResponse>.Failure(DoctorNotFoundMessage);
            }

            Course? course = await GetOwnedCourseAsync(doctor.Id, courseId, ct);

            if (course is null)
            {
                return Result<CourseResponse>.Failure(CourseNotOwnedMessage);
            }

            int studentsCount = await unitOfWork.Courses.GetStudentCountAsync(
                course.Id, ct);

            return Result<CourseResponse>.Success(
                CourseResponse.From(course, doctor.User.FullName, studentsCount));
        }

        public async Task<Result<CourseResponse>> UpdateCourseAsync(
            int userId,
            int courseId,
            UpdateCourseRequest request,
            CancellationToken ct)
        {
            DoctorProfile? doctor = await unitOfWork.GetDoctorByUserIdAsync(
                userId, ct);

            if (doctor is null)
            {
                return Result<CourseResponse>.Failure(DoctorNotFoundMessage);
            }

            Course? course = await GetOwnedCourseAsync(doctor.Id, courseId, ct);

            if (course is null)
            {
                return Result<CourseResponse>.Failure(CourseNotOwnedMessage);
            }

            course.Name = request.Name.Trim();
            course.Description = request.Description?.Trim();
            course.IsActive = request.IsActive;

            unitOfWork.Courses.Update(course);

            await unitOfWork.SaveChangesAsync(ct);

            int studentsCount = await unitOfWork.Courses.GetStudentCountAsync(
                course.Id, ct);

            return Result<CourseResponse>.Success(
                CourseResponse.From(course, doctor.User.FullName, studentsCount));
        }

        public async Task<Result<string>> DeleteCourseAsync(
            int userId,
            int courseId,
            CancellationToken ct)
        {
            DoctorProfile? doctor = await unitOfWork.GetDoctorByUserIdAsync(
                userId, ct);

            if (doctor is null)
            {
                return Result<string>.Failure(DoctorNotFoundMessage);
            }

            Course? course = await GetOwnedCourseAsync(doctor.Id, courseId, ct);

            if (course is null)
            {
                return Result<string>.Failure(CourseNotOwnedMessage);
            }

            bool hasRecords = await unitOfWork.Courses.HasAcademicRecordsAsync(
                course.Id, ct);

            if (hasRecords)
            {
                return Result<string>.Failure(
                    "This course has attendance sessions, assignments or quizzes " +
                    "and cannot be deleted. Deactivate it instead.");
            }

            unitOfWork.Courses.Delete(course);

            await unitOfWork.SaveChangesAsync(ct);

            return Result<string>.Success("Course deleted successfully.");
        }

        public async Task<Result<IReadOnlyList<CourseStudentResponse>>> GetCourseStudentsAsync(
            int userId,
            int courseId,
            CancellationToken ct)
        {
            DoctorProfile? doctor = await unitOfWork.GetDoctorByUserIdAsync(
                userId, ct);

            if (doctor is null)
            {
                return Result<IReadOnlyList<CourseStudentResponse>>.Failure(
                    DoctorNotFoundMessage);
            }

            Course? course = await GetOwnedCourseAsync(doctor.Id, courseId, ct);

            if (course is null)
            {
                return Result<IReadOnlyList<CourseStudentResponse>>.Failure(
                    CourseNotOwnedMessage);
            }

            var enrollments = await unitOfWork.CourseEnrollments.FindAsync(
                e => e.CourseId == course.Id,
                includes: new Expression<Func<CourseEnrollment, object>>[]
                {
                    e => e.Student.User
                },
                cancellationToken: ct);

            List<CourseStudentResponse> response = enrollments
                .OrderBy(e => e.Student.User.FullName)
                .Select(CourseStudentResponse.From)
                .ToList();

            return Result<IReadOnlyList<CourseStudentResponse>>.Success(response);
        }

        public async Task<Result<string>> UnassignStudentAsync(
            int userId,
            int courseId,
            int studentId,
            CancellationToken ct)
        {
            DoctorProfile? doctor = await unitOfWork.GetDoctorByUserIdAsync(
                userId, ct);

            if (doctor is null)
            {
                return Result<string>.Failure(DoctorNotFoundMessage);
            }

            Course? course = await GetOwnedCourseAsync(doctor.Id, courseId, ct);

            if (course is null)
            {
                return Result<string>.Failure(CourseNotOwnedMessage);
            }

            var matches = await unitOfWork.CourseEnrollments.FindAsync(
                e => e.CourseId == course.Id && e.StudentId == studentId,
                cancellationToken: ct);

            CourseEnrollment? enrollment = matches.SingleOrDefault();

            if (enrollment is null)
            {
                return Result<string>.Failure(
                    "This student is not assigned to the course.");
            }

            unitOfWork.CourseEnrollments.Delete(enrollment);

            await unitOfWork.SaveChangesAsync(ct);

            return Result<string>.Success("Student removed from the course.");
        }

        private async Task<Course?> GetOwnedCourseAsync(
            int doctorId,
            int courseId,
            CancellationToken ct)
        {
            Course? course = await unitOfWork.Courses.GetByIdAsync(
                courseId, cancellationToken: ct);

            return course is not null && course.DoctorId == doctorId
                ? course
                : null;
        }
    }
}
