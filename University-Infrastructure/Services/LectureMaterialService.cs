using University_Application.DTO;
using University_Application.Interfaces;
using University_Application.Interfaces.Iservice;
using University_Domain.Common;
using University_Domain.Entities;
using University_Domain.Enums;

namespace University_Infrastructure.Services
{
    public sealed class LectureMaterialService(
        IUnitOfWork unitOfWork,
        IFileStorageService fileStorage)
        : ILectureMaterialService
    {
        private const string DoctorNotFoundMessage =
            "Doctor profile not found.";

        private const string CourseNotOwnedMessage =
            "Course not found or you do not teach it.";

        private const string LectureNotFoundMessage =
            "Lecture not found.";

        private const string MaterialNotFoundMessage =
            "Material not found.";

        private const string InvalidTypeMessage =
            "Invalid material type. Use File, VideoLink or ExternalLink.";

        private const string InvalidUrlMessage =
            "A valid http or https URL (max 1000 characters) is required.";

        private const string FileRequiredMessage =
            "A file is required.";

        private const string FileNotAllowedForLinkMessage =
            "A file cannot be attached to a link material.";

        private const string UrlNotAllowedForFileMessage =
            "A URL cannot be set on a file material.";

        private const string InvalidFileMessage =
            "Invalid file. Allowed types: pdf, doc, docx, ppt, pptx, xls, xlsx, " +
            "txt, zip, rar, png, jpg, jpeg, mp4 (max 25 MB).";

        public async Task<Result<IReadOnlyList<LectureMaterialResponse>>> GetMaterialsForDoctorAsync(
            int userId,
            int courseId,
            int lectureId,
            CancellationToken ct)
        {
            Result<Lecture> lecture = await GetDoctorLectureAsync(
                userId, courseId, lectureId, ct);

            if (!lecture.IsSuccess)
            {
                return Result<IReadOnlyList<LectureMaterialResponse>>.Failure(
                    lecture.Error!);
            }

            var materials = await unitOfWork.LectureMaterials.FindAsync(
                m => m.LectureId == lectureId,
                cancellationToken: ct);

            return Result<IReadOnlyList<LectureMaterialResponse>>.Success(
                ToOrderedResponse(materials));
        }

        public async Task<Result<LectureMaterialResponse>> AddMaterialAsync(
            int userId,
            int courseId,
            int lectureId,
            SaveLectureMaterialRequest request,
            CancellationToken ct)
        {
            Result<Lecture> lecture = await GetDoctorLectureAsync(
                userId, courseId, lectureId, ct);

            if (!lecture.IsSuccess)
            {
                return Result<LectureMaterialResponse>.Failure(lecture.Error!);
            }

            LectureMaterialType type =
                request.MaterialType ?? LectureMaterialType.File;

            if (!Enum.IsDefined(type))
            {
                return Result<LectureMaterialResponse>.Failure(
                    InvalidTypeMessage);
            }

            var material = new LectureMaterial
            {
                LectureId = lectureId,
                Title = request.Title.Trim(),
                MaterialType = type
            };

            string? newFilePath = null;

            if (type == LectureMaterialType.File)
            {
                if (!string.IsNullOrWhiteSpace(request.Url))
                {
                    return Result<LectureMaterialResponse>.Failure(
                        UrlNotAllowedForFileMessage);
                }

                if (request.File is null)
                {
                    return Result<LectureMaterialResponse>.Failure(
                        FileRequiredMessage);
                }

                if (!UploadRules.IsAllowedMaterial(request.File))
                {
                    return Result<LectureMaterialResponse>.Failure(
                        InvalidFileMessage);
                }

                newFilePath = await fileStorage.SaveAsync(
                    request.File, $"lectures/{lectureId}", ct);

                material.FileName = UploadRules.SafeFileName(request.File.FileName);
                material.FilePath = newFilePath;
                material.ContentType = UploadRules.NormalizeContentType(
                    request.File.ContentType);
            }
            else
            {
                if (request.File is not null)
                {
                    return Result<LectureMaterialResponse>.Failure(
                        FileNotAllowedForLinkMessage);
                }

                if (!UploadRules.TryNormalizeUrl(request.Url, out string url))
                {
                    return Result<LectureMaterialResponse>.Failure(
                        InvalidUrlMessage);
                }

                material.Url = url;
            }

            try
            {
                await unitOfWork.LectureMaterials.AddAsync(material, ct);

                await unitOfWork.SaveChangesAsync(ct);
            }
            catch
            {
                if (newFilePath is not null)
                {
                    fileStorage.Delete(newFilePath);
                }

                throw;
            }

            return Result<LectureMaterialResponse>.Success(
                LectureMaterialResponse.From(material));
        }

        public async Task<Result<LectureMaterialResponse>> UpdateMaterialAsync(
            int userId,
            int courseId,
            int lectureId,
            int materialId,
            SaveLectureMaterialRequest request,
            CancellationToken ct)
        {
            Result<Lecture> lecture = await GetDoctorLectureAsync(
                userId, courseId, lectureId, ct);

            if (!lecture.IsSuccess)
            {
                return Result<LectureMaterialResponse>.Failure(lecture.Error!);
            }

            LectureMaterial? material = await unitOfWork.LectureMaterials.GetByIdAsync(
                materialId, cancellationToken: ct);

            if (material is null || material.LectureId != lectureId)
            {
                return Result<LectureMaterialResponse>.Failure(
                    MaterialNotFoundMessage);
            }

            // No type given: a new file means File, otherwise keep what it is now.
            LectureMaterialType type = request.MaterialType
                ?? (request.File is not null
                    ? LectureMaterialType.File
                    : material.MaterialType);

            if (!Enum.IsDefined(type))
            {
                return Result<LectureMaterialResponse>.Failure(
                    InvalidTypeMessage);
            }

            string? oldFilePath = material.FilePath;
            string? newFilePath = null;
            bool removeOldFile = false;

            if (type == LectureMaterialType.File)
            {
                if (!string.IsNullOrWhiteSpace(request.Url))
                {
                    return Result<LectureMaterialResponse>.Failure(
                        UrlNotAllowedForFileMessage);
                }

                if (request.File is not null)
                {
                    if (!UploadRules.IsAllowedMaterial(request.File))
                    {
                        return Result<LectureMaterialResponse>.Failure(
                            InvalidFileMessage);
                    }

                    newFilePath = await fileStorage.SaveAsync(
                        request.File, $"lectures/{lectureId}", ct);

                    material.MaterialType = LectureMaterialType.File;
                    material.FileName = UploadRules.SafeFileName(
                        request.File.FileName);
                    material.FilePath = newFilePath;
                    material.ContentType = UploadRules.NormalizeContentType(
                        request.File.ContentType);
                    material.Url = null;

                    removeOldFile = oldFilePath is not null;
                }
                else if (material.MaterialType != LectureMaterialType.File)
                {
                    // Switching a link into a file needs an actual file.
                    return Result<LectureMaterialResponse>.Failure(
                        FileRequiredMessage);
                }
                // else: same file material, only the title changes.
            }
            else
            {
                if (request.File is not null)
                {
                    return Result<LectureMaterialResponse>.Failure(
                        FileNotAllowedForLinkMessage);
                }

                // No URL sent: keep the current one if this is already a link.
                string? candidateUrl = string.IsNullOrWhiteSpace(request.Url)
                    && material.MaterialType != LectureMaterialType.File
                        ? material.Url
                        : request.Url;

                if (!UploadRules.TryNormalizeUrl(candidateUrl, out string url))
                {
                    return Result<LectureMaterialResponse>.Failure(
                        InvalidUrlMessage);
                }

                material.MaterialType = type;
                material.Url = url;
                material.FileName = null;
                material.FilePath = null;
                material.ContentType = null;

                removeOldFile = oldFilePath is not null;
            }

            material.Title = request.Title.Trim();

            unitOfWork.LectureMaterials.Update(material);

            try
            {
                await unitOfWork.SaveChangesAsync(ct);
            }
            catch
            {
                if (newFilePath is not null)
                {
                    fileStorage.Delete(newFilePath);
                }

                throw;
            }

            if (removeOldFile)
            {
                fileStorage.Delete(oldFilePath!);
            }

            return Result<LectureMaterialResponse>.Success(
                LectureMaterialResponse.From(material));
        }

        public async Task<Result<string>> DeleteMaterialAsync(
            int userId,
            int courseId,
            int lectureId,
            int materialId,
            CancellationToken ct)
        {
            Result<Lecture> lecture = await GetDoctorLectureAsync(
                userId, courseId, lectureId, ct);

            if (!lecture.IsSuccess)
            {
                return Result<string>.Failure(lecture.Error!);
            }

            LectureMaterial? material = await unitOfWork.LectureMaterials.GetByIdAsync(
                materialId, cancellationToken: ct);

            if (material is null || material.LectureId != lectureId)
            {
                return Result<string>.Failure(MaterialNotFoundMessage);
            }

            string? filePath = material.FilePath;

            unitOfWork.LectureMaterials.Delete(material);

            await unitOfWork.SaveChangesAsync(ct);

            if (filePath is not null)
            {
                fileStorage.Delete(filePath);
            }

            return Result<string>.Success("Material deleted successfully.");
        }

        public async Task<Result<IReadOnlyList<LectureMaterialResponse>>> GetMaterialsForStudentAsync(
            int userId,
            int courseId,
            int lectureId,
            CancellationToken ct)
        {
            Result<Lecture> lecture = await GetStudentLectureAsync(
                userId, courseId, lectureId, ct);

            if (!lecture.IsSuccess)
            {
                return Result<IReadOnlyList<LectureMaterialResponse>>.Failure(
                    lecture.Error!);
            }

            var materials = await unitOfWork.LectureMaterials.FindAsync(
                m => m.LectureId == lectureId,
                cancellationToken: ct);

            return Result<IReadOnlyList<LectureMaterialResponse>>.Success(
                ToOrderedResponse(materials));
        }

        public async Task<Result<FileDownload>> DownloadMaterialForStudentAsync(
            int userId,
            int courseId,
            int lectureId,
            int materialId,
            CancellationToken ct)
        {
            Result<Lecture> lecture = await GetStudentLectureAsync(
                userId, courseId, lectureId, ct);

            if (!lecture.IsSuccess)
            {
                return Result<FileDownload>.Failure(lecture.Error!);
            }

            LectureMaterial? material = await unitOfWork.LectureMaterials.GetByIdAsync(
                materialId, cancellationToken: ct);

            if (material is null || material.LectureId != lectureId)
            {
                return Result<FileDownload>.Failure(MaterialNotFoundMessage);
            }

            if (material.MaterialType != LectureMaterialType.File
                || material.FilePath is null)
            {
                return Result<FileDownload>.Failure(
                    "This material is a link, not a file. Open its URL instead.");
            }

            Stream? stream = fileStorage.OpenRead(material.FilePath);

            if (stream is null)
            {
                return Result<FileDownload>.Failure(
                    "The file could not be found on the server.");
            }

            return Result<FileDownload>.Success(
                new FileDownload(
                    stream,
                    material.FileName ?? "material",
                    material.ContentType ?? "application/octet-stream"));
        }

        private async Task<Result<Lecture>> GetDoctorLectureAsync(
            int userId,
            int courseId,
            int lectureId,
            CancellationToken ct)
        {
            DoctorProfile? doctor = await unitOfWork.GetDoctorByUserIdAsync(
                userId, ct);

            if (doctor is null)
            {
                return Result<Lecture>.Failure(DoctorNotFoundMessage);
            }

            bool teachesCourse = await unitOfWork.Courses.ExistsAsync(
                c => c.Id == courseId && c.DoctorId == doctor.Id, ct);

            if (!teachesCourse)
            {
                return Result<Lecture>.Failure(CourseNotOwnedMessage);
            }

            Lecture? lecture = await unitOfWork.Lectures.GetByIdAsync(
                lectureId, cancellationToken: ct);

            if (lecture is null || lecture.CourseId != courseId)
            {
                return Result<Lecture>.Failure(LectureNotFoundMessage);
            }

            return Result<Lecture>.Success(lecture);
        }

        private async Task<Result<Lecture>> GetStudentLectureAsync(
            int userId,
            int courseId,
            int lectureId,
            CancellationToken ct)
        {
            StudentProfile? student = await unitOfWork.GetStudentByUserIdAsync(
                userId, ct);

            if (student is null)
            {
                return Result<Lecture>.Failure("Student profile not found.");
            }

            bool isAssigned = await unitOfWork.CourseEnrollments.ExistsAsync(
                e => e.StudentId == student.Id
                     && e.CourseId == courseId
                     && e.Course.IsActive,
                ct);

            if (!isAssigned)
            {
                return Result<Lecture>.Failure(
                    "Course not found or not assigned to you.");
            }

            Lecture? lecture = await unitOfWork.Lectures.GetByIdAsync(
                lectureId, cancellationToken: ct);

            if (lecture is null
                || lecture.CourseId != courseId
                || !lecture.IsPublished)
            {
                return Result<Lecture>.Failure(LectureNotFoundMessage);
            }

            return Result<Lecture>.Success(lecture);
        }

        private static List<LectureMaterialResponse> ToOrderedResponse(
            IEnumerable<LectureMaterial> materials)
        {
            return materials
                .OrderBy(m => m.CreatedAt)
                .ThenBy(m => m.Id)
                .Select(LectureMaterialResponse.From)
                .ToList();
        }
    }
}
