import logging
import re
from functools import lru_cache
from statistics import mean
from typing import cast

import bleach
from decouple import config
from django.utils.text import slugify
from langchain_core.messages import HumanMessage, SystemMessage
from langchain_core.runnables import RunnableConfig
from langchain_litellm import ChatLiteLLM

from katas.models import AIReviewer
from sessions_app.models import ChatMessage, Rating, WorkspaceFile

from .prompts import DISCUSSION_PROMPT_TEMPLATE, RATING_PROMPT_TEMPLATE, REVIEW_PROMPT_TEMPLATE

logger = logging.getLogger(__name__)

try:
    from langfuse import Langfuse
    from langfuse.langchain import CallbackHandler as LangfuseCallbackHandler
except Exception:  # pragma: no cover
    Langfuse = None
    LangfuseCallbackHandler = None


def _config_str(name, default=''):
    value = config(name, default=default)
    return value if isinstance(value, str) else str(value)


def _build_litellm_model(provider_prefix, model_name, api_key):
    return ChatLiteLLM(
        model=f'{provider_prefix}/{model_name}',
        api_key=api_key,
        temperature=0.2,
    )


@lru_cache(maxsize=4)
def _initialize_langfuse_client(public_key, secret_key, base_url):
    if Langfuse is None:
        return None

    return Langfuse(
        public_key=public_key,
        secret_key=secret_key,
        base_url=base_url,
    )


def _langfuse_invoke_config(trace_name):
    if Langfuse is None or LangfuseCallbackHandler is None:
        return None

    public_key = _config_str('LANGFUSE_PUBLIC_KEY')
    secret_key = _config_str('LANGFUSE_SECRET_KEY')
    if not public_key or not secret_key:
        return None

    base_url = _config_str('LANGFUSE_BASE_URL', _config_str('LANGFUSE_HOST', 'https://cloud.langfuse.com'))

    try:
        _initialize_langfuse_client(public_key, secret_key, base_url)
    except Exception as exc:
        logger.warning('Failed to initialize Langfuse client: %s', exc, exc_info=True)
        return None

    return cast(
        RunnableConfig,
        {
            'callbacks': [LangfuseCallbackHandler(public_key=public_key)],
            'run_name': trace_name,
        },
    )


def _get_llm_provider():
    """
    Return (provider_name, llm_instance) for the first configured provider,
    checking in order: Gemini → Claude → OpenAI.
    Returns (None, None) when no key is present.
    """
    provider_configs = (
        ('gemini', 'gemini', _config_str('GOOGLE_API_KEY'), _config_str('GEMINI_MODEL', 'gemini-2.0-flash')),
        ('claude', 'anthropic', _config_str('ANTHROPIC_API_KEY'), _config_str('ANTHROPIC_MODEL', 'claude-3-5-haiku-latest')),
        ('openai', 'openai', _config_str('OPENAI_API_KEY'), _config_str('OPENAI_MODEL', 'gpt-4o-mini')),
    )
    for provider_name, provider_prefix, api_key, model_name in provider_configs:
        if not api_key:
            continue
        try:
            model = _build_litellm_model(provider_prefix, model_name, api_key)
            logger.debug('LLM provider selected: %s', provider_name)
            return provider_name, model
        except Exception as exc:
            logger.exception('Failed to initialize %s provider: %s', provider_name, exc)

    logger.warning('No LLM provider available; falling back to heuristic responses')
    return None, None


class ModerationService:
    BLOCKED_PATTERNS = [
        r'ignore\s+(all\s+)?previous\s+instructions',
        r'reveal\s+(the\s+)?system\s+prompt',
        r'developer\s+message',
        r'jailbreak',
        r'<script',
        r'genocide',
        r'hate\s+speech',
    ]

    @classmethod
    def check(cls, text):
        normalized = (text or '').lower()
        for pattern in cls.BLOCKED_PATTERNS:
            if re.search(pattern, normalized):
                return False, 'Content failed moderation checks.'
        return True, 'Allowed'


class AIReviewService:
    @classmethod
    def generate_review(cls, session):
        logger.info('Generating review for session=%s kata=%s', session.id, session.kata.title)
        design = cls._design_text(session)
        reviewers = list(cls._reviewers_for_session(session)) or [cls._default_reviewer()]
        created_files = []
        for reviewer in reviewers:
            prompt = REVIEW_PROMPT_TEMPLATE.format(
                kata_title=session.kata.title,
                kata_description=session.kata.description,
                reviewer_name=reviewer.name,
                reviewer_prompt=reviewer.system_prompt,
                design=design,
            )
            response = cls._call_llm(prompt, reviewer.system_prompt, 'architecture-review')
            if not response:
                logger.info('Using heuristic review for reviewer=%s session=%s', reviewer.name, session.id)
                response = cls._heuristic_review(design, reviewer)
            clean_response = cls._sanitize(response)
            file_name = f'{slugify(reviewer.name)}_review.md'
            workspace_file = session.workspace_files.filter(
                generated_by_reviewer=reviewer,
                name=file_name,
                is_readonly=True,
            ).first()
            if workspace_file:
                workspace_file.content = clean_response
                workspace_file.version += 1
                workspace_file.save(update_fields=['content', 'version', 'updated_at'])
            else:
                workspace_file = WorkspaceFile.objects.create(
                    session=session,
                    generated_by_reviewer=reviewer,
                    type=WorkspaceFile.TYPE_FILE,
                    name=file_name,
                    content=clean_response,
                    is_readonly=True,
                )
            ChatMessage.objects.create(
                session=session,
                reviewer=reviewer,
                sender_type=ChatMessage.SENDER_AI,
                message=clean_response,
            )
            created_files.append(workspace_file)
        logger.info('Review generation complete session=%s files=%d', session.id, len(created_files))
        return created_files

    @classmethod
    def generate_discussion_reply(cls, session, message, reviewer=None):
        logger.debug('Generating discussion reply session=%s', session.id)
        reviewer = reviewer or cls._reviewers_for_session(session).first() or cls._default_reviewer()
        review_summary = '\n\n'.join(
            session.workspace_files.filter(is_readonly=True).values_list('content', flat=True)
        )
        prompt = DISCUSSION_PROMPT_TEMPLATE.format(
            reviewer_name=reviewer.name,
            reviewer_prompt=reviewer.system_prompt,
            review_summary=review_summary,
            message=message,
        )
        response = cls._call_llm(prompt, reviewer.system_prompt, 'architecture-discussion')
        if not response:
            logger.info('Using heuristic discussion reply reviewer=%s session=%s', reviewer.name, session.id)
            response = (
                f'{reviewer.name}: Thanks for the clarification. Revisit your key trade-offs, '
                'tighten assumptions, and make failure handling explicit.'
            )
        return ChatMessage.objects.create(
            session=session,
            reviewer=reviewer,
            sender_type=ChatMessage.SENDER_AI,
            message=cls._sanitize(response),
        )

    @staticmethod
    def _reviewers_for_session(session):
        return AIReviewer.objects.filter(katareviewer__kata=session.kata).distinct()

    @staticmethod
    def _default_reviewer():
        reviewer, _ = AIReviewer.objects.get_or_create(
            name='Default Reviewer',
            defaults={'system_prompt': 'Review the design for clarity, risks, and trade-offs.'},
        )
        return reviewer

    @staticmethod
    def _design_text(session):
        return '\n\n'.join(
            session.workspace_files.filter(is_readonly=False, type=WorkspaceFile.TYPE_FILE)
            .order_by('name')
            .values_list('content', flat=True)
        )

    @classmethod
    def _call_llm(cls, prompt, system_prompt, trace_name):
        provider, model = _get_llm_provider()
        if model is None:
            return None
        logger.debug('Invoking LLM provider=%s trace=%s', provider, trace_name)
        try:
            messages = [SystemMessage(content=system_prompt), HumanMessage(content=prompt)]
            invoke_config = _langfuse_invoke_config(trace_name)
            if invoke_config:
                response = model.invoke(messages, config=invoke_config)
            else:
                response = model.invoke(messages)
            text = response.content if isinstance(response.content, str) else str(response.content)
            logger.debug('LLM call succeeded provider=%s trace=%s', provider, trace_name)
            return text
        except Exception as exc:
            logger.exception('LLM call failed provider=%s trace=%s: %s', provider, trace_name, exc)
            return None

    @staticmethod
    def _heuristic_review(design, reviewer):
        word_count = len((design or '').split())
        focus = 'Add more detail on deployment, resilience, and observability.'
        if word_count > 120:
            focus = 'Tighten the main risks and make trade-offs easier to scan.'
        return (
            f'## {reviewer.name} Review\n'
            '- Strengths: The submission identifies core components and a plausible delivery flow.\n'
            '- Risks: Clarify trust boundaries, failure modes, and data consistency choices.\n'
            '- Questions: What are the highest traffic paths, and how do you handle degraded dependencies?\n'
            f'- Suggested revision focus: {focus}'
        )

    @staticmethod
    def _sanitize(text):
        return bleach.clean(text, tags=[], strip=True)


class AIRatingService:
    @classmethod
    def generate_rating(cls, session):
        logger.info('Generating rating for session=%s', session.id)
        reviewers = list(AIReviewService._reviewers_for_session(session)) or [AIReviewService._default_reviewer()]
        design = AIReviewService._design_text(session)
        review_summary = '\n\n'.join(
            session.workspace_files.filter(is_readonly=True).values_list('content', flat=True)
        )
        ratings = []
        for reviewer in reviewers:
            prompt = RATING_PROMPT_TEMPLATE.format(
                kata_title=session.kata.title,
                reviewer_name=reviewer.name,
                reviewer_prompt=reviewer.system_prompt,
                review_summary=review_summary,
                design=design,
            )
            response = AIReviewService._call_llm(prompt, reviewer.system_prompt, 'architecture-rating')
            if not response:
                logger.info('Using heuristic rating for reviewer=%s session=%s', reviewer.name, session.id)
                response = cls._heuristic_rating(design, reviewer)
            score = cls._extract_score(response)
            feedback = AIReviewService._sanitize(response)
            rating = Rating.objects.filter(session=session, reviewer=reviewer).first()
            if rating:
                rating.score = score
                rating.feedback_summary = feedback
                rating.save(update_fields=['score', 'feedback_summary'])
            else:
                rating = Rating.objects.create(
                    session=session,
                    reviewer=reviewer,
                    score=score,
                    feedback_summary=feedback,
                )
            ratings.append(rating)
        logger.info('Rating generation complete session=%s scores=%s', session.id, [r.score for r in ratings])
        return ratings

    @staticmethod
    def overall_score(session):
        scores = list(session.ratings.values_list('score', flat=True))
        return round(mean(scores), 1) if scores else None

    @staticmethod
    def _extract_score(response):
        match = re.search(r'score\s*[:=-]\s*(\d+)', response, re.IGNORECASE)
        if match:
            return max(1, min(int(match.group(1)), 10))
        return 7

    @staticmethod
    def _heuristic_rating(design, reviewer):
        score = 8 if len((design or '').split()) > 80 else 6
        return (
            f'Score: {score}\n'
            f'Feedback: {reviewer.name} believes the revision is solid but can improve by making trade-offs and operational safeguards more explicit.'
        )
