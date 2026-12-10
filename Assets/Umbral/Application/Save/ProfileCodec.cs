using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Umbral.Application.Catalog;
using Umbral.Application.Progression;
using Umbral.Domain.Content;

namespace Umbral.Application.Save
{
    public enum ProfileReadKind
    {
        Ok,
        Invalid,
        NewerSchema
    }

    public static class ProfileCodec
    {
        public static string Write(ProfileState profile)
        {
            var text = new StringBuilder();
            text.Append("{\n");
            Number(text, "schemaVersion", ProfileState.CurrentSchema, true);
            String(text, "profileId", profile.ProfileId);
            String(text, "createdUtc", profile.CreatedUtc);
            String(text, "lastPlayedUtc", profile.LastPlayedUtc);
            Number(text, "completedRoutes", profile.CompletedRoutes);
            Number(text, "nextSeed", profile.NextSeed);
            String(text, "openRunId", profile.OpenRunId ?? string.Empty);
            text.Append(",\n  \"roster\": [");
            WriteStrings(text, profile.Roster);
            text.Append("],\n");
            text.Append("  \"completedRouteIds\": [");
            WriteStrings(text, profile.CompletedRouteIds);
            text.Append("],\n");
            text.Append("  \"units\": [");
            for (int i = 0; i < profile.Units.Count; i++)
            {
                if (i > 0)
                    text.Append(',');
                UnitProgress unit = profile.Units[i];
                text.Append("{\"id\":").Append(Quote(unit.Id));
                text.Append(",\"xp\":").Append(unit.Xp.ToString(CultureInfo.InvariantCulture));
                text.Append(",\"rank\":").Append(unit.Rank.ToString(CultureInfo.InvariantCulture));
                if (unit.Level > 1)
                    text.Append(",\"level\":").Append(unit.Level.ToString(CultureInfo.InvariantCulture));
                if (!string.IsNullOrEmpty(unit.ClassId))
                    text.Append(",\"classId\":").Append(Quote(unit.ClassId));
                if (!string.IsNullOrEmpty(unit.SpecializationId))
                    text.Append(",\"specializationId\":").Append(Quote(unit.SpecializationId));
                text.Append('}');
            }

            text.Append("],\n");
            text.Append("  \"medals\": [");
            for (int i = 0; i < profile.Medals.Count; i++)
            {
                if (i > 0)
                    text.Append(',');
                RouteMedal medal = profile.Medals[i];
                text.Append("{\"routeId\":").Append(Quote(medal.RouteId));
                text.Append(",\"medal\":").Append(medal.Medal.ToString(CultureInfo.InvariantCulture));
                text.Append('}');
            }

            text.Append("],\n");
            text.Append("  \"processedRunIds\": [");
            WriteStrings(text, profile.ProcessedRunIds);
            text.Append("]\n");
            Number(text, "purse", profile.Purse);
            Number(text, "tavernSeed", profile.TavernSeed < 1 ? 1 : profile.TavernSeed);
            text.Append(",\n  \"tavernReady\": ").Append(profile.TavernReady ? "true" : "false");
            text.Append(",\n  \"heroes\": [");
            WriteHeroes(text, profile.Heroes);
            text.Append("],\n");
            text.Append("  \"items\": [");
            WriteItems(text, profile.Items);
            text.Append("],\n");
            text.Append("  \"settings\": {");
            text.Append("\"locale\":").Append(Quote(profile.Settings.Locale));
            text.Append(",\"master\":").Append(profile.Settings.Master.ToString("0.###", CultureInfo.InvariantCulture));
            text.Append(",\"music\":").Append(profile.Settings.Music.ToString("0.###", CultureInfo.InvariantCulture));
            text.Append(",\"sfx\":").Append(profile.Settings.Sfx.ToString("0.###", CultureInfo.InvariantCulture));
            text.Append(",\"textScale\":").Append(profile.Settings.TextScale.ToString("0.###", CultureInfo.InvariantCulture));
            text.Append(",\"reduceVfx\":").Append(profile.Settings.ReduceVfx ? "true" : "false");
            text.Append(",\"vibration\":").Append(profile.Settings.Vibration ? "true" : "false");
            text.Append(",\"quality\":").Append(profile.Settings.Quality.ToString(CultureInfo.InvariantCulture));
            text.Append("}");
            Number(text, "contentVersion", profile.ContentVersion < 1 ? V11Rules.ContentVersion : profile.ContentVersion);
            Number(text, "purchaseCount", profile.PurchaseCount < 0 ? 0 : profile.PurchaseCount);
            Number(text, "stars", profile.Stars < 0 ? 0 : profile.Stars);
            Number(text, "prepSeconds", profile.PrepSeconds < 1 ? 5 : profile.PrepSeconds);
            text.Append(",\n  \"autoAdvance\": ").Append(profile.AutoAdvance ? "true" : "false");
            int repeat = profile.AutoRepeat;
            if (repeat < 0 || repeat > 2)
                repeat = 0;
            text.Append(",\n  \"autoRepeat\": ").Append(repeat.ToString(CultureInfo.InvariantCulture));
            text.Append(",\n  \"briefingSeen\": ").Append(profile.BriefingSeen ? "true" : "false");
            text.Append(",\n  \"goblinGift\": ").Append(profile.GoblinGift ? "true" : "false");
            text.Append(",\n  \"travelers\": [");
            WriteStrings(text, profile.Travelers);
            text.Append("]");
            Number(text, "travelerPaw", profile.TravelerPaw < 0 ? 0 : profile.TravelerPaw);
            Number(text, "travelerWords", profile.TravelerWords < 0 ? 0 : profile.TravelerWords);
            text.Append(",\n  \"travelerFalls\": [");
            WriteStrings(text, profile.TravelerFalls);
            text.Append("]");
            text.Append(",\n  \"travelerTitle\": ").Append(profile.TravelerTitle ? "true" : "false");
            text.Append(",\n  \"grantedModels\": [");
            WriteStrings(text, profile.GrantedModels);
            text.Append("],\n  \"presets\": [");
            WriteStrings(text, profile.Presets);
            text.Append("],\n  \"claimedContracts\": [");
            WriteStrings(text, profile.ClaimedContracts);
            text.Append("],\n  \"campaignClears\": [");
            WriteStrings(text, profile.CampaignClears);
            text.Append("],\n  \"formations\": [");
            WriteFormations(text, profile.Formations);
            text.Append("],\n  \"companyIds\": [");
            WriteStrings(text, profile.CompanyIds);
            text.Append("],\n  \"history\": [");
            WriteHistory(text, profile.History);
            text.Append("]");
            Number(text, "farmStopDefeats", profile.FarmStopDefeats < 0 ? 0 : profile.FarmStopDefeats);
            Number(text, "farmStopGold", profile.FarmStopGold < 0 ? 0 : profile.FarmStopGold);
            Number(text, "farmStopSeconds", profile.FarmStopSeconds < 0 ? 0 : profile.FarmStopSeconds);
            Number(text, "farmDefeatStreak", profile.FarmDefeatStreak < 0 ? 0 : profile.FarmDefeatStreak);
            Number(text, "tutorialStep", profile.TutorialStep < 0 ? 0 : profile.TutorialStep);
            text.Append(",\n  \"tutorialSkipped\": ").Append(profile.TutorialSkipped ? "true" : "false");
            text.Append("\n}");
            return text.ToString();
        }

        public static bool TryRead(string json, out ProfileState profile, out ProfileReadKind kind, out string error)
        {
            profile = null;
            kind = ProfileReadKind.Invalid;
            error = null;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "empty";
                return false;
            }

            JsonNode root;
            try
            {
                root = JsonParser.Parse(json);
            }
            catch (FormatException ex)
            {
                error = ex.Message;
                return false;
            }

            if (root == null || root.Kind != JsonKind.Object)
            {
                error = "root";
                return false;
            }

            JsonNode schema = root.Get("schemaVersion");
            if (schema == null || schema.Kind != JsonKind.Number)
            {
                error = "schema";
                return false;
            }

            int version = (int)schema.Number;
            if (version > ProfileState.CurrentSchema)
            {
                kind = ProfileReadKind.NewerSchema;
                error = "schema " + version.ToString(CultureInfo.InvariantCulture);
                return false;
            }

            if (version != ProfileState.CurrentSchema)
            {
                error = "unsupported schema";
                return false;
            }

            profile = new ProfileState
            {
                SchemaVersion = version,
                ProfileId = Text(root, "profileId"),
                CreatedUtc = Text(root, "createdUtc"),
                LastPlayedUtc = Text(root, "lastPlayedUtc"),
                CompletedRoutes = Int(root, "completedRoutes"),
                NextSeed = Math.Max(1, Int(root, "nextSeed", 1)),
                OpenRunId = Text(root, "openRunId"),
                Purse = Int(root, "purse"),
                TavernSeed = Math.Max(1, Int(root, "tavernSeed", 1)),
                TavernReady = Bool(root, "tavernReady"),
                Roster = Strings(root, "roster"),
                CompletedRouteIds = Strings(root, "completedRouteIds"),
                ProcessedRunIds = Strings(root, "processedRunIds"),
                Settings = ReadSettings(root.Get("settings"))
            };
            ReadUnits(root.Get("units"), profile);
            ReadMedals(root.Get("medals"), profile);
            ReadHeroes(root.Get("heroes"), profile);
            ReadItems(root.Get("items"), profile);
            profile.ContentVersion = Int(root, "contentVersion");
            profile.PurchaseCount = Int(root, "purchaseCount", profile.ContentVersion < 1 ? profile.Heroes.Count : 0);
            profile.Stars = Int(root, "stars");
            profile.PrepSeconds = Int(root, "prepSeconds", 5);
            if (profile.PrepSeconds < 1 || profile.PrepSeconds > 5)
                profile.PrepSeconds = 5;
            profile.AutoAdvance = Bool(root, "autoAdvance");
            profile.AutoRepeat = Int(root, "autoRepeat");
            if (profile.AutoRepeat < 0 || profile.AutoRepeat > 2)
                profile.AutoRepeat = 0;
            profile.BriefingSeen = Bool(root, "briefingSeen");
            profile.GoblinGift = Bool(root, "goblinGift");
            profile.Travelers = Strings(root, "travelers");
            profile.TravelerPaw = Int(root, "travelerPaw");
            profile.TravelerWords = Int(root, "travelerWords");
            profile.TravelerFalls = Strings(root, "travelerFalls");
            profile.TravelerTitle = Bool(root, "travelerTitle");
            profile.GrantedModels = Strings(root, "grantedModels");
            profile.Presets = Strings(root, "presets");
            profile.ClaimedContracts = Strings(root, "claimedContracts");
            profile.CampaignClears = Strings(root, "campaignClears");
            profile.Formations = ReadFormations(root.Get("formations"));
            profile.FarmStopDefeats = Int(root, "farmStopDefeats");
            profile.FarmStopGold = Int(root, "farmStopGold");
            profile.FarmStopSeconds = Int(root, "farmStopSeconds");
            profile.FarmDefeatStreak = Int(root, "farmDefeatStreak");
            profile.TutorialStep = Int(root, "tutorialStep");
            profile.TutorialSkipped = Bool(root, "tutorialSkipped");
            profile.History = ReadHistory(root.Get("history"));
            JsonNode companyIds = root.Get("companyIds");
            profile.CompanyIds = companyIds == null ? CompanyRoster.FirstPrepared(profile) : Strings(root, "companyIds");
            CompanyRoster.Normalize(profile);
            TavernBook.RepairGear(profile);
            if (profile.ContentVersion < 1)
            {
                profile.ContentVersion = V11Rules.ContentVersion;
                for (int i = 0; i < profile.Items.Count; i++)
                {
                    string owned = profile.Items[i].OfferId;
                    if (!string.IsNullOrEmpty(owned) && !profile.GrantedModels.Contains(owned))
                        profile.GrantedModels.Add(owned);
                }
            }
            if (string.IsNullOrEmpty(profile.ProfileId))
            {
                profile = null;
                error = "profileId";
                return false;
            }

            kind = ProfileReadKind.Ok;
            return true;
        }

        static void ReadUnits(JsonNode node, ProfileState profile)
        {
            if (node == null || node.Kind != JsonKind.Array || node.Array == null)
                return;
            for (int i = 0; i < node.Array.Count; i++)
            {
                JsonNode item = node.Array[i];
                if (item == null || item.Kind != JsonKind.Object)
                    continue;
                string id = Text(item, "id");
                if (string.IsNullOrEmpty(id))
                    continue;
                int level = Int(item, "level", 1);
                if (level < 1)
                    level = 1;
                if (level > V1Math.LevelCap)
                    level = V1Math.LevelCap;
                profile.Units.Add(new UnitProgress
                {
                    Id = id,
                    Xp = Int(item, "xp"),
                    Rank = Math.Max(1, Int(item, "rank", 1)),
                    Level = level,
                    ClassId = Text(item, "classId") ?? string.Empty,
                    SpecializationId = Text(item, "specializationId") ?? string.Empty
                });
            }
        }

        static void ReadMedals(JsonNode node, ProfileState profile)
        {
            if (node == null || node.Kind != JsonKind.Array || node.Array == null)
                return;
            for (int i = 0; i < node.Array.Count; i++)
            {
                JsonNode item = node.Array[i];
                if (item == null || item.Kind != JsonKind.Object)
                    continue;
                string id = Text(item, "routeId");
                if (string.IsNullOrEmpty(id))
                    continue;
                profile.Medals.Add(new RouteMedal { RouteId = id, Medal = Int(item, "medal") });
            }
        }

        static void WriteHeroes(StringBuilder text, List<RecruitedHero> heroes)
        {
            if (heroes == null)
                return;
            for (int i = 0; i < heroes.Count; i++)
            {
                if (i > 0)
                    text.Append(',');
                RecruitedHero hero = heroes[i];
                text.Append("{\"id\":").Append(Quote(hero.Id));
                text.Append(",\"name\":").Append(Quote(hero.Name));
                text.Append(",\"raceId\":").Append(Quote(hero.RaceId));
                text.Append(",\"level\":").Append(hero.Level.ToString(CultureInfo.InvariantCulture));
                text.Append(",\"physicalBase\":").Append(hero.PhysicalBase.ToString(CultureInfo.InvariantCulture));
                text.Append(",\"physicalGrowth\":").Append(hero.PhysicalGrowth.ToString(CultureInfo.InvariantCulture));
                text.Append(",\"magicBase\":").Append(hero.MagicBase.ToString(CultureInfo.InvariantCulture));
                text.Append(",\"magicGrowth\":").Append(hero.MagicGrowth.ToString(CultureInfo.InvariantCulture));
                text.Append(",\"classId\":").Append(Quote(hero.ClassId));
                text.Append(",\"specializationId\":").Append(Quote(hero.SpecializationId));
                text.Append(",\"itemId\":").Append(Quote(hero.ItemId));
                text.Append(",\"weaponId\":").Append(Quote(hero.WeaponId));
                text.Append(",\"armorId\":").Append(Quote(hero.ArmorId));
                text.Append(",\"accessoryId\":").Append(Quote(hero.AccessoryId));
                text.Append(",\"cooldown\":").Append(hero.CooldownSeconds.ToString("0.###", CultureInfo.InvariantCulture));
                text.Append(",\"range\":").Append(hero.RangeTiles.ToString("0.###", CultureInfo.InvariantCulture));
                text.Append('}');
            }
        }

        static void WriteItems(StringBuilder text, List<OwnedItem> items)
        {
            if (items == null)
                return;
            for (int i = 0; i < items.Count; i++)
            {
                if (i > 0)
                    text.Append(',');
                OwnedItem item = items[i];
                text.Append("{\"id\":").Append(Quote(item.Id));
                text.Append(",\"offerId\":").Append(Quote(item.OfferId));
                text.Append('}');
            }
        }

        static void ReadHeroes(JsonNode node, ProfileState profile)
        {
            if (node == null || node.Kind != JsonKind.Array || node.Array == null)
                return;
            for (int i = 0; i < node.Array.Count; i++)
            {
                JsonNode item = node.Array[i];
                if (item == null || item.Kind != JsonKind.Object)
                    continue;
                string id = Text(item, "id");
                if (string.IsNullOrEmpty(id))
                    continue;
                profile.Heroes.Add(new RecruitedHero
                {
                    Id = id,
                    Name = Text(item, "name"),
                    RaceId = Text(item, "raceId"),
                    Level = Math.Max(1, Int(item, "level", 1)),
                    PhysicalBase = Int(item, "physicalBase"),
                    PhysicalGrowth = Int(item, "physicalGrowth"),
                    MagicBase = Int(item, "magicBase"),
                    MagicGrowth = Int(item, "magicGrowth"),
                    ClassId = Text(item, "classId"),
                    SpecializationId = Text(item, "specializationId"),
                    ItemId = Text(item, "itemId"),
                    WeaponId = Text(item, "weaponId"),
                    ArmorId = Text(item, "armorId"),
                    AccessoryId = Text(item, "accessoryId"),
                    CooldownSeconds = Double(item, "cooldown", 1.1d),
                    RangeTiles = Double(item, "range", 3d)
                });
            }
        }

        static void ReadItems(JsonNode node, ProfileState profile)
        {
            if (node == null || node.Kind != JsonKind.Array || node.Array == null)
                return;
            for (int i = 0; i < node.Array.Count; i++)
            {
                JsonNode item = node.Array[i];
                if (item == null || item.Kind != JsonKind.Object)
                    continue;
                string id = Text(item, "id");
                if (string.IsNullOrEmpty(id))
                    continue;
                profile.Items.Add(new OwnedItem { Id = id, OfferId = Text(item, "offerId") });
            }
        }

        static ProfileSettings ReadSettings(JsonNode node)
        {
            var settings = new ProfileSettings();
            if (node == null || node.Kind != JsonKind.Object)
                return settings;
            string locale = Text(node, "locale");
            if (!string.IsNullOrEmpty(locale))
                settings.Locale = locale;
            settings.Master = Clamp01(Double(node, "master", 1d));
            settings.Music = Clamp01(Double(node, "music", 1d));
            settings.Sfx = Clamp01(Double(node, "sfx", 1d));
            settings.TextScale = Double(node, "textScale", 1d);
            if (settings.TextScale < 0.8d)
                settings.TextScale = 0.8d;
            if (settings.TextScale > 1.6d)
                settings.TextScale = 1.6d;
            settings.ReduceVfx = Bool(node, "reduceVfx");
            settings.Vibration = Bool(node, "vibration");
            settings.Quality = Int(node, "quality", 1);
            return settings;
        }

        static List<string> Strings(JsonNode node, string key)
        {
            var values = new List<string>();
            JsonNode child = node.Get(key);
            if (child == null || child.Kind != JsonKind.Array || child.Array == null)
                return values;
            for (int i = 0; i < child.Array.Count; i++)
            {
                JsonNode item = child.Array[i];
                if (item != null && item.Kind == JsonKind.String && !string.IsNullOrEmpty(item.String))
                    values.Add(item.String);
            }

            return values;
        }

        static void WriteHistory(StringBuilder text, List<RunNote> notes)
        {
            if (notes == null)
                return;
            for (int i = 0; i < notes.Count; i++)
            {
                if (i > 0)
                    text.Append(',');
                RunNote note = notes[i] ?? new RunNote();
                text.Append("{\"route\":").Append(Quote(note.RouteId ?? string.Empty));
                text.Append(",\"wave\":").Append(note.Wave.ToString(CultureInfo.InvariantCulture));
                text.Append(",\"gold\":").Append(note.Gold.ToString(CultureInfo.InvariantCulture));
                text.Append(",\"finish\":").Append(Quote(note.Finish ?? string.Empty));
                text.Append(",\"at\":").Append(Quote(note.AtUtc ?? string.Empty)).Append('}');
            }
        }

        static List<RunNote> ReadHistory(JsonNode node)
        {
            var notes = new List<RunNote>();
            if (node == null || node.Kind != JsonKind.Array || node.Array == null)
                return notes;
            for (int i = 0; i < node.Array.Count; i++)
            {
                JsonNode item = node.Array[i];
                if (item == null)
                    continue;
                notes.Add(new RunNote
                {
                    RouteId = Text(item, "route"),
                    Wave = Int(item, "wave"),
                    Gold = Int(item, "gold"),
                    Finish = Text(item, "finish"),
                    AtUtc = Text(item, "at")
                });
            }

            return notes;
        }

        static void WriteFormations(StringBuilder text, List<SavedFormation> formations)
        {
            if (formations == null)
                return;
            for (int i = 0; i < formations.Count; i++)
            {
                if (i > 0)
                    text.Append(',');
                SavedFormation formation = formations[i] ?? new SavedFormation();
                text.Append("{\"name\":").Append(Quote(formation.Name ?? string.Empty)).Append(",\"seats\":[");
                List<SavedSeat> seats = formation.Seats;
                if (seats != null)
                {
                    for (int s = 0; s < seats.Count; s++)
                    {
                        if (s > 0)
                            text.Append(',');
                        SavedSeat seat = seats[s] ?? new SavedSeat();
                        text.Append("{\"slot\":").Append(Quote(seat.SlotId ?? string.Empty));
                        text.Append(",\"token\":").Append(Quote(seat.Token ?? string.Empty)).Append('}');
                    }
                }

                text.Append("]}");
            }
        }

        static List<SavedFormation> ReadFormations(JsonNode node)
        {
            var formations = new List<SavedFormation>();
            if (node == null || node.Kind != JsonKind.Array || node.Array == null)
                return formations;
            for (int i = 0; i < node.Array.Count; i++)
            {
                JsonNode item = node.Array[i];
                var formation = new SavedFormation();
                JsonNode name = item == null ? null : item.Get("name");
                formation.Name = name != null && name.Kind == JsonKind.String ? name.String ?? string.Empty : string.Empty;
                JsonNode seats = item == null ? null : item.Get("seats");
                if (seats != null && seats.Kind == JsonKind.Array && seats.Array != null)
                {
                    for (int s = 0; s < seats.Array.Count; s++)
                    {
                        JsonNode seat = seats.Array[s];
                        if (seat == null)
                            continue;
                        JsonNode slot = seat.Get("slot");
                        JsonNode token = seat.Get("token");
                        formation.Seats.Add(new SavedSeat
                        {
                            SlotId = slot != null && slot.Kind == JsonKind.String ? slot.String ?? string.Empty : string.Empty,
                            Token = token != null && token.Kind == JsonKind.String ? token.String ?? string.Empty : string.Empty
                        });
                    }
                }

                formations.Add(formation);
            }

            return formations;
        }

        static void WriteStrings(StringBuilder text, List<string> values)
        {
            if (values == null)
                return;
            for (int i = 0; i < values.Count; i++)
            {
                if (i > 0)
                    text.Append(',');
                text.Append(Quote(values[i]));
            }
        }

        static void Number(StringBuilder text, string key, int value, bool first = false)
        {
            if (!first)
                text.Append(",\n");
            text.Append("  \"").Append(key).Append("\": ").Append(value.ToString(CultureInfo.InvariantCulture));
        }

        static void String(StringBuilder text, string key, string value)
        {
            text.Append(",\n  \"").Append(key).Append("\": ").Append(Quote(value));
        }

        static string Quote(string value)
        {
            var text = new StringBuilder();
            text.Append('"');
            if (value != null)
            {
                for (int i = 0; i < value.Length; i++)
                {
                    char c = value[i];
                    if (c == '\\' || c == '"')
                        text.Append('\\').Append(c);
                    else if (c == '\n')
                        text.Append("\\n");
                    else
                        text.Append(c);
                }
            }

            text.Append('"');
            return text.ToString();
        }

        static string Text(JsonNode node, string key)
        {
            JsonNode child = node.Get(key);
            if (child == null || child.Kind != JsonKind.String)
                return string.Empty;
            return child.String ?? string.Empty;
        }

        static int Int(JsonNode node, string key, int fallback = 0)
        {
            JsonNode child = node.Get(key);
            if (child == null || child.Kind != JsonKind.Number)
                return fallback;
            return (int)child.Number;
        }

        static double Double(JsonNode node, string key, double fallback)
        {
            JsonNode child = node.Get(key);
            if (child == null || child.Kind != JsonKind.Number)
                return fallback;
            return child.Number;
        }

        static bool Bool(JsonNode node, string key)
        {
            JsonNode child = node.Get(key);
            return child != null && child.Kind == JsonKind.Bool && child.Bool;
        }

        static double Clamp01(double value)
        {
            if (value < 0d)
                return 0d;
            if (value > 1d)
                return 1d;
            return value;
        }
    }
}
