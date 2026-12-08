using System.Security.Cryptography;

namespace MoedaEstudantil.Dominio;

public class Cupom
{
    public static readonly TimeSpan PrazoDeUso = TimeSpan.FromDays(30);
    private const string Alfabeto = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public long Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public long TransacaoId { get; set; }
    public Transacao Transacao { get; set; } = null!;
    public long AlunoId { get; set; }
    public Aluno Aluno { get; set; } = null!;
    public long VantagemId { get; set; }
    public Vantagem Vantagem { get; set; } = null!;
    public long EmpresaId { get; set; }
    public EmpresaParceira Empresa { get; set; } = null!;
    public DateTime DataGeracao { get; set; }
    public DateTime DataValidade { get; set; }
    public EstadoCupom Estado { get; private set; } = EstadoCupom.Solicitado;
    public bool Utilizado { get; private set; }
    public DateTime? DataUtilizacao { get; internal set; }
    public Transacao? Devolucao { get; private set; }
    public ComprovanteResgate? Comprovante { get; set; }

    public bool PodeCancelar => Estado is EstadoCupom.Solicitado or EstadoCupom.AguardandoUtilizacao;
    public bool PodeConfirmar => Estado == EstadoCupom.AguardandoUtilizacao;

    public static Cupom Emitir(Transacao resgate, string codigo)
    {
        if (resgate.Tipo != TipoTransacao.Resgate || resgate.Vantagem is null)
            throw new RegraDeNegocioException("O cupom só é gerado no resgate de uma vantagem.");

        var cupom = new Cupom
        {
            Codigo = codigo,
            Transacao = resgate,
            Aluno = resgate.Aluno,
            Vantagem = resgate.Vantagem,
            EmpresaId = resgate.Vantagem.EmpresaId,
            Empresa = resgate.Vantagem.Empresa,
            DataGeracao = resgate.DataHora,
            DataValidade = resgate.DataHora.Add(PrazoDeUso),
            Estado = EstadoCupom.Solicitado
        };
        resgate.Cupom = cupom;
        resgate.Aluno.Cupons.Add(cupom);
        return cupom;
    }

    public void Confirmar(string codigo, long empresaId, DateTime agora)
        => EstadoResgate.Para(Estado).Confirmar(this, codigo, empresaId, agora);

    public void Cancelar(DateTime agora)
        => EstadoResgate.Para(Estado).Cancelar(this, agora);

    public bool ExpirouSeVencido(DateTime agora)
    {
        if (Estado != EstadoCupom.AguardandoUtilizacao || agora <= DataValidade)
            return false;

        EstadoResgate.Para(Estado).Expirar(this, agora);
        return true;
    }

    public void MarcarEmitido()
        => EstadoResgate.Para(Estado).MarcarEmitido(this);

    internal void DefinirEstado(EstadoCupom estado)
    {
        Estado = estado;
        Utilizado = estado == EstadoCupom.Confirmado;
    }

    internal Transacao DevolverMoedas(DateTime agora, string motivo)
    {
        if (Devolucao is not null)
            return Devolucao;

        Aluno.ReceberMoedas(Transacao.Quantidade);
        Devolucao = new Transacao
        {
            Aluno = Aluno,
            AlunoId = Aluno.Id,
            Tipo = TipoTransacao.Devolucao,
            Quantidade = Transacao.Quantidade,
            Motivo = motivo,
            DataHora = agora,
            Origem = Transacao
        };
        return Devolucao;
    }

    public static string GerarCodigoUnico()
    {
        var letras = RandomNumberGenerator.GetString(Alfabeto, 8);
        return $"ME-{letras[..4]}-{letras[4..]}";
    }

    public static string NormalizarCodigo(string? codigo)
        => (codigo ?? string.Empty).Trim().ToUpperInvariant();
}
