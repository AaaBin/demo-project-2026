# API Template

## Desc



## Request

Mathod: `GET`

Path: `/abc?{id}`

Paratemers:

| Column | Type  | Optional | Desc | 
|---|---|---|---|
| `$query.id` | string | Y |  | 
| `$body.column1` | number | N |  | 

if json:

```json
{
  "column1": 123
}
```

if query parameter:

```plain
/abc?id=def
```

## Response

| Column | Type  | Desc | 
|---|---|---|
| `$body.result` | string |  | 

```json
{
  "result":"OK"
}
```

## Implement Flow/Guide

1. 


