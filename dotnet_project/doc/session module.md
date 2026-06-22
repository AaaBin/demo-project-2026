# session module

Session is the core of this arch kata system. User starts a design practice by creating a session and updates the desired architecture by update design of session. Session phase transition can be triggered and transition will be constrained by a explicit state machine. Reviewing and rating operations are executed between phase transition.

### State Diagram

```mermaid:preview
stateDiagram-v2
    [*] --> DesignPhase : Start Session
    DesignPhase --> ReviewPhase : Design is finished
    DesignPhase --> DesignPhase : Update design
    ReviewPhase --> DiscussionPhase : All review ends
    DiscussionPhase --> RevisionPhase : Discussion ends
    DiscussionPhase --> DiscussionPhase : Discuss design
    RevisionPhase --> RatingPhase : Revision ends
    RevisionPhase --> RevisionPhase : Update design
    RatingPhase --> [*] : Display rating result
    
```

- 

### API

[\[API\] Create session.md](./[API]%20Create%20session.md)

[\[API\] Read session.md](./[API]%20Read%20session.md)

[\[API\] Update design.md](./[API]%20Update%20design.md)

[\[API\] Chat with reviewer.md](./[API]%20Chat%20with%20reviewer.md)

[\[API\] Trigger phase.md](./[API]%20Trigger%20phase.md)