using Financeiro.Infrastructure.Persistence;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Financeiro.Features.RegrasClassificacao;

public sealed class Reativar : EndpointWithoutRequest<RegraClassificacaoResponse>
{
    private readonly FinanceiroDbContext _context;

    public Reativar(FinanceiroDbContext context) => _context = context;

    public override void Configure()
    {
        Put("/api/regras-classificacao/{Id}/reativar");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var id = Route<Guid>("id");
        var regra = await _context.RegrasClassificacaoAutomatica
            .Include(r => r.Categoria)
            .SingleOrDefaultAsync(r => r.Id == id, ct);

        if (regra is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        if (!regra.Categoria.Ativa)
        {
            AddError("A categoria da regra está inativa.");
            await Send.ErrorsAsync(StatusCodes.Status400BadRequest, ct);
            return;
        }

        regra.Reativar();
        await _context.SaveChangesAsync(ct);
        await Send.OkAsync(RegraClassificacaoResponse.FromRegra(regra), ct);
    }
}
