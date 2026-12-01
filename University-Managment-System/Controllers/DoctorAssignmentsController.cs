using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using University_Application.DTO;
using University_Application.Interfaces.Iservice;
using University_Managment_System.Extensions;

namespace University_Managment_System.Controllers
{
    [ApiController]
    [Route("api/doctor/courses/{courseId:int}/assignments")]
    [Authorize(Roles = "Doctor")]
    public class DoctorAssignmentsController(
        IDoctorAssignmentService assignmentService) : ControllerBase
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

        [HttpPost]
        public async Task<IActionResult> CreateAssignment(
            int courseId,
            CreateAssignmentRequest request,
            CancellationToken ct)
        {
            var result = await assignmentService.CreateAssignmentAsync(
                User.GetUserId(), courseId, request, ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPut("{assignmentId:int}")]
        public async Task<IActionResult> UpdateAssignment(
            int courseId,
            int assignmentId,
            UpdateAssignmentRequest request,
            CancellationToken ct)
        {
            var result = await assignmentService.UpdateAssignmentAsync(
                User.GetUserId(), courseId, assignmentId, request, ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpDelete("{assignmentId:int}")]
        public async Task<IActionResult> DeleteAssignment(
            int courseId,
            int assignmentId,
            CancellationToken ct)
        {
            var result = await assignmentService.DeleteAssignmentAsync(
                User.GetUserId(), courseId, assignmentId, ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpGet("{assignmentId:int}/submissions")]
        public async Task<IActionResult> GetSubmissions(
            int courseId,
            int assignmentId,
            CancellationToken ct)
        {
            var result = await assignmentService.GetSubmissionsAsync(
                User.GetUserId(), courseId, assignmentId, ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpGet("{assignmentId:int}/submissions/{submissionId:int}/download")]
        public async Task<IActionResult> DownloadSubmission(
            int courseId,
            int assignmentId,
            int submissionId,
            CancellationToken ct)
        {
            var result = await assignmentService.DownloadSubmissionAsync(
                User.GetUserId(), courseId, assignmentId, submissionId, ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            FileDownload file = result.Value!;

            return File(file.Content, file.ContentType, file.FileName);
        }

        [HttpPut("{assignmentId:int}/submissions/{submissionId:int}/grade")]
        public async Task<IActionResult> GradeSubmission(
            int courseId,
            int assignmentId,
            int submissionId,
            GradeSubmissionRequest request,
            CancellationToken ct)
        {
            var result = await assignmentService.GradeSubmissionAsync(
                User.GetUserId(), courseId, assignmentId, submissionId, request, ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }
    }
}
