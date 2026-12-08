namespace MoedaEstudantil.Dominio;

public abstract class ComprovanteResgate
{
    public long Id { get; set; }
    public long CupomId { get; set; }
    public Cupom Cupom { get; set; } = null!;
    public EstadoComprovante Situacao { get; private set; } = EstadoComprovante.EmElaboracao;

    public void ConcluirEmissao()
    {
        if (Situacao != EstadoComprovante.EmElaboracao)
            throw new RegraDeNegocioException("O comprovante já foi emitido.");

        Situacao = EstadoComprovante.Emitido;
    }

    public void RegistrarEnvio(bool aceito)
    {
        if (Situacao == EstadoComprovante.Enviado)
            return;

        if (Situacao == EstadoComprovante.FalhaNoEnvio)
        {
            if (aceito)
                Situacao = EstadoComprovante.Enviado;
            return;
        }

        if (Situacao != EstadoComprovante.Emitido)
            throw new RegraDeNegocioException("O comprovante ainda não foi emitido.");

        Situacao = aceito ? EstadoComprovante.Enviado : EstadoComprovante.FalhaNoEnvio;
    }

    public abstract string AssuntoAluno();
    public abstract string AssuntoEmpresa();
    public abstract string ConteudoParaAluno();
    public abstract string ConteudoParaEmpresa();

    public string BeneficioRegistrado() => this switch
    {
        CupomRestaurante restaurante => restaurante.Desconto,
        ComprovanteMensalidade mensalidade => mensalidade.ValorBeneficio,
        VoucherProduto voucher => voucher.Produto,
        _ => string.Empty
    };

    public string UsoRegistrado() => this switch
    {
        CupomRestaurante restaurante => restaurante.Orientacao,
        VoucherProduto voucher => voucher.Retirada,
        _ => Cupom.Vantagem.Orientacao
    };

    protected string RodapeAluno()
        => $"""
            Código: {Cupom.Codigo}
            Válido até {Cupom.DataValidade:dd/MM/yyyy}.
            Saldo restante: {Cupom.Aluno.Saldo} moedas.

            Moeda Estudantil
            """;

    protected string RodapeEmpresa()
        => $"""
            Código: {Cupom.Codigo}
            Aluno: {Cupom.Aluno.Nome}
            Válido até {Cupom.DataValidade:dd/MM/yyyy}.

            Na troca presencial, confira o código em Cupons e confirme a utilização.

            Moeda Estudantil
            """;
}

public sealed class CupomRestaurante : ComprovanteResgate
{
    public string Desconto { get; set; } = string.Empty;
    public string Estabelecimento { get; set; } = string.Empty;
    public string Orientacao { get; set; } = string.Empty;

    public override string AssuntoAluno() => $"Cupom de restaurante {Cupom.Codigo}";
    public override string AssuntoEmpresa() => $"Resgate de restaurante: cupom {Cupom.Codigo}";

    public override string ConteudoParaAluno()
        => $"""
            Olá, {Cupom.Aluno.Nome}.

            Seu cupom de desconto em {Estabelecimento} está pronto.
            Desconto: {Desconto}
            {Orientacao}

            {RodapeAluno()}
            """;

    public override string ConteudoParaEmpresa()
        => $"""
            Olá, {Estabelecimento}.

            {Cupom.Aluno.Nome} resgatou um desconto de {Desconto}.

            {RodapeEmpresa()}
            """;
}

public sealed class ComprovanteMensalidade : ComprovanteResgate
{
    public string ValorBeneficio { get; set; } = string.Empty;
    public string IdentificacaoAluno { get; set; } = string.Empty;

    public override string AssuntoAluno() => $"Comprovante de mensalidade {Cupom.Codigo}";
    public override string AssuntoEmpresa() => $"Resgate de mensalidade: comprovante {Cupom.Codigo}";

    public override string ConteudoParaAluno()
        => $"""
            Olá, {Cupom.Aluno.Nome}.

            Comprovante de desconto na mensalidade.
            Aluno: {IdentificacaoAluno}
            Benefício: {ValorBeneficio}
            {Cupom.Vantagem.Orientacao}

            {RodapeAluno()}
            """;

    public override string ConteudoParaEmpresa()
        => $"""
            Olá, {Cupom.Empresa.NomeFantasia}.

            {IdentificacaoAluno} resgatou um benefício de mensalidade de {ValorBeneficio}.

            {RodapeEmpresa()}
            """;
}

public sealed class VoucherProduto : ComprovanteResgate
{
    public string Produto { get; set; } = string.Empty;
    public string Retirada { get; set; } = string.Empty;

    public override string AssuntoAluno() => $"Voucher {Cupom.Codigo}";
    public override string AssuntoEmpresa() => $"Resgate de produto: voucher {Cupom.Codigo}";

    public override string ConteudoParaAluno()
        => $"""
            Olá, {Cupom.Aluno.Nome}.

            Voucher para retirada de produto.
            Produto: {Produto}
            {Retirada}

            {RodapeAluno()}
            """;

    public override string ConteudoParaEmpresa()
        => $"""
            Olá, {Cupom.Empresa.NomeFantasia}.

            {Cupom.Aluno.Nome} resgatou o produto {Produto}.
            {Retirada}

            {RodapeEmpresa()}
            """;
}
