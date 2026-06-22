import uuid

from django.db import models


class Kata(models.Model):
    id = models.UUIDField(primary_key=True, default=uuid.uuid4, editable=False)
    title = models.CharField(max_length=255)
    description = models.TextField()
    default_files_json = models.TextField(default='[]')

    def __str__(self):
        return self.title


class AIReviewer(models.Model):
    id = models.UUIDField(primary_key=True, default=uuid.uuid4, editable=False)
    name = models.CharField(max_length=255)
    system_prompt = models.TextField()
    created_at = models.DateTimeField(auto_now_add=True)

    def __str__(self):
        return self.name


class KataReviewer(models.Model):
    kata = models.ForeignKey(Kata, on_delete=models.CASCADE)
    reviewer = models.ForeignKey(AIReviewer, on_delete=models.CASCADE)

    class Meta:
        unique_together = ('kata', 'reviewer')

    def __str__(self):
        return f'{self.kata} / {self.reviewer}'
