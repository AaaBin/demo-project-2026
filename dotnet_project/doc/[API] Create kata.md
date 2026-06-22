# \[API\] Create kata

## Desc

Create new kata. Return created kata.

- only admin user can create kata

## Request

Method: `POST`

Path: `/katas`

Parameters:

| Column | Type | Optional | Desc | 
|---|---|---|---|
| $body.name | string | N | Kata name | 
| $body.description | string | N | Brief introduction | 
| $body.story | string | N | Scenario description | 
| $body.requirement | string | N | Requirements | 
| $body.constraint | string | N | Constraints | 

```json
{
  "name": "Microservice Chat App",
  "description": "Design a scalable chat system",
  "story": "...",
  "requirement": "...",
  "constraint": "..."
}
```

## Response

| Column | Type | Desc | 
|---|---|---|
| $body.id | uuid | Newly created kata id | 
| $body.name | string |  | 
| $body.description | string |  | 
| $body.story | string |  | 
| $body.requirement | string |  | 
| $body.constraint | string |  | 

```json
{
  "id": "00000000-0000-0000-0000-000000000000",
  "name": "Microservice Chat App",
  "description": "Design a scalable chat system",
  "story": "...",
  "requirement": "...",
  "constraint": "..."
}
```

## Error Response

| Status | Desc | 
|---|---|
| 401 | Unauthorized | 
| 403 | Non-admin user | 
| 422 | Missing required fields | 

## Implement Flow/Guide

1. Validate user cookie session

2. Verify the user has admin role (otherwise 403)

3. Validate required fields

4. Create and return the kata


