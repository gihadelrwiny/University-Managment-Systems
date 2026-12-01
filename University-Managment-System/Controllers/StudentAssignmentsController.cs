using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using University_Application.Interfaces.Iservice;
using University_Domain.Common;
using University_Managment_System.Extensions;

namespace University_Managment_System.Controllers
{
    [ApiController]
    [Route("api/student/courses/{courseId:int}/assignments")]
    [Authorize(Roles = "Student")]
    public class StudentAssignmentsController(
        IStudentAssignmentService assignmentService) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetAssignments(
            int courseId,
            CancellationToken ct)
        {
            var result = await assignmentService.GetCourseAssignmentsAsync(
                User.GetUserId(), courseId, ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPost("{assignmentId:int}/submission")]
        public async Task<IActionResult> Submit(
            int courseId,
            int assignmentId,
            IFormFile? file,
            CancellationToken ct)
        {
            if (file is null)
                return BadRequest(Result<string>.Failure("A PDF file is required."));

            var result = await assignmentService.SubmitAssignmentAsync(
                User.GetUserId(), courseId, assignmentId, file.ToFileUpload(), ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPut("{assignmentId:int}/submission")]
        public async Task<IActionResult> UpdateSubmission(
            int courseId,
            int assignmentId,
            IFormFile? file,
            CancellationToken ct)
        {
            if (file is null)
                return BadRequest(Result<string>.Failure("A PDF file is required."));

            var result = await assignmentService.UpdateSubmissionAsync(
                User.GetUserId(), courseId, assignmentId, file.ToFileUpload(), ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }
    }
}
