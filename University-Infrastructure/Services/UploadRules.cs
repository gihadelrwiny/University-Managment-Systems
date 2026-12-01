using System.Text;
using University_Application.DTO;

namespace University_Infrastructure.Services
{
    internal static class UploadRules
    {
        public const long MaxMaterialBytes = 25 * 1024 * 1024;

        public const long MaxAssignmentBytes = 10 * 1024 * 1024;

        private static readonly HashSet<string> MaterialExtensions =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ".pdf", ".doc", ".docx", ".ppt", ".pptx", ".xls", ".xlsx",
                ".txt", ".zip", ".rar", ".png", ".jpg", ".jpeg", ".mp4"
            };

        public static bool IsAllowedMaterial(FileUpload file)
        {
            return file.Length > 0
                && file.Length <= MaxMaterialBytes
                && MaterialExtensions.Contains(Path.GetExtension(file.FileName));
        }

        public const int MaxUrlLength = 1000;

        public static bool TryNormalizeUrl(string? url, out string normalized)
        {
            normalized = string.Empty;

            if (string.IsNullOrWhiteSpace(url))
            {
                return false;
            }

            string trimmed = url.Trim();

            if (trimmed.Length > MaxUrlLength
                || !Uri.TryCreate(trimmed, UriKind.Absolute, out Uri? uri)
                || (uri.Scheme != Uri.UriSchemeHttp
                    && uri.Scheme != Uri.UriSchemeHttps))
            {
                return false;
            }

            normalized = trimmed;

            return true;
        }

        public static async Task<bool> IsValidPdfAsync(
            FileUpload file,
            CancellationToken ct)
        {
            if (file.Length <= 0 || file.Length > MaxAssignmentBytes)
            {
                return false;
            }

            if (!string.Equals(
                    Path.GetExtension(file.FileName),
                    ".pdf",
                    StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (!file.Content.CanSeek)
            {
                return false;
            }

            byte[] header = new byte[5];

            int read = await file.Content.ReadAsync(header.AsMemory(0, 5), ct);

            file.Content.Position = 0;

            return read == 5 && Encoding.ASCII.GetString(header) == "%PDF-";
        }

        public static string SafeFileName(string fileName)
        {
            string name = Path.GetFileName(fileName);

            return name.Length > 255 ? name[^255..] : name;
        }

        public static string NormalizeContentType(string? contentType)
        {
            return string.IsNullOrWhiteSpace(contentType)
                ? "application/octet-stream"
                : contentType.Trim();
        }
    }
}
