from django.contrib.auth.mixins import LoginRequiredMixin
from django.views.generic import ListView

from .models import Kata


class KataListView(LoginRequiredMixin, ListView):
    template_name = 'katas/list.html'
    context_object_name = 'katas'
    model = Kata
    queryset = Kata.objects.order_by('title')
