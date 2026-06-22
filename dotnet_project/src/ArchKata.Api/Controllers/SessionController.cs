using System.Text;
using System.Text.Json;
using ArchKata.Api.Authorization;
using ArchKata.Api.Models;
using ArchKata.Core.Entities;
using ArchKata.Core.Interfaces;
using ArchKata.Infrastructure.Jobs;
using Hangfire;
using Microsoft.AspNetCore.Mvc;

namespace ArchKata.Api.Controllers;

[ApiController]
[Route("sessions")]
public class SessionController : ControllerBase
{
    private readonly ISessionService _sessionService;
    private readonly ILlmService _llmService;
    private readonly ILogger<SessionController> _logger;

    public SessionController(
        ISessionService sessionService,
        ILlmService llmService,
        ILogger<SessionController> logger)
    {
        _sessionService = sessionService;
        _llmService = llmService;
        _logger = logger;
    }

    private Guid GetUserId()
    {
        var userIdClaim = User.FindFirst("user_id")?.Value;
        if (userIdClaim == null || !Guid.TryParse(userIdClaim, out var userId))
        {
            throw new UnauthorizedAccessException("User ID not found in claims");
        }
        return userId;
    }

    /// <summary>
    /// Get a list of sessions for the current user.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<PaginatedResponse<SessionSummaryResponse>>> GetSessions(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (pageSize > 100) pageSize = 100;
        if (page < 1) page = 1;

        var userId = GetUserId();
        var (data, total) = await _sessionService.GetSessionsAsync(userId, page, pageSize);

        var response = new PaginatedResponse<SessionSummaryResponse>(
            Data: data.Select(s => new SessionSummaryResponse(
                s.Id,
                s.UserId,
                s.Phase.ToString().ToLowerInvariant(),
                new KataResponse(s.Kata.Id, s.Kata.Name, s.Kata.Description, 
                    s.Kata.Story, s.Kata.Requirement, s.Kata.Constraint),
                s.CreatedAt
            )).ToList(),
            Total: total,
            Page: page,
            PageSize: pageSize
        );

        return Ok(response);
    }

    /// <summary>
    /// Get a single session with full details.
    /// </summary>
    [HttpGet("{sessionId}")]
    public async Task<ActionResult<SessionResponse>> GetSession(Guid sessionId)
    {
        var userId = GetUserId();
        var session = await _sessionService.GetSessionByIdAsync(sessionId, userId);

        if (session == null)
        {
            return NotFound(new { error = "Session not found or access denied" });
        }

        var response = new SessionResponse(
            session.Id,
            session.UserId,
            session.Phase.ToString().ToLowerInvariant(),
            new KataResponse(session.Kata.Id, session.Kata.Name, session.Kata.Description,
                session.Kata.Story, session.Kata.Requirement, session.Kata.Constraint),
            session.Design.Select(d => new SessionDesignResponse(d.Seq, d.Content)).ToList(),
            session.Reviews.Select(r => new SessionReviewResponse(
                r.Seq,
                new ReviewerSnapshotResponse(r.Reviewer.ReviewerId, r.Reviewer.Name, r.Reviewer.SystemPrompt),
                r.Review,
                r.Discuss.Select(m => new DiscussMessageResponse(
                    m.Seq,
                    m.Role.ToString().ToLowerInvariant(),
                    m.Message,
                    m.CreatedAt
                )).ToList(),
                r.Rating
            )).ToList(),
            session.CreatedAt
        );

        return Ok(response);
    }

    /// <summary>
    /// Create a new session for a kata.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<SessionResponse>> CreateSession([FromBody] CreateSessionRequest request)
    {
        var userId = GetUserId();

        try
        {
            var session = await _sessionService.CreateSessionAsync(userId, request.KataId);

            var response = new SessionResponse(
                session.Id,
                session.UserId,
                session.Phase.ToString().ToLowerInvariant(),
                new KataResponse(session.Kata.Id, session.Kata.Name, session.Kata.Description,
                    session.Kata.Story, session.Kata.Requirement, session.Kata.Constraint),
                new List<SessionDesignResponse>(),
                new List<SessionReviewResponse>(),
                session.CreatedAt
            );

            return CreatedAtAction(nameof(GetSession), new { sessionId = session.Id }, response);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Update the design for a session (versioned, append-only).
    /// </summary>
    [HttpPost("{sessionId}/design")]
    public async Task<ActionResult<SessionDesignResponse>> UpdateDesign(
        Guid sessionId,
        [FromBody] UpdateDesignRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Content))
        {
            return UnprocessableEntity(new { error = "Design content is required" });
        }

        var userId = GetUserId();

        try
        {
            var design = await _sessionService.UpdateDesignAsync(sessionId, userId, request.Content);

            if (design == null)
            {
                return NotFound(new { error = "Session not found or access denied" });
            }

            var response = new SessionDesignResponse(design.Seq, design.Content);
            return Ok(response);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Trigger a phase transition.
    /// </summary>
    [HttpPost("{sessionId}/trigger")]
    public async Task<ActionResult<TriggerPhaseResponse>> TriggerPhase(Guid sessionId)
    {
        var userId = GetUserId();

        try
        {
            var jobId = await _sessionService.TriggerPhaseTransitionAsync(sessionId, userId);

            if (jobId == null)
            {
                return NotFound(new { error = "Session not found or access denied" });
            }

            return Ok(new TriggerPhaseResponse(jobId.Value));
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Get the status of a phase transition job.
    /// </summary>
    [HttpGet("status")]
    public async Task<ActionResult<JobStatusResponse>> GetJobStatus([FromQuery] Guid jobId)
    {
        var jobDetails = await _sessionService.GetJobDetailsAsync(jobId);
        
        if (jobDetails == null)
        {
            return NotFound(new { error = "Job not found" });
        }

        return Ok(new JobStatusResponse(
            jobDetails.JobId,
            jobDetails.Status.ToString().ToLowerInvariant(),
            jobDetails.SessionId,
            jobDetails.CurrentPhase.ToString().ToLowerInvariant(),
            jobDetails.Error
        ));
    }

    /// <summary>
    /// Manually trigger/retry a phase transition job by job ID.
    /// Admin only - useful for retrying failed jobs or manually executing pending jobs.
    /// </summary>
    [HttpPost("jobs/{jobId}/trigger")]
    [RequireAdmin]
    public async Task<ActionResult> TriggerJob(Guid jobId)
    {
        var jobDetails = await _sessionService.GetJobDetailsAsync(jobId);
        
        if (jobDetails == null)
        {
            return NotFound(new { error = "Job not found" });
        }

        // Only allow triggering pending or failed jobs
        if (jobDetails.Status != JobStatus.Pending && jobDetails.Status != JobStatus.Failed)
        {
            return Conflict(new { error = $"Cannot trigger job in {jobDetails.Status} status. Only pending or failed jobs can be triggered." });
        }

        // Enqueue the job
        BackgroundJob.Enqueue<PhaseTransitionJobHandler>(x => x.ExecuteAsync(jobId));

        _logger.LogInformation("Manually triggered job {JobId} by admin", jobId);

        return Ok(new { jobId, message = "Job has been enqueued for execution" });
    }

    /// <summary>
    /// Chat with a reviewer about the design (SSE streaming).
    /// </summary>
    [HttpPost("{sessionId}/reviews/{reviewSeq}/chat")]
    public async Task ChatWithReviewer(
        Guid sessionId,
        int reviewSeq,
        [FromBody] ChatMessageRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
        {
            Response.StatusCode = 422;
            await Response.WriteAsJsonAsync(new { error = "Message is required" });
            return;
        }

        var userId = GetUserId();

        // Get the session to validate access and phase
        var session = await _sessionService.GetSessionByIdAsync(sessionId, userId);
        if (session == null)
        {
            Response.StatusCode = 404;
            await Response.WriteAsJsonAsync(new { error = "Session not found or access denied" });
            return;
        }

        // Validate phase allows discussion
        if (!Core.StateMachine.PhaseTransitionValidator.CanDiscuss(session.Phase))
        {
            Response.StatusCode = 409;
            await Response.WriteAsJsonAsync(new { error = "Discussion is only allowed in Discussion phase" });
            return;
        }

        var review = session.Reviews.FirstOrDefault(r => r.Seq == reviewSeq);
        if (review == null)
        {
            Response.StatusCode = 404;
            await Response.WriteAsJsonAsync(new { error = "Review not found" });
            return;
        }

        // Save user message
        await _sessionService.AddUserMessageAsync(sessionId, userId, reviewSeq, request.Message);

        // Build conversation history
        var messages = review.Discuss
            .Select(m => new ChatMessage(
                m.Role == Core.Enums.MessageRole.User ? "user" : "assistant",
                m.Message
            ))
            .ToList();

        // Add the current user message
        messages.Add(new ChatMessage("user", request.Message));

        // Set up SSE
        Response.ContentType = "text/event-stream";
        Response.Headers.Append("Cache-Control", "no-cache");
        Response.Headers.Append("Connection", "keep-alive");

        var fullResponse = new StringBuilder();

        try
        {
            // Stream LLM response
            await foreach (var token in _llmService.StreamChatCompletionAsync(
                review.Reviewer.SystemPrompt,
                messages,
                HttpContext.RequestAborted))
            {
                fullResponse.Append(token);

                // Send token via SSE
                var sseData = JsonSerializer.Serialize(new { type = "token", content = token });
                await Response.WriteAsync($"data: {sseData}\n\n", HttpContext.RequestAborted);
                await Response.Body.FlushAsync(HttpContext.RequestAborted);
            }

            // Save reviewer response
            await _sessionService.AddReviewerMessageAsync(sessionId, reviewSeq, fullResponse.ToString());

            // Send done event
            var doneData = JsonSerializer.Serialize(new { type = "done", message = fullResponse.ToString() });
            await Response.WriteAsync($"data: {doneData}\n\n", HttpContext.RequestAborted);
            await Response.Body.FlushAsync(HttpContext.RequestAborted);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during chat streaming for session {SessionId}, review {ReviewSeq}",
                sessionId, reviewSeq);

            var errorData = JsonSerializer.Serialize(new { type = "error", content = ex.Message });
            await Response.WriteAsync($"data: {errorData}\n\n", HttpContext.RequestAborted);
            await Response.Body.FlushAsync(HttpContext.RequestAborted);
        }
    }
}
