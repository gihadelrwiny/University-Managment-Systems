using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using University_Application.DTO;
using University_Application.Interfaces.Iservice;
using University_Managment_System.Extensions;

namespace University_Managment_System.Controllers
{
    [ApiController]
    [Route("api/student/courses/{courseId:int}/lectures/{lectureId:int}/materials")]
    [Authorize(Roles = "Student")]
    public class StudentLectureMaterialsController(
        ILectureMaterialService materialService) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetMaterials(
            int courseId,
            int lectureId,
            CancellationToken ct)
        {
            var result = await materialService.GetMaterialsForStudentAsync(
                User.GetUserId(), courseId, lectureId, ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpGet("{materialId:int}/download")]
        public async Task<IActionResult> Download(
            int courseId,
            int lectureId,
            int materialId,
            CancellationToken ct)
        {
            var result = await materialService.DownloadMaterialForStudentAsync(
                User.GetUserId(), courseId, lectureId, materialId, ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            FileDownload file = result.Value!;

            return File(file.Content, file.ContentType, file.FileName);
        }
    }
}
