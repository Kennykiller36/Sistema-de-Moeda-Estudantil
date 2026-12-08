namespace MoedaEstudantil.Dominio;

public abstract class EstadoResgate
{
    public abstract EstadoCupom Nome { get; }

    public virtual void Confirmar(Cupom cupom, string codigo, long empresaId, DateTime agora)
        => Recusar(cupom, "ser confirmado");

    public virtual void Cancelar(Cupom cupom, DateTime agora)
        => Recusar(cupom, "ser cancelado");

    public virtual void Expirar(Cupom cupom, DateTime agora)
        => Recusar(cupom, "expirar");

    public virtual void MarcarEmitido(Cupom cupom)
        => Recusar(cupom, "ser emitido");

    public static EstadoResgate Para(EstadoCupom estado) => estado switch
    {
        EstadoCupom.Solicitado => Solicitado.Instancia,
        EstadoCupom.AguardandoUtilizacao => AguardandoUtilizacao.Instancia,
        EstadoCupom.Confirmado => Confirmado.Instancia,
        EstadoCupom.Cancelado => Cancelado.Instancia,
        EstadoCupom.Expirado => Expirado.Instancia,
        _ => throw new RegraDeNegocioException("Situação de resgate desconhecida.")
    };

    private static void Recusar(Cupom cupom, string acao)
        => throw new RegraDeNegocioException(
            $"O cupom {cupom.Codigo} está {cupom.Estado.Texto()} e não pode {acao}.");

    private sealed class Solicitado : EstadoResgate
    {
        public static readonly Solicitado Instancia = new();
        public override EstadoCupom Nome => EstadoCupom.Solicitado;

        public override void Cancelar(Cupom cupom, DateTime agora)
        {
            cupom.DevolverMoedas(agora, $"Cancelamento do resgate {cupom.Codigo} antes da emissão");
            cupom.DefinirEstado(EstadoCupom.Cancelado);
        }

        public override void MarcarEmitido(Cupom cupom)
            => cupom.DefinirEstado(EstadoCupom.AguardandoUtilizacao);
    }

    private sealed class AguardandoUtilizacao : EstadoResgate
    {
        public static readonly AguardandoUtilizacao Instancia = new();
        public override EstadoCupom Nome => EstadoCupom.AguardandoUtilizacao;

        public override void Confirmar(Cupom cupom, string codigo, long empresaId, DateTime agora)
        {
            if (cupom.EmpresaId != empresaId)
                throw new RegraDeNegocioException("Este cupom foi emitido para outra empresa.");
            if (!string.Equals(cupom.Codigo, Cupom.NormalizarCodigo(codigo), StringComparison.Ordinal))
                throw new RegraDeNegocioException("O código informado não confere com o cupom.");

            cupom.DataUtilizacao = agora;
            cupom.DefinirEstado(EstadoCupom.Confirmado);
        }

        public override void Cancelar(Cupom cupom, DateTime agora)
        {
            cupom.DevolverMoedas(agora, $"Cancelamento do cupom {cupom.Codigo}");
            cupom.DefinirEstado(EstadoCupom.Cancelado);
        }

        public override void Expirar(Cupom cupom, DateTime agora)
        {
            if (agora <= cupom.DataValidade)
                throw new RegraDeNegocioException(
                    $"O cupom {cupom.Codigo} ainda vale até {cupom.DataValidade:dd/MM/yyyy}.");

            cupom.DevolverMoedas(agora, $"Expiração do cupom {cupom.Codigo}");
            cupom.DefinirEstado(EstadoCupom.Expirado);
        }
    }

    private sealed class Confirmado : EstadoResgate
    {
        public static readonly Confirmado Instancia = new();
        public override EstadoCupom Nome => EstadoCupom.Confirmado;

        public override void Confirmar(Cupom cupom, string codigo, long empresaId, DateTime agora)
            => throw new RegraDeNegocioException(
                $"O cupom {cupom.Codigo} já foi utilizado em {cupom.DataUtilizacao:dd/MM/yyyy 'às' HH:mm}.");
    }

    private sealed class Cancelado : EstadoResgate
    {
        public static readonly Cancelado Instancia = new();
        public override EstadoCupom Nome => EstadoCupom.Cancelado;
    }

    private sealed class Expirado : EstadoResgate
    {
        public static readonly Expirado Instancia = new();
        public override EstadoCupom Nome => EstadoCupom.Expirado;

        public override void Confirmar(Cupom cupom, string codigo, long empresaId, DateTime agora)
            => throw new RegraDeNegocioException(
                $"O cupom {cupom.Codigo} expirou em {cupom.DataValidade:dd/MM/yyyy} e as moedas voltaram para o aluno.");
    }
}

public static class TextosDominio
{
    public static string Texto(this EstadoCupom estado) => estado switch
    {
        EstadoCupom.Solicitado => "solicitado",
        EstadoCupom.AguardandoUtilizacao => "aguardando utilização",
        EstadoCupom.Confirmado => "confirmado",
        EstadoCupom.Cancelado => "cancelado",
        EstadoCupom.Expirado => "expirado",
        _ => estado.ToString()
    };

    public static string Rotulo(this EstadoCupom estado) => estado switch
    {
        EstadoCupom.Solicitado => "Solicitado",
        EstadoCupom.AguardandoUtilizacao => "Aguardando utilização",
        EstadoCupom.Confirmado => "Confirmado",
        EstadoCupom.Cancelado => "Cancelado",
        EstadoCupom.Expirado => "Expirado",
        _ => estado.ToString()
    };

    public static string Rotulo(this CategoriaVantagem categoria) => categoria switch
    {
        CategoriaVantagem.Restaurante => "Desconto em restaurante",
        CategoriaVantagem.Mensalidade => "Desconto em mensalidade",
        CategoriaVantagem.Produto => "Aquisição de produto",
        _ => categoria.ToString()
    };
}
