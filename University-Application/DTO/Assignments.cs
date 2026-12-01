using System.ComponentModel.DataAnnotations;
using University_Domain.Entities;

namespace University_Application.DTO
{
    public static class SubmissionStatuses
    {
        public const string NotSubmitted = "NotSubmitted";

        // Submitted and waiting for the doctor's evaluation.
        public const string Submitted = "Submitted";

        public const string Evaluated = "Evaluated";
    }

    public sealed record CreateAssignmentRequest(
        [Required, MaxLength(200)] string Title,
        [Required, MaxLength(4000)] string Description,
        DateTime DueDate,
        [Range(0.01, 9999.99)] decimal MaxGrade = 100m,
        bool IsPublished = true
    );

    public sealed record UpdateAssignmentRequest(
        [Required, MaxLength(200)] string Title,
        [Required, MaxLength(4000)] string Description,
        DateTime DueDate,
        [Range(0.01, 9999.99)] decimal MaxGrade,
        bool IsPublished
    );

    public sealed record GradeSubmissionRequest(
        [Range(0, 9999.99)] decimal Score,
        [MaxLength(4000)] string? Feedback
    );

    public sealed record AssignmentResponse(
        int Id,
        int CourseId,
        string Title,
        string Description,
        decimal MaxGrade,
        DateTime DueDate,
        bool IsPublished,
        DateTime CreatedAt,
        DateTime? UpdatedAt,
        int SubmissionsCount
    )
    {
        public static AssignmentResponse From(
            Assignment assignment,
            int submissionsCount)
        {
            return new AssignmentResponse(
                assignment.Id,
                assignment.CourseId,
                assignment.Title,
                assignment.Description,
                assignment.MaxGrade,
                DateTime.SpecifyKind(assignment.DueDate, DateTimeKind.Utc),
                assignment.IsPublished,
                assignment.CreatedAt,
                assignment.UpdatedAt,
                submissionsCount);
        }
    }

    public sealed record SubmissionResponse(
        int Id,
        int AssignmentId,
        int StudentId,
        string StudentCode,
        string StudentName,
        string? FileName,
        DateTime SubmittedAt,
        string Status,
        decimal? Score,
        string? Feedback,
        DateTime? GradedAt
    )
    {
        public static SubmissionResponse From(AssignmentSubmission submission)
        {
            return new SubmissionResponse(
                submission.Id,
                submission.AssignmentId,
                submission.StudentId,
                submission.Student.StudentCode,
                submission.Student.User.FullName,
                SubmissionFiles.LatestFileName(submission),
                submission.SubmittedAt,
                submission.Grade is null
                    ? SubmissionStatuses.Submitted
                    : SubmissionStatuses.Evaluated,
                submission.Grade?.Score,
                submission.Grade?.Feedback,
                submission.Grade?.GradedAt);
        }
    }

    public sealed record StudentAssignmentResponse(
        int Id,
        int CourseId,
        string Title,
        string Description,
        decimal MaxGrade,
        DateTime DueDate,
        bool IsDeadlinePassed,
        string Status,
        DateTime? SubmittedAt,
        string? FileName,
        decimal? Score,
        string? Feedback,
        DateTime? GradedAt
    )
    {
        public static StudentAssignmentResponse From(
            Assignment assignment,
            AssignmentSubmission? submission,
            DateTime nowUtc)
        {
            string status = submission is null
                ? SubmissionStatuses.NotSubmitted
                : submission.Grade is null
                    ? SubmissionStatuses.Submitted
                    : SubmissionStatuses.Evaluated;

            return new StudentAssignmentResponse(
                assignment.Id,
                assignment.CourseId,
                assignment.Title,
                assignment.Description,
                assignment.MaxGrade,
                DateTime.SpecifyKind(assignment.DueDate, DateTimeKind.Utc),
                nowUtc > assignment.DueDate,
                status,
                submission?.SubmittedAt,
                submission is null ? null : SubmissionFiles.LatestFileName(submission),
                submission?.Grade?.Score,
                submission?.Grade?.Feedback,
                submission?.Grade?.GradedAt);
        }
    }

    internal static class SubmissionFiles
    {
        public static string? LatestFileName(AssignmentSubmission submission)
        {
            return submission.Attachments
                .OrderByDescending(a => a.UploadedAt)
                .Select(a => a.FileName)
                .FirstOrDefault();
        }
    }
}
