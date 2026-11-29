using Financeiro.Infrastructure.Persistence;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Financeiro.Features.Categorias;

public class Listar : Endpoint<Listar.FeatureRequest, Listar.FeatureResponse[]>
{
    private readonly FinanceiroDbContext _context;

    public Listar(FinanceiroDbContext context) => _context = context;

    public override void Configure()
    {
        Get("/api/categorias");
        AllowAnonymous();
    }

    public override async Task HandleAsync(FeatureRequest request, CancellationToken ct)
    {
        var query = _context.Categorias.AsQueryable();

        if (!request.IncluirInativas)
            query = query.Where(categoria => categoria.Ativa);

        var categorias = await query
            .OrderBy(categoria => categoria.Nome)
            .Select(categoria => new FeatureResponse(
                categoria.Id,
                categoria.Nome,
                categoria.CategoriaPaiId,
                categoria.Ativa,
                categoria.CriadaEm))
            .ToArrayAsync(ct);

        await Send.OkAsync(categorias, ct);
    }

    public record FeatureRequest(bool IncluirInativas = false);

    public record FeatureResponse(Guid Id, string Nome, Guid? CategoriaPaiId, bool Ativa, DateTime CriadaEm);
}
