# \[API\] Delete reviewer

## Desc

Delete a reviewer. Only admin can delete.

- only admin user can delete reviewer

## Request

Method: `DELETE`

Path: `/reviewers/:reviewer_id`

Parameters:

| Column | Type | Optional | Desc | 
|---|---|---|---|
| $path.reviewer_id | uuid | N | Target reviewer id | 

```plain
DELETE /reviewers/00000000-0000-0000-0000-000000000000
```

## Response

HTTP 204 No Content

## Error Response

| Status | Desc | 
|---|---|
| 401 | Unauthorized | 
| 403 | Non-admin user | 
| 404 | reviewer_id not found | 

## Implement Flow/Guide

1. Validate user cookie session

2. Verify the user has admin role (otherwise 403)

3. Verify reviewer_id exists (otherwise 404)

4. Delete the reviewer and return 204