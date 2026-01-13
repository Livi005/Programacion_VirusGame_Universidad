using System;

namespace VirusGame.Cli.Model;

public record Card(
    CardKind Kind,
    OrgColor Color = OrgColor.Red,
    TreatmentKind? Effect = null)
{
    public static Card Organ(OrgColor c)                => new(CardKind.Organ, c);
    public static Card OrganBionic()                     => new(CardKind.OrganBionic, OrgColor.BionicGray);
    public static Card OrganMutant()                     => new(CardKind.OrganMutant, OrgColor.Orange);

    public static Card Virus(OrgColor c)                 => new(CardKind.Virus, c);
    public static Card VirusEvolved(OrgColor c)          => new(CardKind.VirusEvolved, c);

    public static Card Medicine(OrgColor c)              => new(CardKind.Medicine, c);
    public static Card MedicineExperimental(OrgColor c)  => new(CardKind.MedicineExperimental, c);

    public static Card Treatment(TreatmentKind t)        => new(CardKind.Treatment, OrgColor.Multicolor, t);
}

public enum OrganShield { None, Vaccinated1, Immune }

public sealed class OrganSlot
{
    public OrgColor Color { get; }
    public bool IsBionic => Color == OrgColor.BionicGray;
    public bool IsMutant => Color == OrgColor.Orange;

    // Infección
    public int  VirusCount { get; private set; }           // 0 o 1; al poner 2º se extirpa (regla base)
    public bool EvolvedInfection { get; private set; }
    public Card? AttachedVirusCard { get; private set; }

    // Protección
    public OrganShield Shield { get; private set; }

    public OrganSlot(OrgColor color)
    {
        Color = color;
        VirusCount = 0;
        EvolvedInfection = false;
        AttachedVirusCard = null;
        Shield = OrganShield.None;
    }

    public bool IsHealthy => VirusCount == 0;
    public bool IsImmune  => Shield == OrganShield.Immune;

    public bool Matches(OrgColor c)
    {
        if (IsBionic) return false; // el biónico no admite virus/medicinas
        if (IsMutant)               // Halloween: mutante solo lo afectan MULTICOLOR y tratamientos
            return c == OrgColor.Multicolor;
        return c == OrgColor.Multicolor || Color == OrgColor.Multicolor || Color == c;
    }

    // ====== Operaciones ======
    public bool TryDestroyVaccineWithEvolved()
    {
        if (IsBionic || IsMutant) return false;
        if (!IsHealthy) return false;
        if (Shield == OrganShield.Vaccinated1)
        {
            Shield = OrganShield.None;
            return true;
        }
        return false;
    }

    public void AttachVirus(Card virusCard, bool evolved)
    {
        VirusCount = 1;
        EvolvedInfection = evolved;
        AttachedVirusCard = virusCard;
    }

    public Card? DetachVirus()
    {
        var v = AttachedVirusCard;
        AttachedVirusCard = null;
        VirusCount = 0;
        EvolvedInfection = false;
        return v;
    }

    public Card? PopAttachedVirusForExtirpate()
    {
        var v = AttachedVirusCard;
        AttachedVirusCard = null;
        VirusCount = 0;
        EvolvedInfection = false;
        return v;
    }

    public string ApplyBasicMedicine(out bool cured)
    {
        cured = false;

        if (IsBionic) return "ℹ️ El órgano biónico no admite medicinas.";
        if (IsMutant && false) { } // sin efecto especial: la básica solo actúa si coincide color; para mutante solo multicolor

        if (VirusCount > 0)
        {
            if (EvolvedInfection)
                return "⛔ La medicina básica NO cura un virus evolucionado.";
            DetachVirus();
            cured = true;
            return "💊 La medicina básica cura la infección (virus básico).";
        }

        if (Shield == OrganShield.None)
        {
            Shield = OrganShield.Vaccinated1;
            return "💉 1ª vacuna aplicada (Vacunado).";
        }
        if (Shield == OrganShield.Vaccinated1)
        {
            Shield = OrganShield.Immune;
            return "🛡️ 2ª vacuna → órgano INMUNE.";
        }
        return "ℹ️ El órgano ya era inmune. Sin efecto adicional.";
    }

    public bool CanImmunizeWithExperimental() => IsHealthy && Shield == OrganShield.Vaccinated1;
    public bool CanSuperImmunize()            => IsHealthy && Shield == OrganShield.None;

    public void SetImmuneDirect()
    {
        Shield = OrganShield.Immune;
        VirusCount = 0;
        EvolvedInfection = false;
        AttachedVirusCard = null;
    }

    public void ClearAll()
    {
        VirusCount = 0;
        EvolvedInfection = false;
        Shield = OrganShield.None;
        AttachedVirusCard = null;
    }

    public void SetOneVirus(VirusKind kind, Card? virusCard)
    {
        AttachVirus(virusCard ?? Card.Virus(OrgColor.Multicolor), kind == VirusKind.Evolved);
        if (Shield == OrganShield.Vaccinated1) Shield = OrganShield.None;
    }

    public void RemoveOneVirusIfAny()
    {
        if (VirusCount > 0)
        {
            VirusCount = 0;
            EvolvedInfection = false;
            AttachedVirusCard = null;
        }
    }

    public void DestroyVaccineIfAny()
    {
        if (Shield == OrganShield.Vaccinated1) Shield = OrganShield.None;
    }
}
