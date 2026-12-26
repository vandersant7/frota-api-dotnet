# Frota API (.NET)

API de gestão de veículos e administradores em **ASP.NET Core Minimal APIs (.NET 10)**,
com autenticação JWT, papéis Admin/Editor, Entity Framework Core e PostgreSQL.

> Projeto em evolução por etapas. A Etapa 1 (fundação e segurança) trocou o
> MySQL por PostgreSQL, removeu segredos do repositório e passou a guardar
> senhas somente como hash. As migrations antigas do MySQL foram substituídas
> por uma migration inicial nova para PostgreSQL (banco novo, sem migração de dados).

## Tecnologias

- .NET 10 / ASP.NET Core Minimal APIs
- JWT Bearer com issuer e audience validados
- EF Core + Npgsql (PostgreSQL); EF InMemory apenas nos testes
- PasswordHasher do ASP.NET Core Identity para hash de senhas
- Swagger (somente em Development)
- MSTest

## Como rodar localmente

Pré-requisitos: .NET 10 SDK e Docker (para o PostgreSQL).

1. Suba o banco:

   ```bash
   cp .env.example .env   # defina POSTGRES_PASSWORD no .env
   docker compose up -d
   ```

2. Configure os segredos por variáveis de ambiente (nunca no `appsettings.json`):

   ```bash
   export ConnectionStrings__DefaultConnection="Host=localhost;Port=5432;Database=frota_api;Username=frota;Password=<senha-do-.env>"
   export Jwt__Key="<chave-com-pelo-menos-32-caracteres>"
   # Opcional, somente em Development: cria o primeiro administrador
   export Seed__AdminEmail="admin@exemplo.com"
   export Seed__AdminPassword="<senha-do-admin-local>"
   ```

3. Aplique as migrations e rode a API:

   ```bash
   dotnet tool restore
   dotnet ef database update --project Api
   dotnet run --project Api
   ```

Sem `Jwt__Key` ou sem connection string a aplicação não sobe e informa o que falta.

## Endpoints principais

- `POST /administrator/login` — login, retorna JWT (30 minutos)
- `GET /administrators`, `GET /administrator/{id}`, `POST /administrator` — somente Admin
- `POST /veiculos` e `DELETE /veiculos/{id}` — somente Admin
- `PUT /veiculos/{id}` — Admin ou Editor
- `GET /veiculos`, `GET /veiculos/{id}` — qualquer usuário autenticado

## Testes

```bash
dotnet test
```

Os testes usam EF Core InMemory; a migration do PostgreSQL é gerada e
conferida, mas não é aplicada pela suíte de testes.
