using System.Collections.Generic;

namespace Umbral.Application.Progression
{
    public sealed class UnitProgress
    {
        public string Id;
        public int Xp;
        public int Rank = 1;
        public int Level = 1;
        public string ClassId = string.Empty;
        public string SpecializationId = string.Empty;
    }

    public sealed class RouteMedal
    {
        public string RouteId;
        public int Medal;
    }

    public sealed class ProfileSettings
    {
        public string Locale = "es";
        public double Master = 1d;
        public double Music = 1d;
        public double Sfx = 1d;
        public double TextScale = 1d;
        public bool ReduceVfx;
        public bool Vibration;
        public int Quality = 1;
    }

    public sealed class ProfileState
    {
        public const int CurrentSchema = 1;

        public int SchemaVersion = CurrentSchema;
        public string ProfileId = string.Empty;
        public string CreatedUtc = string.Empty;
        public string LastPlayedUtc = string.Empty;
        public int CompletedRoutes;
        public int NextSeed = 1;
        public string OpenRunId = string.Empty;
        public List<string> Roster = new List<string>();
        public List<string> CompletedRouteIds = new List<string>();
        public List<UnitProgress> Units = new List<UnitProgress>();
        public List<RouteMedal> Medals = new List<RouteMedal>();
        public List<string> ProcessedRunIds = new List<string>();
        public int Purse;
        public int TavernSeed = 1;
        public bool TavernReady;
        public List<RecruitedHero> Heroes = new List<RecruitedHero>();
        public List<OwnedItem> Items = new List<OwnedItem>();
        public ProfileSettings Settings = new ProfileSettings();
        public int ContentVersion;
        public int PurchaseCount;
        public int Stars;
        public int PrepSeconds = 5;
        public bool AutoAdvance;
        public int AutoRepeat;
        public bool BriefingSeen;
        public bool GoblinGift;
        public List<string> GrantedModels = new List<string>();
        public List<string> Presets = new List<string>();
        public List<string> ClaimedContracts = new List<string>();
        public List<string> CampaignClears = new List<string>();
    }
}
