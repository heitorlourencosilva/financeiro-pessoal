# AGENTS.md

**Financeiro Pessoal** — sistema financeiro pessoal em .NET 10 (FastEndpoints + EF Core/PostgreSQL)
com frontend Blazor Server + MudBlazor. Dois projetos: `src/Financeiro.Api` e `tests/Financeiro.Tests`.

**Leia [CONTEXT.md](CONTEXT.md) antes de qualquer trabalho.** Ele é a fonte da verdade do domínio;
se algo aqui ou em uma resposta da IA o contradisser, o CONTEXT.md vence.

## Comandos

```bash
dotnet build                                                  # deve sair sem warnings
dotnet test                                                   # integração exige Docker
dotnet test --filter "FullyQualifiedName~NomeDaClasse"        # uma classe
dotnet watch run --project src/Financeiro.Api                 # dev
```

## Regras de trabalho

- Uma tarefa por vez. Confirme o próximo passo com o usuário antes de agir e não avance sem confirmação.
- Não invente requisitos: se não está no CONTEXT.md, em `docs/` ou no pedido, **pergunte**.
- Antes de concluir: `dotnet build` sem warnings e `dotnet test` verde.
- Nunca commitar segredos (use user-secrets). Nunca fazer merge nem push sem aprovação do usuário.
- Ao concluir, atualize [docs/status.md](docs/status.md) e, se houver decisão nova, [docs/decisoes.md](docs/decisoes.md) (D-011).
- Mudança de UI (HTML, CSS, layout de componente): use antes a skill `frontend-design`; se ela não carregar, pare.
- Ao final de cada resposta, informe o percentual estimado de contexto em uso (D-020).

## Fluxo com subagentes (testes primeiro — D-022)

Para qualquer tarefa que altere código:

1. **`testador`** escreve os testes do comportamento pedido (incluindo bordas e erros) e confirma que falham
   pelo motivo esperado. Em bug, o teste reproduz o bug (D-005).
2. **`programador`** implementa o código de produção até os testes passarem, sem alterar os testes.
3. **`testador`** roda a suíte completa e reporta o resultado.
4. Se falhar, devolva o erro ao `programador` e repita o passo 3. Limite de 3 tentativas;
   depois, pare e explique o impasse ao usuário.
5. **`qualidade`** revisa antes de dar a tarefa como pronta.
6. Entregue um resumo: o que mudou, testes executados e pendências da revisão.

Não pule nenhuma etapa, mesmo em mudanças pequenas.

### Contexto mínimo para cada subagente

Envie apenas o necessário — nunca o CONTEXT.md inteiro nem este arquivo:

- **Objetivo** em uma ou duas frases e **critérios de aceite** concretos.
- **Arquivos relevantes** (caminhos) e as **regras/decisões que se aplicam**, citadas pelo ID (ex.: D-001, D-015).
- **Links** só para os documentos de `docs/` de que a etapa precisa (tabela abaixo).
- Por etapa: `testador` (passo 1) recebe comportamento + critérios; `programador` recebe os testes que falham
  + caminhos onde implementar; `testador` (passo 3) recebe o que rodar; `qualidade` recebe o escopo do diff.

Se faltar informação para montar esse pacote, pergunte ao usuário em vez de supor.

## Documentação (abra somente quando necessário)

| Documento | Quando ler |
|---|---|
| [docs/status.md](docs/status.md) | Escolher o próximo passo; ver o que já existe e pendências de decisão |
| [docs/decisoes.md](docs/decisoes.md) | Consultar ou registrar decisões D-XXX |
| [docs/arquitetura.md](docs/arquitetura.md) | Estrutura, namespaces, design do domínio, pipeline de transações, frontend |
| [docs/convencoes.md](docs/convencoes.md) | Escrever código de produção ou testes; o que não fazer |
| [docs/configuracao-local.md](docs/configuracao-local.md) | Connection string, user-secrets, perfil de execução, HTTPS/proxy |
