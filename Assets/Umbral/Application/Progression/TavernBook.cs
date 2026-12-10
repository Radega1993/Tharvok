using System.Collections.Generic;
using Umbral.Application.Content;
using Umbral.Domain.Combat;
using Umbral.Domain.Content;
using Umbral.Domain.Progression;

namespace Umbral.Application.Progression
{
    public sealed class RecruitedHero
    {
        public string Id;
        public string Name = string.Empty;
        public string RaceId;
        public int Level = 1;
        public int PhysicalBase;
        public int PhysicalGrowth;
        public int MagicBase;
        public int MagicGrowth;
        public string ClassId = string.Empty;
        public string SpecializationId = string.Empty;
        public string ItemId = string.Empty;
        public string WeaponId = string.Empty;
        public string ArmorId = string.Empty;
        public string AccessoryId = string.Empty;
        public double CooldownSeconds = 1.1d;
        public double RangeTiles = 3d;
    }

    public sealed class OwnedItem
    {
        public string Id;
        public string OfferId;
    }

    public struct GearShift
    {
        public int Physical;
        public int Magic;
        public double Range;
        public double Cooldown;
    }

    public static class TavernBook
    {
        public static int PhysicalOf(ProfileState profile, RecruitedHero hero)
        {
            if (hero == null)
                return 0;
            return TavernRules.Power(hero.PhysicalBase, hero.PhysicalGrowth, hero.Level) + Bonus(profile, hero, true);
        }

        public static int MagicOf(ProfileState profile, RecruitedHero hero)
        {
            if (hero == null)
                return 0;
            return TavernRules.Power(hero.MagicBase, hero.MagicGrowth, hero.Level) + Bonus(profile, hero, false);
        }

        public static int PhysicalAt(ProfileState profile, RecruitedHero hero, int level)
        {
            if (hero == null)
                return 0;
            return TavernRules.Power(hero.PhysicalBase, hero.PhysicalGrowth, Milestone(level)) + Bonus(profile, hero, true);
        }

        public static int MagicAt(ProfileState profile, RecruitedHero hero, int level)
        {
            if (hero == null)
                return 0;
            return TavernRules.Power(hero.MagicBase, hero.MagicGrowth, Milestone(level)) + Bonus(profile, hero, false);
        }

        public static GearShift Shift(ProfileState profile, RecruitedHero hero, string offerId)
        {
            var shift = new GearShift();
            if (hero == null || string.IsNullOrEmpty(offerId))
                return shift;
            string slot = SlotOf(offerId);
            string wornId = slot == "armor" ? hero.ArmorId : slot == "accessory" ? hero.AccessoryId : hero.WeaponId;
            OwnedItem worn = FindItem(profile, wornId);
            ReadOffer(offerId, out int physical, out int magic, out double range, out double cooldown);
            ReadOffer(worn == null ? string.Empty : worn.OfferId, out int wornPhysical, out int wornMagic, out double wornRange, out double wornCooldown);
            shift.Physical = physical - wornPhysical;
            shift.Magic = magic - wornMagic;
            shift.Range = range - wornRange;
            shift.Cooldown = cooldown - wornCooldown;
            return shift;
        }

        static int Milestone(int level)
        {
            if (level < 1)
                return 1;
            if (level > V1Math.LevelCap)
                return V1Math.LevelCap;
            return level;
        }

        static void ReadOffer(string offerId, out int physical, out int magic, out double range, out double cooldown)
        {
            physical = 0;
            magic = 0;
            range = 0d;
            cooldown = 0d;
            if (string.IsNullOrEmpty(offerId))
                return;
            if (V1Content.IsLoaded)
            {
                ItemCard card = V1Content.FindItem(offerId);
                if (card != null)
                {
                    physical = card.Physical;
                    magic = card.Magic;
                    range = card.Range;
                    cooldown = card.CooldownReduction;
                    return;
                }
            }

            ItemOffer offer = TavernRules.FindItem(offerId);
            physical = offer.Physical;
            magic = offer.Magic;
        }

        public static bool HasAttacker(ProfileState profile)
        {
            if (profile == null || profile.Heroes == null)
                return false;
            for (int i = 0; i < profile.Heroes.Count; i++)
            {
                if (CanAttack(profile, profile.Heroes[i]))
                    return true;
            }

            return false;
        }

        public static bool CanAttack(ProfileState profile, RecruitedHero hero)
        {
            if (hero == null)
                return false;
            string classId = string.IsNullOrEmpty(hero.SpecializationId) ? hero.ClassId : hero.SpecializationId;
            return AttackStyle.Resolve(hero.RaceId, classId, WeaponSubtype(profile, hero)) != AttackStyle.Aura;
        }

        public static double EstimatedDps(ProfileState profile, RecruitedHero hero)
        {
            if (!CanAttack(profile, hero))
                return 0d;
            UnitSpec spec = BattleSpec(profile, hero);
            double interval = spec.IntervalSeconds <= 0d ? 0.35d : spec.IntervalSeconds;
            return (spec.Damage + spec.MagicDamage) / interval;
        }

        public static string EffectKey(ClassNumbers numbers)
        {
            AbilityNumbers ability = numbers.Ability;
            if (!numbers.Attacks && ability.PulseHaste > 0d)
                return "haste";
            if (!numbers.Attacks && ability.PulseSlow > 0d)
                return "pulse";
            if (!numbers.Attacks)
                return "aura";
            if (ability.ExecuteBelow > 0d)
                return "execute";
            if (ability.Crit > 1d)
                return "critical";
            if (ability.OnKill > 0d)
                return "onkill";
            if (ability.FollowUpAttacks > 0)
                return "multihit";
            if (ability.SplashIfAir || numbers.PrioritizeAir)
                return "air";
            if (ability.RootSeconds > 0d)
                return "roots";
            if (ability.Dot > 0d)
                return "poison";
            if (ability.Slow > 0d && ability.Splash > 0d)
                return "frost";
            if (ability.Slow > 0d)
                return "slow";
            if (ability.Vulnerable > 0d)
                return "vulnerability";
            if (ability.Shred > 0d)
                return "penetration";
            if (ability.Splash > 0d)
                return "splash";
            if (numbers.Attack == "shadow")
                return "shadow";
            if (numbers.Attack == "burn")
                return "fire";
            return "damage";
        }

        public static bool TryGiftGoblin(ProfileState profile)
        {
            if (profile == null || profile.GoblinGift)
                return false;
            Ensure(profile);
            profile.GoblinGift = true;
            TavernRules.Pace("goblin", out double cooldown, out double range);
            profile.Heroes.Add(new RecruitedHero
            {
                Id = "h" + profile.Heroes.Count.ToString(),
                RaceId = "goblin",
                Level = 10,
                PhysicalBase = 8,
                PhysicalGrowth = 1,
                MagicBase = 13,
                MagicGrowth = 3,
                CooldownSeconds = cooldown,
                RangeTiles = range
            });
            CompanyRoster.Offer(profile, profile.Heroes[profile.Heroes.Count - 1].Id);
            HiddenTravelers.NoteGoblin(profile);
            return true;
        }

        public static void GrantRecruitGold(ProfileState profile)
        {
            if (profile == null)
                return;
            Ensure(profile);
            int cost = TavernRules.CharacterCost(profile.PurchaseCount);
            if (profile.Purse < cost)
                profile.Purse = cost;
        }

        public static bool TryRecruitHero(ProfileState profile)
        {
            if (profile == null)
                return false;
            Ensure(profile);
            int cost = TavernRules.CharacterCost(profile.PurchaseCount);
            if (profile.Purse < cost)
                return false;
            uint state = Opening(profile);
            HeroRoll roll = TavernRules.RollHero(ref state);
            profile.TavernSeed = (int)(state & 0x7fffffffu);
            if (profile.TavernSeed < 1)
                profile.TavernSeed = 1;
            profile.Purse -= cost;
            profile.PurchaseCount++;
            TavernRules.Pace(roll.RaceId, out double cooldown, out double range);
            profile.Heroes.Add(new RecruitedHero
            {
                Id = "h" + profile.Heroes.Count.ToString(),
                RaceId = roll.RaceId,
                Level = 1,
                PhysicalBase = roll.PhysicalBase,
                PhysicalGrowth = roll.PhysicalGrowth,
                MagicBase = roll.MagicBase,
                MagicGrowth = roll.MagicGrowth,
                CooldownSeconds = cooldown,
                RangeTiles = range
            });
            CompanyRoster.Offer(profile, profile.Heroes[profile.Heroes.Count - 1].Id);
            return true;
        }

        public static bool TryRecruitDirected(ProfileState profile, string raceId)
        {
            if (profile == null || profile.Stars < V11Rules.DirectedStars || !TavernRules.IsRace(raceId))
                return false;
            Ensure(profile);
            int cost = V1Math.DirectedRecruitCost(TavernRules.CharacterCost(profile.PurchaseCount));
            if (profile.Purse < cost)
                return false;
            uint state = Opening(profile);
            TavernRules.Next(ref state);
            HeroRoll roll = TavernRules.RollForRace(ref state, raceId);
            profile.TavernSeed = (int)(state & 0x7fffffffu);
            if (profile.TavernSeed < 1)
                profile.TavernSeed = 1;
            profile.Purse -= cost;
            profile.PurchaseCount++;
            TavernRules.Pace(roll.RaceId, out double cooldown, out double range);
            profile.Heroes.Add(new RecruitedHero
            {
                Id = "h" + profile.Heroes.Count.ToString(),
                RaceId = roll.RaceId,
                Level = 1,
                PhysicalBase = roll.PhysicalBase,
                PhysicalGrowth = roll.PhysicalGrowth,
                MagicBase = roll.MagicBase,
                MagicGrowth = roll.MagicGrowth,
                CooldownSeconds = cooldown,
                RangeTiles = range
            });
            CompanyRoster.Offer(profile, profile.Heroes[profile.Heroes.Count - 1].Id);
            return true;
        }

        public static int TryTrainBatch(ProfileState profile, string heroId, int steps)
        {
            if (steps < 1)
                return 0;
            int done = 0;
            for (int i = 0; i < steps; i++)
            {
                RecruitedHero hero = FindHero(profile, heroId);
                if (hero == null || hero.Level >= V1Math.LevelCap)
                    break;
                if (hero.Level == V1Math.ClassLevel - 1 || hero.Level == V1Math.SpecializationLevel - 1)
                    break;
                if (profile.Purse < V1Math.TrainingCost(hero.Level))
                    break;
                if (!TryTrain(profile, heroId, string.Empty))
                    break;
                done++;
            }

            return done;
        }

        public static bool TrySavePreset(ProfileState profile, string name)
        {
            if (profile == null)
                return false;
            Ensure(profile);
            if (profile.Presets.Count >= V11Rules.MaxPresets || profile.Heroes.Count == 0)
                return false;
            int count = profile.Heroes.Count > V11Rules.MaxCompany ? V11Rules.MaxCompany : profile.Heroes.Count;
            var ids = new string[count];
            for (int i = 0; i < count; i++)
                ids[i] = profile.Heroes[i].Id;
            if (!Unique(ids))
                return false;
            string label = string.IsNullOrEmpty(name) ? "Plantilla " + (profile.Presets.Count + 1).ToString() : name.Replace('\t', ' ');
            profile.Presets.Add(label + "\t" + string.Join(",", ids));
            return true;
        }

        public static bool TryRecruitItem(ProfileState profile, string offerId)
        {
            if (profile == null)
                return false;
            string modelId = ResolveOffer(offerId, out int price);
            if (string.IsNullOrEmpty(modelId) || profile.Purse < price)
                return false;
            if (!V11Rules.CanBuy(modelId, profile.Stars, OwnedModels(profile), Granted(profile)))
                return false;
            if (OwnsModel(profile, modelId))
                return false;
            Ensure(profile);
            profile.Purse -= price;
            profile.Items.Add(new OwnedItem
            {
                Id = "i" + profile.Items.Count.ToString(),
                OfferId = modelId
            });
            return true;
        }

        public static bool TryRename(ProfileState profile, string heroId, string name)
        {
            RecruitedHero hero = FindHero(profile, heroId);
            if (hero == null)
                return false;
            if (string.IsNullOrEmpty(name))
                name = string.Empty;
            name = name.Trim().Replace('\n', ' ').Replace('\t', ' ');
            if (name.Length > 24)
                name = name.Substring(0, 24);
            hero.Name = name;
            return true;
        }

        public static RecruitedHero HolderOf(ProfileState profile, string itemId)
        {
            if (profile == null || profile.Heroes == null || string.IsNullOrEmpty(itemId))
                return null;
            for (int i = 0; i < profile.Heroes.Count; i++)
            {
                RecruitedHero hero = profile.Heroes[i];
                if (hero == null)
                    continue;
                if (hero.WeaponId == itemId || hero.ArmorId == itemId || hero.AccessoryId == itemId)
                    return hero;
            }

            return null;
        }

        public static bool TryEquip(ProfileState profile, string heroId, string itemId)
        {
            if (!CanTake(profile, heroId, itemId, false))
                return false;
            RecruitedHero hero = FindHero(profile, heroId);
            OwnedItem item = FindItem(profile, itemId);
            string slot = SlotOf(item.OfferId);
            if (HolderOf(profile, itemId) == hero && SlotOn(hero, itemId) == slot)
                return true;
            Assign(hero, slot, itemId);
            return true;
        }

        public static bool TryTransfer(ProfileState profile, string heroId, string itemId)
        {
            if (!CanTake(profile, heroId, itemId, true))
                return false;
            RecruitedHero hero = FindHero(profile, heroId);
            OwnedItem item = FindItem(profile, itemId);
            for (int i = 0; i < profile.Heroes.Count; i++)
                ClearSlot(profile.Heroes[i], itemId);
            Assign(hero, SlotOf(item.OfferId), itemId);
            return true;
        }

        public static int RepairGear(ProfileState profile)
        {
            if (profile == null || profile.Heroes == null)
                return 0;
            Ensure(profile);
            int fixes = 0;
            var seen = new Dictionary<string, string>();
            for (int i = 0; i < profile.Heroes.Count; i++)
            {
                RecruitedHero hero = profile.Heroes[i];
                if (hero == null)
                    continue;
                fixes += RepairSlot(profile, hero, "weapon", seen);
                fixes += RepairSlot(profile, hero, "armor", seen);
                fixes += RepairSlot(profile, hero, "accessory", seen);
            }

            return fixes;
        }

        static int RepairSlot(ProfileState profile, RecruitedHero hero, string slot, Dictionary<string, string> seen)
        {
            string itemId = slot == "armor" ? hero.ArmorId : slot == "accessory" ? hero.AccessoryId : hero.WeaponId;
            if (string.IsNullOrEmpty(itemId))
                return 0;
            OwnedItem item = FindItem(profile, itemId);
            bool wrong = item == null || SlotOf(item.OfferId) != slot || (seen.ContainsKey(itemId) && seen[itemId] != hero.Id);
            if (item != null && !seen.ContainsKey(itemId))
                seen[itemId] = hero.Id;
            if (!wrong)
                return 0;
            ClearSlot(hero, itemId);
            return 1;
        }

        static bool CanTake(ProfileState profile, string heroId, string itemId, bool transfer)
        {
            if (profile == null)
                return false;
            Ensure(profile);
            RecruitedHero hero = FindHero(profile, heroId);
            OwnedItem item = FindItem(profile, itemId);
            if (hero == null || item == null || string.IsNullOrEmpty(SlotOf(item.OfferId)))
                return false;
            RecruitedHero holder = HolderOf(profile, itemId);
            return holder == null || holder.Id == hero.Id || transfer;
        }

        static string SlotOn(RecruitedHero hero, string itemId)
        {
            if (hero.WeaponId == itemId)
                return "weapon";
            if (hero.ArmorId == itemId)
                return "armor";
            if (hero.AccessoryId == itemId)
                return "accessory";
            return string.Empty;
        }

        public static bool TryUnequipSlot(ProfileState profile, string heroId, string slot)
        {
            RecruitedHero hero = FindHero(profile, heroId);
            if (hero == null)
                return false;
            string itemId = slot == "armor" ? hero.ArmorId : slot == "accessory" ? hero.AccessoryId : hero.WeaponId;
            if (string.IsNullOrEmpty(itemId))
                return false;
            ClearSlot(hero, itemId);
            return true;
        }

        public static bool TryUnequip(ProfileState profile, string heroId)
        {
            RecruitedHero hero = FindHero(profile, heroId);
            if (hero == null)
                return false;
            ClearSlot(hero, hero.WeaponId);
            ClearSlot(hero, hero.ArmorId);
            ClearSlot(hero, hero.AccessoryId);
            hero.ItemId = string.Empty;
            hero.WeaponId = string.Empty;
            hero.ArmorId = string.Empty;
            hero.AccessoryId = string.Empty;
            return true;
        }

        public static bool TryChooseClass(ProfileState profile, string heroId, string classId)
        {
            RecruitedHero hero = FindHero(profile, heroId);
            if (hero == null || !TavernRules.IsClass(classId))
                return false;
            if (!TavernRules.CanChooseClass(hero.Level, hero.ClassId))
                return false;
            hero.ClassId = classId;
            return true;
        }

        public static bool TryTrain(ProfileState profile, string heroId, string choiceId)
        {
            RecruitedHero hero = FindHero(profile, heroId);
            if (hero == null || hero.Level >= V1Math.LevelCap)
                return false;
            int cost = V1Math.TrainingCost(hero.Level);
            if (profile.Purse < cost)
                return false;
            if (hero.Level == V1Math.ClassLevel - 1)
            {
                if (!IsRankOne(choiceId))
                    return false;
                profile.Purse -= cost;
                hero.Level = V1Math.ClassLevel;
                hero.ClassId = choiceId;
                return true;
            }

            if (hero.Level == V1Math.SpecializationLevel - 1)
            {
                if (!IsBranch(hero.ClassId, choiceId))
                    return false;
                profile.Purse -= cost;
                hero.Level = V1Math.SpecializationLevel;
                hero.SpecializationId = choiceId;
                return true;
            }

            profile.Purse -= cost;
            hero.Level++;
            return true;
        }

        public static int StepsBeforeChoice(int level, string classId, bool specialized)
        {
            if (level >= V1Math.LevelCap)
                return 0;
            if (level < V1Math.ClassLevel - 1)
                return V1Math.ClassLevel - 1 - level;
            if (level == V1Math.ClassLevel - 1)
                return 0;
            if (level < V1Math.SpecializationLevel - 1)
                return V1Math.SpecializationLevel - 1 - level;
            if (level == V1Math.SpecializationLevel - 1 && !string.IsNullOrEmpty(classId))
                return 0;
            if (specialized || level >= V1Math.SpecializationLevel)
                return V1Math.LevelCap - level;
            return 0;
        }

        public static int StepsBeforeChoice(ProfileState profile, string heroId)
        {
            RecruitedHero hero = FindHero(profile, heroId);
            if (hero == null)
                return 0;
            return StepsBeforeChoice(hero.Level, hero.ClassId, !string.IsNullOrEmpty(hero.SpecializationId));
        }

        public static int QuoteTraining(ProfileState profile, string heroId, int steps)
        {
            RecruitedHero hero = FindHero(profile, heroId);
            if (hero == null || steps < 1)
                return 0;
            int level = hero.Level;
            int purse = profile.Purse;
            int total = 0;
            for (int i = 0; i < steps && level < V1Math.LevelCap; i++)
            {
                if (StopsForChoice(hero, level))
                    break;
                int cost = V1Math.TrainingCost(level);
                if (purse < cost)
                    break;
                purse -= cost;
                total += cost;
                level++;
            }

            return total;
        }

        public static int TryTrainMany(ProfileState profile, string heroId, int steps)
        {
            int done = 0;
            for (int i = 0; i < steps; i++)
            {
                RecruitedHero hero = FindHero(profile, heroId);
                if (hero == null || StopsForChoice(hero, hero.Level) || hero.Level >= V1Math.LevelCap)
                    break;
                if (!TryTrain(profile, heroId, string.Empty))
                    break;
                done++;
            }

            return done;
        }

        public static int TryTrainUnitMany(ProfileState profile, string unitId, int steps)
        {
            int done = 0;
            for (int i = 0; i < steps; i++)
            {
                int level = LevelOf(profile, unitId);
                if (StopsForChoice(level, ClassIdOf(profile, unitId)) || level >= V1Math.LevelCap)
                    break;
                if (!TryTrainUnit(profile, unitId, string.Empty))
                    break;
                done++;
            }

            return done;
        }

        public static int QuoteUnitTraining(ProfileState profile, string unitId, int steps)
        {
            if (profile == null || steps < 1)
                return 0;
            int level = LevelOf(profile, unitId);
            string classId = ClassIdOf(profile, unitId);
            int purse = profile.Purse;
            int total = 0;
            for (int i = 0; i < steps && level < V1Math.LevelCap; i++)
            {
                if (StopsForChoice(level, classId))
                    break;
                int cost = V1Math.TrainingCost(level);
                if (purse < cost)
                    break;
                purse -= cost;
                total += cost;
                level++;
            }

            return total;
        }

        static bool StopsForChoice(int level, string classId)
        {
            if (level == V1Math.ClassLevel - 1)
                return true;
            return level == V1Math.SpecializationLevel - 1 && !string.IsNullOrEmpty(classId);
        }

        static bool StopsForChoice(RecruitedHero hero, int level)
        {
            return hero != null && StopsForChoice(level, hero.ClassId);
        }

        public static int LevelOf(ProfileState profile, string unitId)
        {
            UnitProgress unit = FindProgress(profile, unitId);
            if (unit == null || unit.Level < 1)
                return 1;
            return unit.Level > V1Math.LevelCap ? V1Math.LevelCap : unit.Level;
        }

        public static string ClassIdOf(ProfileState profile, string unitId)
        {
            UnitProgress unit = FindProgress(profile, unitId);
            return unit == null || unit.ClassId == null ? string.Empty : unit.ClassId;
        }

        public static string SpecializationIdOf(ProfileState profile, string unitId)
        {
            UnitProgress unit = FindProgress(profile, unitId);
            return unit == null || unit.SpecializationId == null ? string.Empty : unit.SpecializationId;
        }

        public static bool TryTrainUnit(ProfileState profile, string unitId, string choiceId)
        {
            if (profile == null || string.IsNullOrEmpty(unitId))
                return false;
            UnitProgress unit = FindOrCreateProgress(profile, unitId);
            int level = unit.Level < 1 ? 1 : unit.Level;
            if (level >= V1Math.LevelCap)
                return false;
            int cost = V1Math.TrainingCost(level);
            if (profile.Purse < cost)
                return false;
            if (level == V1Math.ClassLevel - 1)
            {
                if (!IsRankOne(choiceId))
                    return false;
                profile.Purse -= cost;
                unit.Level = V1Math.ClassLevel;
                unit.ClassId = choiceId;
                return true;
            }

            if (level == V1Math.SpecializationLevel - 1)
            {
                if (!IsBranch(unit.ClassId, choiceId))
                    return false;
                profile.Purse -= cost;
                unit.Level = V1Math.SpecializationLevel;
                unit.SpecializationId = choiceId;
                return true;
            }

            profile.Purse -= cost;
            unit.Level = level + 1;
            return true;
        }

        static UnitProgress FindProgress(ProfileState profile, string unitId)
        {
            if (profile == null || profile.Units == null || string.IsNullOrEmpty(unitId))
                return null;
            for (int i = 0; i < profile.Units.Count; i++)
            {
                if (profile.Units[i].Id == unitId)
                    return profile.Units[i];
            }

            return null;
        }

        static UnitProgress FindOrCreateProgress(ProfileState profile, string unitId)
        {
            UnitProgress found = FindProgress(profile, unitId);
            if (found != null)
            {
                if (found.Level < 1)
                    found.Level = 1;
                return found;
            }

            if (profile.Units == null)
                profile.Units = new List<UnitProgress>();
            var created = new UnitProgress { Id = unitId, Level = 1, Rank = 1 };
            profile.Units.Add(created);
            return created;
        }

        public static bool TryChooseSpec(ProfileState profile, string heroId, string specId)
        {
            RecruitedHero hero = FindHero(profile, heroId);
            if (hero == null || hero.Level < V1Math.SpecializationLevel)
                return false;
            if (!string.IsNullOrEmpty(hero.SpecializationId) || !IsBranch(hero.ClassId, specId))
                return false;
            hero.SpecializationId = specId;
            return true;
        }

        public static bool IsRankOne(string classId)
        {
            if (V1Content.IsLoaded)
            {
                ClassCard card = V1Content.FindClass(classId);
                return card != null && card.Numbers.Rank == 1;
            }

            return TavernRules.IsClass(classId);
        }

        public static bool IsBranch(string classId, string specId)
        {
            if (!V1Content.IsLoaded || string.IsNullOrEmpty(classId))
                return false;
            ClassCard card = V1Content.FindClass(specId);
            return card != null && card.Numbers.Rank == 2 && card.Numbers.ParentId == classId;
        }

        public static void OnVictory(ProfileState profile)
        {
            if (profile == null)
                return;
            Ensure(profile);
        }

        static int Bonus(ProfileState profile, RecruitedHero hero, bool physical)
        {
            Migrate(profile, hero);
            return OfferBonus(FindItem(profile, hero.WeaponId), physical)
                + OfferBonus(FindItem(profile, hero.ArmorId), physical)
                + OfferBonus(FindItem(profile, hero.AccessoryId), physical);
        }

        static int OfferBonus(OwnedItem item, bool physical)
        {
            if (item == null)
                return 0;
            if (V1Content.IsLoaded)
            {
                ItemCard card = V1Content.FindItem(item.OfferId);
                if (card != null)
                    return physical ? card.Physical : card.Magic;
            }

            ItemOffer offer = TavernRules.FindItem(item.OfferId);
            return physical ? offer.Physical : offer.Magic;
        }

        static string ResolveOffer(string offerId, out int price)
        {
            price = 0;
            if (V1Content.IsLoaded)
            {
                ItemCard card = V1Content.FindItem(offerId);
                if (card != null)
                {
                    price = card.Price;
                    return card.Id;
                }
            }

            ItemOffer offer = TavernRules.FindItem(offerId);
            if (string.IsNullOrEmpty(offer.Id))
                return string.Empty;
            price = offer.Cost;
            return offer.Id;
        }

        public static string SlotOf(string offerId)
        {
            if (V1Content.IsLoaded)
            {
                ItemCard card = V1Content.FindItem(offerId);
                if (card != null && !string.IsNullOrEmpty(card.Slot))
                    return card.Slot;
            }

            if (offerId == "charm" || offerId == "I003")
                return "accessory";
            return "weapon";
        }

        static void Assign(RecruitedHero hero, string slot, string itemId)
        {
            if (slot == "armor")
                hero.ArmorId = itemId;
            else if (slot == "accessory")
                hero.AccessoryId = itemId;
            else
                hero.WeaponId = itemId;
            hero.ItemId = itemId;
        }

        static void ClearSlot(RecruitedHero hero, string itemId)
        {
            if (hero == null || string.IsNullOrEmpty(itemId))
                return;
            if (hero.WeaponId == itemId)
                hero.WeaponId = string.Empty;
            if (hero.ArmorId == itemId)
                hero.ArmorId = string.Empty;
            if (hero.AccessoryId == itemId)
                hero.AccessoryId = string.Empty;
            if (hero.ItemId == itemId)
                hero.ItemId = string.Empty;
        }

        static void Migrate(ProfileState profile, RecruitedHero hero)
        {
            if (hero == null || string.IsNullOrEmpty(hero.ItemId))
                return;
            if (hero.WeaponId == hero.ItemId || hero.ArmorId == hero.ItemId || hero.AccessoryId == hero.ItemId)
                return;
            if (!string.IsNullOrEmpty(hero.WeaponId) || !string.IsNullOrEmpty(hero.ArmorId) || !string.IsNullOrEmpty(hero.AccessoryId))
                return;
            OwnedItem item = FindItem(profile, hero.ItemId);
            if (item == null)
                return;
            Assign(hero, SlotOf(item.OfferId), hero.ItemId);
        }

        public static RecruitedHero FindHero(ProfileState profile, string id)
        {
            if (profile == null || profile.Heroes == null || string.IsNullOrEmpty(id))
                return null;
            for (int i = 0; i < profile.Heroes.Count; i++)
            {
                if (profile.Heroes[i].Id == id)
                    return profile.Heroes[i];
            }

            return null;
        }

        public static OwnedItem FindItem(ProfileState profile, string id)
        {
            if (profile == null || profile.Items == null || string.IsNullOrEmpty(id))
                return null;
            for (int i = 0; i < profile.Items.Count; i++)
            {
                if (profile.Items[i].Id == id)
                    return profile.Items[i];
            }

            return null;
        }

        static uint Opening(ProfileState profile)
        {
            uint salt = 2166136261u;
            string id = profile.ProfileId ?? string.Empty;
            for (int i = 0; i < id.Length; i++)
            {
                salt ^= id[i];
                salt *= 16777619u;
            }

            uint state = (uint)profile.TavernSeed ^ salt;
            if (state == 0)
                state = 1;
            return state;
        }

        static string WeaponSubtype(ProfileState profile, RecruitedHero hero)
        {
            OwnedItem item = FindItem(profile, hero.WeaponId);
            if (item == null || !V1Content.IsLoaded)
                return string.Empty;
            ItemCard card = V1Content.FindItem(item.OfferId);
            return card == null || card.Subtype == null ? string.Empty : card.Subtype;
        }

        public static void Ensure(ProfileState profile)
        {
            if (profile.Heroes == null)
                profile.Heroes = new List<RecruitedHero>();
            if (profile.Items == null)
                profile.Items = new List<OwnedItem>();
            if (profile.GrantedModels == null)
                profile.GrantedModels = new List<string>();
            if (profile.Presets == null)
                profile.Presets = new List<string>();
            if (profile.ClaimedContracts == null)
                profile.ClaimedContracts = new List<string>();
            if (profile.PrepSeconds < 1 || profile.PrepSeconds > 5)
                profile.PrepSeconds = 5;
            if (profile.TavernSeed < 1)
                profile.TavernSeed = 1;
        }

        static bool OwnsModel(ProfileState profile, string modelId)
        {
            if (profile.Items == null || string.IsNullOrEmpty(modelId))
                return false;
            for (int i = 0; i < profile.Items.Count; i++)
            {
                if (profile.Items[i] != null && profile.Items[i].OfferId == modelId)
                    return true;
            }

            return false;
        }

        static string[] OwnedModels(ProfileState profile)
        {
            Ensure(profile);
            var ids = new string[profile.Items.Count];
            for (int i = 0; i < profile.Items.Count; i++)
                ids[i] = profile.Items[i].OfferId;
            return ids;
        }

        public static UnitSpec BattleSpec(ProfileState profile, RecruitedHero hero)
        {
            var spec = new UnitSpec
            {
                Id = hero == null ? "hero" : "hero:" + hero.Id,
                Effect = UnitEffect.None,
                TargetsAir = true,
                PreparedStrike = true,
                DamageKind = DamageKind.None
            };
            if (hero == null)
                return spec;

            ClassCard kit = null;
            if (V1Content.IsLoaded)
            {
                if (!string.IsNullOrEmpty(hero.SpecializationId))
                    kit = V1Content.FindClass(hero.SpecializationId);
                if (kit == null && !string.IsNullOrEmpty(hero.ClassId))
                    kit = V1Content.FindClass(hero.ClassId);
            }

            bool attacks = kit == null || kit.Numbers.Attacks;
            string attack = kit == null ? "split" : kit.Numbers.Attack;
            int physical = PhysicalOf(profile, hero);
            int magic = MagicOf(profile, hero);
            double physicalHit = 0d;
            double magicHit = 0d;
            if (attacks && attack == "physical")
                physicalHit = physical;
            else if (attacks && attack == "magic")
                magicHit = magic;
            else if (attacks)
            {
                physicalHit = physical * 0.5d;
                magicHit = magic * 0.5d;
            }

            if (kit != null && kit.Numbers.DamageBonus > 0d)
            {
                physicalHit *= 1d + kit.Numbers.DamageBonus;
                magicHit *= 1d + kit.Numbers.DamageBonus;
            }

            double range = hero.RangeTiles + GearRange(profile, hero);
            if (kit != null)
            {
                range += kit.Numbers.RangeBonus;
                range += kit.Numbers.AuraRangeBonus;
            }
            if (range < 1d)
                range = 1d;
            if (range > 6d)
                range = 6d;
            double cut = GearCooldown(profile, hero);
            if (kit != null)
                cut += kit.Numbers.CooldownReduction;
            if (cut < 0d)
                cut = 0d;
            if (cut > 0.40d)
                cut = 0.40d;
            double interval = hero.CooldownSeconds * (1d - cut);
            if (interval < 0.35d)
                interval = 0.35d;

            spec.Damage = physicalHit;
            spec.MagicDamage = magicHit;
            spec.MagicStat = magic;
            spec.BaseInterval = hero.CooldownSeconds;
            spec.CooldownCut = cut;
            spec.RangeTiles = range;
            spec.IntervalSeconds = interval;
            spec.DamageKind = attacks ? DamageKind.Physical : DamageKind.None;
            if (kit != null)
            {
                spec.HasKit = true;
                spec.Kit = kit.Numbers;
                spec.PrefersAir = kit.Numbers.PrioritizeAir;
                if (!kit.Numbers.Attacks)
                {
                    spec.Effect = UnitEffect.DamageAura;
                    spec.EffectMagnitude = kit.Numbers.AuraDamage;
                }
            }

            return spec;
        }

        static double GearRange(ProfileState profile, RecruitedHero hero)
        {
            return OfferRange(FindItem(profile, hero.WeaponId))
                + OfferRange(FindItem(profile, hero.ArmorId))
                + OfferRange(FindItem(profile, hero.AccessoryId));
        }

        static double GearCooldown(ProfileState profile, RecruitedHero hero)
        {
            return OfferCooldown(FindItem(profile, hero.WeaponId))
                + OfferCooldown(FindItem(profile, hero.ArmorId))
                + OfferCooldown(FindItem(profile, hero.AccessoryId));
        }

        static double OfferRange(OwnedItem item)
        {
            if (item == null || !V1Content.IsLoaded)
                return 0d;
            ItemCard card = V1Content.FindItem(item.OfferId);
            return card == null ? 0d : card.Range;
        }

        static double OfferCooldown(OwnedItem item)
        {
            if (item == null || !V1Content.IsLoaded)
                return 0d;
            ItemCard card = V1Content.FindItem(item.OfferId);
            return card == null ? 0d : card.CooldownReduction;
        }

        static string[] Granted(ProfileState profile)
        {
            Ensure(profile);
            return profile.GrantedModels.ToArray();
        }

        static bool Unique(string[] ids)
        {
            for (int i = 0; i < ids.Length; i++)
            {
                if (string.IsNullOrEmpty(ids[i]))
                    return false;
                for (int j = i + 1; j < ids.Length; j++)
                {
                    if (ids[i] == ids[j])
                        return false;
                }
            }

            return true;
        }
    }
}
