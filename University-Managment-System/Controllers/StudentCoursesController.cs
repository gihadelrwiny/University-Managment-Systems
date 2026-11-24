using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using University_Application.Interfaces.Iservice;
using University_Managment_System.Extensions;

namespace University_Managment_System.Controllers
{
    [ApiController]
    [Route("api/student/courses")]
    [Authorize(Roles = "Student")]
    public class StudentCoursesController(
        IStudentCourseService courseService) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetMyCourses(CancellationToken ct)
        {
            var result = await courseService.GetMyCoursesAsync(
                User.GetUserId(), ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpGet("{courseId:int}")]
        public async Task<IActionResult> GetCourse(
            int courseId,
            CancellationToken ct)
        {
            var result = await courseService.GetCourseAsync(
                User.GetUserId(), courseId, ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }
    }
}
