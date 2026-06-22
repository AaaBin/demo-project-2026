import json

from django.core.exceptions import ValidationError
from django.db import transaction

from .models import Session, SessionPhase, WorkspaceFile


class SessionService:
    ALLOWED_TRANSITIONS = {
        SessionPhase.DESIGN: [SessionPhase.REVIEW],
        SessionPhase.REVIEW: [SessionPhase.DISCUSSION],
        SessionPhase.DISCUSSION: [SessionPhase.REVISION],
        SessionPhase.REVISION: [SessionPhase.RATING],
        SessionPhase.RATING: [SessionPhase.RESULT],
    }

    @classmethod
    @transaction.atomic
    def start_session(cls, user, kata, force_new=False):
        if not force_new:
            existing = (
                Session.objects.filter(user=user, kata=kata)
                .exclude(phase=SessionPhase.RESULT)
                .order_by('-updated_at')
                .first()
            )
            if existing:
                return existing, False

        session = Session.objects.create(user=user, kata=kata)
        try:
            default_files = json.loads(kata.default_files_json or '[]')
        except json.JSONDecodeError:
            default_files = []
        if not default_files:
            default_files = [{'name': 'design.md', 'content': '# Design\nDocument your architecture here.\n'}]
        for file_spec in default_files:
            WorkspaceFile.objects.create(
                session=session,
                name=file_spec.get('name', 'design.md'),
                content=file_spec.get('content', ''),
                type=file_spec.get('type', WorkspaceFile.TYPE_FILE),
                is_readonly=file_spec.get('is_readonly', False),
            )
        return session, True

    @classmethod
    def transition_phase(cls, session, new_phase):
        allowed = cls.ALLOWED_TRANSITIONS.get(session.phase, [])
        if new_phase not in allowed:
            raise ValidationError(f'Cannot move session from {session.phase} to {new_phase}.')
        session.phase = new_phase
        session.save(update_fields=['phase', 'updated_at'])
        return session
