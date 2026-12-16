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

    public enum AnomalyType
    {
        None = 0,
        ExpiredOrInvalidDate = 1,
        CorruptedIdFormat = 2,
        ForgedOfficialSeal = 3,
        AgeOrDistrictContradiction = 4,
        AppearanceMismatch = 5,
        DuplicateVisitor = 6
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
        public PatronArchetype Archetype;
        public bool IsMimic;
        public AnomalyType Anomaly;
        public string AnomalyExplanation;
        public DrinkType OrderedDrink;
        public GeneratedIdCard IdCard;
        public PatronAccessory Actual3DAccessory;
        public string GreetingLine;
    }
}
