# Desafio Técnico - Clínica Agendamentos

API REST em ASP.NET Core com DDD, Dapper e JWT para gestão de agendamentos.

## Stack e decisões técnicas

- .NET 8 com arquitetura em camadas:
  - `ClinicaAgendamentos.Domain`: entidades e exceções de domínio
  - `ClinicaAgendamentos.Application`: regras de negócio e contratos
  - `ClinicaAgendamentos.Infrastructure`: persistência com Dapper + PostgreSQL e geração de JWT
  - `ClinicaAgendamentos.Api`: endpoints REST, autenticação e Swagger
  - `ClinicaAgendamentos.Tests`: testes unitários
- Banco de dados: PostgreSQL
- ORM: Dapper (sem Entity Framework)
- Autenticação: JWT Bearer + Refresh Token com rotação
- Logs persistentes: Serilog com arquivo rotativo em `logs/`
- Mensageria: publisher de eventos de agendamento com mock de Azure Service Bus

## Regras de negócio implementadas

- Paciente só pode ter 1 consulta por profissional por dia
- Profissional só atende 1 consulta por horário
- Atendimento permitido de segunda a sexta, entre 08:00 e 18:00
- Duração fixa da consulta: 30 minutos
- Agendamento valida disponibilidade antes de confirmar

## Executar com Docker

Pré-requisitos: Docker + Docker Compose

```bash
docker compose up --build
```

- API: `http://localhost:8080`
- Swagger: `http://localhost:8080/swagger`

## Executar localmente (sem Docker)

1. Subir PostgreSQL local com base `clinica_agendamentos`
2. Executar script `sql/init.sql`
3. Ajustar connection string em `ClinicaAgendamentos.Api/appsettings.json`
4. Rodar API:

```bash
dotnet run --project ClinicaAgendamentos.Api
```

## Usuário de teste

- Usuário: `admin`
- Senha: `admin123`

## Endpoints principais

- `POST /api/auth/login`
- `POST /api/auth/refresh`
- `POST /api/auth/logout`
- `POST /api/patients`
- `POST /api/professionals`
- `POST /api/appointments`
- `GET /api/professionals/{professionalId}/agenda?day=yyyy-MM-dd`

### Exemplo de resposta de autenticação

```json
{
  "accessToken": "jwt-token",
  "accessTokenExpiresAt": "2026-04-13T11:00:00Z",
  "refreshToken": "refresh-token",
  "refreshTokenExpiresAt": "2026-04-20T11:00:00Z"
}
```

## SPA React

A pasta `spa/` contém um frontend SPA com React + TypeScript (Vite), com estrutura em camadas (`app`, `features`, `shared`) e integração de autenticação. Suas telas são:

- Tela de login
- Cadastro de paciente
- Agendamento de consulta
- Consulta da agenda do profissional

### Executar SPA

```bash
cd spa
# Windows (PowerShell): Copy-Item .env.example .env
# Linux/macOS: cp .env.example .env
npm install
npm run dev
```

- SPA: `http://localhost:5173`
- Ajuste `VITE_API_BASE_URL` no arquivo `.env` se necessário.
- O SPA já usa refresh automático quando recebe `401` da API.

## Logs persistentes

- Arquivos gravados em `ClinicaAgendamentos.Api/logs/` (local) ou `/app/logs` no container.
- No Docker Compose, há volume dedicado `api_logs`.

## Azure Service Bus (mock)

- Ao criar uma consulta, a API publica evento `AppointmentCreated` em um publisher mockado.
- O mock registra no log uma mensagem com o payload do evento.
- Para usar Azure Service Bus real, basta trocar a implementação de `IAppointmentEventPublisher`.

## Deploy em nuvem

- Arquivo `render.yaml` incluído para deploy da API no Render.
- Configure os secrets obrigatórios:
  - `ConnectionStrings__DefaultConnection`
  - `Jwt__Key`

## Pipeline CI/CD

- Workflow em `.github/workflows/ci.yml` com:
  - build + testes do backend (.NET 8)
  - build do frontend SPA
  - build da imagem Docker da API

## Testes

```bash
dotnet test
```

Os testes cobrem regras críticas de agendamento.
