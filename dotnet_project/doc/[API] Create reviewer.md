# \[API\] Create reviewer

## Desc

Create a new reviewer. Only admin can create.

- only admin user can create reviewer

## Request

Method: `POST`

Path: `/reviewers`

Parameters:

| Column | Type | Optional | Desc | 
|---|---|---|---|
| $body.name | string | N | Reviewer name | 
| $body.system_prompt | string | N | Personality and review style, composed into the LLM prompt | 

```json
{
  "name": "Security Hawk",
  "system_prompt": "You are a strict security-focused architect. Challenge every design choice from a security and threat-modeling perspective."
}
```

## Response

| Column | Type | Desc | 
|---|---|---|
| $body.reviewer_id | uuid | Newly created reviewer id | 
| $body.name | string |  | 
| $body.system_prompt | string |  | 

```json
{
  "reviewer_id": "00000000-0000-0000-0000-000000000000",
  "name": "Security Hawk",
  "system_prompt": "You are a strict security-focused architect..."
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

4. Create and return the reviewer (the new reviewer will participate in all future session reviews and ratings)