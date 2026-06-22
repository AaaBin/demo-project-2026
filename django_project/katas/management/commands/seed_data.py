import json

from django.core.management.base import BaseCommand

from katas.models import AIReviewer, Kata, KataReviewer


class Command(BaseCommand):
    help = 'Seed sample katas and AI reviewer personas.'

    def handle(self, *args, **options):
        kata_specs = [
            {
                'title': 'Design a Food Delivery Platform',
                'description': 'Design the architecture for a food delivery service that supports ordering, dispatch, payments, and restaurant onboarding.',
                'default_files_json': json.dumps([
                    {'name': 'overview.md', 'content': '# Context\nDescribe system context and constraints.\n'},
                    {'name': 'architecture.md', 'content': '# Architecture\nList components, interactions, and trade-offs.\n'},
                ]),
            },
            {
                'title': 'Scale an Event Ticketing System',
                'description': 'Create an architecture that handles flash sales, fraud prevention, and resilient checkout flows.',
                'default_files_json': json.dumps([
                    {'name': 'requirements.md', 'content': '# Requirements\nCapture traffic spikes, consistency needs, and SLA targets.\n'},
                    {'name': 'solution.md', 'content': '# Solution\nDocument key services, storage, and scaling strategy.\n'},
                ]),
            },
            {
                'title': 'Modernize a Legacy Banking Back Office',
                'description': 'Propose a migration strategy for a legacy back-office suite with strict audit and compliance requirements.',
                'default_files_json': json.dumps([
                    {'name': 'migration-plan.md', 'content': '# Migration Plan\nDescribe sequencing, risks, and controls.\n'},
                ]),
            },
        ]
        reviewer_specs = [
            {
                'name': 'Security Expert',
                'system_prompt': 'You are a security architect. Focus on trust boundaries, secrets management, abuse cases, and defense in depth.',
            },
            {
                'name': 'Software Architect',
                'system_prompt': 'You are a principal software architect. Focus on modularity, scalability, reliability, and trade-offs.',
            },
            {
                'name': 'DBA',
                'system_prompt': 'You are a database architect. Focus on data modeling, consistency, indexing, and operational concerns.',
            },
        ]

        katas = []
        for spec in kata_specs:
            kata, _ = Kata.objects.update_or_create(title=spec['title'], defaults=spec)
            katas.append(kata)

        reviewers = []
        for spec in reviewer_specs:
            reviewer, _ = AIReviewer.objects.update_or_create(name=spec['name'], defaults=spec)
            reviewers.append(reviewer)

        for kata in katas:
            for reviewer in reviewers:
                KataReviewer.objects.get_or_create(kata=kata, reviewer=reviewer)

        self.stdout.write(self.style.SUCCESS('Seed data created successfully.'))
