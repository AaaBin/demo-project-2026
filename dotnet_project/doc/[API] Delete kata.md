# \[API\] Delete kata

## Desc

Delete kata. 

- only admin user can delete kata

## Request

Method: `DELETE`

Path: `/katas/:kata_id`

Parameters:

| Column | Type | Optional | Desc | 
|---|---|---|---|
| $path.kata_id | uuid | N | Target kata id | 

```plain
DELETE /katas/00000000-0000-0000-0000-000000000000
```

## Response

HTTP 204 No Content

## Error Response

| Status | Desc | 
|---|---|
| 401 | Unauthorized | 
| 403 | Non-admin user | 
| 404 | kata_id not found | 

## Implement Flow/Guide

1. Validate user cookie session

2. Verify the user has admin role (otherwise 403)

3. Verify kata_id exists (otherwise 404)

4. Delete the kata and return 204