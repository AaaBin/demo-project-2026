# \[API\] Update reviewer

## Desc

Update reviewer info. Only admin can update.

- only admin user can update reviewer

## Request

Method: `PATCH`

Path: `/reviewers/:reviewer_id`

Parameters:

| Column | Type | Optional | Desc | 
|---|---|---|---|
| $path.reviewer_id | uuid | N | Target reviewer id | 
| $body.name | string | Y |  | 
| $body.system_prompt | string | Y |  | 

```json
{
  "system_prompt": "You are a performance-obsessed architect. Focus on latency, throughput and scalability."
}
```

## Response

Returns the updated reviewer object.

```json
{
  "reviewer_id": "00000000-0000-0000-0000-000000000000",
  "name": "Security Hawk",
  "system_prompt": "You are a performance-obsessed architect..."
}
```

## Error Response

| Status | Desc | 
|---|---|
| 401 | Unauthorized | 
| 403 | Non-admin user | 
| 404 | reviewer_id not found | 
| 422 | Invalid field format | 

## Implement Flow/Guide

1. Validate user cookie session

2. Verify the user has admin role (otherwise 403)

3. Verify reviewer_id exists (otherwise 404)

4. Apply partial update — only fields present in the body are updated

5. Return the updated reviewer object