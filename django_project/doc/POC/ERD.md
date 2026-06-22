### ERD

```mermaid:preview
erDiagram
    USERS ||--o{ SESSIONS : "starts"
    KATAS ||--o{ SESSIONS : "used in"
    AI_REVIEWERS ||--o{ KATA_REVIEWERS : "assigned to"
    KATAS ||--o{ KATA_REVIEWERS : "has"
    SESSIONS ||--o{ WORKSPACE_FILES : "contains files/folders"
    SESSIONS ||--o{ CHAT_MESSAGES : "logs"
    AI_REVIEWERS ||--o{ CHAT_MESSAGES : "sends (if AI)"
    AI_REVIEWERS ||--o{ WORKSPACE_FILES : "generates review file"
    SESSIONS ||--o{ RATINGS : "receives"
    AI_REVIEWERS ||--o{ RATINGS : "gives rating"

    USERS {
        uuid id PK
        string email UK
        string password_hash
    }

    KATAS {
        uuid id PK
        string title
        text description
        text default_files_json
    }

    AI_REVIEWERS {
        uuid id PK
        string name "e.g., Security Expert, DB Admin"
        text system_prompt "LLM instruction for this persona"
    }

    KATA_REVIEWERS {
        uuid kata_id FK
        uuid reviewer_id FK
    }

    SESSIONS {
        uuid id PK
        uuid user_id FK
        uuid kata_id FK
        string phase
    }

    WORKSPACE_FILES {
        uuid id PK
        uuid session_id FK
        uuid parent_id FK
        uuid generated_by_reviewer_id FK "Nullable, identifies which AI generated this file"
        string type
        string name
        text content
        boolean is_readonly
        int version
    }

    CHAT_MESSAGES {
        uuid id PK
        uuid session_id FK
        uuid reviewer_id FK "Nullable, identifies which AI sent the message"
        string sender_type "USER, AI"
        text message
        datetime created_at
    }

    RATINGS {
        uuid id PK
        uuid session_id FK
        uuid reviewer_id FK "Identifies which AI gave this score"
        int score
        text feedback_summary
    }
```

### Schema Definition

#### 1\. AI_Reviewers

Defines the different AI personas (e.g., "Security Expert", "Software Architect"). This allows the system to send specific prompts to the LLM endpoint for each reviewer persona.

- `id` (UUID, Primary Key)

- `name` (String): The display name of the reviewer (e.g., "Security Architect").

- `system_prompt` (Text): The specific system instruction or persona definition sent to the LLM [\[2\]](https://app.heptabase.com/678f5428-4326-45ca-92d6-3e8d1775de92/section/2f58806e-02b8-482a-8ab2-55e69fea19e5).

- `created_at` (DateTime)

#### 2\. Kata_Reviewers (Junction Table)

Since different Katas might require different sets of reviewers (e.g., a frontend Kata needs a "UI Expert", while a backend Kata needs a "DBA"), this many-to-many table defines which reviewers are assigned to which Kata.

- `kata_id` (UUID, Foreign Key) -> `Katas.id`

- `reviewer_id` (UUID, Foreign Key) -> `AI_Reviewers.id`

- Primary Key is (`kata_id`, `reviewer_id`)

#### 3\. Workspace_Files

We need to know which AI generated which review file so the user can distinguish feedback from different experts.

- `id` (UUID, Primary Key)

- `session_id` (UUID, Foreign Key) -> `Sessions.id`

- `parent_id` (UUID, Foreign Key, Nullable) -> `Workspace_Files.id`

- **`generated_by_reviewer_id` (UUID, Foreign Key, Nullable)** -> `AI_Reviewers.id`: If this file is a review output [\[1\]](https://app.heptabase.com/678f5428-4326-45ca-92d6-3e8d1775de92/card/5c0b9c86-8724-4578-a3ad-c9b13e1fa310?\_agentLine=17#550ffbae-899c-4444-b570-10bc4f640de3), this identifies which AI reviewer created it (e.g., `security_review.md`).

- `type` (Enum): `FILE` or `DIRECTORY`.

- `name` (String)

- `content` (Text)

- `is_readonly` (Boolean)

- `version` (Integer)

- `created_at` (DateTime)

#### 4\. ChatMessages

When a user is in the discussion phase, multiple reviewers might reply [\[1\]](https://app.heptabase.com/678f5428-4326-45ca-92d6-3e8d1775de92/card/5c0b9c86-8724-4578-a3ad-c9b13e1fa310?\_agentLine=17#550ffbae-899c-4444-b570-10bc4f640de3). We must track which AI sent which message in the chat room interface.

- `id` (UUID, Primary Key)

- `session_id` (UUID, Foreign Key) -> `Sessions.id`

- **`reviewer_id` (UUID, Foreign Key, Nullable)** -> `AI_Reviewers.id`: If `sender_type` is `AI`, this indicates exactly which reviewer persona sent the message. Null if the sender is the `USER`.

- `sender_type` (Enum): `USER` or `AI`.

- `message` (Text)

- `created_at` (DateTime)

#### 5\. Ratings

Since there are multiple reviewers, each reviewer might provide their own rating and feedback summary after the discussion phase ends. 

- `id` (UUID, Primary Key)

- `session_id` (UUID, Foreign Key) -> `Sessions.id`

- **`reviewer_id` (UUID, Foreign Key)** -> `AI_Reviewers.id`: Identifies which reviewer gave this specific rating.

- `score` (Integer/Float)

- `feedback_summary` (Text)

- `created_at` (DateTime)