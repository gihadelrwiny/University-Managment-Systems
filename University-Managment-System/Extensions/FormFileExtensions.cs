using University_Application.DTO;

namespace University_Managment_System.Extensions
{
    public static class FormFileExtensions
    {
        public static FileUpload ToFileUpload(this IFormFile file)
        {
            return new FileUpload(
                file.OpenReadStream(),
                file.FileName,
                file.ContentType,
                file.Length);
        }
    }
}
