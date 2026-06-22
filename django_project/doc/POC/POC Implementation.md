# POC Implementation Plan

## Scope And Constraints

- Stack: Python, Django, PostgreSQL.
- Editor: Monaco Editor embedded in a Django template.
- AI integration: LangChain plus Langfuse instrumentation.
- POC simplification: workspace files are flat; `WorkspaceFile.parent_id` is stored but ignored in behavior.
- Data model baseline: `Users`, `Katas`, `AI_Reviewers`, `Kata_Reviewers`, `Sessions`, `Workspace_Files`, `Chat_Messages`, and `Ratings` from the ERD.

## Delivery Sequence

### Step 1. Platform bootstrap, security baseline, and CI gates

- Objective: create the Django project, configure PostgreSQL connectivity, add environment-based settings, enforce HTTPS-aware deployment settings, and establish CI quality gates before feature work starts.
- Implementation:
   - Initialize Django apps for `accounts`, `katas`, `sessions`, `reviews`, and `ui`.
   - Configure environment-driven settings for database, secret key, and LLM credentials.
   - Enable secure cookies, CSRF protection, allowed hosts, and reverse-proxy HTTPS handling.
   - Add CI jobs for tests, linting, migrations, and SAST with a fail-on-high-or-critical rule.
- Referenced ACs: `NFR04_AC_1`, `NFR11_AC_1`, `NFR13_AC_1`.
- Checkpoint: a new environment can boot from environment variables only, and CI rejects insecure or vulnerable changes.
- Verification:
   - Deploy to a staging environment behind HTTPS and confirm HTTP requests redirect to HTTPS.
   - Remove one required environment variable and confirm startup fails fast with a clear configuration error.
   - Run the CI pipeline and confirm SAST is mandatory for merge.

### Step 2. Domain schema, migrations, and seed data

- Objective: implement the POC schema from the ERD so every later phase has durable storage for users, kata catalog, sessions, editor files, review outputs, chat logs, and ratings.
- Implementation:
   - Create Django models and migrations for the ERD entities.
   - Model a session phase enum to support `design`, `review`, `discussion`, `revision`, and `rating/result` transitions.
   - Seed at least a small kata catalog and reviewer-persona assignments for local/demo environments.
   - Keep workspace storage flat for the POC and ignore nested directory behavior.
- Referenced ACs: `FR01_AC_1`, `FR01_AC_2`, `FR02_AC_2`, `FR52_AC_1`, `NFR03_AC_1`.
- Checkpoint: the database can create, relate, and retrieve every record needed for the end-to-end journey.
- Verification:
   - Run migrations on an empty database.
   - Seed demo data and confirm katas, reviewers, and their associations are present.
   - Execute persistence tests for sessions, workspace files, chat messages, and ratings.

### Step 3. Authentication, authorization, and account hardening

- Objective: deliver registration and login while protecting every authenticated surface in both UI and API layers.
- Implementation:
   - Build registration, login, logout, and session/token handling for web requests and protected APIs.
   - Use Django password hashing with Argon2 or bcrypt-compatible OWASP-approved settings.
   - Add login failure counting and temporary lockout for repeated failures.
   - Apply authentication middleware/decorators to all kata, session, review, and results endpoints.
- Referenced ACs: `FR06_AC_1`, `FR06_AC_2`, `FR06_AC_3`, `NFR01_AC_1`, `NFR01_AC_2`, `NFR12_AC_1`.
- Checkpoint: valid users reach the dashboard, invalid users are blocked, and protected resources are inaccessible without valid authentication.
- Verification:
   - Feature tests for registration success, login success, invalid credential rejection, and logout.
   - Security tests for unauthenticated access returning `401` or redirecting to login as designed.
   - Account lockout tests after the configured failed-login threshold.
   - Password storage inspection confirming hashes, salts, and no plaintext persistence.

### Step 4. Dashboard and kata catalog flow

- Objective: expose the first user-facing value by listing available katas and supporting the empty-catalog case cleanly.
- Implementation:
   - Build the dashboard view and kata list API/query layer.
   - Render formatted kata cards or rows with enough metadata to start a session.
   - Provide an explicit empty state when no katas exist.
- Referenced ACs: `FR01_AC_1`, `FR01_AC_2`.
- Checkpoint: the dashboard is usable for both demo data and an empty environment.
- Verification:
   - UI test for populated dashboard rendering.
   - UI test for empty-state rendering when the kata table is empty.
   - Query test confirming all active katas are returned exactly once.

### Step 5. Session creation and server-side phase control

- Objective: initialize sessions safely and make the server the single source of truth for allowed phase transitions.
- Implementation:
   - Add a `Start Session` action from a kata detail or dashboard flow.
   - Detect an existing active session per user and kata, then offer resume or discard behavior.
   - Persist current phase on the session record and centralize transition rules in a service layer.
   - Reject illegal client requests that attempt to skip required phases.
- Referenced ACs: `FR02_AC_1`, `FR02_AC_2`, `NFR03_AC_1`, `NFR03_AC_2`, `NFR01_AC_1`.
- Checkpoint: a session starts exactly once per chosen path, and clients cannot bypass the expected workflow.
- Verification:
   - Feature tests for start-session success and redirect to the design phase.
   - Tests for resume/discard behavior when an active session already exists.
   - API tests proving invalid phase-jump requests are rejected and do not mutate session state.

### Step 6. Design workspace, save flow, and editor safety

- Objective: deliver the text-based whiteboard experience and durable save behavior for the plan phase.
- Implementation:
   - Embed Monaco Editor in the Django template and load the current session workspace file.
   - Implement create/update/save endpoints for the primary design document.
   - Sanitize rendered content and any server-side preview path to prevent script execution.
   - Add validation for empty or whitespace-only designs before phase completion.
- Referenced ACs: `FR11_AC_1`, `FR11_AC_2`, `FR13_AC_2`, `FR52_AC_1`.
- Checkpoint: users can write, edit, and save safely, and the system blocks unsafe or empty completion attempts.
- Verification:
   - UI test for loading, editing, and saving the design text.
   - Persistence test verifying design updates survive page reloads.
   - Security test submitting an XSS payload and confirming it is stored/rendered safely.
   - Validation test confirming empty designs cannot finish the phase.

### Step 7. Content moderation gate and plan-phase completion

- Objective: ensure content is screened before AI submission and that a valid design can move from planning into review.
- Implementation:
   - Add a moderation/filter service that evaluates design and chat payloads before LLM calls.
   - Allow benign content through and block prompt injections, hate speech, and hostile instructions.
   - Implement the `Finish Design` action to close the plan phase only after validation and moderation pass.
- Referenced ACs: `FR13_AC_1`, `NFR07_AC_1`, `NFR07_AC_2`, `NFR03_AC_1`.
- Checkpoint: only valid, policy-compliant designs can enter review.
- Verification:
   - Tests showing benign content proceeds to review.
   - Tests showing blocked content returns a policy violation without calling the LLM.
   - Feature test confirming `Finish Design` transitions the session from `design` to `review`.

### Step 8. AI review orchestration and resilient LLM integration

- Objective: generate reviewer feedback reliably and store the result in a form the discussion phase can consume.
- Implementation:
   - Build prompt assembly from kata context, design text, and reviewer persona definitions.
   - Call the LLM through LangChain and track request/response metadata in Langfuse.
   - Parse structured or semi-structured LLM output into stored review artifacts.
   - Handle timeouts or provider failures with retry-safe error reporting.
   - Save review outputs to workspace files and/or session review records for later display.
- Referenced ACs: `FR21_AC_1`, `FR21_AC_2`, `FR51_AC_1`, `FR52_AC_1`, `NFR13_AC_1`.
- Checkpoint: review generation works on valid input, and failures degrade gracefully without corrupting the session.
- Verification:
   - Integration tests with mocked LLM responses for normal parsing.
   - Failure-path tests for timeout or provider unavailability with a retry option surfaced to the user.
   - Persistence tests proving reviewer outputs are stored and linked to the session and reviewer.

### Step 9. Discussion phase activation and conversational feedback loop

- Objective: move the user automatically into discussion and support a sequential chat experience with persisted history.
- Implementation:
   - Transition the session automatically to discussion once review artifacts are stored.
   - Render a chatroom-like interface showing user messages and reviewer replies in order.
   - Validate non-empty messages before submission.
   - Persist every chat message with sender metadata and timestamps.
   - Reuse the moderation gate for user replies before sending them to AI reviewers.
- Referenced ACs: `FR31_AC_1`, `FR32_AC_1`, `FR32_AC_2`, `FR52_AC_1`, `NFR07_AC_1`, `NFR07_AC_2`.
- Checkpoint: review completion leads directly to discussion, and the conversation is traceable and recoverable.
- Verification:
   - Feature test confirming automatic transition from review to discussion.
   - UI test for sequential rendering of user and AI messages.
   - Validation test rejecting blank chat submissions.
   - Persistence test confirming chat history reloads correctly.

### Step 10. Revision loop, final evaluation, and results view

- Objective: let the user revise the design after discussion, then trigger final scoring and display the outcome clearly.
- Implementation:
   - Reopen the editor in revision mode with the current design content loaded.
   - Allow the user to update the design after discussion closes.
   - Trigger a final LLM evaluation workflow against the revised design.
   - Persist rating scores and feedback summaries per reviewer or per session, depending on the POC result model.
   - Build a results page that clearly presents score and summary feedback.
- Referenced ACs: `FR33_AC_1`, `FR41_AC_1`, `FR43_AC_1`, `FR52_AC_1`, `NFR03_AC_1`.
- Checkpoint: the user can complete the full loop from revision through final results without manual data repair.
- Verification:
   - Feature test for post-discussion editor access and save.
   - Integration test for final evaluation triggering and persistence.
   - UI test confirming rating score and summary render on the result page.

### Step 11. End-to-end readiness review

- Objective: confirm the POC behaves as one coherent flow and that all security and persistence gates remain intact.
- Implementation:
   - Run the full user journey from authentication through final rating.
   - Validate that every phase transition, save point, and AI interaction leaves recoverable state in PostgreSQL.
   - Review logs, error handling, and observability for AI failures and moderation blocks.
- Referenced ACs: `FR01_AC_1`, `FR02_AC_1`, `FR06_AC_1`, `FR11_AC_1`, `FR13_AC_1`, `FR21_AC_1`, `FR31_AC_1`, `FR32_AC_1`, `FR33_AC_1`, `FR41_AC_1`, `FR43_AC_1`, `FR51_AC_1`, `FR52_AC_1`, `NFR01_AC_1`, `NFR03_AC_1`, `NFR04_AC_1`, `NFR07_AC_1`, `NFR11_AC_1`, `NFR12_AC_1`, `NFR13_AC_1`.
- Checkpoint: the POC is demo-ready with documented known limitations only.
- Verification:
   - Execute a scripted end-to-end test suite in CI.
   - Run a manual staging walkthrough with seeded data and capture any residual gaps.

## AC Coverage Matrix

| AC | Planned In Step |
| --- | --- |
| FR01_AC_1 | 2, 4, 11 |
| FR01_AC_2 | 2, 4 |
| FR02_AC_1 | 5, 11 |
| FR02_AC_2 | 2, 5 |
| FR06_AC_1 | 3, 11 |
| FR06_AC_2 | 3 |
| FR06_AC_3 | 3 |
| FR11_AC_1 | 6, 11 |
| FR11_AC_2 | 6 |
| FR13_AC_1 | 7, 11 |
| FR13_AC_2 | 6 |
| FR21_AC_1 | 8, 11 |
| FR21_AC_2 | 8 |
| FR31_AC_1 | 9, 11 |
| FR32_AC_1 | 9, 11 |
| FR32_AC_2 | 9 |
| FR33_AC_1 | 10, 11 |
| FR41_AC_1 | 10, 11 |
| FR43_AC_1 | 10, 11 |
| FR51_AC_1 | 8, 11 |
| FR52_AC_1 | 2, 6, 8, 9, 10, 11 |
| NFR01_AC_1 | 3, 5, 11 |
| NFR01_AC_2 | 3 |
| NFR03_AC_1 | 2, 5, 7, 10, 11 |
| NFR03_AC_2 | 5 |
| NFR04_AC_1 | 1, 11 |
| NFR07_AC_1 | 7, 9, 11 |
| NFR07_AC_2 | 7, 9 |
| NFR11_AC_1 | 1, 11 |
| NFR12_AC_1 | 3, 11 |
| NFR13_AC_1 | 1, 8, 11 |

## POC Exit Criteria

- A user can authenticate, pick a kata, start or resume a session, write a design, finish planning, receive AI review, discuss feedback, revise the design, and view a final rating.
- The database retains design content, review outputs, chat history, phase state, and final ratings across page reloads and restarts.
- Server-side controls enforce authentication, phase order, moderation, password hashing, HTTPS deployment, and secret management.
- CI blocks releases when tests fail or SAST reports high or critical issues.