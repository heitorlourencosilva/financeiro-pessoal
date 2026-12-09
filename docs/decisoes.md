# Histórico de Decisões

> Decisões numeradas e datadas. Nova decisão = nova linha com o próximo ID.
> Em caso de conflito com qualquer resposta da IA, esta tabela vence.

| ID | Data | Decisão |
|---|---|---|
| D-001 | 2026-10-10 | Transferência é neutra |
| D-002 | 2026-10-10 | Conta ≠ Contexto |
| D-003 | 2026-10-10 | Aporte/Resgate = transferência neutra |
| D-004 | 2026-10-10 | Dinheiro com decimal + Value Object |
| D-005 | 2026-10-10 | Testes obrigatórios |
| D-006 | 2026-10-10 | Modelo evolutivo sem reescrita |
| D-007 | 2026-10-10 | Contexto e Pessoa como enum no MVP |
| D-008 | 2026-10-10 | BRL no MVP, Dinheiro com moeda |
| D-009 | 2026-10-10 | Estrutura enxuta: 2 projetos |
| D-010 | 2026-10-10 | Frontend: Blazor Server + MudBlazor |
| D-011 | 2026-10-11 | Atualizar a documentação conforme trabalha |
| D-012 | 2026-10-12 | Classificar retorna 404 se qualquer TagId não existir (não ignora silenciosamente) |
| D-013 | 2026-10-12 | Endpoints PUT com FeatureRequest vazio exigem Content-Type application/json; cliente envia corpo `{}` |
| D-014 | 2026-10-12 | Normalização de descrição é regra de domínio; vive em `Financeiro.Domain.Services.DescricaoNormalizador` e é aplicada pelo construtor de `Transacao` e por `Atualizar`, nunca nos endpoints |
| D-015 | 2026-10-12 | Endpoints de listagem/obtenção não incluem `Tags` via `.Include()` — o `TransacaoResponse` não expõe tags. **Aplica-se a endpoints, não a testes** — testes que verificam persistência de tags devem usar `.Include(t => t.Tags)` |
| D-016 | 2026-10-12 | `Desclassificar` limpa as Tags associadas além de remover a categoria |
| D-017 | 2026-10-12 | Reclassificação é permitida — chamar `Classificar` em transação já classificada sobrescreve a classificação anterior sem erro |
| D-018 | 2026-10-12 | `FeatureResponse` de transações é compartilhado em `TransacaoResponse` (record único), eliminando duplicação entre endpoints |
| D-019 | 2026-10-20 | Dashboard MVP entrega fluxo de caixa **realizado** apenas; projeção futura (recorrências/agendamentos) fica como evolução, dependente de decisão de modelo própria |
| D-020 | 2026-10-22 | Toda resposta da IA deve informar o percentual estimado de contexto em uso no final |
| D-021 | 2026-11-20 | Regras automáticas de classificação com prioridade e correspondência por limites de termos normalizados; histórico serve como sugestão, não classificação automática |
| D-022 | 2026-12-08 | Fluxo dos subagentes é testes primeiro: `testador` escreve os testes → `programador` implementa → `testador` valida → `qualidade` revisa |
| D-023 | 2026-12-09 | Transação é excluída de vez (`DELETE /api/transacoes/{Id}`, hard delete, sem soft delete); o vínculo com Tags é removido e as Tags permanecem. Frontend exige confirmação na listagem e na fila de revisão |
| D-024 | 2026-12-09 | Transferências e investimentos permanecem na fila de revisão e são classificados como qualquer transação. Na classificação o usuário pode corrigir a natureza (ex.: um "TRANSF" importado pode ser pagamento a uma pessoa → Despesa, recebimento → Receita, depósito/aplicação → Transferência/Investimento). Continuam fora de regras automáticas e sugestões (D-021) |
| D-025 | 2026-12-09 | Transações com data futura são aceitas (sem bloqueio); rever se causar problema |
| D-026 | 2026-12-09 | Sugestão por histórico (D-021) também vale para descrição de um termo só quando for idêntica a uma já classificada (ex.: "DROGASIL"); termos genéricos (PIX, TED, DOC, TRANSF, BOLETO) continuam sem sugestão |
| D-027 | 2026-12-09 | A listagem de Transações é paginada com 50 itens por página |
| D-028 | 2026-12-09 | O extrato do Itaú chega como `.txt` (mesmo conteúdo do CSV, sem linha de cabeçalho); a importação aceita `.csv` e `.txt` |
| D-029 | 2026-12-09 | Regra de classificação desativada pode ser reativada pela tela de Regras |
