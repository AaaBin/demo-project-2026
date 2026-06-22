# Domain Object

## kata

| Column Name | Type | Desc | 
|---|---|---|
| id | uuid |  | 
| name | string |  | 
| description | string | brief introduction | 
| story | string |  | 
| requirement | string |  | 
| constraint | string |  | 

## session

| Column Name | Type | Desc | 
|---|---|---|
| id | uuid | unique session identifier | 
| user_id | uuid |  | 
| phase | string/enum | current session phase | 
| kata | `kata` |  | 
| design | `session_design[]` | versioned design | 
| reviews | `session_review[]` |  | 
| created_at | datetime |  | 

## session_design

| Column Name | Type | Desc | 
|---|---|---|
| seq | int | auto incremental | 
| content | string |  | 

## session_review

| Column Name | Type | Desc | 
|---|---|---|
| seq | int |  | 
| reviewer | `reviewer` |  | 
| review | string |  | 
| discuss | `discuss_message[]` |  | 
| rating | int | 0\~10 | 

## reviewer

| Column Name | Type | Desc | 
|---|---|---|
| reviewer_id | uuid |   | 
| name | string |  | 
| system_prompt | string |  | 

## discuss_message

| Column Name | Type | Desc | 
|---|---|---|
| seq | int |   | 
| role | enum | user/reviewer | 
| message | string |  | 
| created_at | datetime |  | 

