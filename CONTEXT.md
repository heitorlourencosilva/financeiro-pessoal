# CONTEXT.md — Sistema Financeiro Pessoal

> Fonte da verdade do domínio e do produto. Se a IA contradizer este arquivo
> (ou [docs/decisoes.md](docs/decisoes.md)), o arquivo vence. O usuário é o guardião;
> os testes são a memória executável do sistema.

## Identidade

Sistema web financeiro pessoal, local, para controle de receitas, despesas,
transferências e aportes. Evolui de PF individual para família, múltiplas
fontes de renda (YouTube, blog, site) e investimentos — sem reescrita.

## Stack

| Camada | Tecnologia |
|---|---|
| Backend | .NET 10 WebAPI + FastEndpoints (Vertical Slice + REPR) |
| Persistência | EF Core + PostgreSQL |
| Validação | FluentValidation |
| Frontend | Blazor Server + MudBlazor; gráficos com ApexCharts.Blazor |
| Importação | Parser CSV em C# (OFX planejado) |
| Testes | xUnit + FluentAssertions + Testcontainers + WebApplicationFactory + bUnit |
| Hospedagem | Local → TV Box com Linux (evolução) |
| Estrutura | 2 projetos: `src/Financeiro.Api` + `tests/Financeiro.Tests` |

## Modelo de Domínio — Eixos Independentes

- **Natureza:** Receita | Despesa | Transferencia | Investimento
- **Categoria:** hierárquica (Categoria > Subcategoria)
- **Contexto:** Pessoal | Familiar | YouTube | Blog | Site | Investimentos | Outro
- **Pessoa:** Eu | Conjuge | Filho | Outro
- **Tags:** livres, várias por transação, transversais

Conta bancária é **meio** (onde o dinheiro está); Contexto é **finalidade** (para quê).

## Regras Invioláveis

- **D-001:** Transferência é neutra — não conta como receita nem despesa.
- **D-002:** Conta ≠ Contexto.
- **D-003:** Aporte/Resgate de investimento = transferência neutra no MVP.
- **D-004:** Dinheiro usa `decimal` no Value Object `Dinheiro`, nunca `double`/`float`.
- **D-005:** Nenhuma funcionalidade sem teste. Bug corrigido = teste que reproduz o bug.
- **D-006:** Modelo evolui para família/investimentos sem reescrita.
- **D-007:** Contexto e Pessoa são enum no MVP; migração para tabela é evolução controlada.
- **D-008:** Moeda BRL no MVP, mas `Dinheiro` já carrega moeda.

Demais decisões: [docs/decisoes.md](docs/decisoes.md).

## Escopo do MVP

1. Importação manual de CSV/OFX
2. Normalização de transações
3. Classificação multi-eixo
4. Regras automáticas + sugestão por histórico + fila de revisão
5. Dashboard: composição + fluxo de caixa realizado (D-019)
6. Relatório por conta (com total no final)
7. Filtros por período, categoria, tags, contexto, pessoa
8. Visão sintética, analítica e drill-down
9. Comparação por período e por categoria
10. Testes automatizados em todos os níveis

O andamento de cada item está em [docs/status.md](docs/status.md).

## Fora do MVP (Evolução)

- Orçamento/metas
- Investimentos com posição e rendimento
- Multiusuário com autenticação
- Open Finance via API
- Dashboard por contexto/fonte
- Rateio de transação (uma linha → várias transações)
- Acesso remoto seguro (VPN/Tailscale)
- TV Box com Linux como servidor
- Fluxo de caixa projetado (recorrências/lançamentos futuros)

## Fluxo de Entrada de Dados

Importação (CSV/OFX) → Normalização → Regras automáticas →
Sugestão por histórico → Fila de revisão → Classificação final

## Decisões de Produto

- Comparação = períodos (A) + categorias (B). Real vs. orçado fica fora.
- Dashboard MVP = composição (B) + fluxo de caixa realizado (C) — D-019.
- Analítico/Sintético = agregado vs. detalhe, com drill-down.
- Relatório por conta é separado, com total no final.
- Frontend começa simples: tabelas e números antes de gráficos sofisticados.
