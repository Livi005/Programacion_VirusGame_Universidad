namespace VirusGame.Cli.Model;

public enum OrgColor
{
    Red, Blue, Green, Yellow,
    Multicolor,
    Orange,          // 🟠 Halloween: órgano mutante
    BionicGray
}

public enum CardKind
{
    Organ,
    Virus,
    Medicine,
    Treatment,

    // Expansión Evolution
    VirusEvolved,
    MedicineExperimental,
    OrganBionic,

    // Halloween
    OrganMutant
}

public enum TreatmentKind
{
    // Base
    Transplant,
    OrganThief,
    Contagion,
    LatexGlove,
    MedicalError,

    // Evolution
    HoursExtra,
    SecondOpinion,
    ProtectionSuit,
    Quarantine,

    // Halloween (11 tratamientos)
    // 4 ladrones específicos por color:
    ColorThiefRed,
    ColorThiefBlue,
    ColorThiefGreen,
    ColorThiefYellow,
    // 2 trasplantes
    AlienTransplant,
    AlienTransplant2, // mismo efecto; facilita construir el mazo por tipo fijo
    // 1 aparición
    Apparition,
    // 2 experimento fallido
    FailedExperiment,
    FailedExperiment2,
    // 1 truco o trato
    TrickOrTreat,
    // 1 cambio de cuerpos
    BodySwap
}

public enum MedKind { Basic, Experimental }
public enum VirusKind { Basic, Evolved }
