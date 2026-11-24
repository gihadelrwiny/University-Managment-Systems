using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using University_Application.DTO;
using University_Application.Interfaces.Iservice;
using University_Managment_System.Extensions;

namespace University_Managment_System.Controllers
{
    [ApiController]
    [Route("api/doctor/courses")]
    [Authorize(Roles = "Doctor")]
    public class DoctorCoursesController(
        IDoctorCourseService courseService) : ControllerBase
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

        [HttpPut("{courseId:int}")]
        public async Task<IActionResult> UpdateCourse(
            int courseId,
            UpdateCourseRequest request,
            CancellationToken ct)
        {
            var result = await courseService.UpdateCourseAsync(
                User.GetUserId(), courseId, request, ct);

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
                User.GetUserId(), courseId, ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpGet("{courseId:int}/students")]
        public async Task<IActionResult> GetCourseStudents(
            int courseId,
            CancellationToken ct)
        {
            var result = await courseService.GetCourseStudentsAsync(
                User.GetUserId(), courseId, ct);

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
                User.GetUserId(), courseId, studentId, ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }
    }
}
