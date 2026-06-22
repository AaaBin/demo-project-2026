# \[API\] Read session

## Desc

Read a single session object.

- Cannot read sessions created by other users

---

### Mode 1: List sessions

## Request

Method: `GET`

Path: `/sessions`

Parameters:

| Column | Type | Optional | Desc | 
|---|---|---|---|
| $query.page | int | Y | Page number, default 1 | 
| $query.page_size | int | Y | Page size, default 20, max 100 | 

```plain
/sessions?page=1&page_size=20
```

## Response

Returns all sessions belonging to the current user. Reviews and discussion details are excluded to reduce payload size.

| Column | Type | Desc | 
|---|---|---|
| $body.data | session_summary\[\] | List of session summaries | 
| $body.total | int | Total count | 
| $body.page | int | Current page number | 
| $body.page_size | int | Page size | 

```json
{
  "data": [
    {
      "id": "00000000-0000-0000-0000-000000000000",
      "user_id": "00000000-0000-0000-0000-000000000000",
      "phase": "discussion",
      "kata": { "id": "...", "name": "Microservice Chat App", "description": "..." },
      "created_at": "2024-01-01T00:00:00Z"
    }
  ],
  "total": 5,
  "page": 1,
  "page_size": 20
}
```

---

### Mode 2: Get single session

## Request

Method: `GET`

Path: `/sessions/:session_id`

Parameters:

| Column | Type | Optional | Desc | 
|---|---|---|---|
| $path.session_id | uuid | N | Session id | 

```plain
/sessions/00000000-0000-0000-0000-000000000000
```

## Response

Returns the full session object including all design versions and reviews.

```json
{
  "id": "00000000-0000-0000-0000-000000000000",
  "user_id": "00000000-0000-0000-0000-000000000000",
  "phase": "discussion",
  "kata": { "id": "...", "name": "...", "description": "...", "story": "...", "requirement": "...", "constraint": "..." },
  "design": [
    { "seq": 1, "content": "..." },
    { "seq": 2, "content": "..." }
  ],
  "reviews": [
    {
      "seq": 1,
      "reviewer": { "reviewer_id": "...", "name": "...", "system_prompt": "..." },
      "review": "...",
      "discuss": [
        { "seq": 1, "role": "reviewer", "message": "...", "created_at": "2024-01-01T00:00:00Z" },
        { "seq": 2, "role": "user", "message": "...", "created_at": "2024-01-01T00:00:01Z" }
      ],
      "rating": null
    }
  ],
  "created_at": "2024-01-01T00:00:00Z"
}
```

## Error Response

| Status | Desc | 
|---|---|
| 401 | Unauthorized | 
| 403 | Attempting to read another user's session | 
| 404 | session_id not found | 

## Implement Flow/Guide

1. Validate user cookie session

2. **List mode**: Filter by user_id, apply pagination, return session summaries (kata includes only id / name / description)

3. **Single mode**: Fetch session, verify user_id matches current user (otherwise 403), return full object


