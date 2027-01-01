using Cargas.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Cargas.Api.Dados;

public class CargasDbContext(DbContextOptions<CargasDbContext> options) : DbContext(options)
{
    public DbSet<Encomenda> Encomendas => Set<Encomenda>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Encomenda>(e =>
        {
            e.ToTable("Encomendas");
            e.Property(x => x.Codigo).HasMaxLength(10).IsUnicode(false);
            e.Property(x => x.Remetente).HasMaxLength(120);
            e.Property(x => x.Destinatario).HasMaxLength(120);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsUnicode(false);
            e.Property(x => x.ValorMercadoria).HasPrecision(12, 2);
            e.Property(x => x.ValorFrete).HasPrecision(12, 2);
            e.Property(x => x.Versao).IsRowVersion();
            e.Ignore(x => x.ProximosStatus);

            e.ComplexProperty(x => x.Origem, l =>
            {
                l.Property(p => p.Cidade).HasMaxLength(80);
                l.Property(p => p.Uf).HasMaxLength(2).IsFixedLength().IsUnicode(false);
            });
            e.ComplexProperty(x => x.Destino, l =>
            {
                l.Property(p => p.Cidade).HasMaxLength(80);
                l.Property(p => p.Uf).HasMaxLength(2).IsFixedLength().IsUnicode(false);
            });
            e.ComplexProperty(x => x.Volume, v =>
            {
                v.Property(p => p.PesoKg).HasPrecision(9, 2);
                v.Property(p => p.AlturaCm).HasPrecision(7, 2);
                v.Property(p => p.LarguraCm).HasPrecision(7, 2);
                v.Property(p => p.ComprimentoCm).HasPrecision(7, 2);
            });

            e.HasMany(x => x.Eventos).WithOne().HasForeignKey("EncomendaId").IsRequired().OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(x => x.Codigo).IsUnique();
            // Atende ao filtro por status, à busca de atrasadas e ao resumo do painel sem ler a tabela inteira.
            e.HasIndex(x => new { x.Status, x.PrazoEntrega }).IncludeProperties(x => x.ValorFrete);
        });

        modelBuilder.Entity<EventoRastreio>(e =>
        {
            e.ToTable("EventosRastreio");
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsUnicode(false);
            e.Property(x => x.Local).HasMaxLength(120);
            e.Property(x => x.Observacao).HasMaxLength(300);
        });
    }
}
