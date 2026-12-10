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
        public List<string> Travelers = new List<string>();
        public int TravelerPaw;
        public int TravelerWords;
        public List<string> TravelerFalls = new List<string>();
        public bool TravelerTitle;
        public List<string> GrantedModels = new List<string>();
        public List<string> Presets = new List<string>();
        public List<string> ClaimedContracts = new List<string>();
        public List<string> CampaignClears = new List<string>();
        public List<SavedFormation> Formations = new List<SavedFormation>();
        public int FarmStopDefeats;
        public int FarmStopGold;
        public int FarmStopSeconds;
        public int FarmDefeatStreak;
        public int TutorialStep;
        public bool TutorialSkipped;
        public List<RunNote> History = new List<RunNote>();
        public List<string> CompanyIds = new List<string>();
    }

    public sealed class RunNote
    {
        public string RouteId = string.Empty;
        public int Wave;
        public int Gold;
        public string Finish = string.Empty;
        public string AtUtc = string.Empty;
    }

    public sealed class SavedSeat
    {
        public string SlotId = string.Empty;
        public string Token = string.Empty;
    }

    public sealed class SavedFormation
    {
        public string Name = string.Empty;
        public List<SavedSeat> Seats = new List<SavedSeat>();
    }
}
