import uuid

from django.conf import settings
from django.db import models


class SessionPhase(models.TextChoices):
    DESIGN = 'design', 'Design'
    REVIEW = 'review', 'Review'
    DISCUSSION = 'discussion', 'Discussion'
    REVISION = 'revision', 'Revision'
    RATING = 'rating', 'Rating'
    RESULT = 'result', 'Result'


class Session(models.Model):
    id = models.UUIDField(primary_key=True, default=uuid.uuid4, editable=False)
    user = models.ForeignKey(settings.AUTH_USER_MODEL, on_delete=models.CASCADE)
    kata = models.ForeignKey('katas.Kata', on_delete=models.CASCADE)
    phase = models.CharField(max_length=20, choices=SessionPhase.choices, default=SessionPhase.DESIGN)
    created_at = models.DateTimeField(auto_now_add=True)
    updated_at = models.DateTimeField(auto_now=True)

    class Meta:
        ordering = ['-updated_at']

    def __str__(self):
        return f'{self.user} / {self.kata} / {self.phase}'


class WorkspaceFile(models.Model):
    TYPE_FILE = 'FILE'
    TYPE_DIRECTORY = 'DIRECTORY'
    TYPE_CHOICES = [(TYPE_FILE, 'FILE'), (TYPE_DIRECTORY, 'DIRECTORY')]

    id = models.UUIDField(primary_key=True, default=uuid.uuid4, editable=False)
    session = models.ForeignKey(Session, on_delete=models.CASCADE, related_name='workspace_files')
    parent = models.ForeignKey('self', null=True, blank=True, on_delete=models.SET_NULL)
    generated_by_reviewer = models.ForeignKey('katas.AIReviewer', null=True, blank=True, on_delete=models.SET_NULL)
    type = models.CharField(max_length=20, choices=TYPE_CHOICES, default=TYPE_FILE)
    name = models.CharField(max_length=255)
    content = models.TextField(default='')
    is_readonly = models.BooleanField(default=False)
    version = models.IntegerField(default=1)
    created_at = models.DateTimeField(auto_now_add=True)
    updated_at = models.DateTimeField(auto_now=True)

    class Meta:
        ordering = ['name', 'created_at']

    def __str__(self):
        return self.name


class ChatMessage(models.Model):
    SENDER_USER = 'USER'
    SENDER_AI = 'AI'
    SENDER_CHOICES = [(SENDER_USER, 'User'), (SENDER_AI, 'AI')]

    id = models.UUIDField(primary_key=True, default=uuid.uuid4, editable=False)
    session = models.ForeignKey(Session, on_delete=models.CASCADE, related_name='chat_messages')
    reviewer = models.ForeignKey('katas.AIReviewer', null=True, blank=True, on_delete=models.SET_NULL)
    sender_type = models.CharField(max_length=5, choices=SENDER_CHOICES)
    message = models.TextField()
    created_at = models.DateTimeField(auto_now_add=True)

    class Meta:
        ordering = ['created_at']

    def __str__(self):
        return f'{self.sender_type}: {self.message[:40]}'


class Rating(models.Model):
    id = models.UUIDField(primary_key=True, default=uuid.uuid4, editable=False)
    session = models.ForeignKey(Session, on_delete=models.CASCADE, related_name='ratings')
    reviewer = models.ForeignKey('katas.AIReviewer', on_delete=models.CASCADE)
    score = models.IntegerField()
    feedback_summary = models.TextField()
    created_at = models.DateTimeField(auto_now_add=True)

    class Meta:
        ordering = ['-created_at']

    def __str__(self):
        return f'{self.reviewer} ({self.score})'
