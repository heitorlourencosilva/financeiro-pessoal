# Revisões de qualidade

- Em 2026-11-21: revisão confirmou build verde, 192 testes verdes e Docker 29.9.2 disponível.
- Warning pendente: NU1902 sobre `AngleSharp 1.2.0` (dependência transitiva dos testes, via bunit/AngleSharp.Diffing).
- Verificar sempre diffs locais antes de atribuir mudanças à validação; neste estado havia muitos arquivos modificados/adicionados não relacionados à execução dos testes.
- Em atualizações FastEndpoints, conferir o lifetime dos validadores e todos os usos de `Send.*Async`.
- Docs desatualizados após feature nova (ex.: docs/arquitetura.md, status.md com pendência já resolvida): checar sempre.
- Ao criar entidades com índice único, revisar também a corrida entre a checagem preventiva e `SaveChangesAsync`.
