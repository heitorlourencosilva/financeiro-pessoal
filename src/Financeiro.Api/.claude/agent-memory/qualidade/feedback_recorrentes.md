---
name: problemas-recorrentes-blazor
description: Problemas que se repetem nas telas Blazor CRUD (copiadas de Categorias.razor) e nos testes bUnit
metadata:
  type: feedback
---

- Telas novas copiam de Categorias.razor: MensagemErroAsync, ExtrairDetalhe e CriarClient duplicados em cada pagina (candidato a extrair helper).
- Rotulo repetido em campos de edicao inline (Label igual em todas as linhas, sem aria-label por linha).
- Testes bUnit: seletores frageis (`input[type=text]` .Last()), varias asserções num teste, falta teste de falha em PUT/DELETE e de erro de carga.
- Testes bUnit: helpers copiados entre classes (RecordingHttpMessageHandler, ConditionalWeakTable de popover, ValorSelect); asserções vazias (`Markup.Should().NotBeNull()`), `await Task.CompletedTask`.
- Chamadas assincronas que preenchem formulario: checar corrida (guarda so por Id, sem cancelar nem respeitar edicao do usuario) e se ha teste com resposta atrasada (handler sincrono nao consegue).
- Docs (docs/status.md, docs/decisoes.md) nao atualizados ao concluir a tarefa (exigido pelo AGENTS.md).

- ExtrairDetalhe devolve o corpo bruto da resposta (JSON/HTML) ao usuario quando nao acha errors/detail/title; testes com `if (href) ... else` (assercao condicional); pagina so em OnInitializedAsync (ignora mudanca de parametro Id).

**Why:** vistos nas revisoes da tela de regras e da sugestao de classificacao (2026-12-09).
**How to apply:** checar primeiro esses pontos em qualquer nova pagina Components/Pages.
