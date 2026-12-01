using System.ComponentModel.DataAnnotations;
using University_Domain.Enums;

namespace University_Managment_System.Requests
{
    public sealed record MaterialFormRequest(
        [Required, MaxLength(200)] string Title,
        LectureMaterialType? MaterialType,
        [MaxLength(1000)] string? Url,
        IFormFile? File
    );
}
