using Financeiro.Domain.Entities;
using Financeiro.Infrastructure.Persistence;
using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Financeiro.Features.Categorias;

public class Criar : Endpoint<Criar.FeatureRequest, Criar.FeatureResponse>
{
    private readonly FinanceiroDbContext _context;

    public Criar(FinanceiroDbContext context)
    {
        _context = context;
    }

    public override void Configure()
    {
        Post("/api/categorias");
        AllowAnonymous();
    }

    public override async Task HandleAsync(FeatureRequest request, CancellationToken ct)
    {
        Categoria? pai = null;

        if (request.CategoriaPaiId.HasValue)
        {
            pai = await _context.Categorias
                .SingleOrDefaultAsync(c => c.Id == request.CategoriaPaiId.Value, ct);

            if (pai is null)
            {
                await Send.NotFoundAsync(ct);
                return;
            }

            if (!pai.Ativa)
            {
                AddError(r => r.CategoriaPaiId, "A categoria pai informada está inativa.");
                await Send.ErrorsAsync(StatusCodes.Status400BadRequest, ct);
                return;
            }
        }

        var categoria = new Categoria(request.Nome, pai);

        _context.Categorias.Add(categoria);
        await _context.SaveChangesAsync(ct);

        await Send.OkAsync(
            new FeatureResponse(categoria.Id, categoria.Nome, categoria.CategoriaPaiId, categoria.Ativa, categoria.CriadaEm),
            ct);
    }

    public record FeatureRequest(string Nome, Guid? CategoriaPaiId);

    public record FeatureResponse(Guid Id, string Nome, Guid? CategoriaPaiId, bool Ativa, DateTime CriadaEm);
}

public class CriarValidator : Validator<Criar.FeatureRequest>
{
    public CriarValidator()
    {
        RuleFor(r => r.Nome)
            .NotEmpty().WithMessage("O nome da categoria é obrigatório.")
            .MaximumLength(100).WithMessage("O nome deve ter no máximo 100 caracteres.");
    }
}
