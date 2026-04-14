# Clinica Agendamentos SPA

Frontend React + TypeScript (Vite) integrado com a API da clinica.

## Telas implementadas

- Login com JWT
- Cadastro de profissionais da saude
- Cadastro de paciente + agendamento de consulta
- Visualizacao da agenda por profissional e dia

## Arquitetura

- `src/app`: providers e router
- `src/features`: modulos por funcionalidade
- `src/shared`: cliente HTTP e utilitarios compartilhados

## Executar

```bash
npm install
npm run dev
```

Configure `.env` a partir de `.env.example`:

```bash
VITE_API_BASE_URL=http://localhost:8080
```

## Testes unitarios

Stack utilizada: `Vitest + React Testing Library + jsdom`.

```bash
npm run test
```

## Build

```bash
npm run build
```
