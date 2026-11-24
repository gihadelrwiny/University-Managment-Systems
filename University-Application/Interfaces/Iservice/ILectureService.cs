using University_Application.DTO;
using University_Domain.Common;

namespace University_Application.Interfaces.Iservice
{
    public interface ILectureService
    {
        Task<Result<IReadOnlyList<LectureResponse>>> GetCourseLecturesForDoctorAsync(
            int userId,
            int courseId,
            CancellationToken ct);

        Task<Result<LectureResponse>> AddLectureAsync(
            int userId,
            int courseId,
            CreateLectureRequest request,
            CancellationToken ct);

        Task<Result<LectureResponse>> UpdateLectureAsync(
            int userId,
            int courseId,
            int lectureId,
            UpdateLectureRequest request,
            CancellationToken ct);

        Task<Result<string>> DeleteLectureAsync(
            int userId,
            int courseId,
            int lectureId,
            CancellationToken ct);

        Task<Result<IReadOnlyList<LectureResponse>>> GetCourseLecturesForStudentAsync(
            int userId,
            int courseId,
            CancellationToken ct);
    }
}
