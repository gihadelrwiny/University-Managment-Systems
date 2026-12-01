using University_Application.DTO;

namespace University_Application.Interfaces.Iservice
{
    public interface IFileStorageService
    {
        Task<string> SaveAsync(
            FileUpload file,
            string folder,
            CancellationToken ct);

        Stream? OpenRead(string relativePath);

        void Delete(string relativePath);
    }
}
