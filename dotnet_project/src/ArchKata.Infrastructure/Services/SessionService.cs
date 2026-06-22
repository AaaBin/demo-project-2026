using ArchKata.Core.Entities;
using ArchKata.Core.Enums;
using ArchKata.Core.Interfaces;
using ArchKata.Core.StateMachine;
using ArchKata.Infrastructure.Data;
using ArchKata.Infrastructure.Jobs;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ArchKata.Infrastructure.Services;

/// <summary>
/// Implementation of session management service.
/// </summary>
public class SessionService : ISessionService
{
    private readonly ArchKataDbContext _context;
    private readonly ILogger<SessionService> _logger;

    public SessionService(ArchKataDbContext context, ILogger<SessionService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<(List<SessionSummary> Data, int Total)> GetSessionsAsync(Guid userId, int page, int pageSize)
    {
        var query = _context.Sessions
            .Include(s => s.Kata)
            .Where(s => s.UserId == userId);

        var total = await query.CountAsync();

        var sessions = await query
            .OrderByDescending(s => s.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var summaries = sessions.Select(s => new SessionSummary
        {
            Id = s.Id,
            UserId = s.UserId,
            Phase = s.Phase,
            Kata = s.Kata,
            CreatedAt = s.CreatedAt
        }).ToList();

        return (summaries, total);
    }

    public async Task<Session?> GetSessionByIdAsync(Guid sessionId, Guid userId)
    {
        var session = await _context.Sessions
            .Include(s => s.Kata)
            .FirstOrDefaultAsync(s => s.Id == sessionId);

        if (session == null || session.UserId != userId)
        {
            return null;
        }

        return session;
    }

    public async Task<Session> CreateSessionAsync(Guid userId, Guid kataId)
    {
        var kata = await _context.Katas.FindAsync(kataId);
        if (kata == null)
        {
            throw new InvalidOperationException($"Kata {kataId} not found");
        }

        var session = new Session
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Phase = SessionPhase.Design,
            Kata = kata,
            Design = new List<SessionDesign>(),
            Reviews = new List<SessionReview>(),
            CreatedAt = DateTime.UtcNow
        };

        _context.Sessions.Add(session);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Created session {SessionId} for user {UserId} with kata {KataId}", 
            session.Id, userId, kataId);

        return session;
    }

    public async Task<SessionDesign?> UpdateDesignAsync(Guid sessionId, Guid userId, string content)
    {
        var session = await _context.Sessions
            .FirstOrDefaultAsync(s => s.Id == sessionId);

        if (session == null || session.UserId != userId)
        {
            return null;
        }

        // Validate phase allows design updates
        if (!PhaseTransitionValidator.CanUpdateDesign(session.Phase))
        {
            throw new InvalidOperationException(
                $"Cannot update design in phase {session.Phase}. Design updates are only allowed in Design or Revision phases.");
        }

        // Create new design version
        var newSeq = session.Design.Count > 0 ? session.Design.Max(d => d.Seq) + 1 : 1;
        var design = new SessionDesign
        {
            Seq = newSeq,
            Content = content
        };

        session.Design.Add(design);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Updated design for session {SessionId}, version {Seq}", sessionId, newSeq);

        return design;
    }

    public async Task<Guid?> TriggerPhaseTransitionAsync(Guid sessionId, Guid userId)
    {
        var session = await _context.Sessions
            .FirstOrDefaultAsync(s => s.Id == sessionId);

        if (session == null || session.UserId != userId)
        {
            return null;
        }

        // Validate phase can be triggered
        if (!PhaseTransitionValidator.CanUserTriggerTransition(session.Phase))
        {
            throw new InvalidOperationException(
                $"Cannot trigger transition from phase {session.Phase}. This phase is either interim or final.");
        }

        // Additional validation: must have design to transition from Design phase
        if (session.Phase == SessionPhase.Design && session.Design.Count == 0)
        {
            throw new InvalidOperationException("Cannot transition to Review phase without submitting a design");
        }

        var nextPhase = PhaseTransitionValidator.GetNextPhase(session.Phase);

        // Create phase transition job
        var job = new PhaseTransitionJob
        {
            JobId = Guid.NewGuid(),
            SessionId = sessionId,
            Status = JobStatus.Pending,
            FromPhase = session.Phase,
            ToPhase = nextPhase,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.PhaseTransitionJobs.Add(job);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Created phase transition job {JobId} for session {SessionId}: {FromPhase} -> {ToPhase}",
            job.JobId, sessionId, session.Phase, nextPhase);

        // Enqueue background job in Hangfire
        BackgroundJob.Enqueue<PhaseTransitionJobHandler>(x => x.ExecuteAsync(job.JobId));

        return job.JobId;
    }

    public async Task<bool> AddUserMessageAsync(Guid sessionId, Guid userId, int reviewSeq, string message)
    {
        var session = await _context.Sessions
            .FirstOrDefaultAsync(s => s.Id == sessionId);

        if (session == null || session.UserId != userId)
        {
            return false;
        }

        // Validate phase allows discussion
        if (!PhaseTransitionValidator.CanDiscuss(session.Phase))
        {
            throw new InvalidOperationException(
                $"Cannot discuss in phase {session.Phase}. Discussion is only allowed in Discussion phase.");
        }

        var review = session.Reviews.FirstOrDefault(r => r.Seq == reviewSeq);
        if (review == null)
        {
            return false;
        }

        var newSeq = review.Discuss.Count > 0 ? review.Discuss.Max(d => d.Seq) + 1 : 1;
        var discussMessage = new DiscussMessage
        {
            Seq = newSeq,
            Role = MessageRole.User,
            Message = message,
            CreatedAt = DateTime.UtcNow
        };

        review.Discuss.Add(discussMessage);
        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<bool> AddReviewerMessageAsync(Guid sessionId, int reviewSeq, string message)
    {
        var session = await _context.Sessions
            .FirstOrDefaultAsync(s => s.Id == sessionId);

        if (session == null)
        {
            return false;
        }

        var review = session.Reviews.FirstOrDefault(r => r.Seq == reviewSeq);
        if (review == null)
        {
            return false;
        }

        var newSeq = review.Discuss.Count > 0 ? review.Discuss.Max(d => d.Seq) + 1 : 1;
        var discussMessage = new DiscussMessage
        {
            Seq = newSeq,
            Role = MessageRole.Reviewer,
            Message = message,
            CreatedAt = DateTime.UtcNow
        };

        review.Discuss.Add(discussMessage);
        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<JobDetails?> GetJobDetailsAsync(Guid jobId)
    {
        var job = await _context.PhaseTransitionJobs
            .FirstOrDefaultAsync(j => j.JobId == jobId);

        if (job == null)
        {
            return null;
        }

        // Get the current session to retrieve current phase
        var session = await _context.Sessions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == job.SessionId);

        return new JobDetails
        {
            JobId = job.JobId,
            SessionId = job.SessionId,
            Status = job.Status,
            CurrentPhase = session?.Phase ?? job.ToPhase,
            FromPhase = job.FromPhase,
            ToPhase = job.ToPhase,
            Error = job.Error,
            CreatedAt = job.CreatedAt,
            StartedAt = job.StartedAt,
            CompletedAt = job.CompletedAt
        };
    }
}
