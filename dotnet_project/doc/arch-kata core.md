# arch-kata core

a backend-only system for arch-kata

Scope: focus on core function like kata management, reviewer management and session progress.

- Simple cookie-based authentication.

- Just use user_id for identify only. User data management is not in this scope.

---

Project Goal: Let user practice for software system architecture design by leveraging LLM for reviewing, discussing and rating architecture.

arch-kata → Terminology

---

## NR → API

- FR01:Must provide list for displaying all katas

   [\[API\] Read kata.md](./[API]%20Read%20kata.md)

- FR02:Must provide function for users starting a new session.

   [\[API\] Create session.md](./[API]%20Create%20session.md)

- FR03:Should have a list view for exist session.

   FR04:Should let user resume exist and unfinished session

   FR43:Must provide a view for display rating result

   [\[API\] Read session.md](./[API]%20Read%20session.md)

- FR05:Can generate new kata

   [\[API\] Create kata.md](./[API]%20Create%20kata.md)

   [\[API\] Update kata.md](./[API]%20Update%20kata.md)

   [\[API\] Delete kata.md](./[API]%20Delete%20kata.md)

- FR11:Must display “whiteboard“ for user. Allow user create/update the design.(Text-based editor)

   FR33:User must be able to modify the design when the discussion end.

   [\[API\] Update design.md](./[API]%20Update%20design.md)

- FR13:Must end plan phase when user’s design is finished

   FR21:Must review the design by AI reviewer(LLM). Reviewers must generate comments and questions or challange the design.

   FR31:Must start discussion phase when review phase ends

   FR41:AI must rate the design after discussion phase end.

   [\[API\] Trigger phase.md](./[API]%20Trigger%20phase.md)

- FR22:AI Reviewers should examine the kata-requirements in different perspectives/personality.

   FR23:User can set reviews parameters like personality

   [\[API\] Create reviewer.md](./[API]%20Create%20reviewer.md)

   [\[API\] Read reviewer.md](./[API]%20Read%20reviewer.md)

   [\[API\] Update reviewer.md](./[API]%20Update%20reviewer.md)

   [\[API\] Delete reviewer.md](./[API]%20Delete%20reviewer.md)

- FR32:Must provide interactively/conversational discuss interface(chatroom-like) let user answer 

   FR51:System must be able to call LLM and get respond.

   [\[API\] Chat with reviewer.md](./[API]%20Chat%20with%20reviewer.md)

## NFR

- NFR01:Only authenticated user can use this system

   Use cookie-based authentication

- NFR03:User must follow the “design, review, discussion and rating” flow. 

   Implement phases transition state machine

- NFR07:System must implement filter to refucing to service hostility content.

   Use Text moderation feature provided by Cloud Natural Language API

- NFR11:System must pass SAST with 0 high level vulnerability










