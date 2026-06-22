from django.urls import path

from . import views

app_name = 'sessions'

urlpatterns = [
    path('start/<uuid:kata_id>/', views.StartSessionView.as_view(), name='start'),
    path('start-fresh/<uuid:kata_id>/', views.StartFreshSessionView.as_view(), name='start_fresh'),
    path('start-random/', views.StartRandomSessionView.as_view(), name='start_random'),
    path('<uuid:session_id>/design/', views.DesignView.as_view(), name='design'),
    path('<uuid:session_id>/design/save/', views.save_design, name='save_design'),
    path('<uuid:session_id>/design/finish/', views.FinishDesignView.as_view(), name='finish_design'),
    path('<uuid:session_id>/review/', views.ReviewView.as_view(), name='review'),
    path('<uuid:session_id>/review/trigger/', views.trigger_review, name='trigger_review'),
    path('<uuid:session_id>/discussion/', views.DiscussionView.as_view(), name='discussion'),
    path('<uuid:session_id>/discussion/message/', views.send_message, name='send_message'),
    path('<uuid:session_id>/discussion/finish/', views.finish_discussion, name='finish_discussion'),
    path('<uuid:session_id>/revision/', views.RevisionView.as_view(), name='revision'),
    path('<uuid:session_id>/revision/save/', views.save_revision, name='save_revision'),
    path('<uuid:session_id>/revision/finish/', views.finish_revision, name='finish_revision'),
    path('<uuid:session_id>/result/', views.ResultView.as_view(), name='result'),
]
