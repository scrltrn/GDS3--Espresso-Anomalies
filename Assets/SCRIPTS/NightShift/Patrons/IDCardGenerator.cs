using NightShift.Brewing;
using NightShift.Core;
using UnityEngine;

namespace NightShift.Patrons
{
    /// <summary>
    /// Generates human and mimic patron encounters against the Crossroads Shift Rules (Current Date: 12/2026).
    /// </summary>
    public static class IDCardGenerator
    {
        public const int CurrentShiftYear = 2026;
        public const int CurrentShiftMonth = 12;
        public const string OfficialSealText = "CROSSROADS OFFICIAL";

        private static readonly PatronArchetype[] Archetypes =
        {
            new PatronArchetype
            {
                FullName = "Elena Vance",
                Surname = "Vance",
                BirthYear = 1994,
                ValidDistrict = "East Harbor",
                OutfitLabel = "Sage Coat",
                ExpectedAccessory = PatronAccessory.Glasses,
                SkinColor = CafePalette.SkinWarmLight,
                OutfitPrimary = CafePalette.OutfitSage,
                OutfitSecondary = CafePalette.CeramicCream,
                HairColor = CafePalette.HairEspresso
            },
            new PatronArchetype
            {
                FullName = "Marcus Thorne",
                Surname = "Thorne",
                BirthYear = 1983,
                ValidDistrict = "Old Spire",
                OutfitLabel = "Slate Trench",
                ExpectedAccessory = PatronAccessory.AmberScarf,
                SkinColor = CafePalette.SkinDeepWarm,
                OutfitPrimary = CafePalette.OutfitTrench,
                OutfitSecondary = CafePalette.AccentAmber,
                HairColor = CafePalette.HairEspresso
            },
            new PatronArchetype
            {
                FullName = "Sora Takahashi",
                Surname = "Takahashi",
                BirthYear = 2003,
                ValidDistrict = "Neon Ward",
                OutfitLabel = "Rust Hoodie",
                ExpectedAccessory = PatronAccessory.CobaltBeanie,
                SkinColor = CafePalette.SkinPale,
                OutfitPrimary = CafePalette.OutfitTerracotta,
                OutfitSecondary = CafePalette.CobaltAccent,
                HairColor = CafePalette.HairAuburn
            },
            new PatronArchetype
            {
                FullName = "Arthur Pendelton",
                Surname = "Pendelton",
                BirthYear = 1966,
                ValidDistrict = "Archive Hill",
                OutfitLabel = "Tweed Vest",
                ExpectedAccessory = PatronAccessory.GlassesAndScarf,
                SkinColor = CafePalette.SkinOlive,
                OutfitPrimary = CafePalette.OutfitTweed,
                OutfitSecondary = CafePalette.CeramicCream,
                HairColor = CafePalette.HairSilver
            }
        };

        private static readonly string[] ForgedSeals =
        {
            "CROSSROADS BURAEU",
            "OUTER RIFT PERMIT",
            "HUMAN VERIFIED",
            "CROSSROAD OFFICAL"
        };

        private static readonly string[] FakeDistricts =
        {
            "Hollow Null",
            "Sector -0",
            "Unmapped Rift"
        };

        public static string AccessoryToLabel(PatronAccessory acc)
        {
            switch (acc)
            {
                case PatronAccessory.Glasses: return "Round Glasses";
                case PatronAccessory.AmberScarf: return "Amber Scarf";
                case PatronAccessory.CobaltBeanie: return "Cobalt Beanie";
                case PatronAccessory.GlassesAndScarf: return "Glasses + Scarf";
                default: return "No Accessory";
            }
        }

        public static ActivePatronEncounter GenerateEncounter(DialoguePoolSO dialoguePool, float mimicProbability, int lastArchetypeIndex, out int chosenArchetypeIndex)
        {
            chosenArchetypeIndex = Random.Range(0, Archetypes.Length);
            if (Archetypes.Length > 1 && chosenArchetypeIndex == lastArchetypeIndex)
            {
                chosenArchetypeIndex = (chosenArchetypeIndex + 1 + Random.Range(0, Archetypes.Length - 1)) % Archetypes.Length;
            }

            PatronArchetype arch = Archetypes[chosenArchetypeIndex];
            bool isMimic = Random.value < mimicProbability;
            DrinkType drink = (DrinkType)Random.Range(1, 4);

            int digits = Random.Range(1000, 9999);
            char surnameInitial = char.ToUpperInvariant(arch.Surname[0]);
            int validAge = CurrentShiftYear - arch.BirthYear;
            int expMonth = Random.Range(1, 13);
            int expYear = Random.Range(2027, 2031);

            var card = new GeneratedIdCard
            {
                FullName = arch.FullName,
                IdNumber = $"CR-{digits}-{surnameInitial}",
                BirthYear = arch.BirthYear,
                ListedAge = validAge,
                ExpiryText = $"{expMonth:00}/{expYear}",
                District = arch.ValidDistrict,
                SealText = OfficialSealText,
                ListedFeature = $"{AccessoryToLabel(arch.ExpectedAccessory)} / {arch.OutfitLabel}",
                PortraitTone = arch.SkinColor,
                OutfitTone = arch.OutfitPrimary
            };

            PatronAccessory actual3DAcc = arch.ExpectedAccessory;
            AnomalyType anomaly = AnomalyType.None;
            string explanation = "Valid Human Transit ID";

            if (isMimic)
            {
                anomaly = (AnomalyType)Random.Range(1, 6);
                switch (anomaly)
                {
                    case AnomalyType.ExpiredOrInvalidDate:
                        if (Random.value < 0.65f)
                        {
                            int oldYear = Random.Range(2022, 2026);
                            int m = Random.Range(1, 12);
                            card.ExpiryText = $"{m:00}/{oldYear}";
                            explanation = $"Expired ID ({card.ExpiryText} is before 12/2026)";
                        }
                        else
                        {
                            int impossibleM = Random.Range(13, 20);
                            card.ExpiryText = $"{impossibleM:00}/2028";
                            explanation = $"Impossible expiry month ({card.ExpiryText})";
                        }
                        break;

                    case AnomalyType.CorruptedIdFormat:
                        int mode = Random.Range(0, 3);
                        if (mode == 0)
                        {
                            card.IdNumber = $"MK-{digits}-{surnameInitial}";
                            explanation = $"Invalid prefix in ID ({card.IdNumber}, expected CR-)";
                        }
                        else if (mode == 1)
                        {
                            char wrongLetter = surnameInitial == 'X' ? 'Z' : 'X';
                            card.IdNumber = $"CR-{digits}-{wrongLetter}";
                            explanation = $"Checksum letter '{wrongLetter}' doesn't match surname '{arch.Surname}'";
                        }
                        else
                        {
                            card.IdNumber = $"CR-{Random.Range(10, 99)}A9-{surnameInitial}";
                            explanation = $"Corrupted non-digit serial ({card.IdNumber})";
                        }
                        break;

                    case AnomalyType.ForgedOfficialSeal:
                        card.SealText = ForgedSeals[Random.Range(0, ForgedSeals.Length)];
                        explanation = $"Forged seal ('{card.SealText}')";
                        break;

                    case AnomalyType.AgeOrDistrictContradiction:
                        if (Random.value < 0.55f)
                        {
                            int badAge = validAge + (Random.value < 0.5f ? 17 : -14);
                            card.ListedAge = Mathf.Max(16, badAge);
                            explanation = $"DOB {card.BirthYear} contradicts listed Age {card.ListedAge} in 2026";
                        }
                        else
                        {
                            card.District = FakeDistricts[Random.Range(0, FakeDistricts.Length)];
                            explanation = $"Non-existent district ('{card.District}')";
                        }
                        break;

                    case AnomalyType.AppearanceMismatch:
                        // Card states expected accessory, but the 3D mimic standing at the counter lacks or swaps it
                        actual3DAcc = arch.ExpectedAccessory == PatronAccessory.None
                            ? PatronAccessory.CobaltBeanie
                            : PatronAccessory.None;
                        explanation = $"3D Patron lacks listed '{AccessoryToLabel(arch.ExpectedAccessory)}' on ID";
                        break;
                }
            }

            string greeting = dialoguePool != null
                ? dialoguePool.GetOrderLine(drink)
                : $"One {BrewedCup.GetDisplayName(drink)}, please.";

            return new ActivePatronEncounter
            {
                Archetype = arch,
                IsMimic = isMimic,
                Anomaly = anomaly,
                AnomalyExplanation = explanation,
                OrderedDrink = drink,
                IdCard = card,
                Actual3DAccessory = actual3DAcc,
                GreetingLine = greeting
            };
        }
    }
}
