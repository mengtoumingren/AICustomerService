# Configuration Guide

All sensitive configuration values are injected via environment variables at runtime.
This keeps the codebase safe for open-source distribution.

## Configuration via Environment Variables or User Secrets

### Option 1: .NET User Secrets (recommended for development)

```bash
cd backend/AiService/hosts/AllInOne.Host
dotnet user-secrets init
dotnet user-secrets set "AgentCompletion:ApiKey" "sk-your-key"
dotnet user-secrets set "Embedding:ApiKey" "sk-your-key"
```

Keys use the colon (`:`) separator to match the JSON config hierarchy.

### Option 2: Environment Variables

Set environment variables using double underscore (`__`) as separator:

```bash
export AgentCompletion__ApiKey="sk-your-key"
export ConnectionStrings__DefaultConnection="Host=...;Database=...;Username=...;Password=..."
```

### Reference Table

| .NET User Secret Key | Env Variable (Double Underscore) | Description | Dev Default |
|---|---|---|---|
| `AgentCompletion:ApiKey` | `AgentCompletion__ApiKey` | AI model provider API key | *(required)* |
| `Embedding:ApiKey` | `Embedding__ApiKey` | Embedding service API key | *(required)* |
| `ConnectionStrings:DefaultConnection` | `ConnectionStrings__DefaultConnection` | PostgreSQL connection string | `Host=localhost;Port=5432;Database=AiService_AllInOne;User ID=postgres;Password=postgres;` |
| `ConnectionStrings:rabbitmq` | `ConnectionStrings__rabbitmq` | RabbitMQ connection string | `amqp://guest:guest@localhost:5672` |
| `Jwt:SecretKey` | `Jwt__SecretKey` | JWT signing key (32+ chars) | `dev-secret-key-do-not-use-in-production` |
| `ServiceAuth:SecretKey` | `ServiceAuth__SecretKey` | Service-to-service auth key | `dev-service-secret-key` |
| `GitHub:ClientId` | `GitHub__ClientId` | GitHub OAuth App client ID | *(optional)* |
| `GitHub:ClientSecret` | `GitHub__ClientSecret` | GitHub OAuth App client secret | *(optional)* |
| `Email:Host` | `Email__Host` | SMTP server hostname | `localhost` |
| `Email:Username` | `Email__Username` | SMTP username | *(optional)* |
| `Email:Password` | `Email__Password` | SMTP password | *(optional)* |

### Docker Compose Environment Variables

For `deploy/infrastructure/docker-compose.yml`, a separate `.env` file in the project root controls infrastructure passwords:

| Variable | Default |
|----------|---------|
| `DB_PASSWORD` | `change_me_deploy` |
| `RABBITMQ_PASSWORD` | `change_me_deploy` |
| `OTLP_ENDPOINT` | OpenTelemetry collector endpoint | `http://127.0.0.1:4317` |

## Quick Start (Development)

### Option 1: .env file

Create a `.env` file in the project root:

```bash
# Database
DB_HOST=localhost
DB_PORT=5432
DB_USER=postgres
DB_PASSWORD=postgres

# RabbitMQ
RABBITMQ_HOST=localhost
RABBITMQ_PORT=5672
RABBITMQ_USER=guest
RABBITMQ_PASSWORD=guest

# AI Model
OPENAI_API_KEY=sk-your-key-here
EMBEDDING_API_KEY=sk-your-key-here
EMBEDDING_HOST=localhost

# JWT
JWT_SECRET=your-development-secret-key-change-in-production

# Service Auth
SERVICE_AUTH_SECRET=your-development-service-secret

# Email (optional for dev)
SMTP_HOST=smtp.example.com
SMTP_USER=noreply@example.com
SMTP_PASSWORD=
SMTP_FROM=noreply@example.com
```

### Option 2: .NET User Secrets (Windows)

```bash
cd backend/AiService/hosts/AllInOne.Host
dotnet user-secrets set "DB_HOST" "localhost"
dotnet user-secrets set "DB_PASSWORD" "postgres"
# ... repeat for each variable
```

## Infrastructure Dependencies

The project requires the following services. Use Docker Compose to start them:

```bash
docker compose -f deploy/infrastructure/docker-compose.yml up -d
```

This starts: PostgreSQL, Redis, RabbitMQ, Consul, and Qdrant.
