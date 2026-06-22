import json

import pytest
from django.contrib.auth import get_user_model
from django.urls import reverse

from katas.models import AIReviewer, Kata, KataReviewer
from sessions_app.models import ChatMessage, Session, SessionPhase
from reviews.services import AIReviewService

User = get_user_model()


@pytest.mark.django_db
def test_start_session_creates_workspace_files(client):
    user = User.objects.create_user(email='architect@example.com', password='GoodPass123')
    kata = Kata.objects.create(
        title='Design Search',
        description='Search service kata',
        default_files_json=json.dumps([{'name': 'solution.md', 'content': 'Initial content'}]),
    )
    client.force_login(user)
    response = client.post(reverse('sessions:start', args=[kata.id]))
    session = Session.objects.get(user=user, kata=kata)
    assert response.status_code == 302
    assert session.workspace_files.filter(name='solution.md').exists()


@pytest.mark.django_db
def test_finish_design_transitions_to_review(client):
    user = User.objects.create_user(email='designer@example.com', password='GoodPass123')
    kata = Kata.objects.create(title='Design Billing', description='Billing kata')
    client.force_login(user)
    client.post(reverse('sessions:start', args=[kata.id]))
    session = Session.objects.get(user=user, kata=kata)
    workspace_file = session.workspace_files.get(is_readonly=False)
    save_response = client.post(
        reverse('sessions:save_design', args=[session.id]),
        {'file_id': workspace_file.id, 'content': 'API gateway, services, database, cache'},
    )
    assert save_response.status_code == 200
    finish_response = client.post(reverse('sessions:finish_design', args=[session.id]))
    assert finish_response.status_code == 200
    session.refresh_from_db()
    assert session.phase == SessionPhase.REVIEW


@pytest.mark.django_db
def test_send_message_uses_selected_reviewer(client, monkeypatch):
    user = User.objects.create_user(email='discuss@example.com', password='GoodPass123')
    kata = Kata.objects.create(title='Design Alerts', description='Alerts kata')
    reviewer_a = AIReviewer.objects.create(name='Reviewer A', system_prompt='Focus on trade-offs.')
    reviewer_b = AIReviewer.objects.create(name='Reviewer B', system_prompt='Focus on operability.')
    KataReviewer.objects.create(kata=kata, reviewer=reviewer_a)
    KataReviewer.objects.create(kata=kata, reviewer=reviewer_b)
    session = Session.objects.create(user=user, kata=kata, phase=SessionPhase.DISCUSSION)
    client.force_login(user)

    def fake_generate_discussion_reply(current_session, message, reviewer=None):
        assert current_session == session
        assert message == 'Can you expand on failure handling?'
        assert reviewer == reviewer_b
        return ChatMessage.objects.create(
            session=session,
            reviewer=reviewer_b,
            sender_type=ChatMessage.SENDER_AI,
            message='Reviewer B reply',
        )

    monkeypatch.setattr(AIReviewService, 'generate_discussion_reply', fake_generate_discussion_reply)

    response = client.post(
        reverse('sessions:send_message', args=[session.id]),
        {'message': 'Can you expand on failure handling?', 'reviewer_id': str(reviewer_b.id)},
    )

    assert response.status_code == 200
    payload = response.json()
    user_message = session.chat_messages.get(sender_type=ChatMessage.SENDER_USER)
    assert user_message.reviewer == reviewer_b
    assert payload['reviewer_name'] == reviewer_b.name
    assert payload['reviewer_id'] == str(reviewer_b.id)
