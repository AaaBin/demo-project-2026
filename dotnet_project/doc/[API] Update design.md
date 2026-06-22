# \[API\] Update design

## Desc

Update desired design of a session.

- only available in design phase and revision phase

- Cannot update designs created by other users

- Design content is versioned. This is a append-only operation

## Request

Method: `POST`

Path: `/sessions/:session_id/design`

Parameters:

| Column | Type | Optional | Desc | 
|---|---|---|---|
| $path.session_id | uuid | N | Session id | 
| $body.content | string | N | Full design snapshot for this version | 

```json
{
  "content": "## Architecture\n\nService A communicates with Service B via gRPC..."
}
```

## Response

| Column | Type | Desc | 
|---|---|---|
| $body.seq | int | Version sequence number (auto increment) | 
| $body.content | string | Stored design content | 

```json
{
  "seq": 3,
  "content": "## Architecture\n\nService A communicates with Service B via gRPC..."
}
```

## Error Response

| Status | Desc | 
|---|---|
| 401 | Unauthorized | 
| 403 | Attempting to update another user's session | 
| 404 | session_id not found | 
| 409 | Current phase does not allow design updates (must be design or revision) | 

## Implement Flow/Guide

1. Validate user cookie session

2. Verify the session exists and belongs to the current user (otherwise 403)

3. Verify the current phase is `design` or `revision` (otherwise 409)

4. Append a new version to the session's design array (seq = max current seq + 1)

5. Return the newly created session_design object


