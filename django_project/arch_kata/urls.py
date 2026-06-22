import json

from django.contrib import admin
from django.contrib.auth.decorators import login_required
from django.shortcuts import render
from django.urls import include, path, reverse

from katas.models import Kata
from sessions_app.models import Session, SessionPhase

_PHASE_ROUTE_MAP = {
    SessionPhase.DESIGN: 'sessions:design',
    SessionPhase.REVIEW: 'sessions:review',
    SessionPhase.DISCUSSION: 'sessions:discussion',
    SessionPhase.REVISION: 'sessions:revision',
    SessionPhase.RATING: 'sessions:result',
    SessionPhase.RESULT: 'sessions:result',
}


@login_required
def home(request):
    katas = list(Kata.objects.order_by('title'))
    active_sessions = list(
        Session.objects.filter(user=request.user)
        .exclude(phase=SessionPhase.RESULT)
        .select_related('kata')
        .order_by('-updated_at')
    )
    # Build a map of kata_id -> active session id for JS dialog logic
    active_session_map = {str(s.kata_id): str(s.id) for s in active_sessions}
    # Attach active session id to each kata for template use
    for kata in katas:
        kata.active_session = active_session_map.get(str(kata.id))
    # Pre-compute resume URLs for active sessions
    sessions_with_urls = [
        (s, reverse(_PHASE_ROUTE_MAP[s.phase], args=[s.id]))
        for s in active_sessions
    ]
    return render(
        request,
        'home.html',
        {
            'katas': katas,
            'sessions_with_urls': sessions_with_urls,
            'has_active_sessions': bool(active_sessions),
        },
    )


urlpatterns = [
    path('admin/', admin.site.urls),
    path('', home, name='home'),
    path('accounts/', include(('accounts.urls', 'accounts'), namespace='accounts')),
    path('katas/', include(('katas.urls', 'katas'), namespace='katas')),
    path('sessions/', include(('sessions_app.urls', 'sessions'), namespace='sessions')),
]
