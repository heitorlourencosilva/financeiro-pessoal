using Financeiro.Domain.Entities;
using Financeiro.Domain.Enums;
using Financeiro.Domain.ValueObjects;
using Financeiro.Infrastructure.Persistence;
using Financeiro.Features.Classificacao;
using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Financeiro.Features.Transacoes;

public class Criar : Endpoint<Criar.FeatureRequest, TransacaoResponse>
{
    private readonly FinanceiroDbContext _context;
    private readonly ServicoClassificacao _servicoClassificacao;

    public Criar(FinanceiroDbContext context, ServicoClassificacao servicoClassificacao)
    {
        _context = context;
        _servicoClassificacao = servicoClassificacao;
    }

    public override void Configure()
    {
        Post("/api/transacoes");
        AllowAnonymous();
    }

    public override async Task HandleAsync(FeatureRequest request, CancellationToken ct)
    {
        var conta = await _context.Contas
            .SingleOrDefaultAsync(c => c.Id == request.ContaId, ct);

        if (conta is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        var transacao = new Transacao(
            data: request.Data,
            descricaoOriginal: request.Descricao,
            valor: new Dinheiro(request.Valor, "BRL"),
            natureza: request.Natureza,
            conta: conta,
            contexto: request.Contexto,
            pessoa: request.Pessoa);

        await _servicoClassificacao.AplicarRegrasAutomaticasAsync([transacao], ct);
        _context.Transacoes.Add(transacao);
        await _context.SaveChangesAsync(ct);

        await Send.OkAsync(TransacaoResponse.FromTransacao(transacao), ct);
    }

    public record FeatureRequest(
        DateOnly Data,
        string Descricao,
        decimal Valor,
        NaturezaTransacao Natureza,
        Guid ContaId,
        Contexto Contexto = Contexto.Pessoal,
        Pessoa Pessoa = Pessoa.Eu);
}

public class CriarValidator : Validator<Criar.FeatureRequest>
{
    public CriarValidator()
    {
        RuleFor(r => r.Data)
            .NotEmpty().WithMessage("A data da transação é obrigatória.");

        RuleFor(r => r.Descricao)
            .NotEmpty().WithMessage("A descrição é obrigatória.")
            .MaximumLength(200).WithMessage("A descrição deve ter no máximo 200 caracteres.");

        RuleFor(r => r.Valor)
            .GreaterThan(0).WithMessage("O valor deve ser maior que zero.");

        RuleFor(r => r.Natureza)
            .IsInEnum().WithMessage("A natureza da transação é inválida.");

        RuleFor(r => r.ContaId)
            .NotEmpty().WithMessage("A conta é obrigatória.");
    }
}
