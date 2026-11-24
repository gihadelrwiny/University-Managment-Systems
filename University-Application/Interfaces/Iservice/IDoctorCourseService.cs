using University_Application.DTO;
using University_Domain.Common;

namespace University_Application.Interfaces.Iservice
{
    public interface IDoctorCourseService
    {
        Task<Result<IReadOnlyList<CourseResponse>>> GetMyCoursesAsync(
            int userId,
            CancellationToken ct);

        Task<Result<CourseResponse>> GetCourseAsync(
            int userId,
            int courseId,
            CancellationToken ct);

        Task<Result<CourseResponse>> UpdateCourseAsync(
            int userId,
            int courseId,
            UpdateCourseRequest request,
            CancellationToken ct);

        Task<Result<string>> DeleteCourseAsync(
            int userId,
            int courseId,
            CancellationToken ct);

        Task<Result<IReadOnlyList<CourseStudentResponse>>> GetCourseStudentsAsync(
            int userId,
            int courseId,
            CancellationToken ct);

        Task<Result<string>> UnassignStudentAsync(
            int userId,
            int courseId,
            int studentId,
            CancellationToken ct);
    }
}
