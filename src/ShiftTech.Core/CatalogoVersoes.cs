namespace ShiftTech.Core;

/// <summary>
/// Versões de acabamento com que a lista começa, de vários anos juntos. Como nos motores,
/// depois o administrador corrige e completa pela tela.
/// </summary>
public static class CatalogoVersoes
{
    private static readonly Dictionary<(string, string), string[]> PorModelo = Ler("""
        Audi | A1 | Attraction, Ambition, Sport
        Audi | A3 | Attraction, Ambiente, Ambition, Prestige, Performance, S line
        Audi | A4 | Attraction, Ambiente, Ambition, Prestige, Performance, S line
        Audi | A5 | Attraction, Ambiente, Ambition, Prestige, Performance, S line
        Audi | Q3 | Attraction, Ambiente, Ambition, Prestige, Performance, Black, S line
        Audi | Q5 | Attraction, Ambiente, Ambition, Prestige, Performance, Black, S line
        BMW | 320i | Sport, GP, M Sport
        BMW | X1 | sDrive18i, sDrive20i, xDrive20i, xDrive25i, M Sport
        BMW | X3 | xDrive20i, xDrive30e, xDrive30i, M40i
        BYD | Dolphin | GS, Plus
        BYD | King | GL, GS
        BYD | Song Pro | GL, GS
        Caoa Chery | Tiggo 2 | Look, ACT
        Caoa Chery | Tiggo 5X | T, TXS, Pro
        Caoa Chery | Tiggo 7 | T, TXS, Pro, Sport
        Caoa Chery | Tiggo 8 | TXS, Pro, Max Drive
        Chevrolet | Agile | LT, LTZ, Effect
        Chevrolet | Astra | GL, GLS, CD, Sunny, Advantage, Elegance, Elite, GSi, SS
        Chevrolet | Blazer | DLX, Advantage, Colina, Executive
        Chevrolet | Celta | Life, Spirit, Super, LS, LT, Advantage
        Chevrolet | Classic | Life, Spirit, LS, Advantage
        Chevrolet | Cobalt | LS, LT, LTZ, Elite
        Chevrolet | Corsa | Wind, Super, GL, GLS, GSi, Joy, Maxx, Premium, SS
        Chevrolet | Cruze | LT, LTZ, Premier, RS, Midnight
        Chevrolet | Equinox | LT, Premier, RS, Activ
        Chevrolet | Kadett | SL, SL/E, GL, GLS, GS, GSi, Sport
        Chevrolet | Meriva | Joy, Maxx, Premium, Expression, SS
        Chevrolet | Montana | Conquest, Sport, LS, LT, LTZ, Premier, RS
        Chevrolet | Monza | SL, SL/E, Classic, GL, GLS, Barcelona
        Chevrolet | Omega | GL, GLS, CD
        Chevrolet | Onix | Joy, LS, LT, LTZ, Activ, Effect, Premier, RS
        Chevrolet | Onix Plus | Joy, LT, LTZ, Premier, Midnight
        Chevrolet | Prisma | Joy, Maxx, LS, LT, LTZ, Advantage
        Chevrolet | S10 | LS, LT, LTZ, High Country, Z71, WT, Colina, Advantage, Executive, Rodeio, Tornado
        Chevrolet | Spin | LS, LT, LTZ, Activ, Premier
        Chevrolet | Tracker | LS, LT, LTZ, Premier, RS, Midnight
        Chevrolet | Trailblazer | LT, LTZ, Premier, High Country
        Chevrolet | Vectra | GL, GLS, CD, Expression, Elegance, Elite, GT, GT-X
        Chevrolet | Zafira | Comfort, Expression, Elegance, Elite, CD
        Citroën | Aircross | GL, GLX, Exclusive, Live, Feel, Shine, Salomon
        Citroën | Basalt | Feel, Shine, Dark Edition
        Citroën | C3 | GL, GLX, Exclusive, XTR, Origine, Tendance, Attraction, Live, Feel, First Edition, You
        Citroën | C3 Aircross | Feel, Shine
        Citroën | C3 Picasso | GL, GLX, Exclusive
        Citroën | C4 | GLX, Exclusive, VTR
        Citroën | C4 Cactus | Live, Feel, Feel Pack, Shine, Shine Pack, X-Series, Noir
        Citroën | C4 Lounge | Origine, Tendance, Exclusive, Live, Feel, Shine
        Citroën | C4 Pallas | GLX, Exclusive
        Citroën | Xsara Picasso | GLX, Exclusive
        Fiat | 500 | Cult, Sport, Lounge, Abarth
        Fiat | Argo | Drive, Precision, HGT, Trekking
        Fiat | Bravo | Essence, Absolute, Sporting, Wolverine, T-Jet, Blackmotion
        Fiat | Cronos | Drive, Precision, HGT
        Fiat | Doblò | ELX, HLX, Essence, Adventure, Cargo
        Fiat | Ducato | Cargo, Maxicargo, Multi, Minibus, Chassi
        Fiat | Fastback | Audace, Impetus, Limited Edition, Abarth
        Fiat | Fiorino | Furgão, Hard Working, Endurance
        Fiat | Grand Siena | Attractive, Essence, Tetrafuel
        Fiat | Idea | ELX, HLX, Attractive, Essence, Sporting, Adventure
        Fiat | Linea | LX, HLX, Essence, Absolute, T-Jet
        Fiat | Marea | SX, ELX, HLX, Turbo
        Fiat | Mobi | Easy, Like, Way, Drive, Trekking
        Fiat | Palio | EX, ED, EDX, EL, ELX, HLX, Young, Fire, Fire Economy, Way, Attractive, Essence, Sporting, 1.8R
        Fiat | Palio Weekend | ELX, HLX, Stile, Trekking, Attractive, Adventure, Adventure Locker
        Fiat | Pulse | Drive, Audace, Impetus, Abarth
        Fiat | Punto | ELX, HLX, Attractive, Essence, Sporting, T-Jet, Blackmotion
        Fiat | Siena | EX, EL, ELX, HLX, Fire, Attractive, Essence, Sporting, Tetrafuel
        Fiat | Stilo | Attractive, Sporting, Dualogic, Abarth, Schumacher, Blackmotion
        Fiat | Strada | Working, Hard Working, Fire, Trekking, Adventure, Adventure Locker, Endurance, Freedom, Volcano, Ranch, Ultra
        Fiat | Titano | Endurance, Volcano, Ranch
        Fiat | Toro | Endurance, Freedom, Volcano, Ranch, Ultra, Blackjack
        Fiat | Uno | S, CS, EP, ELX, SX, Mille, Mille Fire, Mille Economy, Way, Vivace, Attractive, Sporting, Drive, 1.5R, 1.6R, Turbo i.e.
        Ford | Courier | L, XL
        Ford | EcoSport | XL, XLS, XLT, Freestyle, S, SE, Titanium, Storm
        Ford | Edge | SEL, Limited, Titanium, ST
        Ford | Escort | L, GL, GLX, Ghia, XR3, Hobby
        Ford | Fiesta | Street, Personnalité, Supercharger, Trail, Rocam, S, SE, SEL, Titanium
        Ford | Focus | GL, GLX, Ghia, S, SE, SE Plus, Titanium, Titanium Plus, Fastback
        Ford | Fusion | SE, SEL, Titanium, Hybrid
        Ford | Ka | GL, Image, XR, Sport, S, SE, SE Plus, SEL, Trail, FreeStyle, Titanium
        Ford | Ka Sedan | S, SE, SE Plus, SEL, Titanium
        Ford | Maverick | Lariat, Lariat Hybrid, Tremor
        Ford | Mustang | GT, GT Performance, Mach 1, Black Shadow
        Ford | Ranger | XL, XLS, XLT, Limited, Black, Storm, FX4, Raptor
        Ford | Territory | SEL, Titanium
        GWM | Haval H6 | HEV2, PHEV19, PHEV34, GT
        GWM | Ora 03 | Skin, GT
        Honda | Accord | LX, EX, EX-L, Touring
        Honda | City | DX, LX, EX, EXL, Personal, Touring
        Honda | Civic | LX, LXL, LXS, LXR, EX, EXL, EXR, EXS, Sport, Touring, Si, Type R
        Honda | CR-V | LX, EX, EXL, Touring, Advanced Hybrid
        Honda | Fit | DX, LX, LXL, EX, EXL, Twist, Personal
        Honda | HR-V | LX, EX, EXL, Advance, Touring
        Honda | WR-V | LX, EX, EXL
        Honda | ZR-V | Touring
        Hyundai | Creta | Attitude, Action, Smart, Pulse, Pulse Plus, Sport, Prestige, Comfort, Limited, Platinum, N Line, Ultimate
        Hyundai | HB20 | Unique, Comfort, Comfort Plus, Comfort Style, Premium, R spec, Sense, Vision, Evolution, Launch Edition, Diamond, Limited, Platinum, Platinum Plus, Sport
        Hyundai | HB20S | Comfort, Comfort Plus, Comfort Style, Premium, Vision, Evolution, Diamond, Limited, Platinum, Platinum Plus
        Hyundai | HB20X | Style, Premium, Vision, Evolution, Diamond
        Hyundai | ix35 | GL, GLS, Launch Edition
        Hyundai | Tucson | GL, GLS, Limited
        Jeep | Cherokee | Sport, Longitude, Limited
        Jeep | Commander | Longitude, Limited, Overland, Blackhawk
        Jeep | Compass | Sport, Longitude, Night Eagle, Limited, Trailhawk, Série S, Overland, Blackhawk
        Jeep | Grand Cherokee | Laredo, Limited, Overland, SRT8, 4xe
        Jeep | Renegade | Sport, Longitude, Night Eagle, Limited, Moab, Trailhawk, Altitude, Série S, Willys
        Jeep | Wrangler | Sport, Sahara, Rubicon, Unlimited
        Kia | Cerato | LX, EX, SX
        Kia | Picanto | LX, EX, GT Line
        Kia | Soul | EX
        Kia | Sportage | LX, EX, EX Prestige
        Land Rover | Discovery Sport | S, SE, HSE, HSE Luxury, R-Dynamic
        Land Rover | Range Rover Evoque | Pure, Prestige, Dynamic, SE, HSE, HSE Dynamic, R-Dynamic
        Mercedes-Benz | A 200 | Style, Urban, Advance, AMG Line, Night
        Mercedes-Benz | C 180 | Classic, Avantgarde, Exclusive, Sport, Coupé
        Mercedes-Benz | Sprinter | Furgão, Chassi, Van, Street
        Mitsubishi | ASX | GLS, HPE, HPE-S
        Mitsubishi | L200 | GL, GLS, Savana, Outdoor, Sport
        Mitsubishi | L200 Triton | GL, GLX, GLS, HPE, HPE-S, Savana, Outdoor, Sport
        Mitsubishi | Lancer | GT, HL, HL-T, Evolution
        Mitsubishi | Eclipse Cross | GLS, HPE, HPE-S, Rush
        Mitsubishi | Pajero Full | GLS, HPE
        Mitsubishi | Pajero Sport | HPE, HPE-S, Legend
        Nissan | Frontier | SE, XE, LE, S, SE Attack, Attack, SL, XE, Platinum, PRO-4X
        Nissan | Kicks | S, SV, SL, Sense, Advance, Exclusive, Active, XPlay
        Nissan | Livina | S, SL, X-Gear
        Nissan | March | S, SV, SL, SR, Conforto, Rio
        Nissan | Sentra | S, SV, SL, Advance, Exclusive
        Nissan | Tiida | S, SL
        Nissan | Versa | S, SV, SL, Unique, Sense, Advance, Exclusive, V-Drive
        Peugeot | 2008 | Allure, Griffe, Style, Crossway, Active, GT
        Peugeot | 206 | Soleil, Selection, Sensation, Presence, Feline, Rallye, Moonlight, Escapade, Allure
        Peugeot | 207 | X-Line, XR, XR Sport, XS, Passion, Escapade, Quiksilver, Active, Blue Lion
        Peugeot | 208 | Active, Active Pack, Active Pixel, Allure, Allure Pack, Griffe, GT, Like, Like Pack, Style, Roadtrip, Urban, e-GT
        Peugeot | 3008 | Allure, Griffe, Griffe Pack, GT
        Peugeot | 307 | Soleil, Presence, Presence Pack, Feline, Griffe, Rallye
        Peugeot | 308 | Active, Allure, Feline, Griffe, Roland Garros, Quiksilver
        Peugeot | 408 | Active, Allure, Feline, Griffe, Business
        Peugeot | Hoggar | X-Line, XR, Escapade
        RAM | 1500 | Rebel, Limited, Laramie
        RAM | 2500 | Laramie, Limited Longhorn
        RAM | 3500 | Laramie, Limited Longhorn
        RAM | Rampage | Big Horn, Rebel, Laramie, R/T
        Renault | Captur | Life, Zen, Intense, Bose, Iconic
        Renault | Clio | RL, RN, RT, Authentique, Expression, Privilège, Dynamique, Campus, Hi-Flex
        Renault | Duster | Expression, Dynamique, Tech Road, Zen, Intense, Intense Plus, Iconic, Iconic Plus
        Renault | Duster Oroch | Express, Expression, Dynamique, Pro, Intense, Outsider
        Renault | Fluence | Expression, Dynamique, Privilège, GT Line, GT
        Renault | Kardian | Evolution, Techno, Première Edition
        Renault | Kwid | Life, Zen, Intense, Outsider, E-Tech
        Renault | Logan | Authentique, Expression, Dynamique, Privilège, Life, Zen, Intense, Iconic, Avantage
        Renault | Master | Furgão, Grand Furgão, Extra Furgão, Chassi, Minibus, Vitré
        Renault | Mégane | Expression, Dynamique, Privilège, Grand Tour, E-Tech
        Renault | Sandero | Authentique, Expression, Privilège, Dynamique, GT Line, RS, Vibe, Tech Run, Life, Zen, Intense, Stepway
        Renault | Scénic | RXE, RT, Authentique, Expression, Privilège, Kids, Grand Scénic
        Renault | Stepway | Zen, Intense, Iconic
        Renault | Symbol | Expression, Privilège, Connection
        Subaru | Forester | L, S, Sport, XT, e-Boxer
        Suzuki | Grand Vitara | 4x2, 4x4, Limited
        Suzuki | Jimny | 4All, 4Sport, 4Work, Canvas, Desert, Sierra 4You, Sierra 4Style
        Suzuki | Vitara | 4You, 4All, 4Sport, 4Style
        Toyota | Corolla | XLi, GLi, XEi, SE-G, Altis, Altis Premium, XRS, Dynamic, GR-Sport, Altis Hybrid
        Toyota | Corolla Cross | XR, XRE, XRV Hybrid, XRX Hybrid, GR-Sport
        Toyota | Etios | XB, X, XS, XLS, Cross, Platinum, Ready!
        Toyota | Hilux | STD, SR, SRV, SRX, SRX Plus, GR-Sport, Limited, Conquest, Challenge
        Toyota | RAV4 | S Hybrid, SX Hybrid, SX Connect Hybrid
        Toyota | SW4 | SR, SRV, SRX, Diamond, GR-Sport
        Toyota | Yaris | XL, XL Plus, XL Live, XL Plus Connect, XS, XS Connect, XLS, XLS Connect, X-Way
        Volkswagen | Amarok | S, SE, Trendline, Comfortline, Highline, Highline Extreme, Extreme, Dark Label
        Volkswagen | CrossFox | I-Motion, Urban White
        Volkswagen | Fox | City, Plus, Route, Extreme, Trendline, Comfortline, Highline, Prime, BlackFox, BlueMotion, Rock in Rio, Pepper, Run, Connect, Xtreme
        Volkswagen | Fusca | Standard, Luxo, Série Prata, Série Ouro, Itamar
        Volkswagen | Gol | CL, CLi, GL, GLi, GTi, GTS, GT, Mi, Special, City, Plus, Power, Rallye, Track, Trend, Trendline, Comfortline, Highline, Copa, Seleção, Rock in Rio, Last Edition
        Volkswagen | Golf | GL, GLX, Generation, Sportline, Flash, Black Edition, Comfortline, Highline, Trendline, GTI, GTE, Variant
        Volkswagen | Jetta | Trendline, Comfortline, Highline, R-Line, GLI, Variant
        Volkswagen | Kombi | Standard, Furgão, Pick-up, Clipper, Escolar, Last Edition
        Volkswagen | Nivus | Sense, Comfortline, Highline, GTS
        Volkswagen | Parati | CL, GL, GLS, GTi, City, Plus, Track & Field, Crossover, Surf, Titan, Comfortline
        Volkswagen | Passat | LS, TS, GTS Pointer, Village, Comfortline, Highline, Variant
        Volkswagen | Polo | Classic, Sportline, Comfortline, Highline, BlueMotion, GT, GTS, Track, Robust, Sense, MPI, MSI
        Volkswagen | Santana | CL, GL, GLS, CS, CG, CD, Evidence, Exclusiv, Comfortline
        Volkswagen | Saveiro | CL, GL, Summer, Surf, Super Surf, City, Titan, Startline, Robust, Trooper, Trend, Trendline, Highline, Cross, Pepper, Extreme
        Volkswagen | SpaceFox | Plus, Trend, Route, Sportline, Trendline, Comfortline, Highline, Space Cross
        Volkswagen | T-Cross | Sense, 200 TSI, Comfortline, Highline, Extreme
        Volkswagen | Taos | Comfortline, Highline, Launching Edition
        Volkswagen | Tera | MPI, TSI, Comfort, High
        Volkswagen | Tiguan | Allspace Trendline, Allspace Comfortline, Allspace R-Line
        Volkswagen | up! | take up!, move up!, high up!, speed up!, black up!, red up!, white up!, cross up!, run up!, Pepper, Connect, Xtreme
        Volkswagen | Virtus | MSI, Sense, Comfortline, Highline, Exclusive, GTS
        Volkswagen | Voyage | S, LS, CL, GL, GLS, Trend, Comfortline, Trendline, Highline, Evidence
        Volvo | XC40 | Momentum, Inscription, R-Design, Plus, Ultimate, Recharge
        Volvo | XC60 | Kinetic, Momentum, Inscription, R-Design, Plus, Ultimate, Recharge
        BMW | 118i | Sport, Urban, Full, M Sport
        BMW | 120i | Sport, Active Flex, M Sport
        BMW | X5 | xDrive35i, xDrive30d, xDrive45e, xDrive50e, M Sport
        BYD | Dolphin Mini | GL, GS
        BYD | Seal | AWD
        BYD | Song Plus | DM-i, Premium
        Caoa Chery | Arrizo 5 | RT, RX, RXT
        Caoa Chery | Arrizo 6 | GSX, Pro
        Caoa Chery | Tiggo 3X | Plus, Pro
        Chevrolet | Captiva | Sport, Ecotec
        Chevrolet | Chevette | L, SL, SL/E, Junior, DL, Hatch, Marajó
        Chevrolet | Opala | Especial, Luxo, Comodoro, Diplomata, SS
        Chevrolet | Caravan | Comodoro, Diplomata, SS
        Chevrolet | Ipanema | SL, SL/E, GL, GLS
        Chevrolet | Sonic | LT, LTZ, Effect
        Citroën | Jumper | Furgão, Minibus, Vetrato
        Citroën | Jumpy | Furgão, Minibus, Vitré
        Fiat | Brava | SX, ELX, HGT
        Fiat | Elba | S, CS, CSL, Weekend
        Fiat | Prêmio | S, CS, CSL
        Fiat | Scudo | Cargo, Multi
        Fiat | Tempra | Prata, Ouro, SX, HLX, Turbo, SW
        Fiat | Tipo | 1.6 i.e., SLX, Sedicivalvole
        Ford | Bronco Sport | Wildtrak
        Ford | Corcel | L, LDO, GL, GT
        Ford | Del Rey | L, GL, GLX, Ghia, Ouro
        Ford | Pampa | L, GL, S, 4x4
        Ford | F-250 | XL, XLT, Tropical
        Ford | Transit | Furgão, Chassi, Minibus
        Ford | Verona | LX, GLX, GL, Ghia
        Ford | Versailles | GL, Ghia, Royale
        Hyundai | Azera | GLS
        Hyundai | Elantra | GLS, Special Edition, Top
        Hyundai | i30 | GLS, CW
        Hyundai | Santa Fe | GLS
        Iveco | Daily | 30S13, 35S14, 35S15, 45S17, 55C17, 70C17
        Kia | Sorento | EX, EX2, S
        Land Rover | Defender | 90, 110, 130, S, SE, HSE, X
        Land Rover | Discovery | S, SE, HSE, HSE Luxury
        Land Rover | Range Rover Sport | S, SE, HSE, HSE Dynamic, Autobiography
        Mercedes-Benz | C 200 | Avantgarde, Exclusive, EQ Boost, AMG Line
        Mercedes-Benz | CLA 200 | Urban, Vision, First Edition, AMG Line
        Mercedes-Benz | GLA 200 | Style, Advance, Vision, Night, AMG Line
        Mercedes-Benz | GLB 200 | Advance, Progressive, AMG Line
        Mitsubishi | Outlander | GLS, HPE, HPE-S, GT, Comfort
        Mitsubishi | Pajero TR4 | GLS, 4x2, 4x4
        Nissan | Grand Livina | S, SL
        Nissan | Leaf | Tekna
        Peugeot | 5008 | Griffe, Griffe Pack, Allure
        Peugeot | Partner | Furgão, Escapade, Rapid
        Renault | Boreal | Evolution, Techno, Iconic
        Renault | Kangoo | Express, Authentique, Expression, Sportway
        Renault | Twingo | Pack, Initiale
        Subaru | XV | S, Base
        Suzuki | S-Cross | 4You, 4Sport, 4Style, 4All
        Suzuki | Swift | Sport, Sport R
        Toyota | Bandeirante | Jipe, Picape, Cabine dupla
        Toyota | Corolla Fielder | XEi, SE-G, S
        Toyota | Yaris Cross | XRE, XRX, XRE Hybrid, XRX Hybrid
        Volkswagen | Apollo | GL, GLS, VIP
        Volkswagen | Bora | Comfortline
        Volkswagen | Brasília | Standard, LS
        Volkswagen | Logus | CL, CLi, GL, GLi, GLS, GLSi, Wolfsburg
        Volkswagen | Pointer | CLi, GLi, GTi
        Volkswagen | Quantum | CL, GL, GLS, CS, CG, Evidence, Exclusiv
        Volvo | S60 | Kinetic, Momentum, Inscription, R-Design, T4, T5
        Volvo | V40 | Kinetic, Momentum, Inscription, R-Design, Cross Country
        Volvo | XC90 | Momentum, Inscription, R-Design, Plus, Ultimate, Recharge
        """);

    public static IEnumerable<MarcaModelo> Modelos => PorModelo.Keys.Select(c => new MarcaModelo(c.Item1, c.Item2));

    public static IReadOnlyList<string> De(string marca, string modelo) => PorModelo.GetValueOrDefault((marca, modelo)) ?? [];

    private static Dictionary<(string, string), string[]> Ler(string texto) =>
        texto.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(linha => linha.Split('|', StringSplitOptions.TrimEntries))
            .ToDictionary(p => (p[0], p[1]), p => p[2].Split(',', StringSplitOptions.TrimEntries).Distinct().ToArray());
}
