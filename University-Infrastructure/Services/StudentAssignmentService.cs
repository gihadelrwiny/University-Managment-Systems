using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using University_Application.DTO;
using University_Application.Interfaces;
using University_Application.Interfaces.Iservice;
using University_Domain.Common;
using University_Domain.Entities;

namespace University_Infrastructure.Services
{
    public sealed class StudentAssignmentService(
        IUnitOfWork unitOfWork,
        IFileStorageService fileStorage)
        : IStudentAssignmentService
    {
        private const string DeadlinePassedMessage =
            "The deadline has passed. Submissions are closed.";

        private const string InvalidPdfMessage =
            "Invalid file. Only PDF files up to 10 MB are accepted.";

        private const string SaveFailedMessage =
            "Could not save your submission. Please try again.";

        private static readonly Expression<Func<AssignmentSubmission, object>>[] SubmissionDetails =
        {
            s => s.Attachments,
            s => s.Grade
        };

        private sealed record AssignmentContext(
            StudentProfile Student,
            Assignment Assignment);

        public async Task<Result<IReadOnlyList<StudentAssignmentResponse>>> GetCourseAssignmentsAsync(
            int userId,
            int courseId,
            CancellationToken ct)
        {
            StudentProfile? student = await unitOfWork.GetStudentByUserIdAsync(
                userId, ct);

            if (student is null)
            {
                return Result<IReadOnlyList<StudentAssignmentResponse>>.Failure(
                    "Student profile not found.");
            }

            if (!await IsAssignedToCourseAsync(student.Id, courseId, ct))
            {
                return Result<IReadOnlyList<StudentAssignmentResponse>>.Failure(
                    "Course not found or not assigned to you.");
            }

            var assignments = await unitOfWork.Assignments.FindAsync(
                a => a.CourseId == courseId && a.IsPublished,
                cancellationToken: ct);

            var submissions = await unitOfWork.AssignmentSubmissions.FindAsync(
                s => s.StudentId == student.Id
                     && s.Assignment.CourseId == courseId,
                includes: SubmissionDetails,
                cancellationToken: ct);

            Dictionary<int, AssignmentSubmission> byAssignment = submissions
                .ToDictionary(s => s.AssignmentId);

            DateTime now = DateTime.UtcNow;

            List<StudentAssignmentResponse> response = assignments
                .OrderBy(a => a.DueDate)
                .Select(a => StudentAssignmentResponse.From(
                    a,
                    byAssignment.GetValueOrDefault(a.Id),
                    now))
                .ToList();

            return Result<IReadOnlyList<StudentAssignmentResponse>>.Success(response);
        }

        public async Task<Result<StudentAssignmentResponse>> SubmitAssignmentAsync(
            int userId,
            int courseId,
            int assignmentId,
            FileUpload file,
            CancellationToken ct)
        {
            Result<AssignmentContext> context = await GetContextAsync(
                userId, courseId, assignmentId, ct);

            if (!context.IsSuccess)
            {
                return Result<StudentAssignmentResponse>.Failure(context.Error!);
            }

            StudentProfile student = context.Value!.Student;
            Assignment assignment = context.Value.Assignment;

            if (DateTime.UtcNow > assignment.DueDate)
            {
                return Result<StudentAssignmentResponse>.Failure(
                    DeadlinePassedMessage);
            }

            bool alreadySubmitted = await unitOfWork.AssignmentSubmissions.ExistsAsync(
                s => s.AssignmentId == assignmentId && s.StudentId == student.Id,
                ct);

            if (alreadySubmitted)
            {
                return Result<StudentAssignmentResponse>.Failure(
                    "You have already submitted this assignment. Edit your submission instead.");
            }

            if (!await UploadRules.IsValidPdfAsync(file, ct))
            {
                return Result<StudentAssignmentResponse>.Failure(
                    InvalidPdfMessage);
            }

            string filePath = await fileStorage.SaveAsync(
                file, $"assignments/{assignmentId}", ct);

            var attachment = new AssignmentAttachment
            {
                FileName = UploadRules.SafeFileName(file.FileName),
                FilePath = filePath,
                ContentType = "application/pdf"
            };

            var submission = new AssignmentSubmission
            {
                AssignmentId = assignmentId,
                StudentId = student.Id,
                SubmittedAt = DateTime.UtcNow,
                Attachments = new List<AssignmentAttachment> { attachment }
            };

            try
            {
                await unitOfWork.AssignmentSubmissions.AddAsync(submission, ct);

                await unitOfWork.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                fileStorage.Delete(filePath);

                return Result<StudentAssignmentResponse>.Failure(
                    SaveFailedMessage);
            }
            catch
            {
                fileStorage.Delete(filePath);
                throw;
            }

            return Result<StudentAssignmentResponse>.Success(
                StudentAssignmentResponse.From(
                    assignment, submission, DateTime.UtcNow));
        }

        public async Task<Result<StudentAssignmentResponse>> UpdateSubmissionAsync(
            int userId,
            int courseId,
            int assignmentId,
            FileUpload file,
            CancellationToken ct)
        {
            Result<AssignmentContext> context = await GetContextAsync(
                userId, courseId, assignmentId, ct);

            if (!context.IsSuccess)
            {
                return Result<StudentAssignmentResponse>.Failure(context.Error!);
            }

            StudentProfile student = context.Value!.Student;
            Assignment assignment = context.Value.Assignment;

            var matches = await unitOfWork.AssignmentSubmissions.FindAsync(
                s => s.AssignmentId == assignmentId && s.StudentId == student.Id,
                cancellationToken: ct);

            AssignmentSubmission? existing = matches.SingleOrDefault();

            AssignmentSubmission? submission = existing is null
                ? null
                : await unitOfWork.AssignmentSubmissions.GetByIdAsync(
                    existing.Id,
                    includes: SubmissionDetails,
                    cancellationToken: ct);

            if (submission is null)
            {
                return Result<StudentAssignmentResponse>.Failure(
                    "You have not submitted this assignment yet.");
            }

            if (submission.Grade is not null)
            {
                return Result<StudentAssignmentResponse>.Failure(
                    "This submission has already been evaluated and can no longer be edited.");
            }

            if (DateTime.UtcNow > assignment.DueDate)
            {
                return Result<StudentAssignmentResponse>.Failure(
                    DeadlinePassedMessage);
            }

            if (!await UploadRules.IsValidPdfAsync(file, ct))
            {
                return Result<StudentAssignmentResponse>.Failure(
                    InvalidPdfMessage);
            }

            string newFilePath = await fileStorage.SaveAsync(
                file, $"assignments/{assignmentId}", ct);

            List<AssignmentAttachment> oldAttachments =
                submission.Attachments.ToList();

            List<string> oldFilePaths = oldAttachments
                .Select(a => a.FilePath)
                .ToList();

            submission.SubmittedAt = DateTime.UtcNow;

            unitOfWork.AssignmentSubmissions.Update(submission);

            foreach (AssignmentAttachment oldAttachment in oldAttachments)
            {
                unitOfWork.AssignmentAttachments.Delete(oldAttachment);
            }

            await unitOfWork.AssignmentAttachments.AddAsync(
                new AssignmentAttachment
                {
                    AssignmentSubmissionId = submission.Id,
                    FileName = UploadRules.SafeFileName(file.FileName),
                    FilePath = newFilePath,
                    ContentType = "application/pdf"
                },
                ct);

            try
            {
                await unitOfWork.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                fileStorage.Delete(newFilePath);

                return Result<StudentAssignmentResponse>.Failure(
                    SaveFailedMessage);
            }
            catch
            {
                fileStorage.Delete(newFilePath);
                throw;
            }

            foreach (string oldFilePath in oldFilePaths)
            {
                fileStorage.Delete(oldFilePath);
            }

            return Result<StudentAssignmentResponse>.Success(
                StudentAssignmentResponse.From(
                    assignment, submission, DateTime.UtcNow));
        }

        private async Task<Result<AssignmentContext>> GetContextAsync(
            int userId,
            int courseId,
            int assignmentId,
            CancellationToken ct)
        {
            StudentProfile? student = await unitOfWork.GetStudentByUserIdAsync(
                userId, ct);

            if (student is null)
            {
                return Result<AssignmentContext>.Failure(
                    "Student profile not found.");
            }

            if (!await IsAssignedToCourseAsync(student.Id, courseId, ct))
            {
                return Result<AssignmentContext>.Failure(
                    "Course not found or not assigned to you.");
            }

            Assignment? assignment = await unitOfWork.Assignments.GetByIdAsync(
                assignmentId, cancellationToken: ct);

            if (assignment is null
                || assignment.CourseId != courseId
                || !assignment.IsPublished)
            {
                return Result<AssignmentContext>.Failure(
                    "Assignment not found.");
            }

            return Result<AssignmentContext>.Success(
                new AssignmentContext(student, assignment));
        }

        private async Task<bool> IsAssignedToCourseAsync(
            int studentId,
            int courseId,
            CancellationToken ct)
        {
            return await unitOfWork.CourseEnrollments.ExistsAsync(
                e => e.StudentId == studentId
                     && e.CourseId == courseId
                     && e.Course.IsActive,
                ct);
        }
    }
}
