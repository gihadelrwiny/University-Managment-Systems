using University_Domain.Entities;

namespace University_Application.DTO
{
    public sealed record StudentAccountResponse(
        int StudentId,
        int UserId,
        string StudentCode,
        string FullName,
        string Email,
        string Department,
        int AcademicYear,
        bool IsActive,
        DateTime CreatedAt
    )
    {
        public static StudentAccountResponse From(StudentProfile student)
        {
            return new StudentAccountResponse(
                student.Id,
                student.UserId,
                student.StudentCode,
                student.User.FullName,
                student.User.Email,
                student.Department,
                student.AcademicYear,
                student.User.IsActive,
                student.User.CreatedAt);
        }
    }

    public sealed record DoctorAccountResponse(
        int DoctorId,
        int UserId,
        string EmployeeCode,
        string FullName,
        string Email,
        string Department,
        string AcademicTitle,
        bool IsActive,
        DateTime CreatedAt
    )
    {
        public static DoctorAccountResponse From(DoctorProfile doctor)
        {
            return new DoctorAccountResponse(
                doctor.Id,
                doctor.UserId,
                doctor.EmployeeCode,
                doctor.User.FullName,
                doctor.User.Email,
                doctor.Department,
                doctor.AcademicTitle,
                doctor.User.IsActive,
                doctor.User.CreatedAt);
        }
    }
}
