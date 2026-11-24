using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using University_Application.Interfaces.Iservice;
using University_Managment_System.Extensions;

namespace University_Managment_System.Controllers
{
    [ApiController]
    [Route("api/student/courses/{courseId:int}/lectures")]
    [Authorize(Roles = "Student")]
    public class StudentLecturesController(
        ILectureService lectureService) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetLectures(
            int courseId,
            CancellationToken ct)
        {
            var result = await lectureService.GetCourseLecturesForStudentAsync(
                User.GetUserId(), courseId, ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }
    }
}
