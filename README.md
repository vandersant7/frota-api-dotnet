# Frota API (.NET)

[![CI](https://github.com/vandersant7/frota-api-dotnet/actions/workflows/ci.yml/badge.svg)](https://github.com/vandersant7/frota-api-dotnet/actions/workflows/ci.yml)

API de gestão de veículos e administradores em **ASP.NET Core Minimal APIs
(.NET 10)**, com autenticação JWT, papéis Admin/Editor, Entity Framework Core
e PostgreSQL. Interface, rotas e mensagens em português.

![Documentação da API no Scalar](docs/images/scalar-desktop.png)

| Endpoint de cadastro de veículo | No celular |
| --- | --- |
| ![POST /veiculos no Scalar](docs/images/scalar-endpoint-veiculos.png) | ![Scalar em tela de celular](docs/images/scalar-mobile.png) |

## Funcionalidades

- **Autenticação JWT** (30 minutos, issuer e audience validados), senhas
  guardadas somente como hash e e-mail de administrador único.
- **Papéis:** Admin cria administradores, cadastra e exclui veículos;
  Editor atualiza veículos; qualquer usuário autenticado consulta.
- **Veículo com placa única** nos formatos antigo (`ABC1234`) e Mercosul
  (`ABC1D23`), validada e gravada normalizada (maiúsculas, sem hífen).
- **Busca sem acento nem caixa** por nome, modelo ou placa, com paginação
  que informa o total (`{ itens, pagina, tamanhoPagina, total }`).
- **Erros em ProblemDetails** (RFC 9457), com mensagens em pt-BR e
  validação com FluentValidation.
- **`/health`** anônimo, sem vazar detalhes internos.
- **Documentação interativa no Scalar** (somente em Development), sobre o
  documento OpenAPI gerado pelo Swashbuckle.

## Stack

- .NET 10 / ASP.NET Core Minimal APIs
- EF Core + Npgsql (PostgreSQL 17); EF InMemory apenas nos testes locais
- JWT Bearer, PasswordHasher do ASP.NET Core Identity
- FluentValidation, Scalar + OpenAPI
- MSTest, GitHub Actions, Docker

## Arquitetura

```mermaid
flowchart LR
    Cliente -->|JWT| Endpoints[Endpoints por recurso]
    Endpoints --> Servicos[Serviços de domínio]
    Servicos --> EF[EF Core]
    EF --> PG[(PostgreSQL)]
    Endpoints -.->|Development| Scalar[Scalar / OpenAPI]
```

Projeto único, organizado em camadas internas (`Endpoints`, `Domain`,
`Infrastructure`) — sem projetos separados nem CQRS: o tamanho do projeto
não pede essa complexidade.

## Como rodar com Docker Compose (API + banco)

```bash
cp .env.example .env   # defina POSTGRES_PASSWORD, JWT_KEY e, se quiser, o seed
docker compose up --build
```

A API sobe em `http://localhost:8080` (Scalar em `/scalar`, saúde em
`/health`), aplica as migrations na subida e cria o administrador de seed
somente se `SEED_ADMIN_EMAIL`/`SEED_ADMIN_PASSWORD` estiverem no `.env` —
nunca há senha padrão. É o modo de demonstração local (ambiente
Development); fora da sua máquina, use Production e aplique migrations
como passo consciente.

## Como rodar localmente sem Docker na API

Pré-requisitos: .NET 10 SDK e Docker (para o PostgreSQL).

1. Suba o banco:

   ```bash
   cp .env.example .env   # defina POSTGRES_PASSWORD no .env
   docker compose up -d db
   ```

2. Configure os segredos por variáveis de ambiente (nunca no
   `appsettings.json`):

   ```bash
   export ConnectionStrings__DefaultConnection="Host=localhost;Port=5432;Database=frota_api;Username=frota;Password=<sua-senha-do-postgres>"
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

Sem `Jwt__Key` ou sem connection string a aplicação não sobe e informa o
que falta — não existe chave de reserva no código.

## Contrato de rotas

Erros seguem ProblemDetails com mensagens em português. Exemplos curtos:

```bash
# Login (retorna { email, profile, token })
curl -X POST http://localhost:8080/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"admin@exemplo.com","senha":"<senha-do-admin-local>"}'

# Cadastrar veículo (somente Admin)
curl -X POST http://localhost:8080/veiculos \
  -H "Authorization: Bearer <token>" -H "Content-Type: application/json" \
  -d '{"nome":"Caminhão baú","modelo":"Delivery 11.180","anoFabricacao":2024,"placa":"ABC1D23"}'

# Buscar sem acento, com paginação
curl "http://localhost:8080/veiculos?busca=caminhao&pagina=1&tamanhoPagina=10" \
  -H "Authorization: Bearer <token>"
```

| Rota | Quem pode | Descrição |
| --- | --- | --- |
| `POST /auth/login` | anônimo | Login, retorna JWT |
| `GET /administradores`, `GET /administradores/{id}`, `POST /administradores` | Admin | Gestão de administradores |
| `GET /veiculos`, `GET /veiculos/{id}` | autenticado | Consulta com busca e paginação |
| `POST /veiculos`, `DELETE /veiculos/{id}` | Admin | Cadastro e exclusão |
| `PUT /veiculos/{id}` | Admin ou Editor | Atualização |
| `GET /health` | anônimo | Saúde da aplicação e do banco |

Veículo: `{ nome, modelo, anoFabricacao, placa }`, ano entre 1950 e o ano
atual + 1. Placa duplicada ou e-mail duplicado respondem `409`; validação
responde `400` com os campos; não encontrado, `404`.

## Testes e CI

```bash
dotnet test
```

Localmente os testes usam EF Core InMemory (os de banco real ficam
inconclusivos, declarados). No CI (GitHub Actions), a mesma suíte roda
contra PostgreSQL 17 real — um banco descartável por classe de teste, com
as migrations aplicadas — provando índices únicos e a busca traduzida para
SQL; há ainda um job que sobe o Docker Compose do zero e confere `/health`
e o login do administrador de seed. O CI também verifica formatação,
build sem warnings e pacotes vulneráveis.

## Decisões e limites

- Este projeto nasceu como `AutoTrackMinimalApi` (Minimal API de estudo) e
  foi evoluído em etapas: segurança, organização/contrato, testes/CI/Docker
  e vitrine. O nome antigo redireciona para este repositório.
- As rotas antigas em inglês foram substituídas pelas rotas em pt-BR:
  **quebra de contrato declarada** (projeto de portfólio, sem consumidores
  externos conhecidos).
- As migrations antigas do MySQL foram substituídas por migrations novas
  para PostgreSQL: banco novo, sem migração de dados.
- Seed de administrador existe somente em Development e somente com
  e-mail e senha vindos da configuração.
- Não é sistema de rastreamento veicular nem de frotas corporativo: é um
  cadastro de veículos com administradores, feito para demonstrar uma API
  .NET completa e segura em escala pequena.

## Licença

MIT — veja [LICENSE](LICENSE).
