from django.urls import path

from .views import KataListView

app_name = 'katas'

urlpatterns = [
    path('', KataListView.as_view(), name='list'),
]
