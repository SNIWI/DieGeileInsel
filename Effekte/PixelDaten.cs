using System.Collections.Generic;

namespace DynamicIsland
{
    /// <summary>
    /// Die Bilddaten des Claude-Büros im 8-Bit-Stil: feste Palette, Bilder als Zeilen aus Buchstaben, Schrift als Zeilen aus #.
    /// Aus der abgenommenen Vorschau erzeugt, nicht von Hand ändern. Gezeichnet wird in PixelBuero.cs.
    /// </summary>
    internal static class PixelData
    {
        /// <summary>Die festen 24 Farben (0xAARRGGBB).</summary>
        public static readonly Dictionary<string, uint> Palette = new Dictionary<string, uint>
        {
            ["tinte"] = 0xFF15101E, ["nacht"] = 0xFF262649, ["schiefer"] = 0xFF3F4670, ["grau"] = 0xFF7680A0, ["hell"] = 0xFFB9C0D0, ["weiss"] = 0xFFFFF8E8,
            ["wein"] = 0xFF4E2A48, ["wald"] = 0xFF1B4A4A, ["braun"] = 0xFF4A2A26, ["holz"] = 0xFF8C4A2C, ["eiche"] = 0xFFC87C40, ["sand"] = 0xFFF4C878,
            ["gelb"] = 0xFFFFD62E, ["orange"] = 0xFFEE7748, ["rot"] = 0xFFD8384C, ["rosa"] = 0xFFF890A4, ["violett"] = 0xFF9450D0, ["blau"] = 0xFF2C70E8,
            ["himmel"] = 0xFF5CC0F8, ["tuerkis"] = 0xFF28A098, ["gruen"] = 0xFF34B454, ["blatt"] = 0xFF1E7C48, ["hautA"] = 0xFFFFD2A4, ["hautB"] = 0xFFD68E58
        };

        /// <summary>Eine Stufe dunkler: eine andere Farbe derselben Palette.</summary>
        public static readonly Dictionary<string, string> Dunkel = new Dictionary<string, string>
        {
            ["tinte"] = "tinte", ["nacht"] = "tinte", ["schiefer"] = "nacht", ["grau"] = "schiefer", ["hell"] = "grau", ["weiss"] = "hell",
            ["wein"] = "tinte", ["wald"] = "nacht", ["braun"] = "tinte", ["holz"] = "braun", ["eiche"] = "holz", ["sand"] = "eiche",
            ["gelb"] = "eiche", ["orange"] = "holz", ["rot"] = "wein", ["rosa"] = "rot", ["violett"] = "wein", ["blau"] = "schiefer",
            ["himmel"] = "blau", ["tuerkis"] = "wald", ["gruen"] = "blatt", ["blatt"] = "wald", ["hautA"] = "hautB", ["hautB"] = "holz"
        };

        /// <summary>Eine Stufe heller.</summary>
        public static readonly Dictionary<string, string> Hell = new Dictionary<string, string>
        {
            ["tinte"] = "nacht", ["nacht"] = "schiefer", ["schiefer"] = "grau", ["grau"] = "hell", ["hell"] = "weiss", ["weiss"] = "weiss",
            ["wein"] = "holz", ["wald"] = "tuerkis", ["braun"] = "holz", ["holz"] = "eiche", ["eiche"] = "sand", ["sand"] = "weiss",
            ["gelb"] = "weiss", ["orange"] = "sand", ["rot"] = "orange", ["rosa"] = "weiss", ["violett"] = "rosa", ["blau"] = "himmel",
            ["himmel"] = "weiss", ["tuerkis"] = "himmel", ["gruen"] = "gruen", ["blatt"] = "gruen", ["hautA"] = "weiss", ["hautB"] = "hautA"
        };

        /// <summary>Buchstaben, die immer dieselbe Farbe haben. Die Figur setzt dazu: s/S Haut, h/H Haar, t/T/l Hemd, p/P Hose, k Krawatte, g Brille.</summary>
        public static readonly Dictionary<char, string> Fest = new Dictionary<char, string>
        {
            ['o'] = "tinte", ['e'] = "tinte", ['w'] = "weiss", ['X'] = "hell", ['x'] = "grau", ['q'] = "schiefer", ['Q'] = "nacht", ['b'] = "braun",
            ['d'] = "braun", ['f'] = "holz", ['F'] = "eiche", ['a'] = "sand", ['y'] = "gelb", ['z'] = "orange", ['r'] = "rot", ['R'] = "rosa",
            ['v'] = "violett", ['u'] = "blau", ['i'] = "himmel", ['c'] = "tuerkis", ['n'] = "gruen", ['N'] = "blatt", ['W'] = "wein"
        };

        /// <summary>Figuren: Haut, Haarfarbe, Frisur, Zubehör, Farbe der Brille, um wie viele Pixel die Frisur höher sitzt.</summary>
        public static readonly (string Haut, string Haar, string Frisur, string Plus, string Brille, int Hoch)[] Aussehen =
        {
            ("hautA", "sand", "haarKurz", null, null, 0),
            ("holz", "nacht", "haarLang", null, null, 0),
            ("hautB", "braun", "haarKurz", "brille", "rot", 0),
            ("hautA", "hell", "haarGlatt", null, null, 0),
            ("hautA", "orange", "haarKurz", "headset", null, 0),
            ("hautB", "nacht", "haarDutt", null, null, 2),
            ("holz", "braun", "haarLocken", "brille", "gelb", 0),
            ("hautB", "braun", "haarBob", null, null, 0),
            ("hautA", "holz", "haarLang", null, null, 0),
            ("hautA", "eiche", "haarKappe", null, null, 2)
        };

        /// <summary>Bilder. Punkt = durchsichtig. „kopf“ ist nur die linke Hälfte und wird gespiegelt.</summary>
        public static readonly Dictionary<string, string[]> Bild = new Dictionary<string, string[]>
        {
            ["kopf"] = new[]
            {
                "........",
                ".....ooo",
                "...oosss",
                "..osssss",
                "..osssss",
                "..osssss",
                "..osssss",
                ".osSssss",
                ".osSssss",
                "..osssss",
                "..osssss",
                "...ooSSS",
                ".....ooo"
            },
            ["haarKurz"] = new[]
            {
                ".....oooooo.....",
                "...oohhhhhhoo...",
                "..ohhHHHhhhhho..",
                ".ohhHhhhhhhhhho.",
                ".ohhhhhhhhhhhho.",
                ".ohhhhhhh..hhho.",
                ".oho........oho.",
                "..o..........o.."
            },
            ["haarGlatt"] = new[]
            {
                "....ooooooo.....",
                "..oohhhhhhhoo...",
                ".ohhHHHHhhhhho..",
                ".ohHHhhhhhhhhho.",
                ".ohhh...hhhhhho.",
                ".oh.......hhhho.",
                ".oh..........ho.",
                "..o..........o.."
            },
            ["haarLang"] = new[]
            {
                ".....oooooo.....",
                "...oohhhhhhoo...",
                "..ohhHHHhhhhho..",
                ".ohhHhhhhhhhhho.",
                ".ohhhhh..hhhhho.",
                ".ohhh......hhho.",
                ".ohh........hho.",
                ".ohh........hho.",
                ".ohh........hho.",
                ".ohh........hho.",
                ".ohh........hho.",
                ".ohho......ohho.",
                ".ohho......ohho.",
                ".ohhho....ohhho.",
                "..ohho....ohho..",
                "...oo......oo..."
            },
            ["haarBob"] = new[]
            {
                "....oooooooo....",
                "..oohhhhhhhhoo..",
                ".ohhHHHhhhhhhho.",
                "ohhHhhhhhhhhhhho",
                "ohhhhhhh.hhhhhho",
                "ohhhhh.....hhhho",
                "ohhh........hhho",
                "ohhh........hhho",
                "ohhh........hhho",
                "ohhh........hhho",
                "ohhho......ohhho",
                ".ooo........ooo."
            },
            ["haarDutt"] = new[]
            {
                "..ooo......ooo..",
                ".ohHho....ohHho.",
                ".ohhhoooooohhho.",
                "..ooohhhhhhooo..",
                "...ohHHhhhhho...",
                "..ohhHhhhhhhho..",
                ".ohhhhh..hhhhho.",
                ".ohhh......hhho.",
                ".ohh........hho.",
                ".oh..........ho.",
                "..o..........o.."
            },
            ["haarLocken"] = new[]
            {
                "....oo.oo.oo....",
                "..oohhohhohhoo..",
                ".ohhHhhhhHhhhho.",
                "ohHhhhHhhhhhHhho",
                "ohhhhhhhhhhhhhho",
                "ohhHhh.hh.hhHhho",
                ".ohh........hho.",
                ".ohh........hho.",
                "..oo........oo.."
            },
            ["haarKappe"] = new[]
            {
                "....oooooooo....",
                "..oorrrrrrrroo..",
                ".orrRRrrrrrrrro.",
                ".orRrrrwwrrrrro.",
                ".orrrrrwwrrrrro.",
                "oorrrrrrrrrrrroo",
                "owwwwwwwwwwwwwwo",
                ".oooooooooooooo."
            },
            ["brille"] = new[]
            {
                "................",
                "................",
                "................",
                "................",
                "................",
                "...gggg..gggg...",
                "...gwwggggwwg...",
                "...gwwg..gwwg...",
                "...gggg..gggg..."
            },
            ["headset"] = new[]
            {
                "....oXXXXXXo....",
                "..oXX......XXo..",
                ".oX..........Xo.",
                ".X............X.",
                ".X............X.",
                ".o............o.",
                "orro........orro",
                "orro........orro",
                "orro........orro",
                ".oo..........oo.",
                "..X.............",
                "...XXo.........."
            },
            ["rumpf"] = new[]
            {
                "....ottssTTo....",
                "....olttttTo....",
                "....olttttTo....",
                "....olttttTo....",
                "....olttttTo....",
                "....oTTTTTTo...."
            },
            ["rumpfBoss"] = new[]
            {
                "....otwkkwTo....",
                "....otwkkwTo....",
                "....ottkkTTo....",
                "....ottkkTTo....",
                "....ottyTTTo....",
                "....oTTTTTTo...."
            },
            ["steht"] = new[]
            {
                "....oppppppo....",
                "....oppooppo....",
                "....oppooppo....",
                "...obbboobbbo...",
                "...oooooooooo..."
            },
            ["schritt1"] = new[]
            {
                "....oppppppo....",
                "....oppoPPPo....",
                "...oppo.oPPPo...",
                "..obbbo..obbbo..",
                "..ooooo..ooooo.."
            },
            ["schritt2"] = new[]
            {
                "....oppppppo....",
                ".....oppppo.....",
                ".....oPpppo.....",
                ".....obbbbo.....",
                ".....oooooo....."
            },
            ["schritt3"] = new[]
            {
                "....oppppppo....",
                "....oPPPoppo....",
                "...oPPPo.oppo...",
                "..obbbo..obbbo..",
                "..ooooo..ooooo.."
            },
            ["arm"] = new[]
            {
                "..oo",
                ".oto",
                ".oto",
                ".oTo",
                ".oso",
                "..o."
            },
            ["tippt"] = new[]
            {
                "..ooo",
                ".ottt",
                "otTTo",
                "otTo.",
                "osso.",
                ".oo.."
            },
            ["winkt1"] = new[]
            {
                "..ooo.",
                ".ossso",
                ".ossso",
                "..osso",
                "..oto.",
                "..oto.",
                "..oto.",
                ".otTo.",
                "ottTo.",
                "oTTo..",
                "ooo..."
            },
            ["winkt2"] = new[]
            {
                "...ooo.",
                "..ossso",
                "..ossso",
                "..osso.",
                "..oto..",
                "..oto..",
                "..oto..",
                ".otTo..",
                "ottTo..",
                "oTTo...",
                "ooo...."
            },
            ["zeigt"] = new[]
            {
                "ooooooooo.",
                "otttttssso",
                "oTTTTTssso",
                "ooooooooo."
            },
            ["zeugnis"] = new[]
            {
                "oooooooo",
                "owwwwwwo",
                "owXXXXwo",
                "owwwwnwo",
                "ownwnwwo",
                "owwnwwwo",
                "oooooooo"
            },
            ["stuhl"] = new[]
            {
                "..oooooooooooo..",
                ".oqqqqqqqqqqqqo.",
                "oqqQQQQQQQQQQqqo",
                "oqQQQQQQQQQQQQqo",
                "oqQQQQQQQQQQQQqo",
                "oqQQQQQQQQQQQQqo",
                "oqQQQQQQQQQQQQqo",
                "oqQQQQQQQQQQQQqo",
                "oqQQQQQQQQQQQQqo",
                "oqqqqqqqqqqqqqqo",
                "oooooooooooooooo"
            },
            ["sessel"] = new[]
            {
                ".....oooooooooooo.....",
                "...ooFFFFFFFFFFFFoo...",
                "..oFFffffffffffffFFo..",
                "..oFffffffffffffffFo..",
                ".oFfffdffffffffdfffFo.",
                ".oFffffffffffffffffFo.",
                ".oFffffffffffffffffFo.",
                ".oFfffdffffffffdfffFo.",
                ".oFffffffffffffffffFo.",
                ".oFffffffffffffffffFo.",
                ".oFffffffffffffffffFo.",
                "ooFffffffffffffffffFoo",
                "oFFoffffffffffffffoFFo",
                "oFfoffffffffffffffofFo",
                "oFfoffffffffffffffofFo",
                "oFfoffffffffffffffofFo",
                "oFfoffffffffffffffofFo",
                "oooooooooooooooooooooo"
            },
            ["chefsessel"] = new[]
            {
                ".....oooooooooooo.....",
                "...ooqqqqqqqqqqqqoo...",
                "..oqqqQQQQQQQQQQqqqo..",
                "..oqqQQQQQQQQQQQQqqo..",
                ".oqqQQQqQQQQQQqQQQqqo.",
                ".oqQQQQQQQQQQQQQQQQqo.",
                ".oqQQQQQQQQQQQQQQQQqo.",
                ".oqQQQqQQQQQQQQqQQQqo.",
                ".oqQQQQQQQQQQQQQQQQqo.",
                ".oqQQQQQQQQQQQQQQQQqo.",
                ".oqQQQQQQQQQQQQQQQQqo.",
                "ooqQQQQQQQQQQQQQQQQqoo",
                "oqqoQQQQQQQQQQQQQQoqqo",
                "oqqoQQQQQQQQQQQQQQoqqo",
                "oqqoQQQQQQQQQQQQQQoqqo",
                "oooooooooooooooooooooo"
            },
            ["tisch"] = new[]
            {
                "oooooooooooooooooooooooo",
                "oaFFFFFFFFFFFFFFFFFFFFfo",
                "oooooooooooooooooooooooo",
                ".offffffffffffffffffffo.",
                ".offffffffffffffffffffo.",
                ".ofoooooffffffffooooofo.",
                ".ofoFFFoffffffffoFFFofo.",
                ".ofoFaFoffffffffoFaFofo.",
                ".ofoFFFoffffffffoFFFofo.",
                ".ofoooooffffffffooooofo.",
                ".oddddddddddddddddddddo.",
                ".oooooooooooooooooooooo."
            },
            ["bossTisch"] = new[]
            {
                "oooooooooooooooooooooooooooooooooo",
                "oFffffffffffffffffffffffffffffffdo",
                "oooooooooooooooooooooooooooooooooo",
                ".odfdoaaaaaaaaaaaaaaaaaaaaaodfddo.",
                ".odfdoaaaaaaaaaaaaaaaaaaaaaodfddo.",
                ".odfdoaaaaaaaaaaaaaaaaaaaaaodfddo.",
                ".odfdoaaaaaaaaaaaaaaaaaaaaaodfddo.",
                ".odfdoaaaaaaaaaaaaaaaaaaaaaodfddo.",
                ".odfdoaaaaaaaaaaaaaaaaaaaaaodfddo.",
                ".odfdoaaaaaaaaaaaaaaaaaaaaaodfddo.",
                ".odfdoaaaaaaaaaaaaaaaaaaaaaodfddo.",
                ".odfdoaaaaaaaaaaaaaaaaaaaaaodfddo.",
                ".odddooooooooooooooooooooooodddoo.",
                ".oooooooooooooooooooooooooooooooo."
            },
            ["deinTisch"] = new[]
            {
                "oooooooooooooooooooooooooooooooooooooooo",
                "oaFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFfo",
                "oFffffffffffffffffffffffffffffffffffffdo",
                "oooooooooooooooooooooooooooooooooooooooo",
                ".offffffffoaaaaaaaaaaaaaaaaaaoofffffffo.",
                ".ofoooooffoaaaaaaaaaaaaaaaaaaoofooooofo.",
                ".ofoFFFoffoaaaaaaaaaaaaaaaaaaoofoFFFofo.",
                ".ofoFaFoffoaaaaaaaaaaaaaaaaaaoofoFaFofo.",
                ".ofoFFFoffoaaaaaaaaaaaaaaaaaaoofoFFFofo.",
                ".ofoooooffoaaaaaaaaaaaaaaaaaaoofooooofo.",
                ".offffffffoaaaaaaaaaaaaaaaaaaoofffffffo.",
                ".offffffffoaaaaaaaaaaaaaaaaaaoofffffffo.",
                ".offffffffoaaaaaaaaaaaaaaaaaaoofffffffo.",
                ".offffffffooooooooooooooooooooffffffffo.",
                ".oooooooooooooooooooooooooooooooooooooo."
            },
            ["laptop"] = new[]
            {
                "oooooooooo",
                "oXXXXXXXxo",
                "oXXXzzXXxo",
                "oXXzzzzXxo",
                "oXXXzzXXxo",
                "oxxxxxxxxo"
            },
            ["laptopZu"] = new[]
            {
                "oooooooooo",
                "oxxxxxxxxo"
            },
            ["tasse"] = new[]
            {
                "oooo.",
                "owwoo",
                "orrwo",
                "oooo."
            },
            ["lampe"] = new[]
            {
                "....o....",
                "...ooo...",
                "..oXxxo..",
                ".oXxxxxo.",
                "oXxxxxxxo",
                "oyyyyyyyo",
                ".ooooooo."
            },
            ["pflanze"] = new[]
            {
                "....oo..oo...",
                ".oo.onoonno..",
                "onnoonnonno..",
                "onNnonNnnooo.",
                ".onNnnNnonnno",
                "..onNNNnnNno.",
                "...onNNNNoo..",
                "....oNNNo....",
                "...ooooooo...",
                "...ozzzzfo...",
                "...oozzfoo...",
                "....ozzfo....",
                "....ooooo...."
            },
            ["kaktus"] = new[]
            {
                "...ooo...",
                "..onnNo..",
                "..onnNooo",
                "ooonnNono",
                "onononnno",
                "onnnnNoo.",
                ".oonnNo..",
                "..onnNo..",
                ".ooooooo.",
                ".oaaaaFo.",
                "..oaaFo..",
                "..ooooo.."
            },
            ["wasser"] = new[]
            {
                "..ooooo..",
                ".oiiiiuo.",
                ".oiwiiuo.",
                ".oiwiiuo.",
                ".oiiiiuo.",
                "..oiiuo..",
                "ooooooooo",
                "oXXXXXXxo",
                "oXrXXuXxo",
                "oXXXXXXxo",
                "oXoooooxo",
                "oXXXXXXxo",
                "oXXXXXXxo",
                "oXXXXXXxo",
                "oXXXXXXxo",
                "oxxxxxxxo",
                "ooooooooo"
            },
            ["regal"] = new[]
            {
                "oooooooooooooo",
                "ofooooooooooFo",
                "oforuuonzzvoFo",
                "oforuuonzzvoFo",
                "oforuuonzzvoFo",
                "offffffffffffo",
                "ofooooooooooFo",
                "ofonyyoirrooFo",
                "ofonyyoirrooFo",
                "ofonyyoirrooFo",
                "offffffffffffo",
                "oooooooooooooo"
            },
            ["bild"] = new[]
            {
                "oooooooooooo",
                "oaaaaaaaaaao",
                "oaoooooooofo",
                "oaoiiiiyyofo",
                "oaoiiiiyyofo",
                "oaoiiiNiiofo",
                "oaoiNNNNiofo",
                "oaonnnnnnofo",
                "offffffffffo",
                "oooooooooooo"
            },
            ["tafel"] = new[]
            {
                "oooooooooooooooo",
                "oXXXXXXXXXXXXXXo",
                "oXwwwwwwwwwwwwXo",
                "oXwxxxxxwwwwwwXo",
                "oXwwwwwwwwwwwwXo",
                "oXwwwwwwwwwwwwXo",
                "oXwwwwwwwwwwwwXo",
                "oXwwwwwwwwwwwwXo",
                "oXwwwwwwwwwwwwXo",
                "oXwwwwwwwwwwwwXo",
                "oXwxxxxxxxxxxwXo",
                "oXXXXXXXXXXXXXXo",
                "oooooooooooooooo"
            },
            ["uhr"] = new[]
            {
                "...ooooo...",
                "..owwwwwo..",
                ".owwwwwwwo.",
                "owwwwwwwwwo",
                "owwwwwwwwwo",
                "owwwwowwwwo",
                "owwwwwwwwwo",
                "owwwwwwwwwo",
                ".owwwwwwwo.",
                "..owwwwwo..",
                "...ooooo..."
            },
            ["flip"] = new[]
            {
                "...........oo...........",
                ".oooooooooooooooooooooo.",
                ".oxxxxxxxxxxxxxxxxxxxxo.",
                ".oooooooooooooooooooooo.",
                "..owwwwwwwwwwwwwwwwwwo..",
                "..owwwwwwwwwwwwwwwwwwo..",
                "..owwwwwwwwwwwwwwwwwwo..",
                "..owwwwwwwwwwwwwwwwwwo..",
                "..owwwwwwwwwwwwwwwwwwo..",
                "..owwwwwwwwwwwwwwwwwwo..",
                "..owwwwwwwwwwwwwwwwwwo..",
                "..owwwwwwwwwwwwwwwwwwo..",
                "..owwwwwwwwwwwwwwwwwwo..",
                "..owwwwwwwwwwwwwwwwwwo..",
                "..owwwwwwwwwwwwwwwwwwo..",
                "..owwwwwwwwwwwwwwwXXwo..",
                "..owwwwwwwwwwwwwwwXxoo..",
                "..ooooooooooooooooooo...",
                "...oxo............oxo...",
                "...oxo............oxo...",
                "..oxo..............oxo..",
                "..oxo..............oxo..",
                ".oxo................oxo.",
                ".ooo................ooo."
            },
            ["haken"] = new[]
            {
                "....n",
                "...nn",
                "n.nn.",
                "nnn..",
                ".n..."
            },
            ["katze1"] = new[]
            {
                "..oo..oo......",
                "..ozoozo......",
                "..ozzzzoooooo.",
                "..ozozzozzzzzo",
                "..ozzzzzzzfzzo",
                ".oozzzzzzzzfzo",
                "ozzzzzzzzzzzo.",
                ".oooooooooooo."
            },
            ["katze2"] = new[]
            {
                "..............",
                "..oo..oo......",
                "..ozoozooooo..",
                "..ozzzzozzzzo.",
                "..ozozzzzzfzzo",
                ".oozzzzzzzzfzo",
                "ozzzzzzzzzzzo.",
                ".oooooooooooo."
            },
            ["zz"] = new[]
            {
                "iiii",
                "..i.",
                ".i..",
                "iiii"
            },
            ["puff1"] = new[]
            {
                "...oo..oo...",
                "..owwoowwo..",
                ".owwwwwwwwo.",
                "owwwXwwXwwwo",
                ".owwwwwwwwo.",
                "..owwoowwo..",
                "...oo..oo..."
            },
            ["puff2"] = new[]
            {
                ".ww......ww.",
                "wXw..ww..wXw",
                ".w..wXXw..w.",
                "....w..w....",
                ".w..wXXw..w.",
                "wXw..ww..wXw",
                ".ww......ww."
            },
            ["weiter"] = new[]
            {
                "wwwwwww",
                ".wwwww.",
                "..www..",
                "...w..."
            },
        };

        /// <summary>
        /// Festschmuck, von Hand gemalt (nicht aus der Vorlage), in denselben Farben. Mützen liegen eine Spalte links und drei Zeilen über dem Kopf.
        /// „schal“ und „partyhut“: t/T = Farben je Figur.
        /// </summary>
        public static readonly Dictionary<string, string[]> FestBild = new Dictionary<string, string[]>
        {
            ["nikolaus"] = new[]
            {
                "........oooo......",
                "..oo..oorrrroo....",
                ".owwoorRRrrrrro...",
                "owwworRrrrrrrrro..",
                "owwwooorrrrrrrrWo.",
                ".oowwwwwwwwwwwwwo.",
                ".oXwwwwwwwwwwwwXo.",
                "..oooooooooooooo.."
            },
            ["partyhut"] = new[]
            {
                "........ww........",
                ".......owwo.......",
                ".......otTo.......",
                "......oTttTo......",
                "......ottTto......",
                ".....otTttTto.....",
                ".....oTttTttTo....",
                "......ooooooo....."
            },
            ["hexenhut"] = new[]
            {
                "..........oooo....",
                "........oovvvvo...",
                ".......ovRvvoo....",
                "......ovRvvvo.....",
                "......ozzyyzzo....",
                ".oooooozzyyzzoooo.",
                "ovRvvvvvvvvvvvvvvo",
                ".oooooooooooooooo."
            },
            ["schal"] = new[]
            {
                "..oo..........oo..",
                "..ottTttTttTttTo..",
                "..oTttTttTttTtto..",
                "...oooooooottToo..",
                "..........ottTo...",
                "..........otTto...",
                "..........owtwo..."
            },
            ["tanne"] = new[]
            {
                "..........o..........",
                ".........oyo.........",
                "........oywyo........",
                ".........oyo.........",
                ".........ono.........",
                "........onnNo........",
                ".......onnnnNo.......",
                "......onnnnnNNo......",
                ".......oonnNoo.......",
                "......onnnnnNNo......",
                ".....onnnnnnnNNo.....",
                "....onnnnnnnnNNNo....",
                ".....ooonnnnNooo.....",
                ".....onnnnnnnNNo.....",
                "....onnnnnnnnnNNo....",
                "...onnnnnnnnnnNNNo...",
                "..onnnnnnnnnnnnNNNo..",
                "...oooonnnnnNNoooo...",
                "...onnnnnnnnnnNNNo...",
                "..onnnnnnnnnnnnNNNo..",
                ".onnnnnnnnnnnnnnNNNo.",
                "onnnnnnnnnnnnnnnNNNNo",
                ".ooooooooooooooooooo.",
                "........oddfo........",
                ".......orrrrWo.......",
                ".......orRrrWo.......",
                ".......ooooooo......."
            },
            ["tanneKlein"] = new[]
            {
                "......y......",
                ".....ywy.....",
                "......y......",
                ".....ono.....",
                "....onnNo....",
                "...onnnNNo...",
                "....onnNo....",
                "...onnnnNo...",
                "..onnnnnNNo..",
                ".onnnnnnnNNo.",
                "..ooooooooo..",
                ".....odo.....",
                "....orrWo....",
                "....orrWo....",
                "....ooooo...."
            },
            ["tanneMini"] = new[]
            {
                "...y...",
                "..yyy..",
                "..ono..",
                ".onnNo.",
                "..onNo.",
                ".onnNo.",
                "onnnNNo",
                "ooooooo",
                "..ofo.."
            },
            ["geschenk"] = new[]
            {
                "..yy.yy..",
                "...yyy...",
                "ooooooooo",
                "orrryrrWo",
                "oyyyyyyyo",
                "orrryrrWo",
                "orrryrrWo",
                "ooooooooo"
            },
            ["geschenkKlein"] = new[]
            {
                ".y.y..",
                "..y...",
                "oooooo",
                "ovyvvo",
                "ovyvvo",
                "ovyvWo",
                "oooooo"
            },
            ["sekt"] = new[]
            {
                "X..X",
                "XyyX",
                "XyyX",
                "XyyX",
                ".XX.",
                ".XX.",
                "xXXx"
            },
            ["flasche"] = new[]
            {
                "..oo..",
                "..yy..",
                "..yy..",
                "..NN..",
                ".oNNo.",
                "oNnNNo",
                "oNnNNo",
                "owwwwo",
                "owyywo",
                "oNnNNo",
                "oooooo"
            },
            ["kuerbis"] = new[]
            {
                ".....oNNo....",
                "..oooonnooo..",
                ".ozzFzzzFzzo.",
                "ozzFzzzzzFzzo",
                "ozzozzzzzozzo",
                "ozoyozzzoyozo",
                "ozzzzzFzzzzzo",
                "ozozzzzzzzozo",
                "ozoyoyoyoyozo",
                ".ozoooooooFo.",
                "..ooooooooo.."
            },
            ["fledermaus1"] = new[]
            {
                "o.......o",
                "ooo.o.ooo",
                ".ooooooo.",
                "...ooo...",
                "....o...."
            },
            ["fledermaus2"] = new[]
            {
                ".........",
                "....o....",
                ".ooooooo.",
                "ooo.o.ooo",
                "o.......o"
            },
            ["netz"] = new[]
            {
                "XXXXXXXXXXXX",
                "..X..X...X.X",
                "...X..X.X.XX",
                "....XXXX.X.X",
                ".....X.XX..X",
                "......X.XXXX",
                ".......XX..X",
                "........X.XX",
                ".........XXX",
                "...........X"
            },
            ["katzeNikolaus"] = new[]
            {
                "...oo..",
                ".oorro.",
                "owrrrro",
                ".owwwwo"
            },
            ["katzeParty"] = new[]
            {
                "...w...",
                "..oyo..",
                "..ovo..",
                ".oyvyo."
            },
            ["katzeHexe"] = new[]
            {
                "....o..",
                "..ovo..",
                "..ovvo.",
                "ovvvvvo"
            }
        };

        /// <summary>Schrift: Großbuchstaben 7 hoch, Kleinbuchstaben 5 hoch, dazu 2 Zeilen Unterlänge.</summary>
        public static readonly Dictionary<char, string[]> Schrift = new Dictionary<char, string[]>
        {
            ['0'] = new[] { ".##.", "#..#", "#..#", "#..#", "#..#", "#..#", ".##." },
            ['1'] = new[] { ".#.", "##.", ".#.", ".#.", ".#.", ".#.", "###" },
            ['2'] = new[] { ".##.", "#..#", "...#", "..#.", ".#..", "#...", "####" },
            ['3'] = new[] { "###.", "...#", "...#", ".##.", "...#", "...#", "###." },
            ['4'] = new[] { "#..#", "#..#", "#..#", "####", "...#", "...#", "...#" },
            ['5'] = new[] { "####", "#...", "###.", "...#", "...#", "#..#", ".##." },
            ['6'] = new[] { ".##.", "#...", "#...", "###.", "#..#", "#..#", ".##." },
            ['7'] = new[] { "####", "...#", "...#", "..#.", "..#.", ".#..", ".#.." },
            ['8'] = new[] { ".##.", "#..#", "#..#", ".##.", "#..#", "#..#", ".##." },
            ['9'] = new[] { ".##.", "#..#", "#..#", ".###", "...#", "...#", ".##." },
            ['A'] = new[] { ".##.", "#..#", "#..#", "####", "#..#", "#..#", "#..#" },
            ['B'] = new[] { "###.", "#..#", "#..#", "###.", "#..#", "#..#", "###." },
            ['C'] = new[] { ".###", "#...", "#...", "#...", "#...", "#...", ".###" },
            ['D'] = new[] { "###.", "#..#", "#..#", "#..#", "#..#", "#..#", "###." },
            ['E'] = new[] { "####", "#...", "#...", "###.", "#...", "#...", "####" },
            ['F'] = new[] { "####", "#...", "#...", "###.", "#...", "#...", "#..." },
            ['G'] = new[] { ".###", "#...", "#...", "#.##", "#..#", "#..#", ".###" },
            ['H'] = new[] { "#..#", "#..#", "#..#", "####", "#..#", "#..#", "#..#" },
            ['I'] = new[] { "###", ".#.", ".#.", ".#.", ".#.", ".#.", "###" },
            ['J'] = new[] { "..##", "...#", "...#", "...#", "...#", "#..#", ".##." },
            ['K'] = new[] { "#..#", "#..#", "#.#.", "##..", "#.#.", "#..#", "#..#" },
            ['L'] = new[] { "#...", "#...", "#...", "#...", "#...", "#...", "####" },
            ['M'] = new[] { "#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#" },
            ['N'] = new[] { "#..#", "##.#", "##.#", "#.##", "#.##", "#..#", "#..#" },
            ['O'] = new[] { ".##.", "#..#", "#..#", "#..#", "#..#", "#..#", ".##." },
            ['P'] = new[] { "###.", "#..#", "#..#", "###.", "#...", "#...", "#..." },
            ['Q'] = new[] { ".##.", "#..#", "#..#", "#..#", "#..#", "#.#.", ".#.#" },
            ['R'] = new[] { "###.", "#..#", "#..#", "###.", "#.#.", "#..#", "#..#" },
            ['S'] = new[] { ".###", "#...", "#...", ".##.", "...#", "...#", "###." },
            ['T'] = new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.." },
            ['U'] = new[] { "#..#", "#..#", "#..#", "#..#", "#..#", "#..#", ".##." },
            ['V'] = new[] { "#...#", "#...#", "#...#", ".#.#.", ".#.#.", "..#..", "..#.." },
            ['W'] = new[] { "#...#", "#...#", "#...#", "#.#.#", "#.#.#", "##.##", "#...#" },
            ['X'] = new[] { "#..#", "#..#", ".##.", ".##.", ".##.", "#..#", "#..#" },
            ['Y'] = new[] { "#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#.." },
            ['Z'] = new[] { "####", "...#", "..#.", "..#.", ".#..", "#...", "####" },
            ['Ä'] = new[] { "#..#", "....", ".##.", "#..#", "####", "#..#", "#..#" },
            ['Ö'] = new[] { "#..#", "....", ".##.", "#..#", "#..#", "#..#", ".##." },
            ['Ü'] = new[] { "#..#", "....", "#..#", "#..#", "#..#", "#..#", ".##." },
            ['ä'] = new[] { "#.#", "...", "##.", "..#", ".##", "#.#", ".##" },
            ['ö'] = new[] { "#.#", "...", ".#.", "#.#", "#.#", "#.#", ".#." },
            ['ü'] = new[] { "#.#", "...", "#.#", "#.#", "#.#", "#.#", ".##" },
            ['ß'] = new[] { ".##.", "#..#", "#.#.", "#..#", "#..#", "#..#", "#.#." },
            ['b'] = new[] { "#..", "#..", "##.", "#.#", "#.#", "#.#", "##." },
            ['d'] = new[] { "..#", "..#", ".##", "#.#", "#.#", "#.#", ".##" },
            ['f'] = new[] { ".#", "#.", "##", "#.", "#.", "#.", "#." },
            ['h'] = new[] { "#..", "#..", "##.", "#.#", "#.#", "#.#", "#.#" },
            ['i'] = new[] { "#", ".", "#", "#", "#", "#", "#" },
            ['j'] = new[] { ".#", "..", ".#", ".#", ".#", ".#", ".#", ".#", "#." },
            ['k'] = new[] { "#..", "#..", "#.#", "#.#", "##.", "#.#", "#.#" },
            ['l'] = new[] { "#.", "#.", "#.", "#.", "#.", "#.", ".#" },
            ['t'] = new[] { ".#.", ".#.", "###", ".#.", ".#.", ".#.", ".##" },
            ['.'] = new[] { ".", ".", ".", ".", ".", ".", "#" },
            [','] = new[] { "..", "..", "..", "..", "..", "..", ".#", "#." },
            [':'] = new[] { ".", ".", "#", ".", ".", ".", "#" },
            ['!'] = new[] { "#", "#", "#", "#", "#", ".", "#" },
            ['?'] = new[] { "##.", "..#", "..#", ".#.", ".#.", "...", ".#." },
            ['-'] = new[] { "...", "...", "...", "###", "...", "...", "..." },
            ['_'] = new[] { "...", "...", "...", "...", "...", "...", "###" },
            ['·'] = new[] { ".", ".", ".", "#", ".", ".", "." },
            ['…'] = new[] { ".....", ".....", ".....", ".....", ".....", ".....", "#.#.#" },
            ['„'] = new[] { "...", "...", "...", "...", "...", "...", "#.#", "#.#" },
            ['“'] = new[] { "#.#", "#.#", "...", "...", "...", "...", "..." },
            ['+'] = new[] { "...", "...", ".#.", "###", ".#.", "...", "..." },
            ['/'] = new[] { "..#", "..#", ".#.", ".#.", ".#.", "#..", "#.." },
            ['('] = new[] { ".#", "#.", "#.", "#.", "#.", "#.", ".#" },
            [')'] = new[] { "#.", ".#", ".#", ".#", ".#", ".#", "#." },
            ['›'] = new[] { "...", "#..", ".#.", "..#", ".#.", "#..", "..." },
            ['a'] = new[] { "", "", "##.", "..#", ".##", "#.#", ".##" },
            ['c'] = new[] { "", "", ".##", "#..", "#..", "#..", ".##" },
            ['e'] = new[] { "", "", ".#.", "#.#", "###", "#..", ".##" },
            ['g'] = new[] { "", "", ".##", "#.#", "#.#", "#.#", ".##", "..#", "##." },
            ['m'] = new[] { "", "", "####.", "#.#.#", "#.#.#", "#.#.#", "#.#.#" },
            ['n'] = new[] { "", "", "##.", "#.#", "#.#", "#.#", "#.#" },
            ['o'] = new[] { "", "", ".#.", "#.#", "#.#", "#.#", ".#." },
            ['p'] = new[] { "", "", "##.", "#.#", "#.#", "#.#", "##.", "#..", "#.." },
            ['q'] = new[] { "", "", ".##", "#.#", "#.#", "#.#", ".##", "..#", "..#" },
            ['r'] = new[] { "", "", "#.#", "##.", "#..", "#..", "#.." },
            ['s'] = new[] { "", "", ".##", "#..", ".#.", "..#", "##." },
            ['u'] = new[] { "", "", "#.#", "#.#", "#.#", "#.#", ".##" },
            ['v'] = new[] { "", "", "#.#", "#.#", "#.#", "#.#", ".#." },
            ['w'] = new[] { "", "", "#.#.#", "#.#.#", "#.#.#", "#.#.#", ".#.#." },
            ['x'] = new[] { "", "", "#.#", "#.#", ".#.", "#.#", "#.#" },
            ['y'] = new[] { "", "", "#.#", "#.#", "#.#", "#.#", ".##", "..#", "##." },
            ['z'] = new[] { "", "", "###", "..#", ".#.", "#..", "###" },
            [' '] = new[] { ".." },
        };
    }
}
