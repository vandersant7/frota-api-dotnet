# Frota API (.NET)

API de gestão de veículos e administradores em **ASP.NET Core Minimal APIs (.NET 10)**,
com autenticação JWT, papéis Admin/Editor, Entity Framework Core e PostgreSQL.

> Projeto em evolução por etapas. A Etapa 1 (fundação e segurança) trocou o
> MySQL por PostgreSQL, removeu segredos do repositório e passou a guardar
> senhas somente como hash. A Etapa 2 (organização e contrato) trouxe rotas
> em pt-BR, placa única do veículo, busca sem acento, paginação com total e
> erros em ProblemDetails. A Etapa 3 trouxe `/health`, Dockerfile, Compose
completo e CI com PostgreSQL real. As migrations antigas do MySQL foram substituídas
> por migrations novas para PostgreSQL (banco novo, sem migração de dados).

## Tecnologias

- .NET 10 / ASP.NET Core Minimal APIs
- JWT Bearer com issuer e audience validados
- EF Core + Npgsql (PostgreSQL); EF InMemory apenas nos testes
- PasswordHasher do ASP.NET Core Identity para hash de senhas
- Swagger (somente em Development)
- MSTest

## Como rodar com Docker Compose (API + banco)

```bash
cp .env.example .env   # defina POSTGRES_PASSWORD, JWT_KEY e, se quiser, o seed
docker compose up --build
```

A API sobe em `http://localhost:8080` (Swagger em `/swagger`, saúde em
`/health`), aplica as migrations na subida e cria o administrador de seed
somente se `SEED_ADMIN_EMAIL`/`SEED_ADMIN_PASSWORD` estiverem no `.env`.
É o modo de demonstração local (ambiente Development); fora da sua máquina,
use Production e aplique migrations como passo consciente.

## Como rodar localmente sem Docker na API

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

Contrato em pt-BR (quebra declarada em relação às rotas antigas em inglês;
projeto de portfólio, sem consumidores externos conhecidos). Erros seguem
ProblemDetails (RFC 9457) com mensagens em português.

- `POST /auth/login` — login com `{ email, senha }`, retorna JWT (30 minutos)
- `GET /administradores?pagina=1&tamanhoPagina=10`, `GET /administradores/{id}`,
  `POST /administradores` — somente Admin
- `POST /veiculos` e `DELETE /veiculos/{id}` — somente Admin
- `PUT /veiculos/{id}` — Admin ou Editor
- `GET /veiculos?busca=termo&pagina=1&tamanhoPagina=10`, `GET /veiculos/{id}` —
  qualquer usuário autenticado

Veículo: `{ nome, modelo, anoFabricacao, placa }`. A placa é obrigatória e
única, nos formatos antigo (`ABC1234`) ou Mercosul (`ABC1D23`), gravada
normalizada (maiúsculas, sem hífen). A busca por nome, modelo ou placa não
diferencia acento nem caixa. Listagens respondem
`{ itens, pagina, tamanhoPagina, total }`.

## Testes

```bash
dotnet test
```

Localmente os testes usam EF Core InMemory. No CI (GitHub Actions), a
mesma suíte roda contra PostgreSQL 17 real — um banco descartável por
classe de teste, com as migrations aplicadas — provando índices únicos e
a busca traduzida para SQL; há ainda um job que sobe o Docker Compose do
zero e confere `/health` e o login do administrador de seed.
