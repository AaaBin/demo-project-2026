import logging

from django.apps import AppConfig

logger = logging.getLogger(__name__)


class ReviewsConfig(AppConfig):
    default_auto_field = 'django.db.models.BigAutoField'
    name = 'reviews'

    def ready(self):
        from decouple import config
        keys = {
            'Gemini': config('GOOGLE_API_KEY', default=''),
            'Claude': config('ANTHROPIC_API_KEY', default=''),
            'OpenAI': config('OPENAI_API_KEY', default=''),
        }
        configured = [name for name, key in keys.items() if key]
        if configured:
            logger.info('LLM provider(s) configured: %s', ', '.join(configured))
        else:
            logger.warning(
                'No LLM API key found (GOOGLE_API_KEY, ANTHROPIC_API_KEY, OPENAI_API_KEY). '
                'AI review features will fall back to heuristic responses.'
            )
