using ArchKata.Api.Authorization;
using ArchKata.Api.Models;
using ArchKata.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ArchKata.Api.Controllers;

[ApiController]
[Route("reviewers")]
[RequireAdmin] // All reviewer endpoints require admin
public class ReviewerController : ControllerBase
{
    private readonly IReviewerService _reviewerService;
    private readonly ILogger<ReviewerController> _logger;

    public ReviewerController(IReviewerService reviewerService, ILogger<ReviewerController> logger)
    {
        _reviewerService = reviewerService;
        _logger = logger;
    }

    /// <summary>
    /// Get a list of reviewers with pagination (admin only).
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<PaginatedResponse<ReviewerResponse>>> GetReviewers(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (pageSize > 100) pageSize = 100;
        if (page < 1) page = 1;

        var (data, total) = await _reviewerService.GetReviewersAsync(page, pageSize);

        var response = new PaginatedResponse<ReviewerResponse>(
            Data: data.Select(r => new ReviewerResponse(
                r.ReviewerId, r.Name, r.SystemPrompt
            )).ToList(),
            Total: total,
            Page: page,
            PageSize: pageSize
        );

        return Ok(response);
    }

    /// <summary>
    /// Create a new reviewer (admin only).
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<ReviewerResponse>> CreateReviewer([FromBody] CreateReviewerRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) ||
            string.IsNullOrWhiteSpace(request.SystemPrompt))
        {
            return UnprocessableEntity(new { error = "Missing required fields" });
        }

        var reviewer = await _reviewerService.CreateReviewerAsync(
            request.Name,
            request.SystemPrompt
        );

        var response = new ReviewerResponse(
            reviewer.ReviewerId, reviewer.Name, reviewer.SystemPrompt
        );

        return CreatedAtAction(nameof(GetReviewers), new { id = reviewer.ReviewerId }, response);
    }

    /// <summary>
    /// Update an existing reviewer (admin only).
    /// </summary>
    [HttpPatch("{reviewerId}")]
    public async Task<ActionResult<ReviewerResponse>> UpdateReviewer(
        Guid reviewerId,
        [FromBody] UpdateReviewerRequest request)
    {
        var reviewer = await _reviewerService.UpdateReviewerAsync(
            reviewerId,
            request.Name,
            request.SystemPrompt
        );

        if (reviewer == null)
        {
            return NotFound(new { error = "Reviewer not found" });
        }

        var response = new ReviewerResponse(
            reviewer.ReviewerId, reviewer.Name, reviewer.SystemPrompt
        );

        return Ok(response);
    }

    /// <summary>
    /// Delete a reviewer (admin only).
    /// </summary>
    [HttpDelete("{reviewerId}")]
    public async Task<IActionResult> DeleteReviewer(Guid reviewerId)
    {
        var deleted = await _reviewerService.DeleteReviewerAsync(reviewerId);

        if (!deleted)
        {
            return NotFound(new { error = "Reviewer not found" });
        }

        return NoContent();
    }
}
