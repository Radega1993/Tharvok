using System.Collections.Generic;

namespace Umbral.Application.Progression
{
    public static class FormationBook
    {
        public const int Count = 5;

        public static void Ensure(ProfileState profile)
        {
            if (profile == null)
                return;
            if (profile.Formations == null)
                profile.Formations = new List<SavedFormation>();
            while (profile.Formations.Count < Count)
                profile.Formations.Add(new SavedFormation { Name = (profile.Formations.Count + 1).ToString() });
        }

        public static void Save(ProfileState profile, int index, IList<SavedSeat> seats)
        {
            Ensure(profile);
            if (profile == null || index < 0 || index >= Count)
                return;
            var copy = new List<SavedSeat>();
            if (seats != null)
            {
                for (int i = 0; i < seats.Count; i++)
                {
                    SavedSeat seat = seats[i];
                    if (seat == null || string.IsNullOrEmpty(seat.SlotId) || string.IsNullOrEmpty(seat.Token))
                        continue;
                    copy.Add(new SavedSeat { SlotId = seat.SlotId, Token = seat.Token });
                }
            }

            profile.Formations[index].Seats = copy;
        }

        public static List<SavedSeat> Load(ProfileState profile, int index)
        {
            Ensure(profile);
            if (profile == null || index < 0 || index >= profile.Formations.Count)
                return new List<SavedSeat>();
            return profile.Formations[index].Seats ?? new List<SavedSeat>();
        }
    }

    public static class FarmPolicy
    {
        public static int GoldPerMinute(int gold, double elapsedSeconds)
        {
            if (gold <= 0 || elapsedSeconds < 1d)
                return 0;
            double rate = gold * 60d / elapsedSeconds;
            if (rate > int.MaxValue)
                return int.MaxValue;
            return (int)System.Math.Round(rate, System.MidpointRounding.AwayFromZero);
        }

        public static void Remember(ProfileState profile, string routeId, int wave, int gold, string finish)
        {
            if (profile == null)
                return;
            if (profile.History == null)
                profile.History = new List<RunNote>();
            profile.History.Insert(0, new RunNote
            {
                RouteId = routeId ?? string.Empty,
                Wave = wave < 0 ? 0 : wave,
                Gold = gold < 0 ? 0 : gold,
                Finish = finish ?? string.Empty,
                AtUtc = System.DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", System.Globalization.CultureInfo.InvariantCulture)
            });
            while (profile.History.Count > 12)
                profile.History.RemoveAt(profile.History.Count - 1);
        }

        public static bool Stop(ProfileState profile, bool defeat, int purse, double elapsedSeconds)
        {
            if (profile == null)
                return false;
            if (defeat)
                profile.FarmDefeatStreak++;
            else
                profile.FarmDefeatStreak = 0;
            if (profile.FarmStopDefeats > 0 && profile.FarmDefeatStreak >= profile.FarmStopDefeats)
                return true;
            if (profile.FarmStopGold > 0 && purse >= profile.FarmStopGold)
                return true;
            if (profile.FarmStopSeconds > 0 && elapsedSeconds >= profile.FarmStopSeconds)
                return true;
            return false;
        }
    }
}
