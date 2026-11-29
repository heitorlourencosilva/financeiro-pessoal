using Financeiro.Infrastructure.Persistence;
using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Financeiro.Features.Categorias;

public class Atualizar : Endpoint<Atualizar.FeatureRequest, Atualizar.FeatureResponse>
{
    private readonly FinanceiroDbContext _context;

    public Atualizar(FinanceiroDbContext context)
    {
        _context = context;
    }

    public override void Configure()
    {
        Put("/api/categorias/{Id}");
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

        categoria.Renomear(request.Nome);

        await _context.SaveChangesAsync(ct);

        await Send.OkAsync(
            new FeatureResponse(categoria.Id, categoria.Nome, categoria.CategoriaPaiId, categoria.Ativa, categoria.CriadaEm),
            ct);
    }

    public record FeatureRequest(Guid Id, string Nome);

    public record FeatureResponse(Guid Id, string Nome, Guid? CategoriaPaiId, bool Ativa, DateTime CriadaEm);
}

public class AtualizarValidator : Validator<Atualizar.FeatureRequest>
{
    public AtualizarValidator()
    {
        RuleFor(r => r.Nome)
            .NotEmpty().WithMessage("O nome da categoria é obrigatório.")
            .MaximumLength(100).WithMessage("O nome deve ter no máximo 100 caracteres.");
    }
}
