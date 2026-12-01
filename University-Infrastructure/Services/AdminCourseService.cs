using System.Linq.Expressions;
using University_Application.DTO;
using University_Application.Interfaces;
using University_Application.Interfaces.Iservice;
using University_Domain.Common;
using University_Domain.Entities;

namespace University_Infrastructure.Services
{
    public sealed class AdminCourseService(
        IUnitOfWork unitOfWork,
        IFileStorageService fileStorage)
        : IAdminCourseService
    {
        public async Task<Result<CourseResponse>> CreateCourseAsync(
            CreateCourseRequest request,
            CancellationToken ct)
        {
            string code = request.CourseCode.Trim();

            bool codeExists = await unitOfWork.Courses.ExistsAsync(
                c => c.CourseCode == code, ct);

            if (codeExists)
            {
                return Result<CourseResponse>.Failure(
                    "Course code already exists.");
            }

            DoctorProfile? doctor = await unitOfWork.DoctorProfiles.GetByIdAsync(
                request.DoctorId,
                includes: new Expression<Func<DoctorProfile, object>>[]
                {
                    d => d.User
                },
                cancellationToken: ct);

            if (doctor is null)
            {
                return Result<CourseResponse>.Failure("Doctor not found.");
            }

            var course = new Course
            {
                CourseCode = code,
                Name = request.Name.Trim(),
                Description = request.Description?.Trim(),
                DoctorId = doctor.Id,
                IsActive = true
            };

            await unitOfWork.Courses.AddAsync(course, ct);

            await unitOfWork.SaveChangesAsync(ct);

            return Result<CourseResponse>.Success(
                CourseResponse.From(course, doctor.User.FullName, 0));
        }

        public async Task<Result<IReadOnlyList<CourseResponse>>> GetAllCoursesAsync(
            CancellationToken ct)
        {
            var courses = (await unitOfWork.Courses.GetAllAsync(
                includes: new Expression<Func<Course, object>>[]
                {
                    c => c.Doctor.User
                },
                cancellationToken: ct)).ToList();

            var counts = await unitOfWork.Courses.GetStudentCountsAsync(
                courses.Select(c => c.Id), ct);

            List<CourseResponse> response = courses
                .OrderBy(c => c.CourseCode)
                .Select(c => CourseResponse.From(
                    c,
                    c.Doctor.User.FullName,
                    counts.GetValueOrDefault(c.Id)))
                .ToList();

            return Result<IReadOnlyList<CourseResponse>>.Success(response);
        }

        public async Task<Result<IReadOnlyList<CourseStudentResponse>>> GetCourseStudentsAsync(
            int courseId,
            CancellationToken ct)
        {
            bool courseExists = await unitOfWork.Courses.ExistsAsync(
                c => c.Id == courseId, ct);

            if (!courseExists)
            {
                return Result<IReadOnlyList<CourseStudentResponse>>.Failure(
                    "Course not found.");
            }

            var enrollments = await unitOfWork.CourseEnrollments.FindAsync(
                e => e.CourseId == courseId,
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

        public async Task<Result<string>> AssignStudentsAsync(
            int courseId,
            AssignStudentsRequest request,
            CancellationToken ct)
        {
            bool courseExists = await unitOfWork.Courses.ExistsAsync(
                c => c.Id == courseId, ct);

            if (!courseExists)
            {
                return Result<string>.Failure("Course not found.");
            }

            List<int> studentIds = request.StudentIds.Distinct().ToList();

            var students = await unitOfWork.StudentProfiles.FindAsync(
                s => studentIds.Contains(s.Id),
                cancellationToken: ct);

            List<int> missingIds = studentIds
                .Except(students.Select(s => s.Id))
                .ToList();

            if (missingIds.Count > 0)
            {
                return Result<string>.Failure(
                    $"Students not found: {string.Join(", ", missingIds)}.");
            }

            var existing = await unitOfWork.CourseEnrollments.FindAsync(
                e => e.CourseId == courseId && studentIds.Contains(e.StudentId),
                cancellationToken: ct);

            HashSet<int> alreadyAssigned = existing
                .Select(e => e.StudentId)
                .ToHashSet();

            List<int> toAssign = studentIds
                .Where(id => !alreadyAssigned.Contains(id))
                .ToList();

            foreach (int studentId in toAssign)
            {
                await unitOfWork.CourseEnrollments.AddAsync(
                    new CourseEnrollment
                    {
                        CourseId = courseId,
                        StudentId = studentId
                    },
                    ct);
            }

            await unitOfWork.SaveChangesAsync(ct);

            return Result<string>.Success(
                $"{toAssign.Count} student(s) assigned, " +
                $"{alreadyAssigned.Count} already assigned.");
        }

        public async Task<Result<string>> UnassignStudentAsync(
            int courseId,
            int studentId,
            CancellationToken ct)
        {
            var matches = await unitOfWork.CourseEnrollments.FindAsync(
                e => e.CourseId == courseId && e.StudentId == studentId,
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

        public async Task<Result<CourseResponse>> AssignDoctorAsync(
            int courseId,
            AssignDoctorRequest request,
            CancellationToken ct)
        {
            Course? course = await unitOfWork.Courses.GetByIdAsync(
                courseId, cancellationToken: ct);

            if (course is null)
            {
                return Result<CourseResponse>.Failure("Course not found.");
            }

            DoctorProfile? doctor = await unitOfWork.DoctorProfiles.GetByIdAsync(
                request.DoctorId,
                includes: new Expression<Func<DoctorProfile, object>>[]
                {
                    d => d.User
                },
                cancellationToken: ct);

            if (doctor is null)
            {
                return Result<CourseResponse>.Failure("Doctor not found.");
            }

            course.DoctorId = doctor.Id;

            unitOfWork.Courses.Update(course);

            await unitOfWork.SaveChangesAsync(ct);

            int studentsCount = await unitOfWork.Courses.GetStudentCountAsync(
                course.Id, ct);

            return Result<CourseResponse>.Success(
                CourseResponse.From(course, doctor.User.FullName, studentsCount));
        }

        public async Task<Result<string>> DeleteCourseAsync(
            int courseId,
            CancellationToken ct)
        {
            Course? course = await unitOfWork.Courses.GetByIdAsync(
                courseId, cancellationToken: ct);

            if (course is null)
            {
                return Result<string>.Failure("Course not found.");
            }

            bool hasRecords = await unitOfWork.Courses.HasAcademicRecordsAsync(
                course.Id, ct);

            if (hasRecords)
            {
                return Result<string>.Failure(
                    "This course has attendance sessions, assignments or quizzes " +
                    "and cannot be deleted. Ask the doctor to deactivate it instead.");
            }

            var materials = await unitOfWork.LectureMaterials.FindAsync(
                m => m.Lecture.CourseId == course.Id,
                cancellationToken: ct);

            List<string> filePaths = materials
                .Where(m => m.FilePath != null)
                .Select(m => m.FilePath!)
                .ToList();

            unitOfWork.Courses.Delete(course);

            await unitOfWork.SaveChangesAsync(ct);

            foreach (string filePath in filePaths)
            {
                fileStorage.Delete(filePath);
            }

            return Result<string>.Success("Course deleted successfully.");
        }
    }
}
