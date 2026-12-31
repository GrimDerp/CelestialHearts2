using Godot;
using System;
using System.Collections.Generic;

namespace CelestialHearts2.Systems.Visuals;

/// <summary>
/// Tiny native 8x8 indexed pixel sprite generator for the 5 canon StarShipAIs.
/// Encodes compact 8x8 index grids (0 = transparent, 1..6 = palette index, 7 = animated Row-7 energy pixel)
/// for BOTH humanoid and ship forms with 2 animation frames each (idle/step A &amp; B).
/// Zero external assets, zero NuGet deps, mipmap-free RGBA8 output for Nearest filtering.
/// </summary>
public static class RetroSprite8x8Forge
{
    public const int Size = 8;

    private readonly record struct SpritePair(string[] HumanA, string[] HumanB, string[] ShipA, string[] ShipB);

    private static readonly Dictionary<string, Color[]> Palettes = new(StringComparer.OrdinalIgnoreCase)
    {
        // Index 0 = transparent, 1 = dark outline/shadow, 2 = hull/suit base, 3 = trim/highlight,
        // 4 = visor/hair/secondary, 5 = accent/wing/cape, 6 = core/lantern, 7 = animated energy (cycled)
        ["KEEL-0"] = new[]
        {
            Colors.Transparent,
            new Color("#0B0E17"), new Color("#3A4F66"), new Color("#7C9BB5"),
            new Color("#D8E6F2"), new Color("#4FD1E8"), new Color("#F5B971"), new Color("#FFE680")
        },
        ["VERVE-7"] = new[]
        {
            Colors.Transparent,
            new Color("#140B12"), new Color("#9E2B3B"), new Color("#E04F5F"),
            new Color("#F4F6FA"), new Color("#FF9E3B"), new Color("#FFD84D"), new Color("#FFF0A6")
        },
        ["NOCT-9"] = new[]
        {
            Colors.Transparent,
            new Color("#07080F"), new Color("#26223A"), new Color("#4F3E7A"),
            new Color("#9E6BFF"), new Color("#D13468"), new Color("#4FD1E8"), new Color("#FF5CE1")
        },
        ["CAIRN-3"] = new[]
        {
            Colors.Transparent,
            new Color("#101412"), new Color("#4D5B4E"), new Color("#8A9A7B"),
            new Color("#D4C59E"), new Color("#C89B54"), new Color("#6EE7B7"), new Color("#A7FFD8")
        },
        ["VESPER-04"] = new[]
        {
            Colors.Transparent,
            new Color("#0B0D1F"), new Color("#2B356B"), new Color("#6273B8"),
            new Color("#F09CA5"), new Color("#93C5FD"), new Color("#4FD1E8"), new Color("#FFE6F7")
        }
    };

    private static readonly Dictionary<string, SpritePair> Sprites = new(StringComparer.OrdinalIgnoreCase)
    {
        ["KEEL-0"] = new(
            HumanA: new[]
            {
                "00044000",
                "00433400",
                "00277200",
                "05266250",
                "05222206",
                "00233200",
                "00200200",
                "01100110"
            },
            HumanB: new[]
            {
                "00000000",
                "00044000",
                "00433400",
                "00277200",
                "05266260",
                "00233250",
                "00200200",
                "00111100"
            },
            ShipA: new[]
            {
                "00033000",
                "00244200",
                "05277250",
                "55266255",
                "02233220",
                "01222210",
                "00600600",
                "00700700"
            },
            ShipB: new[]
            {
                "00033000",
                "00244200",
                "05277250",
                "55266255",
                "02233220",
                "01222210",
                "00700700",
                "00077000"
            }),

        ["VERVE-7"] = new(
            HumanA: new[]
            {
                "00444400",
                "04277240",
                "00233200",
                "05522550",
                "00266200",
                "00222200",
                "00200200",
                "01000010"
            },
            HumanB: new[]
            {
                "00000000",
                "00444400",
                "04277240",
                "05233250",
                "50266205",
                "00222200",
                "01200210",
                "00000000"
            },
            ShipA: new[]
            {
                "00044000",
                "00033000",
                "00277200",
                "05233250",
                "55222255",
                "50166105",
                "00066000",
                "00077000"
            },
            ShipB: new[]
            {
                "00044000",
                "00033000",
                "00277200",
                "50233205",
                "55222255",
                "00166100",
                "00077000",
                "00070000"
            }),

        ["NOCT-9"] = new(
            HumanA: new[]
            {
                "04044040",
                "00422400",
                "00177100",
                "05166150",
                "55222255",
                "05211250",
                "00200200",
                "01000010"
            },
            HumanB: new[]
            {
                "00044000",
                "04422440",
                "00177100",
                "55166155",
                "05222250",
                "00211200",
                "01000010",
                "00000000"
            },
            ShipA: new[]
            {
                "04000040",
                "05200250",
                "05211250",
                "55277255",
                "01266210",
                "01022010",
                "00077000",
                "00000000"
            },
            ShipB: new[]
            {
                "00000000",
                "04200240",
                "05211250",
                "55277255",
                "51266215",
                "01022010",
                "00066000",
                "00077000"
            }),

        ["CAIRN-3"] = new(
            HumanA: new[]
            {
                "00333300",
                "03444430",
                "02277220",
                "52266225",
                "52333325",
                "02222220",
                "02200220",
                "01100110"
            },
            HumanB: new[]
            {
                "00000000",
                "00333300",
                "03444430",
                "52277225",
                "52266225",
                "02333320",
                "02200220",
                "01100110"
            },
            ShipA: new[]
            {
                "00344300",
                "03222230",
                "03277230",
                "55266255",
                "52233225",
                "01222210",
                "06066060",
                "07000070"
            },
            ShipB: new[]
            {
                "00344300",
                "03222230",
                "03277230",
                "55266255",
                "52233225",
                "01222210",
                "07077070",
                "00077000"
            }),

        ["VESPER-04"] = new(
            HumanA: new[]
            {
                "00444400",
                "04544540",
                "00277200",
                "50266205",
                "05233250",
                "04222240",
                "00400400",
                "01000010"
            },
            HumanB: new[]
            {
                "00000000",
                "00444400",
                "04544540",
                "50277205",
                "05266250",
                "04233240",
                "00400400",
                "00100100"
            },
            ShipA: new[]
            {
                "05033050",
                "05244250",
                "00277200",
                "55266255",
                "04233240",
                "04122140",
                "00066000",
                "00700700"
            },
            ShipB: new[]
            {
                "00033000",
                "05244250",
                "05277250",
                "55266255",
                "04233240",
                "04122140",
                "00766700",
                "00077000"
            })
    };

    /// <summary>
    /// Builds a mipmap-free 8x8 RGBA8 ImageTexture for the given StarShipAI codename, form, frame (0 or 1),
    /// and animated Row-7 cycle tick. Unknown codenames fall back cleanly to KEEL-0.
    /// </summary>
    public static ImageTexture BuildTexture(string codename, bool isShip, int frame, int cycleTick = 0)
    {
        string key = ResolveKey(codename);
        Color[] palette = Palettes[key];
        SpritePair pair = Sprites[key];

        bool useB = (frame & 1) == 1;
        string[] rows = isShip
            ? (useB ? pair.ShipB : pair.ShipA)
            : (useB ? pair.HumanB : pair.HumanA);

        var img = Image.CreateEmpty(Size, Size, false, Image.Format.Rgba8);

        // Animated Row-7 energy pulse cycles subtly between accent (5), core (6), and energy (7).
        int energyPulseIdx = 5 + Math.Abs(cycleTick) % 3;
        Color energyColor = palette[energyPulseIdx];

        for (int y = 0; y < Size && y < rows.Length; y++)
        {
            string row = rows[y];
            for (int x = 0; x < Size && x < row.Length; x++)
            {
                char ch = row[x];
                int idx = ch >= '0' && ch <= '7' ? ch - '0' : 0;
                Color pixel = idx == 0 ? Colors.Transparent : (idx == 7 ? energyColor : palette[idx]);
                img.SetPixel(x, y, pixel);
            }
        }

        return ImageTexture.CreateFromImage(img);
    }

    public static string ResolveKey(string codename)
    {
        if (!string.IsNullOrWhiteSpace(codename))
        {
            string upper = codename.Trim().ToUpperInvariant();
            if (Sprites.ContainsKey(upper))
                return upper;
            foreach (string k in Sprites.Keys)
            {
                if (upper.Contains(k, StringComparison.OrdinalIgnoreCase))
                    return k;
            }
        }
        return "KEEL-0";
    }
}
