using ArchKata.Core.Entities;
using ArchKata.Core.Enums;
using ArchKata.Core.Interfaces;
using ArchKata.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ArchKata.Infrastructure.Jobs;

/// <summary>
/// Background job handler for phase transitions.
/// </summary>
public class PhaseTransitionJobHandler
{
    private readonly ArchKataDbContext _dbContext;
    private readonly ILlmService _llmService;
    private readonly ILogger<PhaseTransitionJobHandler> _logger;

    public PhaseTransitionJobHandler(
        ArchKataDbContext dbContext,
        ILlmService llmService,
        ILogger<PhaseTransitionJobHandler> logger)
    {
        _dbContext = dbContext;
        _llmService = llmService;
        _logger = logger;
    }

    /// <summary>
    /// Execute a phase transition job.
    /// </summary>
    public async Task ExecuteAsync(Guid jobId)
    {
        var job = await _dbContext.PhaseTransitionJobs
            .FirstOrDefaultAsync(j => j.JobId == jobId);

        if (job == null)
        {
            _logger.LogError("Job {JobId} not found", jobId);
            return;
        }

        if (job.Status != JobStatus.Pending && job.Status != JobStatus.Failed)
        {
            _logger.LogWarning("Job {JobId} is not in Pending or Failed state, current state: {Status}", jobId, job.Status);
            return;
        }

        try
        {
            // Update job status to Processing
            job.Status = JobStatus.Processing;
            job.StartedAt = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync();

            _logger.LogInformation("Starting job {JobId} for session {SessionId}: {FromPhase} -> {ToPhase}",
                jobId, job.SessionId, job.FromPhase, job.ToPhase);

            // Execute the appropriate job based on target phase
            switch (job.ToPhase)
            {
                case SessionPhase.Review:
                    await ExecuteReviewJobAsync(job.SessionId);
                    break;
                case SessionPhase.Revision:
                    await ExecuteRevisionTransitionAsync(job.SessionId);
                    break;
                case SessionPhase.Rating:
                    await ExecuteRatingJobAsync(job.SessionId);
                    break;
                default:
                    throw new InvalidOperationException($"No job handler for phase {job.ToPhase}");
            }

            // Mark job as completed
            job.Status = JobStatus.Completed;
            job.CompletedAt = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync();

            _logger.LogInformation("Job {JobId} completed successfully", jobId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Job {JobId} failed", jobId);

            job.Status = JobStatus.Failed;
            job.Error = ex.Message;
            job.CompletedAt = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Execute the review job - generate reviews from all reviewers.
    /// </summary>
    private async Task ExecuteReviewJobAsync(Guid sessionId)
    {
        var session = await _dbContext.Sessions
            .Include(s => s.Kata)
            .FirstOrDefaultAsync(s => s.Id == sessionId);

        if (session == null)
        {
            throw new InvalidOperationException($"Session {sessionId} not found");
        }

        if (session.Phase != SessionPhase.Design)
        {
            throw new InvalidOperationException($"Session {sessionId} is not in Design phase");
        }

        if (session.Design.Count == 0)
        {
            throw new InvalidOperationException($"Session {sessionId} has no design to review");
        }

        // Get all active reviewers
        var reviewers = await _dbContext.Reviewers.ToListAsync();

        if (reviewers.Count == 0)
        {
            _logger.LogWarning("No reviewers found for session {SessionId}", sessionId);
            // Still advance the phase even if no reviewers
        }

        // Get the latest design
        var latestDesign = session.Design.OrderByDescending(d => d.Seq).First();

        var newReviews = new List<SessionReview>();

        // Generate reviews from each reviewer
        foreach (var reviewer in reviewers)
        {
            _logger.LogInformation("Generating review for session {SessionId} from reviewer {ReviewerId}",
                sessionId, reviewer.ReviewerId);

            var prompt = BuildReviewPrompt(session.Kata, latestDesign.Content);
            var messages = new List<ChatMessage>
            {
                new("user", prompt)
            };

            var reviewText = await _llmService.GetChatCompletionAsync(
                reviewer.SystemPrompt,
                messages);

            var newReview = new SessionReview
            {
                Seq = session.Reviews.Count + newReviews.Count + 1,
                Reviewer = new ReviewerSnapshot
                {
                    ReviewerId = reviewer.ReviewerId,
                    Name = reviewer.Name,
                    SystemPrompt = reviewer.SystemPrompt
                },
                Review = reviewText,
                Discuss = new List<DiscussMessage>(),
                Rating = 0 // Rating will be filled in Rating phase
            };

            newReviews.Add(newReview);
        }

        // Add all reviews to the session
        foreach (var review in newReviews)
        {
            session.Reviews.Add(review);
        }

        // Advance phase to Discussion (interim phases auto-advance, but Review needs to go to Discussion)
        session.Phase = SessionPhase.Discussion;

        await _dbContext.SaveChangesAsync();

        _logger.LogInformation("Generated {Count} reviews for session {SessionId}", newReviews.Count, sessionId);
    }

    /// <summary>
    /// Execute the rating job - generate ratings from all reviewers.
    /// </summary>
    private async Task ExecuteRatingJobAsync(Guid sessionId)
    {
        var session = await _dbContext.Sessions
            .Include(s => s.Kata)
            .FirstOrDefaultAsync(s => s.Id == sessionId);

        if (session == null)
        {
            throw new InvalidOperationException($"Session {sessionId} not found");
        }

        if (session.Phase != SessionPhase.Revision)
        {
            throw new InvalidOperationException($"Session {sessionId} is not in Revision phase");
        }

        if (session.Reviews.Count == 0)
        {
            _logger.LogWarning("No reviews found for session {SessionId}", sessionId);
            session.Phase = SessionPhase.Complete;
            await _dbContext.SaveChangesAsync();
            return;
        }

        // Get all design versions for context
        var allDesigns = session.Design.OrderBy(d => d.Seq).ToList();
        var designHistory = string.Join("\n\n---\n\n", allDesigns.Select((d, i) => 
            $"Version {i + 1}:\n{d.Content}"));

        // Generate ratings for each review
        foreach (var review in session.Reviews)
        {
            _logger.LogInformation("Generating rating for session {SessionId}, review {ReviewSeq}",
                sessionId, review.Seq);

            var prompt = BuildRatingPrompt(session.Kata, designHistory, review);

            var messages = new List<ChatMessage>
            {
                new("user", prompt)
            };

            var ratingText = await _llmService.GetChatCompletionAsync(
                review.Reviewer.SystemPrompt,
                messages);

            // Parse rating from response (expecting format like "Rating: 7/10" or just "7")
            var rating = ParseRating(ratingText);

            review.Rating = rating;
        }

        // Advance phase to Complete
        session.Phase = SessionPhase.Complete;

        await _dbContext.SaveChangesAsync();

        _logger.LogInformation("Generated ratings for session {SessionId}", sessionId);
    }

    /// <summary>
    /// Execute the revision transition - advance the session to Revision phase.
    /// </summary>
    private async Task ExecuteRevisionTransitionAsync(Guid sessionId)
    {
        var session = await _dbContext.Sessions
            .FirstOrDefaultAsync(s => s.Id == sessionId);

        if (session == null)
        {
            throw new InvalidOperationException($"Session {sessionId} not found");
        }

        if (session.Phase != SessionPhase.Discussion)
        {
            throw new InvalidOperationException($"Session {sessionId} is not in Discussion phase");
        }

        // Advance phase to Revision
        session.Phase = SessionPhase.Revision;

        await _dbContext.SaveChangesAsync();

        _logger.LogInformation("Transitioned session {SessionId} to Revision phase", sessionId);
    }

    private string BuildReviewPrompt(Kata kata, string design)
    {
        return $@"Please review the following architecture design for this kata:

**Kata: {kata.Name}**

**Description:**
{kata.Description}

**User Story:**
{kata.Story}

**Requirements:**
{kata.Requirement}

**Constraints:**
{kata.Constraint}

**Submitted Design:**
{design}

Please provide a detailed architectural review covering:
1. How well the design addresses the requirements
2. Architectural patterns and their appropriateness
3. Scalability and performance considerations
4. Security and reliability concerns
5. Trade-offs and potential issues
6. Suggestions for improvement

Be constructive, specific, and provide actionable feedback.";
    }

    private string BuildRatingPrompt(Kata kata, string designHistory, SessionReview review)
    {
        var discussionContext = review.Discuss.Count > 0
            ? $"\n\n**Discussion Summary:**\n{string.Join("\n", review.Discuss.Select(m => $"[{m.Role}]: {m.Message}"))}"
            : "";

        return $@"Please provide a final rating for the architecture design.

**Kata: {kata.Name}**

**Design Evolution:**
{designHistory}

**Your Previous Review:**
{review.Review}
{discussionContext}

Based on the final design and the discussion, provide a rating from 1-10 where:
- 1-3: Major flaws, does not meet requirements
- 4-5: Meets basic requirements but has significant issues
- 6-7: Good design with minor issues
- 8-9: Excellent design, well thought out
- 10: Outstanding, production-ready design

Provide your rating as a single number (1-10) followed by a brief justification.
Format: Rating: X/10
Justification: ...";
    }

    private int ParseRating(string ratingText)
    {
        // Try to find "Rating: X" or "X/10" pattern
        var patterns = new[]
        {
            @"Rating:\s*(\d+)",
            @"(\d+)\s*/\s*10",
            @"^(\d+)$"
        };

        foreach (var pattern in patterns)
        {
            var match = System.Text.RegularExpressions.Regex.Match(ratingText, pattern);
            if (match.Success && int.TryParse(match.Groups[1].Value, out var rating))
            {
                return Math.Clamp(rating, 1, 10);
            }
        }

        // Default to 5 if parsing fails
        _logger.LogWarning("Failed to parse rating from text: {RatingText}", ratingText);
        return 5;
    }
}
