# [API] Manual job trigger

## Desc

Manually trigger or retry a phase transition job by job ID.

- Admin-only endpoint for manual intervention
- Useful for retrying failed jobs or manually executing pending jobs
- Only pending or failed jobs can be triggered
- Jobs that are processing or completed cannot be re-triggered

## Request

Method: `POST`

Path: `/sessions/jobs/:job_id/trigger`

Parameters:

| Column | Type | Optional | Desc | 
|---|---|---|---|
| $path.job_id | uuid | N | Job ID to trigger | 

Headers:

- Requires admin role authentication

No request body.

```plain
POST /sessions/jobs/00000000-0000-0000-0000-000000000000/trigger
Authorization: Bearer <admin_token>
```

## Response

| Column | Type | Desc | 
|---|---|---|
| $body.job_id | uuid | The job ID that was triggered | 
| $body.message | string | Confirmation message | 

```json
{
  "job_id": "00000000-0000-0000-0000-000000000000",
  "message": "Job has been enqueued for execution"
}
```

## Error Response

### Job not found (404)

```json
{
  "error": "Job not found"
}
```

### Invalid job status (409)

Occurs when trying to trigger a job that is already processing or completed.

```json
{
  "error": "Cannot trigger job in processing status. Only pending or failed jobs can be triggered."
}
```

### Unauthorized (401/403)

Occurs when the user is not authenticated or does not have admin role.

```json
{
  "error": "Forbidden"
}
```

## Use Cases

1. **Retry failed jobs**: If a phase transition job fails due to temporary issues (network, LLM service unavailable, etc.), an admin can manually retry it.

2. **Manual intervention**: For debugging or testing purposes, admins can manually trigger pending jobs instead of waiting for automatic execution.

3. **Recovery**: After fixing system issues, admins can batch-retry all failed jobs to resume normal operations.

## Related APIs

- [Get session status](./[API]%20Get%20session%20status.md) - Check the current status of a job
- [Trigger phase](./[API]%20Trigger%20phase.md) - Normal user-initiated phase transition
