using ArchKata.Api.Authorization;
using ArchKata.Api.Models;
using ArchKata.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ArchKata.Api.Controllers;

[ApiController]
[Route("katas")]
public class KataController : ControllerBase
{
    private readonly IKataService _kataService;
    private readonly ILogger<KataController> _logger;

    public KataController(IKataService kataService, ILogger<KataController> logger)
    {
        _kataService = kataService;
        _logger = logger;
    }

    /// <summary>
    /// Get a list of katas with optional filtering and pagination.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<PaginatedResponse<KataResponse>>> GetKatas(
        [FromQuery] string? name,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (pageSize > 100) pageSize = 100;
        if (page < 1) page = 1;

        var (data, total) = await _kataService.GetKatasAsync(name, page, pageSize);

        var response = new PaginatedResponse<KataResponse>(
            Data: data.Select(k => new KataResponse(
                k.Id, k.Name, k.Description, k.Story, k.Requirement, k.Constraint
            )).ToList(),
            Total: total,
            Page: page,
            PageSize: pageSize
        );

        return Ok(response);
    }

    /// <summary>
    /// Create a new kata (admin only).
    /// </summary>
    [HttpPost]
    [RequireAdmin]
    public async Task<ActionResult<KataResponse>> CreateKata([FromBody] CreateKataRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) ||
            string.IsNullOrWhiteSpace(request.Description) ||
            string.IsNullOrWhiteSpace(request.Story) ||
            string.IsNullOrWhiteSpace(request.Requirement) ||
            string.IsNullOrWhiteSpace(request.Constraint))
        {
            return UnprocessableEntity(new { error = "Missing required fields" });
        }

        var kata = await _kataService.CreateKataAsync(
            request.Name,
            request.Description,
            request.Story,
            request.Requirement,
            request.Constraint
        );

        var response = new KataResponse(
            kata.Id, kata.Name, kata.Description, kata.Story, kata.Requirement, kata.Constraint
        );

        return CreatedAtAction(nameof(GetKatas), new { id = kata.Id }, response);
    }

    /// <summary>
    /// Update an existing kata (admin only).
    /// </summary>
    [HttpPatch("{kataId}")]
    [RequireAdmin]
    public async Task<ActionResult<KataResponse>> UpdateKata(
        Guid kataId,
        [FromBody] UpdateKataRequest request)
    {
        var kata = await _kataService.UpdateKataAsync(
            kataId,
            request.Description,
            request.Story,
            request.Requirement,
            request.Constraint
        );

        if (kata == null)
        {
            return NotFound(new { error = "Kata not found" });
        }

        var response = new KataResponse(
            kata.Id, kata.Name, kata.Description, kata.Story, kata.Requirement, kata.Constraint
        );

        return Ok(response);
    }

    /// <summary>
    /// Delete a kata (admin only).
    /// </summary>
    [HttpDelete("{kataId}")]
    [RequireAdmin]
    public async Task<IActionResult> DeleteKata(Guid kataId)
    {
        var deleted = await _kataService.DeleteKataAsync(kataId);

        if (!deleted)
        {
            return NotFound(new { error = "Kata not found" });
        }

        return NoContent();
    }
}
