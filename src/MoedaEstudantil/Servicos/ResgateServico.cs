using Microsoft.EntityFrameworkCore;
using MoedaEstudantil.Dominio;
using MoedaEstudantil.Persistencia;
using MoedaEstudantil.Persistencia.Repositorios;

namespace MoedaEstudantil.Servicos;

public class ResgateServico
{
    private const int TentativasDeCodigo = 5;

    private readonly IAlunoRepositorio _alunos;
    private readonly IVantagemRepositorio _vantagens;
    private readonly ITransacaoRepositorio _transacoes;
    private readonly ICupomRepositorio _cupons;
    private readonly IUnidadeDeTrabalho _unidade;
    private readonly MoedaServico _moedas;
    private readonly NotificacaoServico _notificacoes;
    private readonly RegistroDeEmissores _emissores;
    private readonly TimeProvider _relogio;

    public ResgateServico(
        IAlunoRepositorio alunos,
        IVantagemRepositorio vantagens,
        ITransacaoRepositorio transacoes,
        ICupomRepositorio cupons,
        IUnidadeDeTrabalho unidade,
        MoedaServico moedas,
        NotificacaoServico notificacoes,
        RegistroDeEmissores emissores,
        TimeProvider relogio)
    {
        _alunos = alunos;
        _vantagens = vantagens;
        _transacoes = transacoes;
        _cupons = cupons;
        _unidade = unidade;
        _moedas = moedas;
        _notificacoes = notificacoes;
        _emissores = emissores;
        _relogio = relogio;
    }

    public async Task<Resultado<Cupom>> ResgatarAsync(long alunoId, long vantagemId, CancellationToken cancelamento = default)
    {
        var aluno = await _alunos.ObterParaEdicaoAsync(alunoId, cancelamento);
        var vantagem = await _vantagens.ObterParaEdicaoAsync(vantagemId, cancelamento);
        if (aluno is null || vantagem is null)
            return Resultado<Cupom>.Ausente();

        if (!_emissores.Possui(vantagem.Categoria))
            return Resultado<Cupom>.Falha("Esta vantagem não tem um comprovante configurado.");

        Transacao resgate;
        try
        {
            resgate = _moedas.DescontarResgate(aluno, vantagem);
        }
        catch (RegraDeNegocioException erro)
        {
            return Resultado<Cupom>.Falha(erro.Message);
        }

        var cupom = Cupom.Emitir(resgate, await GerarCodigoAsync(cancelamento));
        _emissores.Obter(vantagem.Categoria).Emitir(cupom);
        await _transacoes.AdicionarAsync(resgate, cancelamento);
        await _cupons.AdicionarAsync(cupom, cancelamento);
        try
        {
            await _unidade.SalvarAsync(cancelamento);
        }
        catch (DbUpdateConcurrencyException)
        {
            _unidade.DescartarAlteracoes();
            return Resultado<Cupom>.Falha("O seu saldo mudou durante a troca. Confira o extrato e tente de novo.");
        }

        var avisados = await _notificacoes.NotificarResgateAsync(cupom, cancelamento);
        return Resultado<Cupom>.Ok(cupom, avisados
            ? null
            : "A troca foi registrada, mas algum e-mail do cupom não saiu. O código abaixo continua válido.");
    }

    public async Task<Cupom?> ObterCupomDoAlunoAsync(long alunoId, string codigo, CancellationToken cancelamento = default)
    {
        var cupom = await _cupons.ObterDoAlunoParaAlterarAsync(alunoId, Cupom.NormalizarCodigo(codigo), cancelamento);
        if (cupom is null)
            return null;

        await PersistirSeExpirouAsync(cupom, cancelamento);
        return cupom;
    }

    public async Task<IReadOnlyList<Cupom>> ListarCuponsDaEmpresaAsync(long empresaId, CancellationToken cancelamento = default)
    {
        var cupons = await _cupons.ListarDaEmpresaAsync(empresaId, cancelamento);
        var mudou = false;
        foreach (var cupom in cupons)
            mudou |= cupom.ExpirouSeVencido(_relogio.Agora());

        if (mudou)
            await SalvarComDevolucoesAsync(cupons, cancelamento);
        return cupons;
    }

    public async Task<Cupom?> LocalizarCupomAsync(long empresaId, string? codigo, CancellationToken cancelamento = default)
    {
        var cupom = await _cupons.ObterDaEmpresaAsync(empresaId, Cupom.NormalizarCodigo(codigo), cancelamento);
        if (cupom is null)
            return null;

        await PersistirSeExpirouAsync(cupom, cancelamento);
        return cupom;
    }

    public async Task<Resultado<Cupom>> ConfirmarUtilizacaoAsync(long empresaId, string? codigo, CancellationToken cancelamento = default)
    {
        var cupom = await LocalizarCupomAsync(empresaId, codigo, cancelamento);
        if (cupom is null)
            return Resultado<Cupom>.Falha("Nenhum cupom da sua empresa tem esse código.");

        try
        {
            cupom.Empresa.ConferirCupom(cupom, codigo ?? string.Empty, _relogio.Agora());
        }
        catch (RegraDeNegocioException erro)
        {
            return Resultado<Cupom>.Falha(erro.Message);
        }

        try
        {
            await _unidade.SalvarAsync(cancelamento);
        }
        catch (DbUpdateConcurrencyException)
        {
            _unidade.DescartarAlteracoes();
            return Resultado<Cupom>.Falha("Este cupom acabou de ser confirmado em outro atendimento.");
        }

        return Resultado<Cupom>.Ok(cupom);
    }

    public async Task<Resultado<Cupom>> CancelarAsync(long alunoId, string codigo, CancellationToken cancelamento = default)
    {
        var cupom = await _cupons.ObterDoAlunoParaAlterarAsync(alunoId, Cupom.NormalizarCodigo(codigo), cancelamento);
        if (cupom is null)
            return Resultado<Cupom>.Ausente();

        if (cupom.ExpirouSeVencido(_relogio.Agora()))
        {
            await SalvarComDevolucoesAsync([cupom], cancelamento);
            return Resultado<Cupom>.Falha(
                $"O cupom {cupom.Codigo} expirou em {cupom.DataValidade:dd/MM/yyyy} e as moedas voltaram para o seu saldo.");
        }

        try
        {
            cupom.Cancelar(_relogio.Agora());
        }
        catch (RegraDeNegocioException erro)
        {
            return Resultado<Cupom>.Falha(erro.Message);
        }

        await SalvarComDevolucoesAsync([cupom], cancelamento);
        return Resultado<Cupom>.Ok(cupom);
    }

    private async Task PersistirSeExpirouAsync(Cupom cupom, CancellationToken cancelamento)
    {
        if (!cupom.ExpirouSeVencido(_relogio.Agora()))
            return;

        await SalvarComDevolucoesAsync([cupom], cancelamento);
    }

    private async Task SalvarComDevolucoesAsync(IEnumerable<Cupom> cupons, CancellationToken cancelamento)
    {
        foreach (var cupom in cupons)
        {
            if (cupom.Devolucao is { Id: 0 })
                await _transacoes.AdicionarAsync(cupom.Devolucao, cancelamento);
        }

        await _unidade.SalvarAsync(cancelamento);
    }

    private async Task<string> GerarCodigoAsync(CancellationToken cancelamento)
    {
        for (var tentativa = 0; tentativa < TentativasDeCodigo; tentativa++)
        {
            var codigo = Cupom.GerarCodigoUnico();
            if (!await _cupons.CodigoEmUsoAsync(codigo, cancelamento))
                return codigo;
        }

        throw new InvalidOperationException("Não foi possível gerar um código de cupom único.");
    }
}
