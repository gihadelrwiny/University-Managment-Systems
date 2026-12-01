using University_Application.DTO;
using University_Application.Interfaces;
using University_Application.Interfaces.Iservice;
using University_Domain.Common;
using University_Domain.Entities;

namespace University_Infrastructure.Services
{
    public sealed class LectureService(
        IUnitOfWork unitOfWork,
        IFileStorageService fileStorage)
        : ILectureService
    {
        private const string DoctorNotFoundMessage =
            "Doctor profile not found.";

        private const string CourseNotOwnedMessage =
            "Course not found or you do not teach it.";

        private const string LectureNotFoundMessage =
            "Lecture not found.";

        public async Task<Result<IReadOnlyList<LectureResponse>>> GetCourseLecturesForDoctorAsync(
            int userId,
            int courseId,
            CancellationToken ct)
        {
            DoctorProfile? doctor = await unitOfWork.GetDoctorByUserIdAsync(
                userId, ct);

            if (doctor is null)
            {
                return Result<IReadOnlyList<LectureResponse>>.Failure(
                    DoctorNotFoundMessage);
            }

            if (!await DoctorTeachesCourseAsync(doctor.Id, courseId, ct))
            {
                return Result<IReadOnlyList<LectureResponse>>.Failure(
                    CourseNotOwnedMessage);
            }

            var lectures = await unitOfWork.Lectures.FindAsync(
                l => l.CourseId == courseId,
                cancellationToken: ct);

            return Result<IReadOnlyList<LectureResponse>>.Success(
                ToOrderedResponse(lectures));
        }

        public async Task<Result<LectureResponse>> AddLectureAsync(
            int userId,
            int courseId,
            CreateLectureRequest request,
            CancellationToken ct)
        {
            DoctorProfile? doctor = await unitOfWork.GetDoctorByUserIdAsync(
                userId, ct);

            if (doctor is null)
            {
                return Result<LectureResponse>.Failure(DoctorNotFoundMessage);
            }

            if (!await DoctorTeachesCourseAsync(doctor.Id, courseId, ct))
            {
                return Result<LectureResponse>.Failure(CourseNotOwnedMessage);
            }

            int orderNumber = request.OrderNumber
                ?? await GetNextOrderNumberAsync(courseId, ct);

            var lecture = new Lecture
            {
                CourseId = courseId,
                Title = request.Title.Trim(),
                Description = request.Description?.Trim(),
                OrderNumber = orderNumber,
                IsPublished = request.IsPublished
            };

            await unitOfWork.Lectures.AddAsync(lecture, ct);

            await unitOfWork.SaveChangesAsync(ct);

            return Result<LectureResponse>.Success(
                LectureResponse.From(lecture));
        }

        public async Task<Result<LectureResponse>> UpdateLectureAsync(
            int userId,
            int courseId,
            int lectureId,
            UpdateLectureRequest request,
            CancellationToken ct)
        {
            DoctorProfile? doctor = await unitOfWork.GetDoctorByUserIdAsync(
                userId, ct);

            if (doctor is null)
            {
                return Result<LectureResponse>.Failure(DoctorNotFoundMessage);
            }

            if (!await DoctorTeachesCourseAsync(doctor.Id, courseId, ct))
            {
                return Result<LectureResponse>.Failure(CourseNotOwnedMessage);
            }

            Lecture? lecture = await unitOfWork.Lectures.GetByIdAsync(
                lectureId, cancellationToken: ct);

            if (lecture is null || lecture.CourseId != courseId)
            {
                return Result<LectureResponse>.Failure(LectureNotFoundMessage);
            }

            lecture.Title = request.Title.Trim();
            lecture.Description = request.Description?.Trim();
            lecture.OrderNumber = request.OrderNumber;
            lecture.IsPublished = request.IsPublished;
            lecture.UpdatedAt = DateTime.UtcNow;

            unitOfWork.Lectures.Update(lecture);

            await unitOfWork.SaveChangesAsync(ct);

            return Result<LectureResponse>.Success(
                LectureResponse.From(lecture));
        }

        public async Task<Result<string>> DeleteLectureAsync(
            int userId,
            int courseId,
            int lectureId,
            CancellationToken ct)
        {
            DoctorProfile? doctor = await unitOfWork.GetDoctorByUserIdAsync(
                userId, ct);

            if (doctor is null)
            {
                return Result<string>.Failure(DoctorNotFoundMessage);
            }

            if (!await DoctorTeachesCourseAsync(doctor.Id, courseId, ct))
            {
                return Result<string>.Failure(CourseNotOwnedMessage);
            }

            Lecture? lecture = await unitOfWork.Lectures.GetByIdAsync(
                lectureId, cancellationToken: ct);

            if (lecture is null || lecture.CourseId != courseId)
            {
                return Result<string>.Failure(LectureNotFoundMessage);
            }

            var materials = await unitOfWork.LectureMaterials.FindAsync(
                m => m.LectureId == lectureId,
                cancellationToken: ct);

            List<string> filePaths = materials
                .Where(m => m.FilePath != null)
                .Select(m => m.FilePath!)
                .ToList();

            unitOfWork.Lectures.Delete(lecture);

            await unitOfWork.SaveChangesAsync(ct);

            foreach (string filePath in filePaths)
            {
                fileStorage.Delete(filePath);
            }

            return Result<string>.Success("Lecture deleted successfully.");
        }

        public async Task<Result<IReadOnlyList<LectureResponse>>> GetCourseLecturesForStudentAsync(
            int userId,
            int courseId,
            CancellationToken ct)
        {
            StudentProfile? student = await unitOfWork.GetStudentByUserIdAsync(
                userId, ct);

            if (student is null)
            {
                return Result<IReadOnlyList<LectureResponse>>.Failure(
                    "Student profile not found.");
            }

            bool isAssigned = await unitOfWork.CourseEnrollments.ExistsAsync(
                e => e.StudentId == student.Id
                     && e.CourseId == courseId
                     && e.Course.IsActive,
                ct);

            if (!isAssigned)
            {
                return Result<IReadOnlyList<LectureResponse>>.Failure(
                    "Course not found or not assigned to you.");
            }

            var lectures = await unitOfWork.Lectures.FindAsync(
                l => l.CourseId == courseId && l.IsPublished,
                cancellationToken: ct);

            return Result<IReadOnlyList<LectureResponse>>.Success(
                ToOrderedResponse(lectures));
        }

        private async Task<bool> DoctorTeachesCourseAsync(
            int doctorId,
            int courseId,
            CancellationToken ct)
        {
            return await unitOfWork.Courses.ExistsAsync(
                c => c.Id == courseId && c.DoctorId == doctorId, ct);
        }

        private async Task<int> GetNextOrderNumberAsync(
            int courseId,
            CancellationToken ct)
        {
            var lectures = (await unitOfWork.Lectures.FindAsync(
                l => l.CourseId == courseId,
                cancellationToken: ct)).ToList();

            return lectures.Count == 0
                ? 1
                : lectures.Max(l => l.OrderNumber) + 1;
        }

        private static List<LectureResponse> ToOrderedResponse(
            IEnumerable<Lecture> lectures)
        {
            return lectures
                .OrderBy(l => l.OrderNumber)
                .ThenBy(l => l.Id)
                .Select(LectureResponse.From)
                .ToList();
        }
    }
}
