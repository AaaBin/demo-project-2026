# \[API\] Update kata

## Desc

Update kata. Return updated kata.

- only admin user can update kata

## Request

Method: `PATCH`

Path: `/katas/:kata_id`

Parameters:

| Column | Type | Optional | Desc | 
|---|---|---|---|
| $path.kata_id | uuid | N | Target kata id | 
| $body.description | string | Y |  | 
| $body.story | string | Y |  | 
| $body.requirement | string | Y |  | 
| $body.constraint | string | Y |  | 

```json
{
  "requirement": "Updated requirement text",
  "constraint": "Updated constraint text"
}
```

## Response

Returns the updated kata object.

```json
{
  "id": "00000000-0000-0000-0000-000000000000",
  "name": "Microservice Chat App",
  "description": "Design a scalable chat system",
  "story": "...",
  "requirement": "Updated requirement text",
  "constraint": "Updated constraint text"
}
```

## Error Response

| Status | Desc | 
|---|---|
| 401 | Unauthorized | 
| 403 | Non-admin user | 
| 404 | kata_id not found | 
| 422 | Invalid field format | 

## Implement Flow/Guide

1. Validate user cookie session

2. Verify the user has admin role (otherwise 403)

3. Verify kata_id exists (otherwise 404)

4. Apply partial update — only fields present in the body are updated

5. Return the updated kata object