using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using University_Application.DTO;
using University_Application.Interfaces.Iservice;
using University_Managment_System.Extensions;

namespace University_Managment_System.Controllers
{
    [ApiController]
    [Route("api/doctor/courses/{courseId:int}/lectures")]
    [Authorize(Roles = "Doctor")]
    public class DoctorLecturesController(
        ILectureService lectureService) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetLectures(
            int courseId,
            CancellationToken ct)
        {
            var result = await lectureService.GetCourseLecturesForDoctorAsync(
                User.GetUserId(), courseId, ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> AddLecture(
            int courseId,
            CreateLectureRequest request,
            CancellationToken ct)
        {
            var result = await lectureService.AddLectureAsync(
                User.GetUserId(), courseId, request, ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPut("{lectureId:int}")]
        public async Task<IActionResult> UpdateLecture(
            int courseId,
            int lectureId,
            UpdateLectureRequest request,
            CancellationToken ct)
        {
            var result = await lectureService.UpdateLectureAsync(
                User.GetUserId(), courseId, lectureId, request, ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpDelete("{lectureId:int}")]
        public async Task<IActionResult> DeleteLecture(
            int courseId,
            int lectureId,
            CancellationToken ct)
        {
            var result = await lectureService.DeleteLectureAsync(
                User.GetUserId(), courseId, lectureId, ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }
    }
}
