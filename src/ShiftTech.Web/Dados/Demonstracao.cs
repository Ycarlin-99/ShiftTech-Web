using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ShiftTech.Core;
using ShiftTech.Web.Infra;

namespace ShiftTech.Web.Dados;

/// <summary>Dados fictícios para avaliar o sistema. Só entram com "Demonstracao": true e o banco vazio.</summary>
public static class Demonstracao
{
    public const string Senha = "oficina123";

    public static readonly (string Nome, string Email, Perfil Perfil)[] Contas =
    [
        ("Helena Prado", "admin@shifttech.exemplo", Perfil.Administrador),
        ("Carla Mendes", "atendente@shifttech.exemplo", Perfil.Atendente),
        ("Rafael Souza", "mecanico@shifttech.exemplo", Perfil.Mecanico)
    ];

    public static async Task CriarAsync(OficinaDb db, IPasswordHasher<Usuario> hasher, Relogio relogio)
    {
        if (await db.Usuarios.AnyAsync())
            return;

        var agora = relogio.Agora;

        var usuarios = Contas.Select(c => new Usuario { Nome = c.Nome, Email = c.Email, Perfil = c.Perfil }).ToList();
        usuarios.Add(new Usuario { Nome = "Tiago Nunes", Email = "tiago@shifttech.exemplo", Perfil = Perfil.Mecanico });
        foreach (var usuario in usuarios)
            usuario.SenhaHash = hasher.HashPassword(usuario, Senha);
        db.Usuarios.AddRange(usuarios);

        Cliente NovoCliente(string nome, string documento, string telefone, string cidade, string endereco, string cep, int diasAtras) => new()
        {
            Nome = nome, Documento = documento, Telefone = telefone, Cidade = cidade, Uf = "SP",
            Endereco = endereco, Cep = cep, CriadoEm = agora.AddDays(-diasAtras),
            Email = nome.Split(' ')[0].ToLowerInvariant() + "@cliente.exemplo"
        };

        var ana = NovoCliente("Ana Lima", "52998224725", "(17) 99123-4567", "Bebedouro", "Rua das Flores, 100", "14701000", 190);
        var bruno = NovoCliente("Bruno Prates", "11144477735", "(17) 98888-1234", "Bebedouro", "Av. Brasil, 250", "14700000", 150);
        var clara = NovoCliente("Clara Nogueira", "12345678909", "(17) 97777-5555", "Barretos", "Rua 20, 815", "14780000", 92);
        var diego = NovoCliente("Diego Farias", "98765432100", "(16) 99666-2020", "Jaboticabal", "Rua São Bento, 44", "14870000", 60);
        var entregas = NovoCliente("Entregas Rápidas Ltda", "11222333000181", "(17) 3344-1000", "Bebedouro", "Rod. Armando Sales, km 3", "14711000", 45);
        var fabio = NovoCliente("Frota Sul Transportes", "12ABC34501DE35", "(17) 3355-2000", "Olímpia", "Av. Aurora, 900", "15400000", 20);
        db.Clientes.AddRange(ana, bruno, clara, diego, entregas, fabio);

        Veiculo NovoVeiculo(Cliente dono, string placa, string marca, string modelo, int ano, string cor, string motor, string combustivel)
        {
            var veiculo = new Veiculo { Cliente = dono, Placa = placa, Marca = marca, Modelo = modelo, Ano = ano, Cor = cor, Motor = motor, Combustivel = combustivel };
            db.Veiculos.Add(veiculo);
            return veiculo;
        }

        var gol = NovoVeiculo(ana, "FKT2B47", "Volkswagen", "Gol", 2019, "Prata", "1.0", "Flex");
        var uno = NovoVeiculo(bruno, "DLP4821", "Fiat", "Uno", 2012, "Vermelho", "1.4", "Flex");
        var civic = NovoVeiculo(clara, "GHN7C19", "Honda", "Civic", 2021, "Preto", "2.0", "Flex");
        var strada = NovoVeiculo(diego, "EZQ9D03", "Fiat", "Strada", 2023, "Branco", "1.3", "Flex");
        var fiorino = NovoVeiculo(entregas, "FRB5E62", "Fiat", "Fiorino", 2022, "Branco", "1.4", "Flex");
        var master = NovoVeiculo(entregas, "GAX1H88", "Renault", "Master", 2020, "Branco", "2.3", "Diesel");
        var hilux = NovoVeiculo(fabio, "GCM3J55", "Toyota", "Hilux", 2021, "Cinza", "2.8", "Diesel");
        var renegade = NovoVeiculo(clara, "GJW4E21", "Jeep", "Renegade", 2022, "Verde", "1.3 Turbo", "Flex");
        var ka = NovoVeiculo(diego, "FEK7712", "Ford", "Ka", 2016, "Branco", "1.0", "Flex");
        var onix = NovoVeiculo(bruno, "GBP6F40", "Chevrolet", "Onix", 2020, "Prata", "1.0 Turbo", "Flex");
        NovoVeiculo(ana, "BTR3390", "Chevrolet", "Corsa", 2009, "Azul", "1.4", "Flex");

        Peca NovaPeca(string codigo, string nome, decimal preco, int minimo, int estoque)
        {
            var peca = new Peca { Codigo = codigo, Nome = nome, Preco = preco, EstoqueMinimo = minimo };
            peca.DarEntrada(estoque, "Estoque inicial", agora.AddDays(-60));
            db.Pecas.Add(peca);
            return peca;
        }

        var pastilha = NovaPeca("FRE-010", "Jogo de pastilhas dianteiras", 149.90m, 3, 8);
        var disco = NovaPeca("FRE-020", "Par de discos de freio", 289.00m, 2, 7);
        var oleo = NovaPeca("LUB-001", "Óleo 5W30 sintético (litro)", 46.50m, 12, 40);
        var filtroOleo = NovaPeca("FIL-001", "Filtro de óleo", 38.90m, 5, 14);
        NovaPeca("FIL-002", "Filtro de ar", 54.00m, 4, 3);
        var bucha = NovaPeca("SUS-110", "Bucha da bandeja", 62.00m, 4, 12);
        var embreagem = NovaPeca("EMB-300", "Kit de embreagem", 689.00m, 1, 4);
        NovaPeca("ARR-040", "Bomba d'água", 214.00m, 1, 1);
        NovaPeca("ELE-200", "Bateria 60 Ah", 459.00m, 2, 5);

        var (carla, rafael, tiago) = (usuarios[1], usuarios[2], usuarios[3]);
        await db.SaveChangesAsync();

        OrdemServico Abrir(Veiculo veiculo, string problema, int diasAtras, int prazo, Usuario? mecanico)
        {
            var abertura = agora.AddDays(-diasAtras).AddHours(-2);
            var ordem = new OrdemServico(veiculo, problema, DateOnly.FromDateTime(abertura).AddDays(prazo), mecanico?.Id, carla.Nome, abertura);
            db.Ordens.Add(ordem);
            return ordem;
        }

        void Detalhar(OrdemServico ordem, string diagnostico, decimal maoDeObra, Usuario mecanico) =>
            ordem.AtualizarDetalhes(diagnostico, null, maoDeObra, ordem.Previsao, mecanico.Id, ordem.AbertaEm);

        void Avancar(OrdemServico ordem, Usuario usuario, params (StatusOrdem Status, double Horas)[] passos)
        {
            foreach (var (status, horas) in passos)
                ordem.AlterarStatus(status, usuario.Nome, ordem.AbertaEm.AddHours(horas));
        }

        var entregue1 = Abrir(civic, "Revisão dos 60.000 km", 24, 2, tiago);
        Detalhar(entregue1, "Revisão completa, sem outras pendências.", 180, tiago);
        entregue1.AdicionarPeca(oleo, 4, entregue1.AbertaEm);
        entregue1.AdicionarPeca(filtroOleo, 1, entregue1.AbertaEm);
        Avancar(entregue1, tiago, (StatusOrdem.EmAndamento, 3), (StatusOrdem.Concluida, 26));
        Avancar(entregue1, carla, (StatusOrdem.Entregue, 29));

        var entregue2 = Abrir(fiorino, "Freio baixo e chiando", 9, 2, rafael);
        Detalhar(entregue2, "Pastilhas no fim e discos empenados.", 220, rafael);
        entregue2.AdicionarPeca(pastilha, 1, entregue2.AbertaEm);
        entregue2.AdicionarPeca(disco, 1, entregue2.AbertaEm);
        Avancar(entregue2, rafael, (StatusOrdem.AguardandoAprovacao, 2), (StatusOrdem.EmAndamento, 5), (StatusOrdem.Concluida, 25));
        Avancar(entregue2, carla, (StatusOrdem.Entregue, 27));

        var pronta = Abrir(gol, "Barulho na suspensão dianteira", 3, 4, rafael);
        Detalhar(pronta, "Buchas da bandeja gastas dos dois lados.", 160, rafael);
        pronta.AdicionarPeca(bucha, 2, pronta.AbertaEm);
        pronta.AdicionarServico("Alinhamento e balanceamento", 120);
        Avancar(pronta, rafael, (StatusOrdem.EmAndamento, 4), (StatusOrdem.Concluida, 50));

        var andamento = Abrir(master, "Embreagem patinando na subida", 5, 3, tiago);
        Detalhar(andamento, "Disco de embreagem gasto. Troca do kit completo.", 480, tiago);
        andamento.AdicionarPeca(embreagem, 1, andamento.AbertaEm);
        Avancar(andamento, tiago, (StatusOrdem.AguardandoAprovacao, 3), (StatusOrdem.EmAndamento, 24));

        var aprovacao = Abrir(hilux, "Pedal do freio vibrando", 1, 4, rafael);
        Detalhar(aprovacao, "Discos dianteiros empenados.", 240, rafael);
        aprovacao.AdicionarPeca(disco, 1, aprovacao.AbertaEm);
        aprovacao.AdicionarPeca(pastilha, 1, aprovacao.AbertaEm);
        Avancar(aprovacao, rafael, (StatusOrdem.AguardandoAprovacao, 4));

        var semPeca = Abrir(uno, "Motor esquentando", 4, 6, tiago);
        Detalhar(semPeca, "Radiador com vazamento. Peça encomendada.", 190, tiago);
        Avancar(semPeca, tiago, (StatusOrdem.EmAndamento, 2), (StatusOrdem.AguardandoPecas, 6));

        var revisao = Abrir(renegade, "Revisão dos 40.000 km", 1, 2, rafael);
        Detalhar(revisao, "Troca de óleo e filtro. Freios em bom estado.", 150, rafael);
        revisao.AdicionarPeca(oleo, 5, revisao.AbertaEm);
        revisao.AdicionarPeca(filtroOleo, 1, revisao.AbertaEm);
        Avancar(revisao, rafael, (StatusOrdem.EmAndamento, 5));

        var freios = Abrir(onix, "Freio fazendo barulho ao parar", 2, 3, tiago);
        Detalhar(freios, "Pastilhas dianteiras no fim.", 130, tiago);
        freios.AdicionarPeca(pastilha, 1, freios.AbertaEm);
        Avancar(freios, tiago, (StatusOrdem.EmAndamento, 20));

        var pronta2 = Abrir(ka, "Volante puxando para a direita", 2, 3, tiago);
        Detalhar(pronta2, "Geometria fora do padrão.", 0, tiago);
        pronta2.AdicionarServico("Alinhamento e balanceamento", 120);
        Avancar(pronta2, tiago, (StatusOrdem.EmAndamento, 3), (StatusOrdem.Concluida, 7));

        Abrir(strada, "Luz da injeção acesa", 0, 2, null);
        Abrir(civic, "Ar-condicionado não gela", 0, 3, rafael);

        await db.SaveChangesAsync();
    }
}
