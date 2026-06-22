# \[API\] Create session

## Desc

Start a new session. Return created session.

- input kata

- starter phase: design

## Request

Method: `POST`

Path: `/sessions`

Parameters:

| Column | Type | Optional | Desc | 
|---|---|---|---|
| $body.kata_id | uuid | N | The kata to practice | 

```json
{
  "kata_id": "00000000-0000-0000-0000-000000000000"
}
```

## Response

| Column | Type | Desc | 
|---|---|---|
| $body.id | uuid | Newly created session id | 
| $body.user_id | uuid | Owner user id | 
| $body.phase | string | Initial phase: design | 
| $body.kata | kata | Associated kata object | 
| $body.design | session_design\[\] | Initially empty array | 
| $body.reviews | session_review\[\] | Initially empty array | 
| $body.created_at | datetime | Creation timestamp | 

```json
{
  "id": "00000000-0000-0000-0000-000000000000",
  "user_id": "00000000-0000-0000-0000-000000000000",
  "phase": "design",
  "kata": { "id": "...", "name": "...", "description": "...", "story": "...", "requirement": "...", "constraint": "..." },
  "design": [],
  "reviews": [],
  "created_at": "2024-01-01T00:00:00Z"
}
```

## Error Response

| Status | Desc | 
|---|---|
| 401 | Unauthorized | 
| 404 | kata_id not found | 

## Implement Flow/Guide

1. Validate user cookie session

2. Verify kata_id exists

3. Create session with user_id set to current user, phase set to `design`

4. Return the full session object