using System;
using System.Linq;
using VirusGame.Cli.Model;

namespace VirusGame.Cli.View;

public static class Ui
{
    private const string Reset = "\u001b[0m";
    private const string Bold  = "\u001b[1m";

    private const string Red   = "\u001b[31m";
    private const string Green = "\u001b[32m";
    private const string Yellow= "\u001b[33m";
    private const string Blue  = "\u001b[34m";
    private const string Magenta = "\u001b[35m";
    private const string Cyan  = "\u001b[36m";
    private const string Gray  = "\u001b[90m";

    public static string Colorize(string text, string color) => $"{color}{text}{Reset}";
    public static string B(string text) => $"{Bold}{text}{Reset}";

    public static string CardLabel(Card c) => c.Kind switch
    {
        CardKind.Organ        => $"{Colorize("🫁 Órgano", Cyan)}:{Colorize(ColorName(c.Color), ColorOf(c.Color))}",
        CardKind.OrganBionic  => $"{Colorize("🫁 Órgano BIÓNICO", Cyan)}:{Colorize(ColorName(c.Color), ColorOf(c.Color))}",
        CardKind.OrganMutant  => $"{Colorize("🫁 Órgano MUTANTE", Cyan)}:{Colorize(ColorName(c.Color), ColorOf(c.Color))}",
        CardKind.Virus        => $"{Colorize("🦠 Virus", Red)}:{Colorize(ColorName(c.Color), ColorOf(c.Color))}",
        CardKind.VirusEvolved => $"{Colorize("🦠 Virus EVOL.", Red)}:{Colorize(ColorName(c.Color), ColorOf(c.Color))}",
        CardKind.Medicine     => $"{Colorize("💊 Medicina", Green)}:{Colorize(ColorName(c.Color), ColorOf(c.Color))}",
        CardKind.MedicineExperimental => $"{Colorize("💊 Med. EXP", Green)}:{Colorize(ColorName(c.Color), ColorOf(c.Color))}",
        CardKind.Treatment    => $"{Colorize("🧪 Tratamiento", Magenta)}:{Colorize(c.Effect?.ToString() ?? "?", Magenta)}",
        _ => c.ToString() ?? "?"
    };

    public static string OrganStatus(OrganSlot o)
    {
        if (o.IsBionic) return Colorize("🤖 BIÓNICO", Yellow);
        if (o.IsMutant) return Colorize("🟠 Mutante", Yellow);
        if (o.IsImmune) return Colorize("🛡️ Inmune", Yellow);
        if (o.IsHealthy) return o.Shield == OrganShield.Vaccinated1
            ? $"{Colorize("✅ Sano", Green)} {Colorize("[Vacuna]", Yellow)}"
            : Colorize("✅ Sano", Green);
        return Colorize("⚠️ Infectado", Red);
    }

    public static string ColorName(OrgColor c) => c switch
    {
        OrgColor.Red => "Rojo",
        OrgColor.Blue => "Azul",
        OrgColor.Green => "Verde",
        OrgColor.Yellow => "Amarillo",
        OrgColor.Multicolor => "Multicolor",
        OrgColor.Orange => "Naranja",
        OrgColor.BionicGray => "Gris (Biónico)",
        _ => c.ToString() ?? "?"
    };

    public static string ColorOf(OrgColor c) => c switch
    {
        OrgColor.Red => Red,
        OrgColor.Blue => Blue,
        OrgColor.Green => Green,
        OrgColor.Yellow => Yellow,
        OrgColor.Multicolor => Magenta,
        OrgColor.Orange => Yellow,     // no hay ANSI naranja estándar; usamos amarillo como aproximación
        OrgColor.BionicGray => Gray,
        _ => Gray
    };

    public static void H1(string text)
    {
        Console.WriteLine($"\n{B(Colorize($"== {text} ==", Cyan))}");
    }
    public static void Info(string text)    => Console.WriteLine($"ℹ️  {text}");
    public static void Ok(string text)      => Console.WriteLine($"{Colorize("✅", Green)} {text}");
    public static void Warn(string text)    => Console.WriteLine($"{Colorize("⚠️", Yellow)} {text}");
    public static void Err(string text)     => Console.WriteLine($"{Colorize("⛔", Red)} {text}");
    public static void Action(string text)  => Console.WriteLine($"{Colorize("▶", Blue)} {text}");

    public static void ListHand(Player p)
    {
        if (p.Hand.Count == 0) { Console.WriteLine("  Mano: (vacía)"); Console.WriteLine(); return; }
        Console.WriteLine("  Mano:");
        for (int i = 0; i < p.Hand.Count; i++)
            Console.WriteLine($"    [{i}] {CardLabel(p.Hand[i])}");
        Console.WriteLine();
    }

    public static void ListBody(Player p)
    {
        if (p.Body.Count == 0) { Console.WriteLine("  Cuerpo: (vacío)"); Console.WriteLine(); return; }
        Console.WriteLine("  Cuerpo:");
        for (int i = 0; i < p.Body.Count; i++)
        {
            var o = p.Body[i];
            Console.WriteLine($"    Org[{i}] {Colorize(ColorName(o.Color), ColorOf(o.Color))}  {OrganStatus(o)}");
        }
        Console.WriteLine();
    }

    public static void Legend()
    {
        Console.WriteLine($"Tipos de cartas: {Colorize("🫁 Órgano", Cyan)}, {Colorize("🦠 Virus", Red)}, {Colorize("💊 Medicina", Green)}, {Colorize("🧪 Tratamiento", Magenta)} | " +
                          $"{Colorize("✅ Sano", Green)}, {Colorize("🛡️ Inmune/Biónico/Mutante", Yellow)}, {Colorize("⚠️ Infectado", Red)}");
    }
}
