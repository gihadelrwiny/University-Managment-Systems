using University_Application.DTO;
using University_Domain.Common;

namespace University_Application.Interfaces.Iservice
{
    public interface IStudentAssignmentService
    {
        Task<Result<IReadOnlyList<StudentAssignmentResponse>>> GetCourseAssignmentsAsync(
            int userId,
            int courseId,
            CancellationToken ct);

        Task<Result<StudentAssignmentResponse>> SubmitAssignmentAsync(
            int userId,
            int courseId,
            int assignmentId,
            FileUpload file,
            CancellationToken ct);

        Task<Result<StudentAssignmentResponse>> UpdateSubmissionAsync(
            int userId,
            int courseId,
            int assignmentId,
            FileUpload file,
            CancellationToken ct);
    }
}
