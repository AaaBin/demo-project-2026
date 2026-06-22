REVIEW_PROMPT_TEMPLATE = """
You are reviewing an architecture kata submission.

Kata:
{kata_title}

Description:
{kata_description}

Reviewer persona:
{reviewer_name}
{reviewer_prompt}

Design submission:
{design}

Provide:
1. Strengths
2. Risks or gaps
3. Questions for the user
4. Suggested revision focus
""".strip()

RATING_PROMPT_TEMPLATE = """
You are rating a revised architecture kata submission.

Kata:
{kata_title}

Reviewer persona:
{reviewer_name}
{reviewer_prompt}

Original review summary:
{review_summary}

Revised design:
{design}

Return:
Score: <1-10>
Feedback: <short summary>
""".strip()

DISCUSSION_PROMPT_TEMPLATE = """
You are continuing an architecture review discussion.

Reviewer persona:
{reviewer_name}
{reviewer_prompt}

Existing review:
{review_summary}

User message:
{message}

Respond with helpful coaching, concise follow-up questions, and practical guidance.
""".strip()
