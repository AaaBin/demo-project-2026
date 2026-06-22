### Functional Requirements (FR)

**FR01: Must provide list for displaying all katas**

[FR01_AC_1 (Happy Path)! Given a user is on the dashboard, When they request to view available kat.md](./FR01_AC_1%20\(Happy%20Path\)!%20Given%20a%20user%20is%20on%20the%20dashboard,%20When%20they%20request%20to%20view%20available%20kat.md)

**FR02: Must provide function for users starting a new session**

[FR02_AC_1 (Happy Path)! Given an authenticated user is viewing a kata, When they click the !Start.md](./FR02_AC_1%20\(Happy%20Path\)!%20Given%20an%20authenticated%20user%20is%20viewing%20a%20kata,%20When%20they%20click%20the%20!Start.md)

**FR06: Must provide register/login interface for user**

[FR06_AC_1 (Happy Path)! Given a visitor provides valid credentials, When they submit the login or.md](./FR06_AC_1%20\(Happy%20Path\)!%20Given%20a%20visitor%20provides%20valid%20credentials,%20When%20they%20submit%20the%20login%20or.md)

**FR11: Must display "whiteboard" for user. Allow user create/update the design. (Text-based editor)**

[FR11_AC_1 (Happy Path)! Given a user is in the plan phase, When they interact with the text-based.md](./FR11_AC_1%20\(Happy%20Path\)!%20Given%20a%20user%20is%20in%20the%20plan%20phase,%20When%20they%20interact%20with%20the%20text-based.md)

**FR13: Must end plan phase when user’s design is finished**

[FR13_AC_1 (Happy Path)! Given a user has completed their design, When they submit or click !Finis.md](./FR13_AC_1%20\(Happy%20Path\)!%20Given%20a%20user%20has%20completed%20their%20design,%20When%20they%20submit%20or%20click%20!Finis.md)

**FR21: Must review the design by AI reviewer(LLM). Reviewers must generate comments and questions or challenge the design.**

[FR21_AC_1 (Happy Path)! Given the plan phase has ended, When the AI reviewer analyzes the design .md](./FR21_AC_1%20\(Happy%20Path\)!%20Given%20the%20plan%20phase%20has%20ended,%20When%20the%20AI%20reviewer%20analyzes%20the%20design%20.md)

**FR31: Must start discussion phase when review phase ends**

[FR31_AC_1 (Happy Path)! Given the AI reviewer has successfully returned its questions and feedbac.md](./FR31_AC_1%20\(Happy%20Path\)!%20Given%20the%20AI%20reviewer%20has%20successfully%20returned%20its%20questions%20and%20feedbac.md)

**FR32: Must provide interactively/conversational discuss interface (chatroom-like) let user answer**

[FR32_AC_1 (Happy Path)! Given a user is in the discussion phase, When they submit a response in t.md](./FR32_AC_1%20\(Happy%20Path\)!%20Given%20a%20user%20is%20in%20the%20discussion%20phase,%20When%20they%20submit%20a%20response%20in%20t.md)

**FR33: User must be able to modify the design when the discussion end.**

[FR33_AC_1 (Happy Path)! Given the discussion phase has concluded, When the user accesses the whit.md](./FR33_AC_1%20\(Happy%20Path\)!%20Given%20the%20discussion%20phase%20has%20concluded,%20When%20the%20user%20accesses%20the%20whit.md)

**FR41: AI must rate the design after discussion phase end.**

[FR41_AC_1 (Happy Path)! Given the user has finalized their modified design, When the post-discuss.md](./FR41_AC_1%20\(Happy%20Path\)!%20Given%20the%20user%20has%20finalized%20their%20modified%20design,%20When%20the%20post-discuss.md)

**FR43: Must provide a view for display rating result**

[FR43_AC_1 (Happy Path)! Given the AI rating has been successfully generated, When the user naviga.md](./FR43_AC_1%20\(Happy%20Path\)!%20Given%20the%20AI%20rating%20has%20been%20successfully%20generated,%20When%20the%20user%20naviga.md)

**FR51: System must be able to call LLM and get respond.**

[FR51_AC_1 (Happy Path)! Given the backend requires an AI analysis, When a formatted prompt is sen.md](./FR51_AC_1%20\(Happy%20Path\)!%20Given%20the%20backend%20requires%20an%20AI%20analysis,%20When%20a%20formatted%20prompt%20is%20sen.md)

**FR52: System must store session data like designs, questions, discussion logs and rating.**

[FR52_AC_1 (Happy Path)! Given a session progresses through various phases, When a user saves a de.md](./FR52_AC_1%20\(Happy%20Path\)!%20Given%20a%20session%20progresses%20through%20various%20phases,%20When%20a%20user%20saves%20a%20de.md)

### Non-Functional Requirements (NFR)

**NFR01: Only authenticated user can use this system**

[NFR01_AC_1 (Happy Path)! Given an authenticated user with a valid token, When they attempt to acc.md](./NFR01_AC_1%20\(Happy%20Path\)!%20Given%20an%20authenticated%20user%20with%20a%20valid%20token,%20When%20they%20attempt%20to%20acc.md)

**NFR03: User must follow the “design, review, discussion and rating” flow.**

[NFR03_AC_1 (Happy Path)! Given a user is active in a session, When they complete a phase, Then th.md](./NFR03_AC_1%20\(Happy%20Path\)!%20Given%20a%20user%20is%20active%20in%20a%20session,%20When%20they%20complete%20a%20phase,%20Then%20th.md)

**NFR04: Client-service must use secure protocol for communication for confidentiality & integrity**

[NFR04_AC_1 (Security Constraint)! Given a client attempts to connect to the web application, When.md](./NFR04_AC_1%20\(Security%20Constraint\)!%20Given%20a%20client%20attempts%20to%20connect%20to%20the%20web%20application,%20When.md)

**NFR07: System must implement filter to refusing to service hostility content.**

[NFR07_AC_1 (Happy Path)! Given a user writes a benign and professional design, When the content i.md](./NFR07_AC_1%20\(Happy%20Path\)!%20Given%20a%20user%20writes%20a%20benign%20and%20professional%20design,%20When%20the%20content%20i.md)

**NFR11: System must pass SAST with 0 high level vulnerability**

[NFR11_AC_1 (Security Constraint)! Given a developer pushes new code, When the CI!CD pipeline exec.md](./NFR11_AC_1%20\(Security%20Constraint\)!%20Given%20a%20developer%20pushes%20new%20code,%20When%20the%20CI!CD%20pipeline%20exec.md)

**NFR12: Must store user password securely (Follow OWASP guidance)**

[NFR12_AC_1 (Security Constraint)! Given a user creates an account or changes their password, When.md](./NFR12_AC_1%20\(Security%20Constraint\)!%20Given%20a%20user%20creates%20an%20account%20or%20changes%20their%20password,%20When.md)

**NFR13: Must not hardcode sensitive information (e.g. API key)**

[NFR13_AC_1 (Security Constraint)! Given the application is deployed, When it initializes services.md](./NFR13_AC_1%20\(Security%20Constraint\)!%20Given%20the%20application%20is%20deployed,%20When%20it%20initializes%20services.md)