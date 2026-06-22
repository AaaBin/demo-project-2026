# \[API\] Chat with reviewer

## Desc

Chat with a reviewer about the the design

- Cannot chat in sessions created by other users

- Call llm for receiving response

- Use SSE, send only current message into request body

## Request

Method: `POST`

Path: `/sessions/:session_id/reviews/:review_seq/chat`

Headers:

| Header | Value | 
|---|---|
| Accept | text/event-stream | 
| Content-Type | application/json | 

Parameters:

| Column | Type | Optional | Desc | 
|---|---|---|---|
| $path.session_id | uuid | N | Session id | 
| $path.review_seq | int | N | The seq of the target session_review | 
| $body.message | string | N | The user's current message | 

```json
{
  "message": "Can you elaborate on why you think this design won't scale?"
}
```

## Response

Content-Type: `text/event-stream`

Streams the reviewer's response via SSE. Each event carries a token or a status signal.

```plain
data: {"type":"token","content":"Sure, "}

data: {"type":"token","content":"the main concern is..."}

data: {"type":"done","message":"Sure, the main concern is..."}
```

|

| Event type | Desc | 
|---|---|
| token | A streamed text fragment from the LLM | 
| done | Stream finished; message contains the full response | 
| error | LLM call failed; content contains the error detail | 

## Error Response

| Status | Desc | 
|---|---|
| 401 | Unauthorized | 
| 403 | Attempting to chat in another user's session | 
| 404 | session_id or review_seq not found | 
| 409 | Current phase is not discussion | 

## Implement Flow/Guide

1. Validate user cookie session

2. Verify the session exists and belongs to the current user (otherwise 403)

3. Verify the current phase is `discussion` (otherwise 409)

4. Verify the session_review identified by review_seq exists

5. Load message history from session_review.discuss to build the LLM context

6. Persist the user's message to discuss (role: user)

7. Call the LLM module, stream the response token by token via SSE

8. Once the stream ends, persist the full response to discuss (role: reviewer)

9. Send the `done` event to close the connection