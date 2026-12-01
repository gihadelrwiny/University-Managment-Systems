using University_Application.DTO;
using University_Domain.Common;

namespace University_Application.Interfaces.Iservice
{
    public interface ILectureMaterialService
    {
        Task<Result<IReadOnlyList<LectureMaterialResponse>>> GetMaterialsForDoctorAsync(
            int userId,
            int courseId,
            int lectureId,
            CancellationToken ct);

        Task<Result<LectureMaterialResponse>> AddMaterialAsync(
            int userId,
            int courseId,
            int lectureId,
            SaveLectureMaterialRequest request,
            CancellationToken ct);

        Task<Result<LectureMaterialResponse>> UpdateMaterialAsync(
            int userId,
            int courseId,
            int lectureId,
            int materialId,
            SaveLectureMaterialRequest request,
            CancellationToken ct);

        Task<Result<string>> DeleteMaterialAsync(
            int userId,
            int courseId,
            int lectureId,
            int materialId,
            CancellationToken ct);

        Task<Result<IReadOnlyList<LectureMaterialResponse>>> GetMaterialsForStudentAsync(
            int userId,
            int courseId,
            int lectureId,
            CancellationToken ct);

        Task<Result<FileDownload>> DownloadMaterialForStudentAsync(
            int userId,
            int courseId,
            int lectureId,
            int materialId,
            CancellationToken ct);
    }
}
