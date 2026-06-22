# \[API\] Trigger phase

## Desc

Trigger the phase transition and return a tracing code that client can use to get the process status.

- enqueue the trigger request and process in sequence

- Cannot trigger sessions created by other users

## Request

Method: `POST`

Path: `/sessions/:session_id/trigger`

Parameters:

| Column | Type | Optional | Desc | 
|---|---|---|---|
| $path.session_id | uuid | N | Session id | 

No request body. The system automatically advances to the next phase based on the current phase.

```plain
POST /sessions/00000000-0000-0000-0000-000000000000/trigger
```

## Response

| Column | Type | Desc | 
|---|---|---|
| $body.job_id | uuid | Tracing code for polling job progress | 

```json
{
  "job_id": "00000000-0000-0000-0000-000000000000"
}
```

## Phase Transition Reference

| Current Phase | Next Phase | Note | 
|---|---|---|
| design | review (interim) | LLM reviews the design; automatically advances to discussion once all reviews complete | 
| discussion | revision | Discussion ends; enters the revision phase | 
| revision | rating (interim) | LLM rates the design; automatically completes the session once rating is done | 

## Error Response

| Status | Desc | 
|---|---|
| 401 | Unauthorized | 
| 403 | Attempting to trigger another user's session | 
| 404 | session_id not found | 
| 409 | Current phase cannot be triggered (review / rating are interim phases, or session is already complete) | 

## Implement Flow/Guide

1. Validate user cookie session

2. Verify the session exists and belongs to the current user (otherwise 403)

3. Verify the current phase is triggerable (design / discussion / revision), otherwise 409

4. Create a phase transition job, enqueue it, and generate a UUID as the job_id

5. Return the job_id (client polls \[API\] Get session status with this id)