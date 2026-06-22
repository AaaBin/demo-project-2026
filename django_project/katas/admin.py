from django.contrib import admin

from .models import AIReviewer, Kata, KataReviewer


@admin.register(Kata)
class KataAdmin(admin.ModelAdmin):
    list_display = ('title',)
    search_fields = ('title',)


@admin.register(AIReviewer)
class AIReviewerAdmin(admin.ModelAdmin):
    list_display = ('name', 'created_at')
    search_fields = ('name',)


@admin.register(KataReviewer)
class KataReviewerAdmin(admin.ModelAdmin):
    list_display = ('kata', 'reviewer')
    search_fields = ('kata__title', 'reviewer__name')
