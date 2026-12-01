using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using University_Application.DTO;
using University_Application.Interfaces.Iservice;
using University_Managment_System.Extensions;
using University_Managment_System.Requests;

namespace University_Managment_System.Controllers
{
    [ApiController]
    [Route("api/doctor/courses/{courseId:int}/lectures/{lectureId:int}/materials")]
    [Authorize(Roles = "Doctor")]
    public class DoctorLectureMaterialsController(
        ILectureMaterialService materialService) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetMaterials(
            int courseId,
            int lectureId,
            CancellationToken ct)
        {
            var result = await materialService.GetMaterialsForDoctorAsync(
                User.GetUserId(), courseId, lectureId, ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> AddMaterial(
            int courseId,
            int lectureId,
            [FromForm] MaterialFormRequest request,
            CancellationToken ct)
        {
            var result = await materialService.AddMaterialAsync(
                User.GetUserId(),
                courseId,
                lectureId,
                new SaveLectureMaterialRequest(
                    request.Title,
                    request.MaterialType,
                    request.Url,
                    request.File?.ToFileUpload()),
                ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPut("{materialId:int}")]
        public async Task<IActionResult> UpdateMaterial(
            int courseId,
            int lectureId,
            int materialId,
            [FromForm] MaterialFormRequest request,
            CancellationToken ct)
        {
            var result = await materialService.UpdateMaterialAsync(
                User.GetUserId(),
                courseId,
                lectureId,
                materialId,
                new SaveLectureMaterialRequest(
                    request.Title,
                    request.MaterialType,
                    request.Url,
                    request.File?.ToFileUpload()),
                ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpDelete("{materialId:int}")]
        public async Task<IActionResult> DeleteMaterial(
            int courseId,
            int lectureId,
            int materialId,
            CancellationToken ct)
        {
            var result = await materialService.DeleteMaterialAsync(
                User.GetUserId(), courseId, lectureId, materialId, ct);

            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }
    }
}
