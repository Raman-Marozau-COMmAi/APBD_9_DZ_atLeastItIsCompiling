using APBD_9.DTOs;
using APBD_9.Services;
using Microsoft.AspNetCore.Mvc;

namespace APBD_9.Controllers;

[ApiController]
[Route("api/submissions")]
public class SubmissionsController : ControllerBase
{
    private readonly SubmissionService _service;

    public SubmissionsController(SubmissionService service)
    {
        _service = service;
    }

    [HttpPost]
    public async Task<IActionResult> CreateSubmission(CreateSubmissionDto dto)
    {
        var result = await _service.CreateSubmissionAsync(dto);

        return result.StatusCode switch
        {
            201 => Created($"/api/submissions/{result.Data?.SubmissionId}", result.Data),
            400 => BadRequest(result.ErrorMessage),
            404 => NotFound(result.ErrorMessage),
            409 => Conflict(result.ErrorMessage),
            _ => StatusCode(500, result.ErrorMessage)
        };
    }

    [HttpPut("{submissionId:int}/grade")]
    public async Task<IActionResult> GradeSubmission(int submissionId, GradeSubmissionDto dto)
    {
        var result = await _service.GradeSubmissionAsync(submissionId, dto);

        return result.StatusCode switch
        {
            200 => Ok(result.Data),
            400 => BadRequest(result.ErrorMessage),
            404 => NotFound(result.ErrorMessage),
            _ => StatusCode(500, result.ErrorMessage)
        };
    }

    [HttpDelete("{submissionId:int}")]
    public async Task<IActionResult> DeleteSubmission(int submissionId)
    {
        var result = await _service.DeleteSubmissionAsync(submissionId);

        return result.StatusCode switch
        {
            204 => NoContent(),
            400 => BadRequest(result.ErrorMessage),
            404 => NotFound(result.ErrorMessage),
            _ => StatusCode(500, result.ErrorMessage)
        };
    }
}