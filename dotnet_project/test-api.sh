#!/bin/bash

# Helper script for testing ArchKata API with authentication

# User IDs for testing
REGULAR_USER="550e8400-e29b-41d4-a716-446655440000"
ADMIN_USER="550e8400-e29b-41d4-a716-446655440001"

# API Base URL
API_URL="${API_URL:-http://localhost:5000}"

echo "ArchKata API Test Helper"
echo "========================"
echo ""

# Function to test health endpoint
test_health() {
    echo "Testing health endpoint..."
    curl -s "${API_URL}/health" | jq .
    echo ""
}

# Function to create a sample kata (admin only)
create_sample_kata() {
    echo "Creating sample kata (admin)..."
    curl -s -X POST "${API_URL}/katas" \
        -H "Cookie: ArchKataAuth=${ADMIN_USER}|true" \
        -H "Content-Type: application/json" \
        -d '{
            "name": "Microservice Chat App",
            "description": "Design a scalable real-time chat system",
            "story": "Your startup is building a chat application that needs to support millions of users with real-time messaging, presence indicators, and message history.",
            "requirement": "Must support: 10K concurrent users, <100ms message latency, message persistence, typing indicators, user presence, read receipts, file sharing up to 10MB",
            "constraint": "Budget $50K/month AWS, 6-month timeline, 3-person team (1 backend, 1 frontend, 1 DevOps), Must use managed services where possible"
        }' | jq .
    echo ""
}

# Function to list katas
list_katas() {
    echo "Listing katas..."
    curl -s "${API_URL}/katas" \
        -H "Cookie: ArchKataAuth=${REGULAR_USER}|false" | jq .
    echo ""
}

# Function to create a reviewer (admin only)
create_sample_reviewer() {
    echo "Creating sample reviewer (admin)..."
    curl -s -X POST "${API_URL}/reviewers" \
        -H "Cookie: ArchKataAuth=${ADMIN_USER}|true" \
        -H "Content-Type: application/json" \
        -d '{
            "name": "Security Architect",
            "systemPrompt": "You are a security-focused software architect with 15 years of experience. Review designs with a critical eye toward security vulnerabilities, threat modeling, authentication/authorization, data protection, and compliance. Ask probing questions about potential attack vectors and suggest security best practices."
        }' | jq .
    echo ""
}

# Function to list reviewers
list_reviewers() {
    echo "Listing reviewers (admin)..."
    curl -s "${API_URL}/reviewers" \
        -H "Cookie: ArchKataAuth=${ADMIN_USER}|true" | jq .
    echo ""
}

# Main menu
case "${1}" in
    health)
        test_health
        ;;
    kata:create)
        create_sample_kata
        ;;
    kata:list)
        list_katas
        ;;
    reviewer:create)
        create_sample_reviewer
        ;;
    reviewer:list)
        list_reviewers
        ;;
    setup)
        echo "Running initial setup..."
        test_health
        create_sample_kata
        create_sample_reviewer
        echo "Setup complete!"
        ;;
    *)
        echo "Usage: $0 {health|kata:create|kata:list|reviewer:create|reviewer:list|setup}"
        echo ""
        echo "Commands:"
        echo "  health           - Test health endpoint"
        echo "  kata:create      - Create a sample kata"
        echo "  kata:list        - List all katas"
        echo "  reviewer:create  - Create a sample reviewer"
        echo "  reviewer:list    - List all reviewers"
        echo "  setup            - Run initial setup (create sample data)"
        echo ""
        echo "Environment:"
        echo "  API_URL          - Base URL for API (default: http://localhost:5000)"
        exit 1
        ;;
esac
