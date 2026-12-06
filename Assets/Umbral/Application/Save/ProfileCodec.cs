using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Umbral.Application.Catalog;
using Umbral.Application.Progression;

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
            text.Append("}\n}");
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
                Roster = Strings(root, "roster"),
                CompletedRouteIds = Strings(root, "completedRouteIds"),
                ProcessedRunIds = Strings(root, "processedRunIds"),
                Settings = ReadSettings(root.Get("settings"))
            };
            ReadUnits(root.Get("units"), profile);
            ReadMedals(root.Get("medals"), profile);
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
                profile.Units.Add(new UnitProgress
                {
                    Id = id,
                    Xp = Int(item, "xp"),
                    Rank = Math.Max(1, Int(item, "rank", 1))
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
