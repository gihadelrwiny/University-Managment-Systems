using University_Application.DTO;
using University_Domain.Common;

namespace University_Application.Interfaces.Iservice
{
    public interface IDoctorAssignmentService
    {
        Task<Result<IReadOnlyList<AssignmentResponse>>> GetCourseAssignmentsAsync(
            int userId,
            int courseId,
            CancellationToken ct);

        Task<Result<AssignmentResponse>> CreateAssignmentAsync(
            int userId,
            int courseId,
            CreateAssignmentRequest request,
            CancellationToken ct);

        Task<Result<AssignmentResponse>> UpdateAssignmentAsync(
            int userId,
            int courseId,
            int assignmentId,
            UpdateAssignmentRequest request,
            CancellationToken ct);

        Task<Result<string>> DeleteAssignmentAsync(
            int userId,
            int courseId,
            int assignmentId,
            CancellationToken ct);

        Task<Result<IReadOnlyList<SubmissionResponse>>> GetSubmissionsAsync(
            int userId,
            int courseId,
            int assignmentId,
            CancellationToken ct);

        Task<Result<FileDownload>> DownloadSubmissionAsync(
            int userId,
            int courseId,
            int assignmentId,
            int submissionId,
            CancellationToken ct);

        Task<Result<SubmissionResponse>> GradeSubmissionAsync(
            int userId,
            int courseId,
            int assignmentId,
            int submissionId,
            GradeSubmissionRequest request,
            CancellationToken ct);
    }
}
