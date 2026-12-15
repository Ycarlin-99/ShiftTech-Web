using Microsoft.EntityFrameworkCore;
using ShiftTech.Core;

namespace ShiftTech.Web.Dados;

public class OficinaDb(DbContextOptions<OficinaDb> opcoes) : DbContext(opcoes)
{
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Veiculo> Veiculos => Set<Veiculo>();
    public DbSet<Peca> Pecas => Set<Peca>();
    public DbSet<OrdemServico> Ordens => Set<OrdemServico>();
    public DbSet<Despesa> Despesas => Set<Despesa>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();

    protected override void ConfigureConventions(ModelConfigurationBuilder config)
    {
        config.Properties<decimal>().HavePrecision(10, 2);
        config.Properties<StatusOrdem>().HaveConversion<string>().HaveMaxLength(30);
        config.Properties<TipoItem>().HaveConversion<string>().HaveMaxLength(10);
        config.Properties<CategoriaDespesa>().HaveConversion<string>().HaveMaxLength(20);
        config.Properties<Perfil>().HaveConversion<string>().HaveMaxLength(20);
    }

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        modelo.Entity<Cliente>(e =>
        {
            e.ToTable("Cliente");
            e.Property(c => c.Nome).HasMaxLength(150);
            e.Property(c => c.Documento).HasMaxLength(14);
            e.Property(c => c.Telefone).HasMaxLength(20);
            e.Property(c => c.Email).HasMaxLength(150);
            e.Property(c => c.Cep).HasMaxLength(8);
            e.Property(c => c.Endereco).HasMaxLength(200);
            e.Property(c => c.Cidade).HasMaxLength(100);
            e.Property(c => c.Uf).HasMaxLength(2);
            e.HasIndex(c => c.Documento).IsUnique();
            e.HasIndex(c => c.Nome);
        });

        modelo.Entity<Veiculo>(e =>
        {
            e.ToTable("Veiculo");
            e.Property(v => v.Placa).HasMaxLength(7);
            e.Property(v => v.Marca).HasMaxLength(60);
            e.Property(v => v.Modelo).HasMaxLength(80);
            e.Property(v => v.Cor).HasMaxLength(30);
            e.Property(v => v.Motor).HasMaxLength(30);
            e.Property(v => v.Combustivel).HasMaxLength(20);
            e.HasIndex(v => v.Placa).IsUnique();
            e.HasOne(v => v.Cliente).WithMany(c => c.Veiculos).OnDelete(DeleteBehavior.Restrict);
        });

        modelo.Entity<Peca>(e =>
        {
            e.ToTable("Peca", t =>
            {
                t.HasCheckConstraint("CK_Peca_Estoque", "[Estoque] >= 0");
                t.HasCheckConstraint("CK_Peca_Preco", "[Preco] >= 0");
                t.HasCheckConstraint("CK_Peca_Custo", "[Custo] >= 0");
            });
            e.Property(p => p.Codigo).HasMaxLength(30);
            e.Property(p => p.Nome).HasMaxLength(120);
            e.Property(p => p.Versao).IsRowVersion();
            e.HasIndex(p => p.Codigo).IsUnique();
            e.HasMany(p => p.Movimentos).WithOne().HasForeignKey(m => m.PecaId);
        });

        modelo.Entity<MovimentoEstoque>(e =>
        {
            e.ToTable("MovimentoEstoque");
            e.Property(m => m.Motivo).HasMaxLength(120);
            e.HasOne(m => m.OrdemServico).WithMany().OnDelete(DeleteBehavior.Restrict);
        });

        modelo.Entity<OrdemServico>(e =>
        {
            e.ToTable("OrdemServico");
            e.Property(o => o.Problema).HasMaxLength(1000);
            e.Property(o => o.Diagnostico).HasMaxLength(1000);
            e.Property(o => o.Observacoes).HasMaxLength(1000);
            e.Property(o => o.CodigoAcompanhamento).HasMaxLength(24);
            e.HasIndex(o => o.CodigoAcompanhamento).IsUnique();
            e.HasIndex(o => o.Status);
            e.HasIndex(o => o.EntregueEm);
            e.HasOne(o => o.Cliente).WithMany().OnDelete(DeleteBehavior.Restrict);
            e.HasOne(o => o.Veiculo).WithMany(v => v.Ordens).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(o => o.Responsavel).WithMany().OnDelete(DeleteBehavior.Restrict);
            e.HasMany(o => o.Itens).WithOne().HasForeignKey(i => i.OrdemServicoId);
            e.HasMany(o => o.Historico).WithOne().HasForeignKey(h => h.OrdemServicoId);
        });

        modelo.Entity<ItemOrdem>(e =>
        {
            e.ToTable("OrdemServicoItem");
            e.Property(i => i.Descricao).HasMaxLength(200);
            e.HasOne(i => i.Peca).WithMany().OnDelete(DeleteBehavior.Restrict);
        });

        modelo.Entity<HistoricoOrdem>(e =>
        {
            e.ToTable("OrdemServicoHistorico");
            e.Property(h => h.Usuario).HasMaxLength(120);
        });

        modelo.Entity<Despesa>(e =>
        {
            e.ToTable("Despesa", t => t.HasCheckConstraint("CK_Despesa_Valor", "[Valor] > 0"));
            e.Property(d => d.Descricao).HasMaxLength(150);
            e.Property(d => d.Usuario).HasMaxLength(120);
            e.HasIndex(d => d.Data);
        });

        modelo.Entity<Usuario>(e =>
        {
            e.ToTable("Usuario");
            e.Property(u => u.Nome).HasMaxLength(120);
            e.Property(u => u.Email).HasMaxLength(150);
            e.Property(u => u.SeloSeguranca).HasMaxLength(32);
            e.HasIndex(u => u.Email).IsUnique();
        });
    }
}
