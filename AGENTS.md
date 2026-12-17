# Escala do Louvor — Hinos e Escalas de Domingo da Igreja

Guia para agentes de IA e contribuidores que forem trabalhar neste
repositório. Leia este arquivo antes de alterar qualquer código.

## O que é

Aplicativo para montar as escalas de domingo da igreja: escolhe 2 hinos
por domingo a partir da palavra do líder, monta a equipe em rodízio justo
de músicos e cantores, registra confirmações de presença ("Posso" /
"Não posso") com substituto sugerido e exporta a escala em Excel.

Os usuários finais são voluntários da equipe de louvor, muitos com pouca
familiaridade com tecnologia. Toda mudança de interface deve manter a
linguagem simples, botões grandes, confirmações claras (com Desfazer
quando possível) e poucos passos por tarefa.

## Stack e estrutura

- `backend/` — API em C#/.NET 9 (ASP.NET Core) com Clean Architecture e
  DDD:
  - `src/EscalaDoLouvor.Domain` — domínio rico (regras de escala,
    rodízio, substituto, assistente), sem dependências de framework.
  - `src/EscalaDoLouvor.Application` — casos de uso, DTOs, validação
    (FluentValidation) e Result Pattern com erros tipados.
  - `src/EscalaDoLouvor.Infrastructure` — EF Core + Npgsql, migrations,
    seed e exportação Excel (ClosedXML).
  - `src/EscalaDoLouvor.Api` — controllers finos, Swagger/OpenAPI e
    ProblemDetails. Porta local: 5080.
  - `tests/` — testes unitários e de integração (xUnit).
- `src/` — frontend em Next.js (App Router), React e TypeScript. Consome
  a API em `/api` via rewrites para `API_BASE_URL` (ver `next.config.ts`).
- `docs/diagnostico-e-migracao.md` — diagnóstico da migração do backend
  Next.js para .NET: mapa de regras, decisões e riscos. Consulte antes
  de mexer em regras de negócio.
- `docker-compose.yml` — PostgreSQL 17 + API para desenvolvimento.

## Regras de negócio (não quebrar)

1. Cada domingo tem exatamente 2 hinos.
2. Os hinos são escolhidos casando a palavra do líder com as
   palavras-chave de cada hino; sem casamento, varia o repertório
   evitando muitas repetições (repetição ocasional é permitida).
3. Rodízio justo: não repetir músico ou cantor quando há alternativa.
4. A mesma pessoa nunca é escalada em dois instrumentos no mesmo
   domingo.
5. O tom de cada hino é o tom da equipe (editável), não o da gravação
   original.
6. Voluntário responde "Posso" ou "Não posso"; ao recusar, o sistema
   sugere um substituto.
7. Domingo confirmado nunca é alterado por uma regeneração de escala.
8. A escala pode ser gerada por trimestre, por mês ou por data
   específica, e exportada em Excel (.xlsx com abas Escala, Repertório
   e Equipe).
9. Os contratos HTTP/JSON de `/api` são estáveis: ao mudar um contrato,
   atualize frontend e testes na mesma entrega.

## Comandos

```bash
# Ambiente completo (PostgreSQL + API)
docker compose up --build

# Backend: build, formatação e testes
dotnet build backend/EscalaDoLouvor.sln
dotnet format backend/EscalaDoLouvor.sln --verify-no-changes
dotnet test backend/EscalaDoLouvor.sln

# Frontend: tipos, lint e build
npm run typecheck
npm run lint
npm run build
```

Os testes de integração usam Testcontainers (PostgreSQL em Docker). Sem
Docker, defina `ESCALA_TEST_CONNECTION` com uma connection string
administrativa para um PostgreSQL real; a fixture cria e remove um banco
temporário.

## Convenções de código

- Clean Code, KISS e DRY sempre; SOLID e YAGNI quando agregam valor.
- Sem overengineering e sem abstrações prematuras.
- Backend: Result Pattern obrigatório (nada de exceção para fluxo de
  negócio), domínio rico protegendo invariantes (sem modelo anêmico),
  controllers finos delegando para casos de uso.
- Frontend: TypeScript com tipagem explícita, sem `any`; componentes
  React pequenos, Hooks e estado usados corretamente.
- Testes para toda regra de negócio importante; bug corrigido ganha
  teste que o reproduz.
- Antes de entregar: rodar testes, typecheck, lint e build, e revisar
  segurança, performance e tipagem do que foi alterado.

## Dados e segredos

- O seed cria 3 hinos ("Ele é exaltado" em G, "Na unção de Deus" em F e
  "Vem cantar louvores" com tom a definir) e 12 músicos/cantores.
- Credenciais só por variável de ambiente (ver `.env.example`). Nunca
  commitar `.env`, tokens ou senhas reais.

## Fluxo de trabalho

- Branch de trabalho: `dev`.
- O CI roda frontend (typecheck, lint, build) e backend (restore,
  formatação, build, testes unitários e de integração) a cada push.
- Mudanças de regra de negócio começam no domínio e nos testes; a
  interface só reflete o resultado.
