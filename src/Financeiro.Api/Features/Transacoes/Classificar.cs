using Financeiro.Domain.Enums;
using Financeiro.Infrastructure.Persistence;
using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Financeiro.Features.Transacoes;

public class Classificar : Endpoint<Classificar.FeatureRequest, TransacaoResponse>
{
    private readonly FinanceiroDbContext _context;

    public Classificar(FinanceiroDbContext context)
    {
        _context = context;
    }

    public override void Configure()
    {
        Put("/api/transacoes/{Id}/classificar");
        AllowAnonymous();
    }

    public override async Task HandleAsync(FeatureRequest request, CancellationToken ct)
    {
        var id = Route<Guid>("id");

        var transacao = await _context.Transacoes
            .Include(t => t.Conta)
            .Include(t => t.Categoria)
            .Include(t => t.Tags)
            .SingleOrDefaultAsync(t => t.Id == id, ct);

        if (transacao is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        var categoria = await _context.Categorias
            .SingleOrDefaultAsync(c => c.Id == request.CategoriaId, ct);

        if (categoria is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        // D-012: se qualquer TagId não existir, retorna 404 (não ignora silenciosamente)
        var tagIds = request.TagIds ?? [];
        var tags = await _context.Tags
            .Where(t => tagIds.Contains(t.Id))
            .ToListAsync(ct);

        if (tags.Count != tagIds.Distinct().Count())
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        transacao.Classificar(categoria, request.Contexto, request.Pessoa, tags, request.Natureza);

        await _context.SaveChangesAsync(ct);

        await Send.OkAsync(TransacaoResponse.FromTransacao(transacao), ct);
    }

    public record FeatureRequest(
        Guid CategoriaId,
        Contexto Contexto,
        Pessoa Pessoa,
        List<Guid>? TagIds = null,
        NaturezaTransacao? Natureza = null);
}

public class ClassificarValidator : Validator<Classificar.FeatureRequest>
{
    public ClassificarValidator()
    {
        RuleFor(r => r.CategoriaId)
            .NotEmpty().WithMessage("A categoria é obrigatória.");

        RuleFor(r => r.Contexto)
            .IsInEnum().WithMessage("O contexto é inválido.");

        RuleFor(r => r.Pessoa)
            .IsInEnum().WithMessage("A pessoa é inválida.");

        RuleFor(r => r.Natureza)
            .IsInEnum().When(r => r.Natureza is not null).WithMessage("A natureza é inválida.");
    }
}