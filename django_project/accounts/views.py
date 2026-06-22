from datetime import timedelta

from django.contrib import messages
from django.contrib.auth import authenticate, get_user_model, login, logout
from django.contrib.auth.mixins import LoginRequiredMixin
from django.shortcuts import redirect
from django.urls import reverse_lazy
from django.utils import timezone
from django.views import View
from django.views.generic.edit import FormView

from .forms import LoginForm, RegistrationForm

User = get_user_model()


class RegisterView(FormView):
    template_name = 'accounts/register.html'
    form_class = RegistrationForm
    success_url = reverse_lazy('katas:list')

    def dispatch(self, request, *args, **kwargs):
        if request.user.is_authenticated:
            return redirect('katas:list')
        return super().dispatch(request, *args, **kwargs)

    def form_valid(self, form):
        user = form.save()
        login(self.request, user, backend='accounts.backends.EmailBackend')
        messages.success(self.request, 'Your account has been created.')
        return super().form_valid(form)


class LoginView(FormView):
    template_name = 'accounts/login.html'
    form_class = LoginForm
    success_url = reverse_lazy('katas:list')
    max_attempts = 5
    lockout_minutes = 15

    def dispatch(self, request, *args, **kwargs):
        if request.user.is_authenticated:
            return redirect('katas:list')
        return super().dispatch(request, *args, **kwargs)

    def form_valid(self, form):
        email = form.cleaned_data['email'].strip().lower()
        password = form.cleaned_data['password']
        user = User.objects.filter(email__iexact=email).first()

        if user and user.locked_until and user.locked_until > timezone.now():
            form.add_error(None, 'Account temporarily locked. Please try again later.')
            return self.form_invalid(form)

        authenticated_user = authenticate(self.request, email=email, password=password)
        if authenticated_user is None:
            if user:
                user.failed_login_attempts += 1
                if user.failed_login_attempts >= self.max_attempts:
                    user.locked_until = timezone.now() + timedelta(minutes=self.lockout_minutes)
                    user.failed_login_attempts = 0
                user.save(update_fields=['failed_login_attempts', 'locked_until'])
            form.add_error(None, 'Invalid email or password.')
            return self.form_invalid(form)

        authenticated_user.failed_login_attempts = 0
        authenticated_user.locked_until = None
        authenticated_user.save(update_fields=['failed_login_attempts', 'locked_until'])
        login(self.request, authenticated_user, backend='accounts.backends.EmailBackend')
        messages.success(self.request, 'Welcome back.')
        return super().form_valid(form)


class LogoutView(LoginRequiredMixin, View):
    def post(self, request, *args, **kwargs):
        logout(request)
        messages.info(request, 'You have been logged out.')
        return redirect('accounts:login')
