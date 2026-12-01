using System.Linq.Expressions;
using University_Application.DTO;
using University_Application.Interfaces;
using University_Application.Interfaces.Iservice;
using University_Domain.Common;
using University_Domain.Entities;

namespace University_Infrastructure.Services
{
    public sealed class DoctorAssignmentService(
        IUnitOfWork unitOfWork,
        IFileStorageService fileStorage)
        : IDoctorAssignmentService
    {
        private const string DoctorNotFoundMessage =
            "Doctor profile not found.";

        private const string CourseNotOwnedMessage =
            "Course not found or you do not teach it.";

        private const string AssignmentNotFoundMessage =
            "Assignment not found.";

        private const string SubmissionNotFoundMessage =
            "Submission not found.";

        private static readonly Expression<Func<AssignmentSubmission, object>>[] SubmissionDetails =
        {
            s => s.Student.User,
            s => s.Attachments,
            s => s.Grade
        };

        public async Task<Result<IReadOnlyList<AssignmentResponse>>> GetCourseAssignmentsAsync(
            int userId,
            int courseId,
            CancellationToken ct)
        {
            Result<DoctorProfile> teacher = await GetTeachingDoctorAsync(
                userId, courseId, ct);

            if (!teacher.IsSuccess)
            {
                return Result<IReadOnlyList<AssignmentResponse>>.Failure(
                    teacher.Error!);
            }

            var assignments = await unitOfWork.Assignments.FindAsync(
                a => a.CourseId == courseId,
                cancellationToken: ct);

            var submissions = await unitOfWork.AssignmentSubmissions.FindAsync(
                s => s.Assignment.CourseId == courseId,
                cancellationToken: ct);

            Dictionary<int, int> counts = submissions
                .GroupBy(s => s.AssignmentId)
                .ToDictionary(g => g.Key, g => g.Count());

            List<AssignmentResponse> response = assignments
                .OrderByDescending(a => a.DueDate)
                .Select(a => AssignmentResponse.From(
                    a,
                    counts.GetValueOrDefault(a.Id)))
                .ToList();

            return Result<IReadOnlyList<AssignmentResponse>>.Success(response);
        }

        public async Task<Result<AssignmentResponse>> CreateAssignmentAsync(
            int userId,
            int courseId,
            CreateAssignmentRequest request,
            CancellationToken ct)
        {
            Result<DoctorProfile> teacher = await GetTeachingDoctorAsync(
                userId, courseId, ct);

            if (!teacher.IsSuccess)
            {
                return Result<AssignmentResponse>.Failure(teacher.Error!);
            }

            DateTime dueDate = ToUtc(request.DueDate);

            if (dueDate <= DateTime.UtcNow)
            {
                return Result<AssignmentResponse>.Failure(
                    "The deadline must be in the future.");
            }

            var assignment = new Assignment
            {
                CourseId = courseId,
                Title = request.Title.Trim(),
                Description = request.Description.Trim(),
                MaxGrade = request.MaxGrade,
                DueDate = dueDate,
                IsPublished = request.IsPublished
            };

            await unitOfWork.Assignments.AddAsync(assignment, ct);

            await unitOfWork.SaveChangesAsync(ct);

            return Result<AssignmentResponse>.Success(
                AssignmentResponse.From(assignment, 0));
        }

        public async Task<Result<AssignmentResponse>> UpdateAssignmentAsync(
            int userId,
            int courseId,
            int assignmentId,
            UpdateAssignmentRequest request,
            CancellationToken ct)
        {
            Result<DoctorProfile> teacher = await GetTeachingDoctorAsync(
                userId, courseId, ct);

            if (!teacher.IsSuccess)
            {
                return Result<AssignmentResponse>.Failure(teacher.Error!);
            }

            Assignment? assignment = await GetCourseAssignmentAsync(
                courseId, assignmentId, ct);

            if (assignment is null)
            {
                return Result<AssignmentResponse>.Failure(
                    AssignmentNotFoundMessage);
            }

            bool gradesExceedMax = await unitOfWork.AssignmentGrades.ExistsAsync(
                g => g.AssignmentSubmission.AssignmentId == assignmentId
                     && g.Score > request.MaxGrade,
                ct);

            if (gradesExceedMax)
            {
                return Result<AssignmentResponse>.Failure(
                    "Some submissions already have a grade higher than the new maximum grade.");
            }

            assignment.Title = request.Title.Trim();
            assignment.Description = request.Description.Trim();
            assignment.MaxGrade = request.MaxGrade;
            assignment.DueDate = ToUtc(request.DueDate);
            assignment.IsPublished = request.IsPublished;
            assignment.UpdatedAt = DateTime.UtcNow;

            unitOfWork.Assignments.Update(assignment);

            await unitOfWork.SaveChangesAsync(ct);

            var submissions = await unitOfWork.AssignmentSubmissions.FindAsync(
                s => s.AssignmentId == assignmentId,
                cancellationToken: ct);

            return Result<AssignmentResponse>.Success(
                AssignmentResponse.From(assignment, submissions.Count()));
        }

        public async Task<Result<string>> DeleteAssignmentAsync(
            int userId,
            int courseId,
            int assignmentId,
            CancellationToken ct)
        {
            Result<DoctorProfile> teacher = await GetTeachingDoctorAsync(
                userId, courseId, ct);

            if (!teacher.IsSuccess)
            {
                return Result<string>.Failure(teacher.Error!);
            }

            Assignment? assignment = await GetCourseAssignmentAsync(
                courseId, assignmentId, ct);

            if (assignment is null)
            {
                return Result<string>.Failure(AssignmentNotFoundMessage);
            }

            var submissions = await unitOfWork.AssignmentSubmissions.FindAsync(
                s => s.AssignmentId == assignmentId,
                includes: new Expression<Func<AssignmentSubmission, object>>[]
                {
                    s => s.Attachments
                },
                cancellationToken: ct);

            List<string> filePaths = submissions
                .SelectMany(s => s.Attachments)
                .Select(a => a.FilePath)
                .ToList();

            unitOfWork.Assignments.Delete(assignment);

            await unitOfWork.SaveChangesAsync(ct);

            foreach (string filePath in filePaths)
            {
                fileStorage.Delete(filePath);
            }

            return Result<string>.Success("Assignment deleted successfully.");
        }

        public async Task<Result<IReadOnlyList<SubmissionResponse>>> GetSubmissionsAsync(
            int userId,
            int courseId,
            int assignmentId,
            CancellationToken ct)
        {
            Result<DoctorProfile> teacher = await GetTeachingDoctorAsync(
                userId, courseId, ct);

            if (!teacher.IsSuccess)
            {
                return Result<IReadOnlyList<SubmissionResponse>>.Failure(
                    teacher.Error!);
            }

            Assignment? assignment = await GetCourseAssignmentAsync(
                courseId, assignmentId, ct);

            if (assignment is null)
            {
                return Result<IReadOnlyList<SubmissionResponse>>.Failure(
                    AssignmentNotFoundMessage);
            }

            var submissions = await unitOfWork.AssignmentSubmissions.FindAsync(
                s => s.AssignmentId == assignmentId,
                includes: SubmissionDetails,
                cancellationToken: ct);

            List<SubmissionResponse> response = submissions
                .OrderBy(s => s.Student.User.FullName)
                .Select(SubmissionResponse.From)
                .ToList();

            return Result<IReadOnlyList<SubmissionResponse>>.Success(response);
        }

        public async Task<Result<FileDownload>> DownloadSubmissionAsync(
            int userId,
            int courseId,
            int assignmentId,
            int submissionId,
            CancellationToken ct)
        {
            Result<DoctorProfile> teacher = await GetTeachingDoctorAsync(
                userId, courseId, ct);

            if (!teacher.IsSuccess)
            {
                return Result<FileDownload>.Failure(teacher.Error!);
            }

            Assignment? assignment = await GetCourseAssignmentAsync(
                courseId, assignmentId, ct);

            if (assignment is null)
            {
                return Result<FileDownload>.Failure(AssignmentNotFoundMessage);
            }

            AssignmentSubmission? submission = await unitOfWork.AssignmentSubmissions.GetByIdAsync(
                submissionId,
                includes: new Expression<Func<AssignmentSubmission, object>>[]
                {
                    s => s.Attachments
                },
                cancellationToken: ct);

            if (submission is null || submission.AssignmentId != assignmentId)
            {
                return Result<FileDownload>.Failure(SubmissionNotFoundMessage);
            }

            AssignmentAttachment? attachment = submission.Attachments
                .OrderByDescending(a => a.UploadedAt)
                .FirstOrDefault();

            if (attachment is null)
            {
                return Result<FileDownload>.Failure(
                    "This submission has no file.");
            }

            Stream? stream = fileStorage.OpenRead(attachment.FilePath);

            if (stream is null)
            {
                return Result<FileDownload>.Failure(
                    "The file could not be found on the server.");
            }

            return Result<FileDownload>.Success(
                new FileDownload(
                    stream,
                    attachment.FileName,
                    attachment.ContentType));
        }

        public async Task<Result<SubmissionResponse>> GradeSubmissionAsync(
            int userId,
            int courseId,
            int assignmentId,
            int submissionId,
            GradeSubmissionRequest request,
            CancellationToken ct)
        {
            Result<DoctorProfile> teacher = await GetTeachingDoctorAsync(
                userId, courseId, ct);

            if (!teacher.IsSuccess)
            {
                return Result<SubmissionResponse>.Failure(teacher.Error!);
            }

            Assignment? assignment = await GetCourseAssignmentAsync(
                courseId, assignmentId, ct);

            if (assignment is null)
            {
                return Result<SubmissionResponse>.Failure(
                    AssignmentNotFoundMessage);
            }

            AssignmentSubmission? submission = await unitOfWork.AssignmentSubmissions.GetByIdAsync(
                submissionId,
                includes: SubmissionDetails,
                cancellationToken: ct);

            if (submission is null || submission.AssignmentId != assignmentId)
            {
                return Result<SubmissionResponse>.Failure(
                    SubmissionNotFoundMessage);
            }

            if (request.Score > assignment.MaxGrade)
            {
                return Result<SubmissionResponse>.Failure(
                    $"The score cannot exceed the maximum grade ({assignment.MaxGrade}).");
            }

            if (submission.Grade is null)
            {
                var grade = new AssignmentGrade
                {
                    AssignmentSubmissionId = submission.Id,
                    GradedByUserId = userId,
                    Score = request.Score,
                    Feedback = request.Feedback?.Trim(),
                    GradedAt = DateTime.UtcNow
                };

                await unitOfWork.AssignmentGrades.AddAsync(grade, ct);

                await unitOfWork.SaveChangesAsync(ct);

                submission.Grade = grade;
            }
            else
            {
                AssignmentGrade grade = submission.Grade;

                grade.GradedByUserId = userId;
                grade.Score = request.Score;
                grade.Feedback = request.Feedback?.Trim();
                grade.GradedAt = DateTime.UtcNow;

                unitOfWork.AssignmentGrades.Update(grade);

                await unitOfWork.SaveChangesAsync(ct);
            }

            return Result<SubmissionResponse>.Success(
                SubmissionResponse.From(submission));
        }

        private async Task<Result<DoctorProfile>> GetTeachingDoctorAsync(
            int userId,
            int courseId,
            CancellationToken ct)
        {
            DoctorProfile? doctor = await unitOfWork.GetDoctorByUserIdAsync(
                userId, ct);

            if (doctor is null)
            {
                return Result<DoctorProfile>.Failure(DoctorNotFoundMessage);
            }

            bool teachesCourse = await unitOfWork.Courses.ExistsAsync(
                c => c.Id == courseId && c.DoctorId == doctor.Id, ct);

            if (!teachesCourse)
            {
                return Result<DoctorProfile>.Failure(CourseNotOwnedMessage);
            }

            return Result<DoctorProfile>.Success(doctor);
        }

        private async Task<Assignment?> GetCourseAssignmentAsync(
            int courseId,
            int assignmentId,
            CancellationToken ct)
        {
            Assignment? assignment = await unitOfWork.Assignments.GetByIdAsync(
                assignmentId, cancellationToken: ct);

            return assignment is not null && assignment.CourseId == courseId
                ? assignment
                : null;
        }

        private static DateTime ToUtc(DateTime value)
        {
            return value.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
                : value.ToUniversalTime();
        }
    }
}
