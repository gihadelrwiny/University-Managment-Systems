using System.ComponentModel.DataAnnotations;
using University_Domain.Entities;

namespace University_Application.DTO
{

    public sealed record CreateCourseRequest(
        [Required, MaxLength(30)] string CourseCode,
        [Required, MaxLength(200)] string Name,
        [MaxLength(2000)] string? Description,
        [Range(1, int.MaxValue)] int DoctorId
    );

    public sealed record UpdateCourseRequest(
        [Required, MaxLength(200)] string Name,
        [MaxLength(2000)] string? Description,
        bool IsActive
    );

    public sealed record AssignStudentsRequest(
        [Required, MinLength(1)] List<int> StudentIds
    );

    public sealed record AssignDoctorRequest(
        [Range(1, int.MaxValue)] int DoctorId
    );

    public sealed record CourseResponse(
        int Id,
        string CourseCode,
        string Name,
        string? Description,
        int DoctorId,
        string DoctorName,
        bool IsActive,
        DateTime CreatedAt,
        int StudentsCount
    )
    {
        public static CourseResponse From(
            Course course,
            string doctorName,
            int studentsCount)
        {
            return new CourseResponse(
                course.Id,
                course.CourseCode,
                course.Name,
                course.Description,
                course.DoctorId,
                doctorName,
                course.IsActive,
                course.CreatedAt,
                studentsCount);
        }
    }

    public sealed record CourseStudentResponse(
        int StudentId,
        string StudentCode,
        string FullName,
        string Email,
        string Department,
        int AcademicYear,
        DateTime EnrolledAt
    )
    {
        public static CourseStudentResponse From(CourseEnrollment enrollment)
        {
            return new CourseStudentResponse(
                enrollment.StudentId,
                enrollment.Student.StudentCode,
                enrollment.Student.User.FullName,
                enrollment.Student.User.Email,
                enrollment.Student.Department,
                enrollment.Student.AcademicYear,
                enrollment.EnrolledAt);
        }
    }
}
