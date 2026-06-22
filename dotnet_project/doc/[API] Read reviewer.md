# \[API\] Read reviewer

## Desc

Read the list of all reviewers. Only admin can read.

- only admin user can read reviewer

## Request

Method: `GET`

Path: `/reviewers`

Parameters:

| Column | Type | Optional | Desc | 
|---|---|---|---|
| $query.page | int | Y | Page number, default 1 | 
| $query.page_size | int | Y | Page size, default 20, max 100 | 

```plain
/reviewers?page=1&page_size=20
```

## Response

| Column | Type | Desc | 
|---|---|---|
| $body.data | reviewer\[\] | List of reviewer objects | 
| $body.total | int | Total count | 
| $body.page | int | Current page number | 
| $body.page_size | int | Page size | 

```json
{
  "data": [
    {
      "reviewer_id": "00000000-0000-0000-0000-000000000000",
      "name": "Security Hawk",
      "system_prompt": "You are a strict security-focused architect..."
    }
  ],
  "total": 3,
  "page": 1,
  "page_size": 20
}
```

## Error Response

| Status | Desc | 
|---|---|
| 401 | Unauthorized | 
| 403 | Non-admin user | 

## Implement Flow/Guide

1. Validate user cookie session

2. Verify the user has admin role (otherwise 403)

3. Apply pagination and return the reviewer list