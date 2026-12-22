using System.Collections.Generic;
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
                HairStyle = PatronHairStyle.BobCut,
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
                HairStyle = PatronHairStyle.ShortCrop,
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
                HairStyle = PatronHairStyle.SidePart,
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
                HairStyle = PatronHairStyle.Bald,
                ExpectedAccessory = PatronAccessory.GlassesAndScarf,
                SkinColor = CafePalette.SkinOlive,
                OutfitPrimary = CafePalette.OutfitTweed,
                OutfitSecondary = CafePalette.CeramicCream,
                HairColor = CafePalette.HairSilver
            },
            new PatronArchetype
            {
                FullName = "Nadia Koval",
                Surname = "Koval",
                BirthYear = 1991,
                ValidDistrict = "Clockwork Row",
                OutfitLabel = "Crimson Jacket",
                HairStyle = PatronHairStyle.TopBun,
                ExpectedAccessory = PatronAccessory.GoldEarrings,
                SkinColor = CafePalette.SkinPale,
                OutfitPrimary = CafePalette.MachineCrimson,
                OutfitSecondary = CafePalette.MachineBrass,
                HairColor = CafePalette.HairEspresso
            },
            new PatronArchetype
            {
                FullName = "Julian Mercer",
                Surname = "Mercer",
                BirthYear = 1988,
                ValidDistrict = "West Canal",
                OutfitLabel = "Brass Pea Coat",
                HairStyle = PatronHairStyle.SidePart,
                ExpectedAccessory = PatronAccessory.FlatCap,
                SkinColor = CafePalette.SkinWarmLight,
                OutfitPrimary = CafePalette.CounterMahogany,
                OutfitSecondary = CafePalette.AccentAmber,
                HairColor = CafePalette.HairAuburn
            },
            new PatronArchetype
            {
                FullName = "Zara Okafor",
                Surname = "Okafor",
                BirthYear = 1999,
                ValidDistrict = "Signal Park",
                OutfitLabel = "Cobalt Parka",
                HairStyle = PatronHairStyle.CurlyCrown,
                ExpectedAccessory = PatronAccessory.Headphones,
                SkinColor = CafePalette.SkinDeepWarm,
                OutfitPrimary = CafePalette.CobaltAccent,
                OutfitSecondary = CafePalette.CeramicCream,
                HairColor = CafePalette.HairEspresso
            },
            new PatronArchetype
            {
                FullName = "Viktor Lindqvist",
                Surname = "Lindqvist",
                BirthYear = 1974,
                ValidDistrict = "North Station",
                OutfitLabel = "Charcoal Suit",
                HairStyle = PatronHairStyle.ShortCrop,
                ExpectedAccessory = PatronAccessory.Glasses,
                SkinColor = CafePalette.SkinOlive,
                OutfitPrimary = CafePalette.MachineDarkMetal,
                OutfitSecondary = CafePalette.MachineSteel,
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

        /// <summary>Chance that a Mimic with an ID anomaly ALSO shows a bodily flaw (an extra hint, not required).</summary>
        public const float BonusPhysicalTellChance = 0.40f;

        public static string PhysicalTellToLabel(PhysicalTell tell)
        {
            switch (tell)
            {
                case PhysicalTell.MissingEye:    return "one eye socket is empty";
                case PhysicalTell.ThirdEye:      return "a third eye in the forehead";
                case PhysicalTell.Towering:      return "far too tall for a human";
                case PhysicalTell.Shrunken:      return "shrunken to child height";
                case PhysicalTell.AshenSkin:     return "grey, bloodless skin";
                case PhysicalTell.BackwardsFace: return "face sits on the back of the head";
                case PhysicalTell.WideEyes:      return "huge eyes that never blink";
                case PhysicalTell.TiltedHead:    return "head locked at an unnatural angle";
                default: return "no bodily flaw";
            }
        }

        private static PhysicalTell RollPhysicalTell()
        {
            int count = System.Enum.GetValues(typeof(PhysicalTell)).Length;
            return (PhysicalTell)Random.Range(1, count);
        }

        public static string AccessoryToLabel(PatronAccessory acc)
        {
            switch (acc)
            {
                case PatronAccessory.Glasses: return "Round Glasses";
                case PatronAccessory.AmberScarf: return "Amber Scarf";
                case PatronAccessory.CobaltBeanie: return "Cobalt Beanie";
                case PatronAccessory.GlassesAndScarf: return "Glasses + Scarf";
                case PatronAccessory.FlatCap: return "Flat Cap";
                case PatronAccessory.Headphones: return "Studio Headphones";
                case PatronAccessory.GoldEarrings: return "Gold Earrings";
                default: return "No Accessory";
            }
        }

        public static ActivePatronEncounter GenerateEncounter(
            DialoguePoolSO dialoguePool,
            float mimicProbability,
            int lastArchetypeIndex,
            ICollection<string> visitedHumanNames,
            out int chosenArchetypeIndex)
        {
            chosenArchetypeIndex = Random.Range(0, Archetypes.Length);
            if (Archetypes.Length > 1 && chosenArchetypeIndex == lastArchetypeIndex)
            {
                chosenArchetypeIndex = (chosenArchetypeIndex + 1 + Random.Range(0, Archetypes.Length - 1)) % Archetypes.Length;
            }

            PatronArchetype arch = Archetypes[chosenArchetypeIndex];
            bool alreadyVisited = visitedHumanNames != null && visitedHumanNames.Contains(arch.FullName);

            // If this human already visited tonight, a 2nd appearance is ALWAYS a Mimic!
            bool isMimic = alreadyVisited || (Random.value < mimicProbability);

            // If rolled human, prefer an unseen archetype if any remain
            if (!isMimic && visitedHumanNames != null)
            {
                for (int k = 0; k < Archetypes.Length; k++)
                {
                    if (!visitedHumanNames.Contains(Archetypes[k].FullName))
                    {
                        break;
                    }
                }
            }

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
            PhysicalTell physicalTell = PhysicalTell.None;
            AnomalyType anomaly = AnomalyType.None;
            string explanation = "Valid Human Transit ID";

            if (isMimic)
            {
                if (alreadyVisited)
                {
                    anomaly = AnomalyType.DuplicateVisitor;
                    explanation = $"REPEAT VISITOR! {arch.FullName} already visited tonight (Humans only visit once!)";
                }
                else
                {
                    // 1..5 = ID anomalies, 7 = clean ID but a visibly wrong body
                    anomaly = (AnomalyType)Random.Range(1, 7);
                    if (anomaly == AnomalyType.DuplicateVisitor) anomaly = AnomalyType.PhysicalDeformity;
                }
                switch (anomaly)
                {
                    case AnomalyType.PhysicalDeformity:
                        physicalTell = RollPhysicalTell();
                        explanation = $"ID is clean, but the body is wrong: {PhysicalTellToLabel(physicalTell)}";
                        break;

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

                // Sometimes (not always) a Mimic with an ID anomaly also fails to hold a human shape.
                if (physicalTell == PhysicalTell.None && Random.value < BonusPhysicalTellChance)
                {
                    physicalTell = RollPhysicalTell();
                    explanation += $" + body tell: {PhysicalTellToLabel(physicalTell)}";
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
                PhysicalTell = physicalTell,
                GreetingLine = greeting
            };
        }

        public static ActivePatronEncounter GenerateTutorialEncounter(DialoguePoolSO dialoguePool, bool isMimic)
        {
            PatronArchetype arch = isMimic ? Archetypes[1] : Archetypes[0]; // Marcus Thorne (Mimic) or Elena Vance (Human)
            DrinkType drink = isMimic ? DrinkType.Cappuccino : DrinkType.Espresso;
            int validAge = CurrentShiftYear - arch.BirthYear;

            var card = new GeneratedIdCard
            {
                FullName = arch.FullName,
                IdNumber = isMimic ? "CR-4410-T" : "CR-4821-V",
                BirthYear = arch.BirthYear,
                ListedAge = validAge,
                ExpiryText = isMimic ? "04/2023" : "08/2029",
                District = arch.ValidDistrict,
                SealText = isMimic ? "CROSSROADS BURAEU" : OfficialSealText,
                ListedFeature = $"{AccessoryToLabel(arch.ExpectedAccessory)} / {arch.OutfitLabel}",
                PortraitTone = arch.SkinColor,
                OutfitTone = arch.OutfitPrimary
            };

            string greeting = isMimic
                ? "I need a Cappuccino. Quickly. Don't look too closely at the card."
                : "Evening! One Espresso, please. Here's my Crossroads ID on the clipboard.";

            return new ActivePatronEncounter
            {
                Archetype = arch,
                IsMimic = isMimic,
                Anomaly = isMimic ? AnomalyType.ExpiredOrInvalidDate : AnomalyType.None,
                AnomalyExplanation = isMimic ? "Expired ID (04/2023) & Forged Seal ('CROSSROADS BURAEU')" : "Valid Human Transit ID",
                OrderedDrink = drink,
                IdCard = card,
                Actual3DAccessory = arch.ExpectedAccessory,
                PhysicalTell = PhysicalTell.None,
                GreetingLine = greeting
            };
        }
    }
}
