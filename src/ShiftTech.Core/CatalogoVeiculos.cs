using System.Globalization;
using System.Text;

namespace ShiftTech.Core;

public record MarcaModelo(string Marca, string Modelo);

/// <summary>
/// Marcas e modelos com que a lista começa. Depois disso ela vive no banco, onde o administrador
/// corrige e completa. É uma ajuda, não uma trava: um carro fora dela pode ser digitado.
/// </summary>
public static class CatalogoVeiculos
{
    private static readonly Dictionary<string, string[]> Marcas = new()
    {
        ["Audi"] = ["A1", "A3", "A4", "A5", "Q3", "Q5", "Q7"],
        ["BMW"] = ["118i", "120i", "320i", "328i", "X1", "X3", "X5"],
        ["BYD"] = ["Dolphin", "Dolphin Mini", "King", "Seal", "Shark", "Song Plus", "Song Pro", "Yuan Plus"],
        ["Caoa Chery"] = ["Arrizo 5", "Arrizo 6", "Celer", "QQ", "Tiggo 2", "Tiggo 3X", "Tiggo 5X", "Tiggo 7", "Tiggo 8"],
        ["Chevrolet"] = ["Agile", "Astra", "Blazer", "Captiva", "Caravan", "Celta", "Chevette", "Classic", "Cobalt", "Corsa", "Cruze", "D20", "Equinox", "Ipanema", "Kadett", "Meriva", "Montana", "Monza", "Omega", "Onix", "Onix Plus", "Opala", "Prisma", "S10", "Silverado", "Sonic", "Spin", "Tracker", "Trailblazer", "Vectra", "Zafira"],
        ["Citroën"] = ["Aircross", "Basalt", "Berlingo", "C3", "C3 Aircross", "C3 Picasso", "C4", "C4 Cactus", "C4 Lounge", "C4 Pallas", "Jumper", "Jumpy", "Xsara Picasso"],
        ["Fiat"] = ["147", "500", "Argo", "Brava", "Bravo", "Cronos", "Doblò", "Ducato", "Elba", "Fastback", "Fiorino", "Grand Siena", "Idea", "Linea", "Marea", "Mobi", "Palio", "Palio Weekend", "Prêmio", "Pulse", "Punto", "Scudo", "Siena", "Stilo", "Strada", "Tempra", "Tipo", "Titano", "Toro", "Uno"],
        ["Ford"] = ["Belina", "Bronco Sport", "Corcel", "Courier", "Del Rey", "EcoSport", "Edge", "Escort", "F-1000", "F-250", "Fiesta", "Focus", "Fusion", "Ka", "Ka Sedan", "Maverick", "Mustang", "Pampa", "Ranger", "Territory", "Transit", "Verona", "Versailles"],
        ["GWM"] = ["Haval H6", "Ora 03", "Tank 300"],
        ["Honda"] = ["Accord", "City", "Civic", "CR-V", "Fit", "HR-V", "WR-V", "ZR-V"],
        ["Hyundai"] = ["Azera", "Creta", "Elantra", "HB20", "HB20S", "HB20X", "HR", "i30", "ix35", "Santa Fe", "Sonata", "Tucson", "Veloster"],
        ["Iveco"] = ["Daily"],
        ["JAC"] = ["J2", "J3", "J5", "J6", "T40", "T5", "T6"],
        ["Jeep"] = ["Cherokee", "Commander", "Compass", "Grand Cherokee", "Renegade", "Wrangler"],
        ["Kia"] = ["Bongo", "Carnival", "Cerato", "Niro", "Picanto", "Sorento", "Soul", "Sportage", "Stonic"],
        ["Land Rover"] = ["Defender", "Discovery", "Discovery Sport", "Freelander", "Range Rover", "Range Rover Evoque", "Range Rover Sport"],
        ["Mercedes-Benz"] = ["A 200", "C 180", "C 200", "CLA 200", "GLA 200", "GLB 200", "GLC 300", "Sprinter", "Vito"],
        ["Mitsubishi"] = ["ASX", "Eclipse Cross", "L200", "L200 Triton", "Lancer", "Outlander", "Pajero", "Pajero Full", "Pajero Sport", "Pajero TR4"],
        ["Nissan"] = ["Frontier", "Grand Livina", "Kicks", "Leaf", "Livina", "March", "Sentra", "Tiida", "Versa", "X-Trail"],
        ["Peugeot"] = ["106", "2008", "206", "207", "208", "3008", "306", "307", "308", "408", "5008", "Boxer", "Expert", "Hoggar", "Partner"],
        ["RAM"] = ["1500", "2500", "3500", "Rampage"],
        ["Renault"] = ["Boreal", "Captur", "Clio", "Duster", "Duster Oroch", "Fluence", "Kangoo", "Kardian", "Kwid", "Logan", "Master", "Mégane", "Sandero", "Scénic", "Stepway", "Symbol", "Twingo"],
        ["Subaru"] = ["Forester", "Impreza", "Outback", "XV"],
        ["Suzuki"] = ["Grand Vitara", "Jimny", "S-Cross", "Swift", "SX4", "Vitara"],
        ["Toyota"] = ["Bandeirante", "Camry", "Corolla", "Corolla Cross", "Corolla Fielder", "Etios", "Hilux", "Prius", "RAV4", "SW4", "Yaris", "Yaris Cross"],
        ["Volkswagen"] = ["Amarok", "Apollo", "Bora", "Brasília", "CrossFox", "Fox", "Fusca", "Gol", "Golf", "Jetta", "Kombi", "Logus", "Nivus", "Parati", "Passat", "Pointer", "Polo", "Quantum", "Santana", "Saveiro", "SpaceFox", "T-Cross", "Taos", "Tera", "Tiguan", "up!", "Variant", "Virtus", "Voyage"],
        ["Volvo"] = ["C40", "EX30", "S60", "V40", "XC40", "XC60", "XC90"],
    };

    private static readonly Dictionary<string, string> Apelidos = new()
    {
        ["vw"] = "Volkswagen", ["volks"] = "Volkswagen", ["gm"] = "Chevrolet", ["chevy"] = "Chevrolet",
        ["mercedes"] = "Mercedes-Benz", ["chery"] = "Caoa Chery"
    };

    public static IReadOnlyList<MarcaModelo> Todos { get; } =
        Marcas.SelectMany(m => m.Value.Select(modelo => new MarcaModelo(m.Key, modelo))).ToList();

    /// <summary>Usa a grafia da lista: "vw" e "gol" viram "Volkswagen" e "Gol".</summary>
    public static MarcaModelo Ajustar(string marca, string modelo, IReadOnlyList<MarcaModelo> opcoes)
    {
        marca = marca.Trim();
        modelo = modelo.Trim();
        if (Apelidos.TryGetValue(Chave(marca), out var nome))
            marca = nome;
        var chave = Chave(marca);

        var daMarca = opcoes.Where(o => Chave(o.Marca) == chave && chave != "").ToList();
        var igual = daMarca.FirstOrDefault(o => Chave(o.Modelo) == Chave(modelo) && Chave(modelo) != "")
            ?? daMarca.FirstOrDefault(o => Semelhanca.Iguais(o.Modelo, modelo));
        return new MarcaModelo(daMarca.FirstOrDefault()?.Marca ?? marca, igual?.Modelo ?? modelo);
    }

    /// <summary>Como <see cref="Chave"/>, entendendo os apelidos: "vw" vira "volkswagen".</summary>
    public static string ChaveDaMarca(string texto) => Apelidos.TryGetValue(Chave(texto), out var nome) && !nome.Contains(' ') ? Chave(nome) : Chave(texto);

    /// <summary>Só letras e números, sem acento: "HR-V", "hrv" e "HR V" são o mesmo modelo.</summary>
    public static string Chave(string texto) => new(SemAcento(texto).Where(char.IsLetterOrDigit).ToArray());

    internal static string SemAcento(string texto) => new(texto.Normalize(NormalizationForm.FormD)
        .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).Select(char.ToLowerInvariant).ToArray());
}
