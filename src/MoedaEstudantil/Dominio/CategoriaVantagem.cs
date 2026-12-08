using System.ComponentModel.DataAnnotations;

namespace MoedaEstudantil.Dominio;

public enum CategoriaVantagem
{
    [Display(Name = "Desconto em restaurante")]
    Restaurante,

    [Display(Name = "Desconto em mensalidade")]
    Mensalidade,

    [Display(Name = "Aquisição de produto")]
    Produto
}
