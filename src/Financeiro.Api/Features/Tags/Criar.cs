using Financeiro.Domain.Entities;
using Financeiro.Infrastructure.Persistence;
using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Financeiro.Features.Tags;

public sealed class Criar : Endpoint<Criar.FeatureRequest, Criar.FeatureResponse>
{
    private readonly FinanceiroDbContext _context;

    public Criar(FinanceiroDbContext context) => _context = context;

    public override void Configure()
    {
        Post("/api/tags");
        AllowAnonymous();
    }

    public override async Task HandleAsync(FeatureRequest request, CancellationToken ct)
    {
        var tag = new Tag(request.Nome);
        var duplicada = await _context.Tags
            .AnyAsync(t => t.Nome.ToLower() == tag.Nome, ct);

        if (duplicada)
        {
            AddError(r => r.Nome, "Já existe uma tag com esse nome.");
            await Send.ErrorsAsync(StatusCodes.Status409Conflict, ct);
            return;
        }

        _context.Tags.Add(tag);
        try
        {
            await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: "23505" })
        {
            AddError(r => r.Nome, "Já existe uma tag com esse nome.");
            await Send.ErrorsAsync(StatusCodes.Status409Conflict, ct);
            return;
        }

        await Send.OkAsync(new FeatureResponse(tag.Id, tag.Nome, tag.CriadaEm), ct);
    }

    public sealed record FeatureRequest(string Nome);

    public sealed record FeatureResponse(Guid Id, string Nome, DateTime CriadaEm);
}

public sealed class CriarValidator : Validator<Criar.FeatureRequest>
{
    public CriarValidator()
    {
        RuleFor(r => r.Nome)
            .Must(nome => !string.IsNullOrWhiteSpace(nome))
            .WithMessage("O nome da tag é obrigatório.")
            .MaximumLength(100)
            .WithMessage("O nome da tag deve ter no máximo 100 caracteres.");
    }
}
