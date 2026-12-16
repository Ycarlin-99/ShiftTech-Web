namespace ShiftTech.Core;

/// <param name="Codigo">Família do motor. O final do código varia por ano, então o exato é o gravado no bloco.</param>
/// <param name="Combustivel">Nulo quando o mesmo motor saiu com mais de um combustível.</param>
public record Motor(string Nome, string? Codigo, string Tipo, string? Combustivel);

/// <summary>
/// Motores com que a lista começa, por modelo vendido no Brasil. Depois ela vive no banco,
/// onde o administrador corrige e completa.
/// </summary>
public static class CatalogoMotores
{
    private static readonly Dictionary<(string, string), List<Motor>> PorModelo = Montar();

    public static IEnumerable<MarcaModelo> Modelos => PorModelo.Keys.Select(c => new MarcaModelo(c.Item1, c.Item2));

    public static IReadOnlyList<Motor> De(string marca, string modelo) => PorModelo.GetValueOrDefault((marca, modelo)) ?? [];

    public static Motor? Procurar(string marca, string modelo, string? nome)
    {
        var chave = CatalogoVeiculos.Chave(nome ?? "");
        return chave == "" ? null : De(marca, modelo).FirstOrDefault(m => CatalogoVeiculos.Chave(m.Nome) == chave);
    }

    private static Dictionary<(string, string), List<Motor>> Montar()
    {
        var mapa = new Dictionary<(string, string), List<Motor>>();

        // carros: "Marca: Modelo, Modelo; Outra marca: Modelo"
        void M(string nome, string? codigo, string tipo, string? combustivel, string carros)
        {
            var motor = new Motor(nome, codigo, tipo, combustivel);
            foreach (var grupo in carros.Split(';'))
            {
                var partes = grupo.Split(':');
                foreach (var modelo in partes[1].Split(',', StringSplitOptions.TrimEntries))
                {
                    var chave = (partes[0].Trim(), modelo);
                    if (!mapa.TryGetValue(chave, out var lista))
                        mapa[chave] = lista = [];
                    lista.Add(motor);
                }
            }
        }

        const string Flex = "Flex", Gasolina = "Gasolina", Diesel = "Diesel", Hibrido = "Híbrido";
        const string L3 = "3 cilindros, aspirado", L3T = "3 cilindros, turbo", L4 = "4 cilindros, aspirado", L4T = "4 cilindros, turbo";
        const string V6 = "V6, aspirado", V6T = "V6, turbo", V8 = "V8, aspirado", Ar = "4 cilindros opostos (boxer), refrigerado a ar";
        const string Boxer = "4 cilindros opostos (boxer), aspirado";

        // Volkswagen e Audi
        M("1.0 8V", "EA111", L4, null, "Volkswagen: Gol, Fox, Voyage, Parati, Polo");
        M("1.0 16V Turbo", "EA111", L4T, Gasolina, "Volkswagen: Gol, Parati");
        M("1.4 8V", "EA111", L4, Flex, "Volkswagen: Kombi");
        M("1.6 8V", "EA111", L4, null, "Volkswagen: Gol, Fox, CrossFox, SpaceFox, Voyage, Saveiro, Parati, Polo, Golf");
        M("1.0 MPI", "EA211", L3, Flex, "Volkswagen: up!, Gol, Fox, Voyage, Polo, Tera");
        M("1.0 TSI", "EA211", L3T, Flex, "Volkswagen: up!, Polo, Virtus, T-Cross, Nivus, Tera, Golf");
        M("1.4 TSI", "EA211", L4T, null, "Volkswagen: Golf, Jetta, T-Cross, Polo, Virtus, Taos, Tiguan");
        M("1.6 MSI 16V", "EA211", L4, Flex, "Volkswagen: Gol, Voyage, Fox, CrossFox, SpaceFox, Saveiro, Polo, Virtus, Golf");
        M("1.6 AP", "AP", L4, null, "Volkswagen: Gol, Parati, Voyage, Saveiro, Passat");
        M("1.8 AP", "AP", L4, null, "Volkswagen: Gol, Parati, Voyage, Saveiro, Santana, Quantum, Passat, Logus");
        M("2.0 AP", "AP", L4, null, "Volkswagen: Gol, Parati, Saveiro, Santana, Quantum, Logus");
        M("2.0 8V", "EA113", L4, null, "Volkswagen: Golf, Bora, Polo, Jetta");
        M("1.8 20V Turbo", "EA113", L4T, Gasolina, "Volkswagen: Golf; Audi: A3");
        M("2.0 TSI", "EA888", L4T, Gasolina, "Volkswagen: Golf, Jetta, Passat, Tiguan");
        M("1.4 TFSI", "EA211", L4T, null, "Audi: A1, A3, Q3");
        M("1.8 TFSI", "EA888", L4T, Gasolina, "Audi: A3, A4, A5");
        M("2.0 TFSI", "EA888", L4T, Gasolina, "Audi: A3, A4, A5, Q3, Q5");
        M("2.0 TDI", "EA189", L4T, Diesel, "Volkswagen: Amarok");
        M("3.0 V6 TDI", "EA897", V6T, Diesel, "Volkswagen: Amarok");
        M("1300", "Boxer a ar", Ar, Gasolina, "Volkswagen: Fusca");
        M("1500", "Boxer a ar", Ar, Gasolina, "Volkswagen: Fusca, Kombi");
        M("1600", "Boxer a ar", Ar, null, "Volkswagen: Fusca, Kombi, Brasília");

        // Fiat, Jeep, RAM e os Peugeot e Citroën com motor Fiat
        M("1.0 Fire", "Fire", L4, null, "Fiat: Uno, Palio, Siena, Mobi, Grand Siena");
        M("1.4 Fire", "Fire", L4, Flex, "Fiat: Uno, Palio, Palio Weekend, Siena, Grand Siena, Strada, Fiorino, Punto, Idea, Doblò, 500");
        M("1.0 Firefly", "Firefly", L3, Flex, "Fiat: Mobi, Uno, Argo, Cronos; Peugeot: 208; Citroën: C3, Basalt");
        M("1.3 Firefly", "Firefly", L4, Flex, "Fiat: Argo, Cronos, Uno, Strada, Pulse");
        M("1.0 Turbo 200", "GSE T3", L3T, Flex, "Fiat: Pulse, Fastback, Strada; Peugeot: 208, 2008; Citroën: C3, C3 Aircross, Aircross, Basalt");
        M("1.3 Turbo 270", "GSE T4", L4T, Flex, "Fiat: Toro, Pulse, Fastback; Jeep: Renegade, Compass, Commander");
        M("1.6 E.torQ", "E.torQ", L4, Flex, "Fiat: Palio, Palio Weekend, Siena, Grand Siena, Punto, Idea, Strada");
        M("1.8 E.torQ", "E.torQ", L4, Flex, "Fiat: Argo, Cronos, Toro, Strada, Palio Weekend, Punto, Bravo, Idea, Doblò, Linea; Jeep: Renegade");
        M("1.5 Fiasa", "Fiasa", L4, null, "Fiat: Uno, Palio, Fiorino, Strada");
        M("2.0 Tigershark", "Tigershark", L4, Flex, "Jeep: Compass");
        M("2.4 Tigershark", "Tigershark", L4, Flex, "Fiat: Toro");
        M("2.0 Turbo Hurricane", "Hurricane", L4T, Gasolina, "Jeep: Compass, Commander, Wrangler; RAM: Rampage");
        M("2.0 Multijet", "Multijet II", L4T, Diesel, "Fiat: Toro; Jeep: Renegade, Compass, Commander; RAM: Rampage");
        M("2.3 Multijet", "F1A", L4T, Diesel, "Fiat: Ducato");
        M("3.6 V6", "Pentastar", V6, Gasolina, "Jeep: Wrangler, Grand Cherokee, Cherokee");
        M("5.7 V8 HEMI", "HEMI", V8, Gasolina, "RAM: 1500");
        M("6.7 Turbo Diesel", "Cummins 6.7", "6 cilindros em linha, turbo", Diesel, "RAM: 2500, 3500");

        // Chevrolet
        M("1.0 8V", "Família I", L4, null, "Chevrolet: Corsa, Celta, Classic, Prisma, Onix");
        M("1.4 8V", "Família I", L4, null, "Chevrolet: Corsa, Celta, Prisma, Agile, Montana, Cobalt, Onix, Meriva");
        M("1.6 8V", "Família I", L4, null, "Chevrolet: Corsa, Classic");
        M("1.8 8V", "Família I", L4, null, "Chevrolet: Corsa, Montana, Meriva, Cobalt, Spin");
        M("1.8 8V MPFI", "Família II", L4, null, "Chevrolet: Monza, Kadett, Astra");
        M("2.0 8V", "Família II", L4, null, "Chevrolet: Monza, Kadett, Astra, Vectra, Zafira, Omega");
        M("2.0 16V", "Família II", L4, Gasolina, "Chevrolet: Astra, Vectra, Zafira");
        M("2.4 8V", "Família II", L4, null, "Chevrolet: S10, Blazer");
        M("1.0 12V", "CSS Prime", L3, Flex, "Chevrolet: Onix, Onix Plus");
        M("1.0 Turbo", "CSS Prime", L3T, Flex, "Chevrolet: Onix, Onix Plus, Tracker");
        M("1.2 Turbo", "CSS Prime", L3T, Flex, "Chevrolet: Tracker, Montana");
        M("1.4 Turbo", "Ecotec", L4T, Flex, "Chevrolet: Cruze, Tracker");
        M("1.8 16V", "Ecotec", L4, Flex, "Chevrolet: Cruze, Tracker");
        M("2.5 16V", "Ecotec", L4, Flex, "Chevrolet: S10");
        M("2.8 Turbo Diesel", "Duramax", L4T, Diesel, "Chevrolet: S10, Trailblazer");

        // Ford
        M("1.0 Rocam", "Zetec Rocam", L4, null, "Ford: Ka, Fiesta");
        M("1.6 Rocam", "Zetec Rocam", L4, null, "Ford: Ka, Fiesta, EcoSport, Courier, Focus");
        M("1.0 12V", "Ti-VCT 1.0", L3, Flex, "Ford: Ka, Ka Sedan");
        M("1.5 12V", "Dragon", L3, Flex, "Ford: Ka, Ka Sedan, EcoSport");
        M("1.5 16V", "Sigma", L4, Flex, "Ford: Ka, Ka Sedan, Fiesta");
        M("1.6 16V", "Sigma", L4, Flex, "Ford: Fiesta, Focus, EcoSport");
        M("2.0 16V", "Duratec", L4, null, "Ford: Focus, EcoSport");
        M("2.3 16V", "Duratec", L4, Gasolina, "Ford: Fusion, Ranger");
        M("2.5 16V", "Duratec", L4, null, "Ford: Fusion, Ranger");
        M("2.0 EcoBoost", "EcoBoost", L4T, Gasolina, "Ford: Fusion, Maverick, Bronco Sport");
        M("1.6 CHT", "CHT", L4, null, "Ford: Escort");
        M("1.8 AP", "AP", L4, null, "Ford: Escort");
        M("2.2 Turbo Diesel", "Duratorq", L4T, Diesel, "Ford: Ranger");
        M("3.2 Turbo Diesel", "Duratorq", "5 cilindros, turbo", Diesel, "Ford: Ranger");
        M("5.0 V8", "Coyote", V8, Gasolina, "Ford: Mustang");

        // Honda e Toyota
        M("1.5 16V", "L15", L4, Flex, "Honda: Fit, City, WR-V, HR-V");
        M("1.4 8V", "L13", L4, null, "Honda: Fit");
        M("1.5 Turbo", "L15", L4T, null, "Honda: Civic, HR-V, CR-V, Accord");
        M("1.7 16V", "D17", L4, Gasolina, "Honda: Civic");
        M("1.8 16V", "R18", L4, null, "Honda: Civic, HR-V");
        M("2.0 16V", "R20", L4, null, "Honda: Civic, CR-V");
        M("1.8 16V (até 2008)", "1ZZ", L4, null, "Toyota: Corolla");
        M("1.8 16V", "2ZR", L4, Flex, "Toyota: Corolla");
        M("2.0 16V", "3ZR", L4, null, "Toyota: Corolla, RAV4");
        M("2.0 Dynamic Force", "M20A", L4, Flex, "Toyota: Corolla, Corolla Cross");
        M("1.8 Híbrido", "2ZR", L4 + ", com motor elétrico", Hibrido, "Toyota: Corolla, Corolla Cross, Prius");
        M("2.5 Híbrido", "A25A", L4 + ", com motor elétrico", Hibrido, "Toyota: RAV4, Camry");
        M("1.3 16V", "1NR", L4, Flex, "Toyota: Etios, Yaris");
        M("1.5 16V", "2NR", L4, Flex, "Toyota: Etios, Yaris");
        M("2.7 16V", "2TR", L4, null, "Toyota: Hilux, SW4");
        M("2.5 Turbo Diesel", "2KD", L4T, Diesel, "Toyota: Hilux");
        M("3.0 Turbo Diesel", "1KD", L4T, Diesel, "Toyota: Hilux, SW4");
        M("2.8 Turbo Diesel", "1GD", L4T, Diesel, "Toyota: Hilux, SW4");

        // Hyundai e Kia
        M("1.0 12V", "Kappa", L3, Flex, "Hyundai: HB20, HB20S; Kia: Picanto");
        M("1.0 Turbo", "Kappa", L3T, Flex, "Hyundai: HB20, HB20S, Creta");
        M("1.6 16V", "Gamma", L4, null, "Hyundai: HB20, HB20S, HB20X, Creta, Veloster; Kia: Cerato, Soul");
        M("2.0 16V", "Nu", L4, Flex, "Hyundai: Creta");
        M("2.0 16V", "Beta", L4, null, "Hyundai: Tucson");

        // Renault e Nissan
        M("1.0 16V", "D4D", L4, null, "Renault: Clio, Logan, Sandero");
        M("1.0 SCe", "B4D", L3, Flex, "Renault: Kwid, Logan, Sandero");
        M("1.0 Turbo", "HR10", L3T, Flex, "Renault: Kardian");
        M("1.3 Turbo", "H5H", L4T, Flex, "Renault: Duster, Captur, Duster Oroch");
        M("1.6 8V", "K7M", L4, null, "Renault: Logan, Sandero, Stepway");
        M("1.6 16V", "K4M", L4, null, "Renault: Clio, Mégane, Scénic, Kangoo, Logan, Sandero, Duster, Duster Oroch, Symbol");
        M("1.6 SCe", "H4M", L4, Flex, "Renault: Logan, Sandero, Stepway, Duster, Duster Oroch, Captur");
        M("2.0 16V", "F4R", L4, null, "Renault: Duster, Duster Oroch, Captur, Sandero, Mégane, Scénic");
        M("2.0 16V", "M4R", L4, Flex, "Renault: Fluence");
        M("2.3 dCi", "M9T", L4T, Diesel, "Renault: Master");
        M("1.6 16V", "HR16", L4, Flex, "Nissan: March, Versa, Kicks");
        M("1.8 16V", "MR18", L4, null, "Nissan: Tiida, Livina");
        M("2.0 16V", "MR20", L4, null, "Nissan: Sentra");
        M("2.5 Turbo Diesel", "YD25", L4T, Diesel, "Nissan: Frontier");
        M("2.3 Turbo Diesel", "YS23", L4T, Diesel, "Nissan: Frontier");

        // Peugeot e Citroën
        M("1.4 8V", "TU3", L4, null, "Peugeot: 206, 207, Hoggar; Citroën: C3");
        M("1.6 16V (TU5)", "TU5", L4, null, "Peugeot: 206, 207, 307, Hoggar; Citroën: C3, C3 Picasso, Aircross, C4, Xsara Picasso");
        M("1.6 16V", "EC5", L4, Flex, "Peugeot: 208, 2008, 308; Citroën: C3, C3 Picasso, Aircross, C4 Cactus");
        M("1.2 PureTech", "EB2", L3, Flex, "Peugeot: 208; Citroën: C3");
        M("1.6 THP", "EP6", L4T, null, "Peugeot: 208, 2008, 308, 408, 3008, 5008; Citroën: C4 Lounge, C4 Cactus");
        M("2.0 16V", "EW10", L4, null, "Peugeot: 307, 308, 408; Citroën: C4, C4 Pallas, C4 Lounge, Xsara Picasso");

        // Outras
        M("2.0 16V", "4B11", L4, null, "Mitsubishi: ASX, Lancer, Outlander");
        M("1.5 Turbo", "4B40", L4T, Gasolina, "Mitsubishi: Eclipse Cross");
        M("2.5 Turbo Diesel", "4D56", L4T, Diesel, "Mitsubishi: L200, Pajero Sport");
        M("3.2 Turbo Diesel", "4M41", L4T, Diesel, "Mitsubishi: L200 Triton, Pajero Full");
        M("2.4 Turbo Diesel", "4N15", L4T, Diesel, "Mitsubishi: L200 Triton, Pajero Sport");
        M("2.0 16V", "J20A", L4, Gasolina, "Suzuki: Grand Vitara");
        M("1.3 16V", "M13A", L4, Gasolina, "Suzuki: Jimny");
        M("1.4 Turbo", "K14C", L4T, Gasolina, "Suzuki: Vitara, S-Cross");
        M("2.0 16V", "FB20", Boxer, Gasolina, "Subaru: Forester, Impreza, XV");
        M("2.0 Turbo (N20)", "N20", L4T, null, "BMW: 320i, 328i, X1");
        M("2.0 Turbo (B48)", "B48", L4T, null, "BMW: 320i, X1, X3");
        M("1.6 Turbo", "M270", L4T, null, "Mercedes-Benz: A 200, CLA 200, GLA 200");
        M("1.3 Turbo", "M282", L4T, null, "Mercedes-Benz: A 200, GLA 200, GLB 200");

        // Modelos menos comuns. Sem certeza do código, fica só a cilindrada.
        const string Elet = "Motor elétrico", Eletrico = "Elétrico", L4H = L4 + ", com motor elétrico", L4TH = L4T + ", com motor elétrico";
        const string L5 = "5 cilindros, aspirado", L6 = "6 cilindros em linha, aspirado", L6T = "6 cilindros em linha, turbo";
        M("Elétrico", null, Elet, Eletrico, "BYD: Dolphin, Dolphin Mini, Seal, Yuan Plus; Nissan: Leaf; GWM: Ora 03; Volvo: C40, EX30, XC40; Renault: Kwid");
        M("1.5 Híbrido", null, L4H, Hibrido, "BYD: King, Song Plus, Song Pro; Toyota: Yaris Cross");
        M("1.5 Turbo Híbrido", null, L4TH, Hibrido, "GWM: Haval H6");
        M("2.0 Turbo Híbrido", null, L4TH, Hibrido, "GWM: Tank 300");
        M("1.6 Híbrido", null, L4H, Hibrido, "Kia: Niro");
        M("2.0 Híbrido", null, L4H, Hibrido, "Honda: Civic, CR-V, Accord");
        M("1.5 Turbo", "E4T15", L4T, Flex, "Caoa Chery: Arrizo 5, Arrizo 6, Tiggo 5X, Tiggo 7");
        M("1.6 Turbo", "F4J16", L4T, Gasolina, "Caoa Chery: Tiggo 7, Tiggo 8");
        M("1.0 Turbo", null, L3T, Flex, "Caoa Chery: Tiggo 3X");
        M("1.0 12V", null, L3, null, "Caoa Chery: QQ");
        M("1.5 16V", null, L4, Flex, "Caoa Chery: Celer, Tiggo 2, Arrizo 5; JAC: J5, T5, T40");
        M("1.4 16V", null, L4, null, "JAC: J2, J3");
        M("1.6 16V", null, L4, null, "JAC: T40; Peugeot: 306; Fiat: Brava, Tipo");
        M("2.0 16V", null, L4, null, "JAC: J6, T6; Honda: ZR-V; Hyundai: ix35; Kia: Sportage; Fiat: Tempra");
        M("1.5 Turbo", "B38", L3T, null, "BMW: 118i");
        M("2.0 Turbo", null, L4T, null, "BMW: 120i; Audi: Q7");
        M("3.0 Turbo", null, L6T, Gasolina, "BMW: X5");
        M("3.0 Turbo Diesel", null, L6T, Diesel, "BMW: X5");
        M("3.0 V6 Turbo", null, V6T, null, "Audi: Q7");
        M("2.4 16V", "Ecotec", L4, Gasolina, "Chevrolet: Captiva");
        M("3.6 V6", null, V6, Gasolina, "Chevrolet: Captiva");
        M("1.5 Turbo", "Ecotec", L4T, Gasolina, "Chevrolet: Equinox");
        M("2.0 Turbo", "Ecotec", L4T, Gasolina, "Chevrolet: Equinox");
        M("1.6 16V", "Ecotec", L4, Flex, "Chevrolet: Sonic");
        M("1.8 8V MPFI", "Família II", L4, null, "Chevrolet: Ipanema");
        M("2.0 8V", "Família II", L4, null, "Chevrolet: Ipanema");
        M("1.4 8V", null, L4, null, "Chevrolet: Chevette");
        M("1.6 8V", null, L4, null, "Chevrolet: Chevette");
        M("2.5 8V", null, L4, null, "Chevrolet: Opala, Caravan");
        M("4.1 12V", "250", L6, null, "Chevrolet: Opala, Caravan, Omega, Silverado");
        M("Diesel 4 cilindros", null, "4 cilindros", Diesel, "Chevrolet: D20, Silverado; Ford: F-1000");
        M("1.8 8V", "Família I", L4, null, "Fiat: Palio, Palio Weekend, Siena, Strada, Idea, Doblò, Punto, Stilo");
        M("1.8 16V", null, L4, Gasolina, "Fiat: Marea, Brava");
        M("2.0 20V", "Fivetech", L5, Gasolina, "Fiat: Marea");
        M("2.0 20V Turbo", "Fivetech", "5 cilindros, turbo", Gasolina, "Fiat: Marea");
        M("2.4 20V", "Fivetech", L5, Gasolina, "Fiat: Marea, Stilo");
        M("2.0 8V", null, L4, null, "Fiat: Tempra, Tipo");
        M("1.3 8V", null, L4, null, "Fiat: 147");
        M("1.5 Fiasa", "Fiasa", L4, null, "Fiat: Elba, Prêmio");
        M("2.2 Turbo Diesel", null, L4T, Diesel, "Fiat: Titano, Toro; RAM: Rampage; Jeep: Commander");
        M("1.6 HDi", "DV6", L4T, Diesel, "Citroën: Jumpy; Peugeot: Expert");
        M("1.5 Turbo Diesel", null, L4T, Diesel, "Citroën: Jumpy; Peugeot: Expert; Fiat: Scudo");
        M("1.6 16V", "TU5", L4, null, "Citroën: Berlingo; Peugeot: Partner");
        M("2.3 Multijet", "F1A", L4T, Diesel, "Citroën: Jumper; Peugeot: Boxer; Iveco: Daily");
        M("3.0 Turbo Diesel", "F1C", L4T, Diesel, "Iveco: Daily");
        M("1.0 8V", null, L4, Gasolina, "Peugeot: 106");
        M("1.8 16V", null, L4, Gasolina, "Peugeot: 306");
        M("3.5 V6", "Duratec", V6, Gasolina, "Ford: Edge");
        M("3.9 Turbo Diesel", "Cummins B", L4T, Diesel, "Ford: F-250");
        M("1.5 Turbo", null, L4T, Gasolina, "Ford: Territory");
        M("2.2 Turbo Diesel", "Duratorq", L4T, Diesel, "Ford: Transit");
        M("2.0 Turbo Diesel", "EcoBlue", L4T, Diesel, "Ford: Transit, Ranger");
        M("3.0 V6 Turbo Diesel", null, V6T, Diesel, "Ford: Ranger");
        M("1.6 CHT", "CHT", L4, null, "Ford: Corcel, Belina, Del Rey, Pampa, Verona; Volkswagen: Logus, Gol, Voyage");
        M("1.8 AP", "AP", L4, null, "Ford: Del Rey, Pampa, Belina, Verona, Versailles; Volkswagen: Apollo, Pointer");
        M("2.0 AP", "AP", L4, null, "Ford: Versailles, Escort, Verona; Volkswagen: Pointer");
        M("1600", "Boxer a ar", Ar, null, "Volkswagen: Variant");
        M("3.0 V6", "Lambda", V6, Gasolina, "Hyundai: Azera");
        M("3.3 V6", "Lambda", V6, Gasolina, "Hyundai: Azera, Santa Fe");
        M("3.5 V6", "Lambda", V6, Gasolina, "Hyundai: Santa Fe; Kia: Carnival, Sorento");
        M("2.4 16V", "Theta", L4, Gasolina, "Hyundai: Santa Fe, Sonata; Kia: Sorento");
        M("1.8 16V", "Nu", L4, Gasolina, "Hyundai: Elantra, i30");
        M("2.0 16V", "Nu", L4, Flex, "Hyundai: Elantra");
        M("2.0 16V", "Beta", L4, Gasolina, "Hyundai: i30");
        M("1.6 16V", "Gamma", L4, Flex, "Hyundai: i30");
        M("2.5 Turbo Diesel", null, L4T, Diesel, "Hyundai: HR; Kia: Bongo");
        M("1.0 Turbo", "Kappa", L3T + ", com motor elétrico", Hibrido, "Kia: Stonic");
        M("2.0 Turbo Diesel", "Ingenium", L4T, Diesel, "Land Rover: Discovery Sport, Range Rover Evoque, Defender, Discovery");
        M("2.0 Turbo", "Ingenium", L4T, null, "Land Rover: Discovery Sport, Range Rover Evoque, Defender");
        M("2.2 Turbo Diesel", null, L4T, Diesel, "Land Rover: Freelander, Discovery Sport, Range Rover Evoque, Defender");
        M("2.4 Turbo Diesel", null, L4T, Diesel, "Land Rover: Defender");
        M("3.0 V6 Turbo Diesel", null, V6T, Diesel, "Land Rover: Discovery, Range Rover, Range Rover Sport");
        M("1.6 Turbo", "M274", L4T, null, "Mercedes-Benz: C 180");
        M("1.8 Turbo", "M271", L4T, Gasolina, "Mercedes-Benz: C 180, C 200");
        M("2.0 Turbo", "M274", L4T, null, "Mercedes-Benz: C 200");
        M("1.5 Turbo", "M264", L4T, null, "Mercedes-Benz: C 200");
        M("2.0 Turbo", "M264", L4T, Gasolina, "Mercedes-Benz: GLC 300");
        M("2.2 Turbo Diesel", "OM651", L4T, Diesel, "Mercedes-Benz: Sprinter");
        M("1.6 Turbo Diesel", null, L4T, Diesel, "Mercedes-Benz: Vito");
        M("2.0 16V", "4G94", L4, null, "Mitsubishi: Pajero TR4");
        M("3.0 V6", "6G72", V6, Gasolina, "Mitsubishi: Pajero");
        M("2.8 Turbo Diesel", "4M40", L4T, Diesel, "Mitsubishi: Pajero");
        M("2.5 16V", null, Boxer, Gasolina, "Subaru: Outback, Forester");
        M("2.0 16V", "J20A", L4, Gasolina, "Suzuki: SX4");
        M("1.6 16V", "M16A", L4, Gasolina, "Suzuki: Swift");
        M("1.5 16V", "K15B", L4, Gasolina, "Suzuki: Jimny");
        M("3.7 Diesel", "14B", "4 cilindros, aspirado", Diesel, "Toyota: Bandeirante");
        M("1.8 16V", "1ZZ", L4, null, "Toyota: Corolla Fielder");
        M("1.5 16V", "2NR", L4, Flex, "Toyota: Yaris Cross");
        M("1.8 16V", "MR18", L4, null, "Nissan: Grand Livina");
        M("2.5 16V", null, L4, Gasolina, "Nissan: X-Trail");
        M("1.0 16V", "D4D", L4, Gasolina, "Renault: Twingo");
        M("1.2 8V", "D7F", L4, Gasolina, "Renault: Twingo");
        M("1.3 Turbo", "H5H", L4T, Flex, "Renault: Boreal");
        M("2.0 Turbo", "Drive-E", L4T, null, "Volvo: S60, V40, XC40, XC60, XC90");
        M("2.0 Turbo Híbrido", "Drive-E", L4TH, Hibrido, "Volvo: S60, XC60, XC90");

        return mapa;
    }
}
