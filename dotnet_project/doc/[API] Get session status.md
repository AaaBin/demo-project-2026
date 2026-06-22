# \[API\] Get session status

## Desc

Input tracing code for check phase transition job progress.

## Request

Method: `GET`

Path: `/sessions/status`

Parameters:

| Column | Type | Optional | Desc | 
|---|---|---|---|
| $query.job_id | uuid | N | Tracing code returned by Trigger phase | 

```plain
/sessions/status?job_id=00000000-0000-0000-0000-000000000000
```

## Response

| Column | Type | Desc | 
|---|---|---|
| $body.job_id | uuid | Tracing code | 
| $body.status | string | pending / processing / completed / failed | 
| $body.session_id | uuid | Associated session id | 
| $body.current_phase | string | Current phase of the session | 
| $body.error | string | Failure reason; present only when status is failed | 

```json
{
  "job_id": "00000000-0000-0000-0000-000000000000",
  "status": "completed",
  "session_id": "00000000-0000-0000-0000-000000000000",
  "current_phase": "discussion",
  "error": null
}
```

## Error Response

| Status | Desc | 
|---|---|
| 401 | Unauthorized | 
| 404 | job_id not found | 

## Implement Flow/Guide

1. Validate user cookie session

2. Look up the job record by job_id

3. Return the job status and the current session phase