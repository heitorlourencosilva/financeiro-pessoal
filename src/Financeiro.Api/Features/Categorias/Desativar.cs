using Financeiro.Infrastructure.Persistence;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Financeiro.Features.Categorias;

public class Desativar : Endpoint<Desativar.FeatureRequest, Desativar.FeatureResponse>
{
    private readonly FinanceiroDbContext _context;

    public Desativar(FinanceiroDbContext context)
    {
        _context = context;
    }

    public override void Configure()
    {
        Delete("/api/categorias/{Id}/desativar");
        AllowAnonymous();
    }

    public override async Task HandleAsync(FeatureRequest request, CancellationToken ct)
    {
        var categoria = await _context.Categorias
            .SingleOrDefaultAsync(c => c.Id == request.Id, ct);

        if (categoria is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        categoria.Desativar();
        await _context.SaveChangesAsync(ct);

        await Send.OkAsync(
            new FeatureResponse(categoria.Id, categoria.Nome, categoria.CategoriaPaiId, categoria.Ativa, categoria.CriadaEm),
            ct);
    }

    public record FeatureRequest(Guid Id);

    public record FeatureResponse(Guid Id, string Nome, Guid? CategoriaPaiId, bool Ativa, DateTime CriadaEm);
}
