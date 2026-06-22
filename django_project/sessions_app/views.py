import json
import logging
import random

import bleach
from django.contrib import messages
from django.contrib.auth.decorators import login_required
from django.contrib.auth.mixins import LoginRequiredMixin
from django.http import HttpResponseBadRequest, JsonResponse
from django.shortcuts import get_object_or_404, redirect, render
from django.urls import reverse
from django.views import View
from django.views.generic import TemplateView

from katas.models import AIReviewer
from katas.models import Kata
from reviews.services import AIRatingService, AIReviewService, ModerationService

from .models import ChatMessage, Session, SessionPhase, WorkspaceFile
from .services import SessionService

logger = logging.getLogger(__name__)


PHASE_ROUTE_MAP = {
    SessionPhase.DESIGN: 'sessions:design',
    SessionPhase.REVIEW: 'sessions:review',
    SessionPhase.DISCUSSION: 'sessions:discussion',
    SessionPhase.REVISION: 'sessions:revision',
    SessionPhase.RATING: 'sessions:result',
    SessionPhase.RESULT: 'sessions:result',
}


class OwnedSessionMixin(LoginRequiredMixin):
    session_obj = None

    def dispatch(self, request, *args, **kwargs):
        self.session_obj = get_object_or_404(Session, id=kwargs['session_id'], user=request.user)
        return super().dispatch(request, *args, **kwargs)

    def redirect_for_phase(self):
        return redirect(PHASE_ROUTE_MAP[self.session_obj.phase], session_id=self.session_obj.id)

    def require_phase(self, *allowed_phases):
        if self.session_obj.phase not in allowed_phases:
            return self.redirect_for_phase()
        return None


class StartSessionView(LoginRequiredMixin, View):
    def post(self, request, kata_id, *args, **kwargs):
        kata = get_object_or_404(Kata, id=kata_id)
        session, created = SessionService.start_session(request.user, kata)
        messages.success(request, 'Session started.' if created else 'Resumed your existing session.')
        return redirect(PHASE_ROUTE_MAP[session.phase], session_id=session.id)


class StartFreshSessionView(LoginRequiredMixin, View):
    """Start a brand-new session for a kata, ignoring any existing active session."""

    def post(self, request, kata_id, *args, **kwargs):
        kata = get_object_or_404(Kata, id=kata_id)
        session, _ = SessionService.start_session(request.user, kata, force_new=True)
        return redirect(PHASE_ROUTE_MAP[session.phase], session_id=session.id)


class StartRandomSessionView(LoginRequiredMixin, View):
    """Start or resume a session for a randomly chosen kata."""

    def post(self, request, *args, **kwargs):
        kata_ids = list(Kata.objects.values_list('id', flat=True))
        if not kata_ids:
            messages.error(request, 'No katas available.')
            return redirect('home')
        kata = get_object_or_404(Kata, id=random.choice(kata_ids))
        session, created = SessionService.start_session(request.user, kata)
        messages.success(request, 'Session started.' if created else 'Resumed your existing session.')
        return redirect(PHASE_ROUTE_MAP[session.phase], session_id=session.id)


class DesignView(OwnedSessionMixin, TemplateView):
    template_name = 'sessions/design.html'

    def get(self, request, *args, **kwargs):
        phase_response = self.require_phase(SessionPhase.DESIGN)
        if phase_response:
            return phase_response
        return super().get(request, *args, **kwargs)

    def get_context_data(self, **kwargs):
        context = super().get_context_data(**kwargs)
        files = list(self.session_obj.workspace_files.filter(is_readonly=False, type=WorkspaceFile.TYPE_FILE))
        context.update(_editor_context(self.session_obj, files, 'sessions:save_design', 'sessions:finish_design'))
        return context


class FinishDesignView(OwnedSessionMixin, View):
    def post(self, request, *args, **kwargs):
        phase_response = self.require_phase(SessionPhase.DESIGN)
        if phase_response:
            return JsonResponse({'error': 'Invalid session phase.'}, status=400)
        design_text = _combined_workspace_text(self.session_obj, readonly=False)
        is_allowed, reason = ModerationService.check(design_text)
        if not is_allowed:
            return JsonResponse({'error': reason}, status=400)
        SessionService.transition_phase(self.session_obj, SessionPhase.REVIEW)
        try:
            AIReviewService.generate_review(self.session_obj)
        except (Exception, SystemExit):
            logger.exception('Review generation failed session=%s', self.session_obj.id)
            return JsonResponse({'redirect_url': reverse('sessions:review', args=[self.session_obj.id])})
        SessionService.transition_phase(self.session_obj, SessionPhase.DISCUSSION)
        return JsonResponse({'redirect_url': reverse('sessions:discussion', args=[self.session_obj.id])})


class ReviewView(OwnedSessionMixin, TemplateView):
    template_name = 'sessions/review.html'

    def get(self, request, *args, **kwargs):
        allowed = (
            SessionPhase.REVIEW,
            SessionPhase.DISCUSSION,
            SessionPhase.REVISION,
            SessionPhase.RATING,
            SessionPhase.RESULT,
        )
        phase_response = self.require_phase(*allowed)
        if phase_response:
            return phase_response
        return super().get(request, *args, **kwargs)

    def get_context_data(self, **kwargs):
        context = super().get_context_data(**kwargs)
        context.update(
            {
                'session': self.session_obj,
                'review_files': self.session_obj.workspace_files.filter(
                    is_readonly=True,
                    generated_by_reviewer__isnull=False,
                ),
                'can_trigger': self.session_obj.phase == SessionPhase.REVIEW,
                'discussion_url': reverse('sessions:discussion', args=[self.session_obj.id]),
                'trigger_url': reverse('sessions:trigger_review', args=[self.session_obj.id]),
            }
        )
        return context


class DiscussionView(OwnedSessionMixin, TemplateView):
    template_name = 'sessions/discussion.html'

    def get(self, request, *args, **kwargs):
        phase_response = self.require_phase(SessionPhase.DISCUSSION)
        if phase_response:
            return phase_response
        return super().get(request, *args, **kwargs)

    def get_context_data(self, **kwargs):
        context = super().get_context_data(**kwargs)
        reviewers = _session_reviewers(self.session_obj)
        context.update(
            {
                'session': self.session_obj,
                'reviewers': reviewers,
                'default_reviewer_id': str(reviewers[0].id) if reviewers else '',
                'messages': self.session_obj.chat_messages.select_related('reviewer'),
                'workspace_files': self.session_obj.workspace_files.filter(
                    is_readonly=False, type=WorkspaceFile.TYPE_FILE
                ),
                'review_files': self.session_obj.workspace_files.filter(
                    is_readonly=True, generated_by_reviewer__isnull=False
                ).select_related('generated_by_reviewer'),
                'send_url': reverse('sessions:send_message', args=[self.session_obj.id]),
                'finish_url': reverse('sessions:finish_discussion', args=[self.session_obj.id]),
            }
        )
        return context


class RevisionView(OwnedSessionMixin, TemplateView):
    template_name = 'sessions/revision.html'

    def get(self, request, *args, **kwargs):
        phase_response = self.require_phase(SessionPhase.REVISION)
        if phase_response:
            return phase_response
        return super().get(request, *args, **kwargs)

    def get_context_data(self, **kwargs):
        context = super().get_context_data(**kwargs)
        files = list(self.session_obj.workspace_files.filter(is_readonly=False, type=WorkspaceFile.TYPE_FILE))
        context.update(_editor_context(self.session_obj, files, 'sessions:save_revision', 'sessions:finish_revision'))
        return context


class ResultView(OwnedSessionMixin, TemplateView):
    template_name = 'sessions/result.html'

    def get(self, request, *args, **kwargs):
        phase_response = self.require_phase(SessionPhase.RESULT, SessionPhase.RATING)
        if phase_response:
            return phase_response
        return super().get(request, *args, **kwargs)

    def get_context_data(self, **kwargs):
        context = super().get_context_data(**kwargs)
        ratings = list(self.session_obj.ratings.select_related('reviewer'))
        reviewers = [rating.reviewer for rating in ratings] or _session_reviewers(self.session_obj)
        context.update(
            {
                'session': self.session_obj,
                'reviewers': reviewers,
                'default_reviewer_id': str(reviewers[0].id) if reviewers else '',
                'ratings': ratings,
                'review_files': self.session_obj.workspace_files.filter(
                    is_readonly=True,
                    generated_by_reviewer__isnull=False,
                ),
                'design_files': self.session_obj.workspace_files.filter(
                    is_readonly=False,
                    type=WorkspaceFile.TYPE_FILE,
                ),
            }
        )
        return context


@login_required
def save_design(request, session_id):
    return _save_workspace_file(request, session_id, SessionPhase.DESIGN)


@login_required
def save_revision(request, session_id):
    return _save_workspace_file(request, session_id, SessionPhase.REVISION)


@login_required
def trigger_review(request, session_id):
    if request.method != 'POST':
        return HttpResponseBadRequest('POST required.')
    session = get_object_or_404(Session, id=session_id, user=request.user)
    if session.phase != SessionPhase.REVIEW:
        return JsonResponse({'error': 'Review cannot be triggered in this phase.'}, status=400)
    try:
        AIReviewService.generate_review(session)
    except (Exception, SystemExit):
        logger.exception('Review generation failed session=%s', session_id)
        return JsonResponse({'error': 'Review generation failed. Please try again.'}, status=500)
    SessionService.transition_phase(session, SessionPhase.DISCUSSION)
    return JsonResponse({'redirect_url': reverse('sessions:discussion', args=[session.id])})


@login_required
def send_message(request, session_id):
    if request.method != 'POST':
        return HttpResponseBadRequest('POST required.')
    session = get_object_or_404(Session, id=session_id, user=request.user)
    if session.phase != SessionPhase.DISCUSSION:
        return JsonResponse({'error': 'Discussion is unavailable.'}, status=400)
    message = bleach.clean(request.POST.get('message', '').strip(), tags=[], strip=True)
    if not message:
        return JsonResponse({'error': 'Message is required.'}, status=400)
    reviewer_id = request.POST.get('reviewer_id', '').strip()
    reviewer = None
    if reviewer_id:
        reviewer = AIReviewer.objects.filter(id=reviewer_id, katareviewer__kata=session.kata).distinct().first()
        if reviewer is None:
            return JsonResponse({'error': 'Reviewer is unavailable for this kata.'}, status=400)
    ChatMessage.objects.create(
        session=session,
        reviewer=reviewer,
        sender_type=ChatMessage.SENDER_USER,
        message=message,
    )
    ai_message = AIReviewService.generate_discussion_reply(session, message, reviewer=reviewer)
    return JsonResponse({
        'message': ai_message.message,
        'sender_type': ai_message.sender_type,
        'reviewer_id': str(ai_message.reviewer_id) if ai_message.reviewer_id else '',
        'reviewer_name': ai_message.reviewer.name if ai_message.reviewer else 'AI Reviewer',
        'created_at': ai_message.created_at.strftime('%H:%M'),
    })


@login_required
def finish_discussion(request, session_id):
    if request.method != 'POST':
        return HttpResponseBadRequest('POST required.')
    session = get_object_or_404(Session, id=session_id, user=request.user)
    if session.phase != SessionPhase.DISCUSSION:
        return JsonResponse({'error': 'Discussion cannot be finished now.'}, status=400)
    SessionService.transition_phase(session, SessionPhase.REVISION)
    return JsonResponse({'redirect_url': reverse('sessions:revision', args=[session.id])})


@login_required
def finish_revision(request, session_id):
    if request.method != 'POST':
        return HttpResponseBadRequest('POST required.')
    session = get_object_or_404(Session, id=session_id, user=request.user)
    if session.phase != SessionPhase.REVISION:
        return JsonResponse({'error': 'Revision cannot be finished now.'}, status=400)
    revision_text = _combined_workspace_text(session, readonly=False)
    is_allowed, reason = ModerationService.check(revision_text)
    if not is_allowed:
        return JsonResponse({'error': reason}, status=400)
    SessionService.transition_phase(session, SessionPhase.RATING)
    try:
        AIRatingService.generate_rating(session)
    except (Exception, SystemExit):
        logger.exception('Rating generation failed session=%s', session_id)
    SessionService.transition_phase(session, SessionPhase.RESULT)
    return JsonResponse({'redirect_url': reverse('sessions:result', args=[session.id])})


def _editor_context(session, files, save_url_name, finish_url_name):
    payload = [
        {'id': str(file.id), 'name': file.name, 'content': file.content, 'version': file.version}
        for file in files
    ]
    return {
        'session': session,
        'workspace_files': files,
        'workspace_files_payload': json.dumps(payload),
        'save_url': reverse(save_url_name, args=[session.id]),
        'finish_url': reverse(finish_url_name, args=[session.id]),
    }


def _session_reviewers(session):
    reviewers = {
        str(reviewer.id): reviewer
        for reviewer in AIReviewer.objects.filter(katareviewer__kata=session.kata).distinct().order_by('name')
    }
    related_ids = list(
        session.workspace_files.filter(generated_by_reviewer__isnull=False).values_list('generated_by_reviewer_id', flat=True)
    )
    related_ids.extend(session.chat_messages.filter(reviewer__isnull=False).values_list('reviewer_id', flat=True))
    related_ids.extend(session.ratings.values_list('reviewer_id', flat=True))
    missing_ids = [reviewer_id for reviewer_id in related_ids if reviewer_id and str(reviewer_id) not in reviewers]
    if missing_ids:
        for reviewer in AIReviewer.objects.filter(id__in=missing_ids).order_by('name'):
            reviewers[str(reviewer.id)] = reviewer
    return list(reviewers.values())


def _combined_workspace_text(session, readonly=False):
    return '\n\n'.join(
        session.workspace_files.filter(is_readonly=readonly, type=WorkspaceFile.TYPE_FILE)
        .order_by('name')
        .values_list('content', flat=True)
    )


def _save_workspace_file(request, session_id, required_phase):
    if request.method != 'POST':
        return HttpResponseBadRequest('POST required.')
    session = get_object_or_404(Session, id=session_id, user=request.user)
    if session.phase != required_phase:
        return JsonResponse({'error': 'Editing is unavailable in this phase.'}, status=400)
    workspace_file = get_object_or_404(
        WorkspaceFile,
        id=request.POST.get('file_id'),
        session=session,
        is_readonly=False,
        type=WorkspaceFile.TYPE_FILE,
    )
    workspace_file.content = bleach.clean(request.POST.get('content', ''), tags=[], strip=True)
    workspace_file.version += 1
    workspace_file.save(update_fields=['content', 'version', 'updated_at'])
    return JsonResponse({'saved': True, 'version': workspace_file.version})
