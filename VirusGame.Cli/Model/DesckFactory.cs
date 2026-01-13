using System.Collections.Generic;
using System.Linq;

namespace VirusGame.Cli.Model;

public static class DeckFactory
{
    /// <summary>
    /// Mazo base oficial: 68 cartas
    /// - 21 ÓRG.: 5R, 5A, 5V, 5Am, 1 Multicolor
    /// - 17 VIR: 4R, 4A, 4V, 4Am, 1 Multicolor
    /// - 17 MED: 4R, 4A, 4V, 4Am, 1 Multicolor
    /// - 13 TRAT: 4 Transplante, 3 Ladrón, 2 Contagio, 2 Guante, 2 Error médico
    /// </summary>
    public static IEnumerable<Card> CreateBasicDeck()
    {
        OrgColor[] colors = { OrgColor.Red, OrgColor.Blue, OrgColor.Green, OrgColor.Yellow };

        // 21 Órganos
        foreach (var c in colors) for (int i = 0; i < 5; i++) yield return Card.Organ(c);
        yield return Card.Organ(OrgColor.Multicolor);

        // 17 Virus
        foreach (var c in colors) for (int i = 0; i < 4; i++) yield return Card.Virus(c);
        yield return Card.Virus(OrgColor.Multicolor);

        // 17 Medicinas
        foreach (var c in colors) for (int i = 0; i < 4; i++) yield return Card.Medicine(c);
        yield return Card.Medicine(OrgColor.Multicolor);

        // 13 Tratamientos (base)
        for (int i = 0; i < 4; i++) yield return Card.Treatment(TreatmentKind.Transplant);
        for (int i = 0; i < 3; i++) yield return Card.Treatment(TreatmentKind.OrganThief);
        for (int i = 0; i < 2; i++) yield return Card.Treatment(TreatmentKind.Contagion);
        for (int i = 0; i < 2; i++) yield return Card.Treatment(TreatmentKind.LatexGlove);
        for (int i = 0; i < 2; i++) yield return Card.Treatment(TreatmentKind.MedicalError);
    }

    /// <summary>VIRUS! 2 Evolution: 33 cartas (se mezcla con el mazo base si se activa).</summary>
    public static IEnumerable<Card> CreateEvolutionDeck()
    {
        OrgColor[] colors = { OrgColor.Red, OrgColor.Blue, OrgColor.Green, OrgColor.Yellow };

        // Órgano Biónico
        yield return Card.OrganBionic();

        // Virus EVOL: 2 por color + 1 multicolor
        foreach (var c in colors) for (int i = 0; i < 2; i++) yield return Card.VirusEvolved(c);
        yield return Card.VirusEvolved(OrgColor.Multicolor);

        // Medicinas EXP: 2 por color + 1 multicolor
        foreach (var c in colors) for (int i = 0; i < 2; i++) yield return Card.MedicineExperimental(c);
        yield return Card.MedicineExperimental(OrgColor.Multicolor);

        // Tratamientos (2 de cada)
        for (int i = 0; i < 2; i++) yield return Card.Treatment(TreatmentKind.HoursExtra);
        for (int i = 0; i < 2; i++) yield return Card.Treatment(TreatmentKind.SecondOpinion);
        for (int i = 0; i < 2; i++) yield return Card.Treatment(TreatmentKind.ProtectionSuit);
        for (int i = 0; i < 2; i++) yield return Card.Treatment(TreatmentKind.Quarantine);
    }

    /// <summary>
    /// VIRUS! Halloween: 12 cartas → 11 tratamientos + 1 órgano (Mutante).
    /// Reparto: 4 Ladrones (R,B,G,Y), 2 Trasplante Alienígena, 1 Aparición, 2 Experimento Fallido, 1 Truco o Trato, 1 Cambio de Cuerpos, 1 Órgano Mutante.
    /// </summary>
    public static IEnumerable<Card> CreateHalloweenDeck()
    {
        // 11 Tratamientos
        yield return Card.Treatment(TreatmentKind.ColorThiefRed);
        yield return Card.Treatment(TreatmentKind.ColorThiefBlue);
        yield return Card.Treatment(TreatmentKind.ColorThiefGreen);
        yield return Card.Treatment(TreatmentKind.ColorThiefYellow);

        yield return Card.Treatment(TreatmentKind.AlienTransplant);
        yield return Card.Treatment(TreatmentKind.AlienTransplant2);

        yield return Card.Treatment(TreatmentKind.Apparition);

        yield return Card.Treatment(TreatmentKind.FailedExperiment);
        yield return Card.Treatment(TreatmentKind.FailedExperiment2);

        yield return Card.Treatment(TreatmentKind.TrickOrTreat);

        yield return Card.Treatment(TreatmentKind.BodySwap);

        // 1 Órgano Mutante
        yield return Card.OrganMutant();
    }

    public static IEnumerable<Card> CreateDeck_Evolution() =>
        CreateBasicDeck().Concat(CreateEvolutionDeck());

    public static IEnumerable<Card> CreateDeck_Halloween() =>
        CreateBasicDeck().Concat(CreateHalloweenDeck());
}
