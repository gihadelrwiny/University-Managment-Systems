using University_Domain.Entities;
using University_Domain.Enums;

namespace University_Application.DTO
{
    public sealed record SaveLectureMaterialRequest(
        string Title,
        LectureMaterialType? MaterialType,
        string? Url,
        FileUpload? File
    );

    public sealed record LectureMaterialResponse(
        int Id,
        int LectureId,
        string Title,
        string MaterialType,
        string? FileName,
        string? ContentType,
        string? Url,
        DateTime CreatedAt
    )
    {
        public static LectureMaterialResponse From(LectureMaterial material)
        {
            return new LectureMaterialResponse(
                material.Id,
                material.LectureId,
                material.Title,
                material.MaterialType.ToString(),
                material.FileName,
                material.ContentType,
                material.Url,
                material.CreatedAt);
        }
    }
}
