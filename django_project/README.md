# arch kata

The arch kata is a Django-based application designed to help me practice system architecture design. By utilizing LLMs, the platform automates the process of reviewing, discussing, and rating proposed architecture designs across various scenario-based katas.

---

## Technical Stack
* Language: Python `3.14`
* Framework: Django `6.0+`
* Database: SQLite (development), PostgreSQL (production)
* Frontend: Tailwind CSS (CDN-based), Monaco Editor (for VS-Code-like text editing in browser)
* AI Integration: LangChain & LiteLLM (supporting Gemini, Claude, and OpenAI), Langfuse for tracing/observability
* Authentication/Security: Argon2 password hashing, secure environment variables with `python-decouple`

---

## Getting Started

### 1. Prerequisites
Ensure you have Python 3.14 installed.
This project is configured to use [uv](https://github.com/astral-sh/uv) for fast package and environment management, but standard virtual environments and `pip` are also supported.

### 2. Environment Setup

#### Option A: Using `uv` (Recommended)
`uv` automatically handles Python versions, virtual environment creation, and dependency resolution:
```bash
# Sync dependencies and create a virtual environment
uv sync
```

#### Option B: Using standard Python & pip
```bash
# Create and activate a virtual environment
python -m venv .venv
source .venv/bin/activate  # On Windows: .venv\Scripts\activate

# Install dependencies
pip install -r requirements.txt
```

### 3. Environment Variables
Copy the sample environment file and configure your API keys and settings:
```bash
cp .env.example .env
```
Open `.env` and configure:
* LLM API Keys: Ensure at least one LLM provider is active (`GOOGLE_API_KEY`, `ANTHROPIC_API_KEY`, or `OPENAI_API_KEY`).
* Database URL: Defaults to SQLite `db.sqlite3` in development.

---

## Database & Initialization

Run the migrations to set up the database schema:
```bash
# Using uv
uv run python manage.py migrate

# Or with activated venv
python manage.py migrate
```

Seed the application with default Architectural Katas (e.g., Food Delivery Platform, Ticket System) and AI Reviewer Personas (e.g., Security Expert, Software Architect, DBA):
```bash
# Using uv
uv run python manage.py seed_data

# Or with activated venv
python manage.py seed_data
```

---

## Running the Application

Start the local development server:
```bash
# Using uv
uv run python manage.py runserver

# Or with activated venv
python manage.py runserver
```
Visit the application in your browser at `http://127.0.0.1:8000/`.

---

## Running Tests

Tests are managed using `pytest` and `pytest-django`:
```bash
# Using uv
uv run pytest

# Or with activated venv
pytest
```
To run tests with code coverage:
```bash
uv run pytest --cov
```
