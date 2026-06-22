# Implementation Plan: arch-kata Backend Service (C# .NET 10)

Backend-only system for practicing software architecture design. Users create sessions based on katas (architecture challenges), submit designs, and receive AI-powered reviews, discussions, and ratings through a state-driven workflow.

## Steps

### Phase 1: Project Setup & Infrastructure (parallel-capable)
1. Initialize .NET 10 Web API project with solution structure
2. Configure PostgreSQL/SQL Server with Entity Framework Core 10 (*parallel with step 1*)
3. Set up Docker Compose for LiteLLM proxy with langfuse integration (*parallel with step 1-2*)
4. Configure authentication middleware for cookie-based auth with user_id extraction (*depends on step 1*)

### Phase 2: Domain Models & Database
5. Implement domain entities (Kata, Session, SessionDesign, SessionReview, Reviewer, DiscussMessage)
6. Configure EF Core DbContext with entity relationships and indexes (*depends on step 5*)
7. Create database migrations and seed data (*depends on step 6*)

### Phase 3: Core API - Kata Management Module
8. Implement KataController with CRUD endpoints (GET /katas, POST /katas, PATCH /katas/:id, DELETE /katas/:id)
9. Add admin authorization attribute/filter (*parallel with step 8*)
10. Implement pagination and filtering for kata listing (*depends on step 8*)

### Phase 4: Core API - Reviewer Management Module
11. Implement ReviewerController with CRUD endpoints (GET /reviewers, POST /reviewers, PATCH /reviewers/:id, DELETE /reviewers/:id)
12. Apply admin authorization to all reviewer endpoints (*depends on step 11*)

### Phase 5: Core API - Session Management (Complex)
13. Implement SessionController with create and read endpoints (POST /sessions, GET /sessions, GET /sessions/:id)
14. Implement design update endpoint POST /sessions/:id/design with phase validation (design/revision only) (*depends on step 13*)
15. Implement phase validation middleware/filter for session operations (*parallel with step 14*)

### Phase 6: LLM Integration Module
16. Create LLM service abstraction for LiteLLM proxy communication
17. Implement retry logic and circuit breaker pattern (Polly library) (*depends on step 16*)
18. Configure content moderation integration with Cloud Natural Language API (*depends on step 16*)
19. Implement SSE streaming for chat responses (*parallel with step 17-18*)

### Phase 7: Chat & Discussion
20. Implement chat endpoint POST /sessions/:id/reviews/:seq/chat with SSE streaming (*depends on steps 14, 16, 19*)
21. Add discussion message persistence (user and reviewer messages) (*depends on step 20*)

### Phase 8: Background Job System - Phase Transitions
22. Set up background job processing (Hangfire or custom queue with hosted service)
23. Implement phase transition state machine validator (*parallel with step 22*)
24. Implement trigger endpoint POST /sessions/:id/trigger that enqueues jobs (*depends on steps 22, 23*)
25. Implement job status endpoint GET /sessions/status?job_id=xxx (*depends on step 22*)

### Phase 9: Phase Transition Jobs (LLM-powered)
26. Implement review job: design→review→discussion phase (calls LLM for all reviewers in parallel) (*depends on steps 16, 22, 23*)
27. Implement rating job: revision→rating→complete phase (calls LLM for all reviewers in parallel) (*depends on steps 16, 22, 23*)
28. Add automatic phase advancement after interim phases complete (*depends on steps 26, 27*)

### Phase 10: Security & Quality
29. Implement input validation using FluentValidation or Data Annotations
30. Add global exception handling middleware (*parallel with step 29*)
31. Configure CORS and security headers (*parallel with step 29-30*)
32. Run SAST scan (SonarQube/GitHub Advanced Security) and fix high vulnerabilities (*depends on all implementation steps*)

### Phase 11: Testing & Documentation
33. Write unit tests for business logic (services, state machine) (*can start after step 23*)
34. Write integration tests for API endpoints (*can start after step 25*)
35. Generate OpenAPI/Swagger documentation (*depends on all API implementation*)
36. Document deployment configuration (appsettings, environment variables, Docker)

## Relevant Files (to be created)

### Project Structure
```
ArchKata.sln                        # Solution file
ArchKata.Api/                       # Web API project
├── Controllers/
│   ├── KataController.cs
│   ├── ReviewerController.cs
│   └── SessionController.cs
├── Models/                         # Request/response DTOs
├── Middleware/
│   ├── AuthenticationMiddleware.cs
│   ├── ExceptionHandlingMiddleware.cs
│   └── PhaseValidationMiddleware.cs
└── Program.cs

ArchKata.Core/                      # Domain logic
├── Entities/
│   ├── Kata.cs
│   ├── Session.cs
│   ├── SessionDesign.cs
│   ├── SessionReview.cs
│   ├── Reviewer.cs
│   └── DiscussMessage.cs
├── Enums/
│   └── SessionPhase.cs
├── Interfaces/
│   ├── IKataService.cs
│   ├── IReviewerService.cs
│   ├── ISessionService.cs
│   └── ILlmService.cs
├── Services/
│   ├── KataService.cs
│   ├── ReviewerService.cs
│   └── SessionService.cs
└── StateMachine/
    └── PhaseTransitionValidator.cs

ArchKata.Infrastructure/            # Data access & external services
├── Data/
│   ├── ArchKataDbContext.cs
│   ├── Migrations/
│   └── Repositories/
├── LLM/
│   ├── LiteLLMClient.cs
│   └── ContentModerationService.cs
└── Jobs/
    ├── PhaseTransitionJob.cs
    ├── ReviewJob.cs
    └── RatingJob.cs

ArchKata.Tests/                     # Unit and integration tests
├── UnitTests/
└── IntegrationTests/

docker-compose.yml                  # LiteLLM proxy, langfuse, database
Dockerfile                          # API containerization
appsettings.json                    # Configuration
appsettings.Development.json
```

### Key Configuration Files
- `appsettings.json` - Database connection, LiteLLM proxy URL, Cloud Natural Language API keys
- `docker-compose.yml` - LiteLLM proxy with litellm_content_filter enabled, langfuse, PostgreSQL

## Verification Steps

1. **Unit Tests**: Run `dotnet test` - all service and state machine tests pass
2. **Integration Tests**: API endpoint tests with in-memory database - all CRUD operations work
3. **State Machine**: Verify phase transitions follow the state diagram (design→review→discussion→revision→rating→complete)
4. **LLM Integration**: Test LiteLLM proxy connection, streaming SSE responses, and content moderation
5. **Authentication**: Verify cookie-based auth middleware extracts user_id and blocks unauthenticated requests
6. **Admin Authorization**: Confirm non-admin users receive 403 for kata/reviewer CRUD operations
7. **Background Jobs**: Trigger phase transitions and verify job status polling works
8. **SAST Scan**: Run security scan and confirm 0 high-level vulnerabilities
9. **API Documentation**: Verify Swagger UI displays all endpoints with correct schemas
10. **Load Testing**: Basic performance test for chat streaming with multiple concurrent requests

## Decisions & Recommendations

### Technology Choices
- **Database**: PostgreSQL recommended for better JSON support (session.design[], reviews[]) but SQL Server also works
- **Background Jobs**: Hangfire recommended for job persistence, retry mechanism, and monitoring UI
- **Authentication**: Cookie-based auth middleware reads user_id and admin role from claims
- **LLM Proxy**: LiteLLM runs in Docker with environment variable config for API keys
- **Content Moderation**: Google Cloud Natural Language API integrated at LLM service layer
- **Resilience**: Polly library for retry and circuit breaker patterns

### Design Decisions
- **State Machine**: Explicit enum for phases with validation service before database updates
- **SSE Implementation**: ASP.NET Core Response.WriteAsync with Content-Type: text/event-stream
- **Versioning**: Design content is append-only (session_design.seq auto-increments)
- **Authorization**: Attribute-based authorization for admin-only endpoints
- **Error Handling**: Global exception middleware for consistent error responses

### Included in Scope
- All API endpoints as specified in documentation
- Cookie-based authentication with user_id and admin role
- State machine enforcement for session phases
- LLM integration for reviews, discussions, and ratings
- Background job system for async phase transitions
- Content moderation using Cloud Natural Language API
- Basic pagination for list endpoints
- Input validation
- Error handling
- OpenAPI/Swagger documentation

### Excluded from Scope
- User management system (registration, login, password reset)
- Frontend/UI implementation
- Advanced features (webhooks, notifications, real-time updates beyond SSE)
- Multi-tenancy or organization support
- Comprehensive audit logging beyond basic application logs
- Rate limiting (should be added for production)
- Caching layer
- CDN integration

## Further Considerations

1. **Database Choice**: 
   - PostgreSQL (better JSON support with JSONB) vs SQL Server (enterprise familiarity)?
   - **Recommendation**: PostgreSQL for flexibility with JSONB columns

2. **Background Job Framework**: 
   - Hangfire (robust, UI dashboard, retries) vs Custom Queue with IHostedService (lightweight, simple)?
   - **Recommendation**: Hangfire for reliability and monitoring capabilities

3. **LLM Error Handling**: If all reviewers fail during review phase:
   - **Option A**: Mark job as failed and require manual retry
   - **Option B**: Retry automatically with exponential backoff (max 3 retries)
   - **Option C**: Partially complete with warnings for failed reviewers
   - **Recommendation**: Option B with max 3 retries for transient errors

## Phase State Diagram

```
[*] → DesignPhase: Start Session
DesignPhase → DesignPhase: Update design
DesignPhase → ReviewPhase: Design finished (trigger)
ReviewPhase → DiscussionPhase: All reviews complete (auto)
DiscussionPhase → DiscussionPhase: Chat with reviewers
DiscussionPhase → RevisionPhase: Discussion ends (trigger)
RevisionPhase → RevisionPhase: Update design
RevisionPhase → RatingPhase: Revision ends (trigger)
RatingPhase → [*]: All ratings complete (auto)
```

**Interim Phases** (auto-advance): ReviewPhase, RatingPhase  
**User-triggered Phases**: DesignPhase, DiscussionPhase, RevisionPhase
