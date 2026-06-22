from django.contrib import admin

from .models import ChatMessage, Rating, Session, WorkspaceFile


@admin.register(Session)
class SessionAdmin(admin.ModelAdmin):
    list_display = ('id', 'user', 'kata', 'phase', 'updated_at')
    list_filter = ('phase',)
    search_fields = ('user__email', 'kata__title')


@admin.register(WorkspaceFile)
class WorkspaceFileAdmin(admin.ModelAdmin):
    list_display = ('name', 'session', 'type', 'is_readonly', 'version', 'updated_at')
    list_filter = ('type', 'is_readonly')
    search_fields = ('name', 'session__user__email')


@admin.register(ChatMessage)
class ChatMessageAdmin(admin.ModelAdmin):
    list_display = ('session', 'sender_type', 'reviewer', 'created_at')
    list_filter = ('sender_type',)
    search_fields = ('message',)


@admin.register(Rating)
class RatingAdmin(admin.ModelAdmin):
    list_display = ('session', 'reviewer', 'score', 'created_at')
    list_filter = ('score',)
