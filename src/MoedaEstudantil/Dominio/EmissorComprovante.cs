namespace MoedaEstudantil.Dominio;

public abstract class EmissorComprovante
{
    public abstract CategoriaVantagem Categoria { get; }

    public ComprovanteResgate Emitir(Cupom cupom)
    {
        var documento = Criar(cupom);
        documento.Cupom = cupom;
        documento.ConcluirEmissao();
        cupom.Comprovante = documento;
        cupom.MarcarEmitido();
        return documento;
    }

    protected abstract ComprovanteResgate Criar(Cupom cupom);
}

public sealed class EmissorRestaurante : EmissorComprovante
{
    public override CategoriaVantagem Categoria => CategoriaVantagem.Restaurante;

    protected override ComprovanteResgate Criar(Cupom cupom) => new CupomRestaurante
    {
        Desconto = cupom.Vantagem.DetalheBeneficio,
        Estabelecimento = cupom.Empresa.NomeFantasia,
        Orientacao = cupom.Vantagem.Orientacao
    };
}

public sealed class EmissorMensalidade : EmissorComprovante
{
    public override CategoriaVantagem Categoria => CategoriaVantagem.Mensalidade;

    protected override ComprovanteResgate Criar(Cupom cupom) => new ComprovanteMensalidade
    {
        ValorBeneficio = cupom.Vantagem.DetalheBeneficio,
        IdentificacaoAluno = $"{cupom.Aluno.Nome} ({cupom.Aluno.Email})"
    };
}

public sealed class EmissorProduto : EmissorComprovante
{
    public override CategoriaVantagem Categoria => CategoriaVantagem.Produto;

    protected override ComprovanteResgate Criar(Cupom cupom) => new VoucherProduto
    {
        Produto = cupom.Vantagem.DetalheBeneficio,
        Retirada = cupom.Vantagem.Orientacao
    };
}

public sealed class RegistroDeEmissores
{
    private readonly IReadOnlyDictionary<CategoriaVantagem, EmissorComprovante> _emissores;

    public RegistroDeEmissores(IEnumerable<EmissorComprovante> emissores)
        => _emissores = emissores.ToDictionary(emissor => emissor.Categoria);

    public bool Possui(CategoriaVantagem categoria) => _emissores.ContainsKey(categoria);

    public EmissorComprovante Obter(CategoriaVantagem categoria)
        => _emissores.TryGetValue(categoria, out var emissor)
            ? emissor
            : throw new RegraDeNegocioException("Esta vantagem não tem um comprovante configurado.");
}
