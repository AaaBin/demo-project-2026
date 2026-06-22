import pytest
from django.contrib.auth import get_user_model
from django.urls import reverse

User = get_user_model()


@pytest.mark.django_db
def test_register_view_creates_user(client):
    response = client.post(
        reverse('accounts:register'),
        {
            'email': 'new@example.com',
            'password1': 'VerySecurePass123',
            'password2': 'VerySecurePass123',
        },
    )
    assert response.status_code == 302
    assert User.objects.filter(email='new@example.com').exists()


@pytest.mark.django_db
def test_login_lockout_after_five_failures(client):
    user = User.objects.create_user(email='locked@example.com', password='GoodPass123')
    for _ in range(5):
        client.post(reverse('accounts:login'), {'email': user.email, 'password': 'wrong-password'})
    user.refresh_from_db()
    assert user.locked_until is not None
    response = client.post(reverse('accounts:login'), {'email': user.email, 'password': 'GoodPass123'})
    assert b'Account temporarily locked' in response.content
