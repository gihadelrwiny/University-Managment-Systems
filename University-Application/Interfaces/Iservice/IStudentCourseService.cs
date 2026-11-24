using University_Application.DTO;
using University_Domain.Common;

namespace University_Application.Interfaces.Iservice
{
    public interface IStudentCourseService
    {
        Task<Result<IReadOnlyList<CourseResponse>>> GetMyCoursesAsync(
            int userId,
            CancellationToken ct);

        Task<Result<CourseResponse>> GetCourseAsync(
            int userId,
            int courseId,
            CancellationToken ct);
    }
}
