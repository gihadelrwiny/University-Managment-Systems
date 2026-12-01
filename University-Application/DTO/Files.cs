namespace University_Application.DTO
{
    public sealed record FileUpload(
        Stream Content,
        string FileName,
        string ContentType,
        long Length
    );

    public sealed record FileDownload(
        Stream Content,
        string FileName,
        string ContentType
    );
}
