using System.Collections.Generic;

namespace Umbral.Application.Progression
{
    /// <summary>
    /// The six heroes prepared for battle. The full roster stays in the guild.
    /// </summary>
    public static class CompanyRoster
    {
        public const int Cap = 6;

        public static List<RecruitedHero> Members(ProfileState profile)
        {
            var members = new List<RecruitedHero>();
            if (profile == null || profile.CompanyIds == null)
                return members;
            for (int i = 0; i < profile.CompanyIds.Count && members.Count < Cap; i++)
            {
                RecruitedHero hero = TavernBook.FindHero(profile, profile.CompanyIds[i]);
                if (hero != null && !Contains(members, hero.Id))
                    members.Add(hero);
            }

            return members;
        }

        public static bool Contains(ProfileState profile, string heroId)
        {
            if (profile == null || profile.CompanyIds == null || string.IsNullOrEmpty(heroId))
                return false;
            for (int i = 0; i < profile.CompanyIds.Count; i++)
            {
                if (profile.CompanyIds[i] == heroId)
                    return true;
            }

            return false;
        }

        public static bool TryAdd(ProfileState profile, string heroId)
        {
            if (profile == null || TavernBook.FindHero(profile, heroId) == null)
                return false;
            Ensure(profile);
            if (Contains(profile, heroId))
                return true;
            if (profile.CompanyIds.Count >= Cap)
                return false;
            profile.CompanyIds.Add(heroId);
            return true;
        }

        public static bool TryRemove(ProfileState profile, string heroId)
        {
            if (!Contains(profile, heroId))
                return false;
            profile.CompanyIds.Remove(heroId);
            return true;
        }

        public static bool TryReplace(ProfileState profile, string leavingId, string joiningId)
        {
            if (profile == null || !Contains(profile, leavingId) || TavernBook.FindHero(profile, joiningId) == null)
                return false;
            if (leavingId == joiningId)
                return true;
            if (Contains(profile, joiningId))
                return false;
            for (int i = 0; i < profile.CompanyIds.Count; i++)
            {
                if (profile.CompanyIds[i] != leavingId)
                    continue;
                profile.CompanyIds[i] = joiningId;
                return true;
            }

            return false;
        }

        public static void Offer(ProfileState profile, string heroId)
        {
            TryAdd(profile, heroId);
        }

        public static void Normalize(ProfileState profile)
        {
            if (profile == null)
                return;
            Ensure(profile);
            var kept = new List<string>();
            for (int i = 0; i < profile.CompanyIds.Count && kept.Count < Cap; i++)
            {
                string id = profile.CompanyIds[i];
                if (TavernBook.FindHero(profile, id) == null || kept.Contains(id))
                    continue;
                kept.Add(id);
            }

            profile.CompanyIds = kept;
        }

        public static List<string> FirstPrepared(ProfileState profile)
        {
            var ids = new List<string>();
            if (profile == null || profile.Heroes == null)
                return ids;
            for (int i = 0; i < profile.Heroes.Count && ids.Count < Cap; i++)
            {
                if (profile.Heroes[i] != null && !string.IsNullOrEmpty(profile.Heroes[i].Id))
                    ids.Add(profile.Heroes[i].Id);
            }

            return ids;
        }

        static void Ensure(ProfileState profile)
        {
            if (profile.CompanyIds == null)
                profile.CompanyIds = new List<string>();
        }

        static bool Contains(List<RecruitedHero> heroes, string id)
        {
            for (int i = 0; i < heroes.Count; i++)
            {
                if (heroes[i].Id == id)
                    return true;
            }

            return false;
        }
    }
}
