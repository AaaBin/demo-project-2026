using ArchKata.Core.Enums;

namespace ArchKata.Api.Models;

// Kata DTOs
public record CreateKataRequest(
    string Name,
    string Description,
    string Story,
    string Requirement,
    string Constraint
);

public record UpdateKataRequest(
    string? Description,
    string? Story,
    string? Requirement,
    string? Constraint
);

public record KataResponse(
    Guid Id,
    string Name,
    string Description,
    string Story,
    string Requirement,
    string Constraint
);

public record PaginatedResponse<T>(
    List<T> Data,
    int Total,
    int Page,
    int PageSize
);

// Reviewer DTOs
public record CreateReviewerRequest(
    string Name,
    string SystemPrompt
);

public record UpdateReviewerRequest(
    string? Name,
    string? SystemPrompt
);

public record ReviewerResponse(
    Guid ReviewerId,
    string Name,
    string SystemPrompt
);

// Session DTOs
public record CreateSessionRequest(
    Guid KataId
);

public record UpdateDesignRequest(
    string Content
);

public record SessionSummaryResponse(
    Guid Id,
    Guid UserId,
    string Phase,
    KataResponse Kata,
    DateTime CreatedAt
);

public record SessionResponse(
    Guid Id,
    Guid UserId,
    string Phase,
    KataResponse Kata,
    List<SessionDesignResponse> Design,
    List<SessionReviewResponse> Reviews,
    DateTime CreatedAt
);

public record SessionDesignResponse(
    int Seq,
    string Content
);

public record SessionReviewResponse(
    int Seq,
    ReviewerSnapshotResponse Reviewer,
    string Review,
    List<DiscussMessageResponse> Discuss,
    int Rating
);

public record ReviewerSnapshotResponse(
    Guid ReviewerId,
    string Name,
    string SystemPrompt
);

public record DiscussMessageResponse(
    int Seq,
    string Role,
    string Message,
    DateTime CreatedAt
);

public record TriggerPhaseResponse(
    Guid JobId
);

public record ChatMessageRequest(
    string Message
);

public record JobStatusResponse(
    Guid JobId,
    string Status,
    Guid SessionId,
    string CurrentPhase,
    string? Error
);
