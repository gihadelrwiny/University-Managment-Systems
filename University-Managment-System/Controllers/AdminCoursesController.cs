using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using University_Application.DTO;
using University_Application.Interfaces.Iservice;

namespace University_Managment_System.Controllers
{
    [ApiController]
    [Route("api/admin/courses")]
    [Authorize(Roles = "Admin")]
    public class AdminCoursesController(
        IAdminCourseService courseService) : ControllerBase
    {
        [HttpPost]
        public async Task<IActionResult> CreateCourse(
            CreateCourseRequest request,
            CancellationToken ct)
        {
            var result = await courseService.CreateCourseAsync(request, ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpGet]
        public async Task<IActionResult> GetAllCourses(CancellationToken ct)
        {
            var result = await courseService.GetAllCoursesAsync(ct);

            return Ok(result);
        }

        [HttpGet("{courseId:int}/students")]
        public async Task<IActionResult> GetCourseStudents(
            int courseId,
            CancellationToken ct)
        {
            var result = await courseService.GetCourseStudentsAsync(
                courseId, ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPost("{courseId:int}/students")]
        public async Task<IActionResult> AssignStudents(
            int courseId,
            AssignStudentsRequest request,
            CancellationToken ct)
        {
            var result = await courseService.AssignStudentsAsync(
                courseId, request, ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpDelete("{courseId:int}/students/{studentId:int}")]
        public async Task<IActionResult> UnassignStudent(
            int courseId,
            int studentId,
            CancellationToken ct)
        {
            var result = await courseService.UnassignStudentAsync(
                courseId, studentId, ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPut("{courseId:int}/doctor")]
        public async Task<IActionResult> AssignDoctor(
            int courseId,
            AssignDoctorRequest request,
            CancellationToken ct)
        {
            var result = await courseService.AssignDoctorAsync(
                courseId, request, ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpDelete("{courseId:int}")]
        public async Task<IActionResult> DeleteCourse(
            int courseId,
            CancellationToken ct)
        {
            var result = await courseService.DeleteCourseAsync(
                courseId, ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }
    }
}
