using University_Application.DTO;
using University_Domain.Common;

namespace University_Application.Interfaces.Iservice
{
    public interface IAdminCourseService
    {
        Task<Result<CourseResponse>> CreateCourseAsync(
            CreateCourseRequest request,
            CancellationToken ct);

        Task<Result<IReadOnlyList<CourseResponse>>> GetAllCoursesAsync(
            CancellationToken ct);

        Task<Result<IReadOnlyList<CourseStudentResponse>>> GetCourseStudentsAsync(
            int courseId,
            CancellationToken ct);

        Task<Result<string>> AssignStudentsAsync(
            int courseId,
            AssignStudentsRequest request,
            CancellationToken ct);

        Task<Result<string>> UnassignStudentAsync(
            int courseId,
            int studentId,
            CancellationToken ct);

        Task<Result<CourseResponse>> AssignDoctorAsync(
            int courseId,
            AssignDoctorRequest request,
            CancellationToken ct);

        Task<Result<string>> DeleteCourseAsync(
            int courseId,
            CancellationToken ct);
    }
}
