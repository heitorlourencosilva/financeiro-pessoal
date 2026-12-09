using Financeiro.Infrastructure.Persistence;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Financeiro.Features.Transacoes;

public class Excluir : Endpoint<Excluir.FeatureRequest>
{
    private readonly FinanceiroDbContext _context;

    public Excluir(FinanceiroDbContext context)
    {
        _context = context;
    }

    public override void Configure()
    {
        Delete("/api/transacoes/{Id}");
        AllowAnonymous();
    }

    public override async Task HandleAsync(Excluir.FeatureRequest request, CancellationToken ct)
    {
        var transacao = await _context.Transacoes
            .Include(t => t.Tags)
            .SingleOrDefaultAsync(t => t.Id == request.Id, ct);

        if (transacao is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        // A junção TransacaoTags usa DeleteBehavior.Restrict: remove os vínculos antes da transação.
        transacao.Tags.Clear();
        _context.Transacoes.Remove(transacao);
        await _context.SaveChangesAsync(ct);

        await Send.NoContentAsync(ct);
    }

    public record FeatureRequest(Guid Id);
}
