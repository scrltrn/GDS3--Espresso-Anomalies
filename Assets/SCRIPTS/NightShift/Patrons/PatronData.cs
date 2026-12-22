// AI-assisted: written with Claude Code / Gemini and reviewed, tested and edited by Team Triple T. See Docs/AI_PROMPT_LOG.md
using NightShift.Brewing;
using UnityEngine;

namespace NightShift.Patrons
{
    public enum PatronHairStyle
    {
        ShortCrop = 0,
        BobCut = 1,
        TopBun = 2,
        CurlyCrown = 3,
        SidePart = 4,
        Bald = 5
    }

    public enum PatronAccessory
    {
        None = 0,
        Glasses = 1,
        AmberScarf = 2,
        CobaltBeanie = 3,
        GlassesAndScarf = 4,
        FlatCap = 5,
        Headphones = 6,
        GoldEarrings = 7
    }

    /// <summary>
    /// Every anomaly is something the player can SEE on screen: no memorised district lists, no age arithmetic.
    /// </summary>
    public enum AnomalyType
    {
        None = 0,
        ExpiredOrInvalidDate = 1,   // EXP is before 12/2026
        CorruptedIdFormat = 2,      // ID number does not start with "CR-"
        ForgedOfficialSeal = 3,     // seal text is misspelled / wrong
        PhotoMismatch = 4,          // the ID photo shows a different hair / skin than the patron at the counter
        AppearanceMismatch = 5,     // listed accessory is missing on the 3D patron
        DuplicateVisitor = 6,
        /// <summary>ID is perfectly clean; the only tell is the body itself (see <see cref="PhysicalTell"/>).</summary>
        PhysicalDeformity = 7
    }

    /// <summary>
    /// A visible flaw in how a Mimic holds its human shape. Only Mimics ever carry one.
    /// </summary>
    public enum PhysicalTell
    {
        None = 0,
        MissingEye = 1,      // one eye socket is simply empty
        ThirdEye = 2,        // an extra eye sits in the forehead
        Towering = 3,        // stretched ~40% taller than any human
        Shrunken = 4,        // ~70% of normal size, child-like but adult proportions
        AshenSkin = 5,       // grey-green, bloodless skin
        BackwardsFace = 6,   // face (eyes, hair, accessories) sits on the back of the head
        WideEyes = 7,        // huge eyes that never blink
        TiltedHead = 8       // head locked at an unnatural sideways angle
    }

    [System.Serializable]
    public class PatronArchetype
    {
        public string FullName;
        public string Surname;
        public int BirthYear;
        public string ValidDistrict;
        public string OutfitLabel;
        public PatronHairStyle HairStyle;
        public PatronAccessory ExpectedAccessory;
        public Color SkinColor;
        public Color OutfitPrimary;
        public Color OutfitSecondary;
        public Color HairColor;

        public PatronArchetype Clone() => (PatronArchetype)MemberwiseClone();
    }

    [System.Serializable]
    public class GeneratedIdCard
    {
        public string FullName;
        public string IdNumber;
        public int BirthYear;
        public int ListedAge;
        public string ExpiryText;
        public string District;
        public string SealText;
        public string ListedFeature;
        public Color PortraitTone;
        public Color OutfitTone;
    }

    [System.Serializable]
    public class ActivePatronEncounter
    {
        /// <summary>Who the ID card claims this is. The ID photo is rendered from this look.</summary>
        public PatronArchetype Archetype;
        /// <summary>How the patron at the counter actually looks. Same as Archetype unless the Mimic's photo lies.</summary>
        public PatronArchetype ActualAppearance;
        public bool IsMimic;
        public AnomalyType Anomaly;
        public string AnomalyExplanation;
        public DrinkType OrderedDrink;
        public GeneratedIdCard IdCard;
        public PatronAccessory Actual3DAccessory;
        public PhysicalTell PhysicalTell;
        public string GreetingLine;
    }
}
