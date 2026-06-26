namespace MicroservicoPedidos.Domain.Entities;

public class Pedido
{
    public Guid Id { get; set; }
    public string ClienteId { get; set; } = string.Empty;
    public PedidoStatus Status { get; set; } = PedidoStatus.Pendente;
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
    public List<ItemPedido> Itens { get; set; } = [];
    public EnderecoEntrega Endereco { get; set; } = new();
}

public class ItemPedido
{
    public Guid Id { get; set; }
    public Guid PedidoId { get; set; }
    public string ProdutoId { get; set; } = string.Empty;
    public int Quantidade { get; set; }
    public decimal PrecoUnitario { get; set; }
}

public class EnderecoEntrega
{
    public string Rua { get; set; } = string.Empty;
    public string Cidade { get; set; } = string.Empty;
    public string Cep { get; set; } = string.Empty;
}

public enum PedidoStatus
{
    Pendente = 0,
    Confirmado = 1,
    Cancelado = 2
}
