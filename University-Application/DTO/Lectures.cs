using System.ComponentModel.DataAnnotations;
using University_Domain.Entities;

namespace University_Application.DTO
{
    public sealed record CreateLectureRequest(
        [Required, MaxLength(200)] string Title,
        [MaxLength(2000)] string? Description,
        [Range(1, int.MaxValue)] int? OrderNumber,
        bool IsPublished = true
    );

    public sealed record UpdateLectureRequest(
        [Required, MaxLength(200)] string Title,
        [MaxLength(2000)] string? Description,
        [Range(1, int.MaxValue)] int OrderNumber,
        bool IsPublished
    );

    public sealed record LectureResponse(
        int Id,
        int CourseId,
        string Title,
        string? Description,
        int OrderNumber,
        bool IsPublished,
        DateTime CreatedAt,
        DateTime? UpdatedAt
    )
    {
        public static LectureResponse From(Lecture lecture)
        {
            return new LectureResponse(
                lecture.Id,
                lecture.CourseId,
                lecture.Title,
                lecture.Description,
                lecture.OrderNumber,
                lecture.IsPublished,
                lecture.CreatedAt,
                lecture.UpdatedAt);
        }
    }
}
