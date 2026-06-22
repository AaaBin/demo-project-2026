# \[API\] Read kata

## Desc

Read katas, filtered by input parameters.

- support pagination

## Request

Method: `GET`

Path: `/katas`

Parameters:

| Column | Type | Optional | Desc | 
|---|---|---|---|
| $query.name | string | Y | Filter by kata name, partial match | 
| $query.page | int | Y | Page number, default 1 | 
| $query.page_size | int | Y | Page size, default 20, max 100 | 

```plain
/katas?name=microservice&page=1&page_size=20
```

## Response

| Column | Type | Desc | 
|---|---|---|
| $body.data | kata\[\] | List of kata objects | 
| $body.total | int | Total count matching the filter | 
| $body.page | int | Current page number | 
| $body.page_size | int | Page size | 

```json
{
  "data": [
    {
      "id": "00000000-0000-0000-0000-000000000000",
      "name": "Microservice Chat App",
      "description": "brief introduction",
      "story": "...",
      "requirement": "...",
      "constraint": "..."
    }
  ],
  "total": 42,
  "page": 1,
  "page_size": 20
}
```

## Error Response

| Status | Desc | 
|---|---|
| 401 | 未通過身份驗證 | 

## Implement Flow/Guide

1. 驗證使用者 cookie session

2. 套用 name 過濾條件（LIKE 查詢，可選）

3. 套用分頁參數，回傳結果