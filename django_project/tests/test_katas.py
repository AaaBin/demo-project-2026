import pytest
from django.contrib.auth import get_user_model
from django.urls import reverse

from katas.models import Kata

User = get_user_model()


@pytest.mark.django_db
def test_kata_list_requires_login(client):
    response = client.get(reverse('katas:list'))
    assert response.status_code == 302
    assert reverse('accounts:login') in response.url


@pytest.mark.django_db
def test_kata_list_shows_empty_state_and_items(client):
    user = User.objects.create_user(email='viewer@example.com', password='GoodPass123')
    client.force_login(user)
    response = client.get(reverse('katas:list'))
    assert b'No katas yet' in response.content

    Kata.objects.create(title='Design Payments', description='Design a payment platform.')
    response = client.get(reverse('katas:list'))
    assert b'Design Payments' in response.content
