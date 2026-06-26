using MicroservicoPedidos.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Pedidos.Infrastructure.Persistence.Configurations;

public class PedidoConfiguration : IEntityTypeConfiguration<Pedido>
{
    public void Configure(EntityTypeBuilder<Pedido> builder)
    {
        builder.ToTable("pedidos");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.ClienteId).HasMaxLength(100).IsRequired();
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.CriadoEm).IsRequired();

        builder.OwnsOne(p => p.Endereco, endereco =>
        {
            endereco.ToJson();
            endereco.Property(e => e.Rua).HasMaxLength(200);
            endereco.Property(e => e.Cidade).HasMaxLength(100);
            endereco.Property(e => e.Cep).HasMaxLength(8);
        });

        builder.HasMany(p => p.Itens)
            .WithOne()
            .HasForeignKey(i => i.PedidoId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(p => p.ClienteId);
    }
}

public class ItemPedidoConfiguration : IEntityTypeConfiguration<ItemPedido>
{
    public void Configure(EntityTypeBuilder<ItemPedido> builder)
    {
        builder.ToTable("itens_pedido");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();
        builder.Property(i => i.ProdutoId).HasMaxLength(50).IsRequired();
        builder.Property(i => i.PrecoUnitario).HasPrecision(18, 2);
    }
}
