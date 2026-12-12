using Common;
using ProjectMage.character;
using ProjectMage.gamestate;
using ProjectMage.particles;
using ProjectMage.player;
using SaS2Explorer.Utility;

namespace SaS2Explorer.ObjectExplorer;

public enum SearchContext
{
    Entity,
    Singleton,
    Class
}

public enum EntityFilter
{
    Any,
    Character,
    Player,
    Particle,
    Manager
}

/// <summary>
/// Game-native search provider. Replaces the Unity scene/object search with
/// searches over live game entities, singletons and classes.
/// </summary>
public static class SearchProvider
{
    /// <summary>
    /// Enumerates live game entities: characters, players, particles, and
    /// the main game managers.
    /// </summary>
    internal static List<object> EntitySearch(string input, EntityFilter filter)
    {
        List<object> results = new();

        string nameFilter = string.IsNullOrEmpty(input) ? null : input;

        bool MatchesName(string candidate)
            => nameFilter == null || candidate.ContainsIgnoreCase(nameFilter);

        // Characters
        if (filter == EntityFilter.Any || filter == EntityFilter.Character || filter == EntityFilter.Player)
        {
            var chars = CharMgr.character;
            if (chars != null)
            {
                foreach (var c in chars)
                {
                    if (c == null || !c.exists) continue;

                    bool isPlayer = c.playerIdx > -1;
                    if (filter == EntityFilter.Player && !isPlayer) continue;
                    if (filter == EntityFilter.Character && isPlayer) continue;

                    string label = isPlayer ? $"Player Character (id {c.ID})" : $"Character (id {c.ID})";
                    if (MatchesName(label))
                        results.Add(c);
                }
            }

            // Players
            var players = PlayerMgr.player;
            if (players != null)
            {
                foreach (var p in players)
                {
                    if (p == null || !p.active) continue;
                    if (MatchesName($"Player (id {p.ID})"))
                        results.Add(p);
                }
            }
        }

        // Particles (coarse listing)
        if (filter == EntityFilter.Any || filter == EntityFilter.Particle)
        {
            var lists = ParticleManager.particleList;
            if (lists != null)
            {
                int count = 0;
                foreach (var list in lists)
                {
                    if (list?.particle == null) continue;
                    foreach (var p in list.particle)
                    {
                        if (p == null || !p.exists) continue;
                        count++;
                        if (count > 256) break; // cap the list
                        if (MatchesName($"Particle (id {p.ID}, type {p.type})"))
                            results.Add(p);
                    }
                }
            }
        }

        // Managers
        if (filter == EntityFilter.Any || filter == EntityFilter.Manager)
        {
            if (GameSessionMgr.gameSession != null)
            {
                if (MatchesName("GameSession")) results.Add(GameSessionMgr.gameSession);
                if (GameSessionMgr.gameSession.mapMgr != null && MatchesName("MapMgr"))
                    results.Add(GameSessionMgr.gameSession.mapMgr);
                if (GameSessionMgr.gameSession.mageMgr != null && MatchesName("MageMgr"))
                    results.Add(GameSessionMgr.gameSession.mageMgr);
            }

            if (MatchesName("CharMgr")) results.Add(typeof(CharMgr));
            if (MatchesName("ParticleManager")) results.Add(typeof(ParticleManager));
            if (MatchesName("PlayerMgr")) results.Add(typeof(PlayerMgr));
        }

        return results;
    }

    internal static List<object> ClassSearch(string input)
    {
        List<object> list = new();

        if (string.IsNullOrEmpty(input))
        {
            return list;
        }

        foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            foreach (Type type in asm.TryGetTypes())
            {
                try
                {
                    if (!type.FullName.ContainsIgnoreCase(input))
                    {
                        continue;
                    }
                    list.Add(type);
                }
                catch (Exception e)
                {
                    ExplorerCore.LogError($"Error while searching for classes in {type.FullName}!  {e.Message}");
                }
            }
        }

        return list;
    }

    internal static string[] instanceNames = [
        "m_instance",
        "m_Instance",
        "s_instance",
        "s_Instance",
        "_instance",
        "_Instance",
        "instance",
        "Instance",
        "<Instance>k__BackingField",
        "<instance>k__BackingField",
    ];

    internal static List<object> InstanceSearch(string input)
    {
        List<object> instances = new();

        if (string.IsNullOrEmpty(input))
        {
            return instances;
        }

        BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.FlattenHierarchy;

        foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            // Search all non-static, non-enum classes.
            foreach (Type type in asm.TryGetTypes().Where(it => !(it.IsSealed && it.IsAbstract) && !it.IsEnum))
            {
                try
                {
                    if (!type.FullName.ContainsIgnoreCase(input))
                    {
                        continue;
                    }

                    ReflectionUtility.FindSingleton(instanceNames, type, flags, instances);
                }
                catch (Exception e)
                {
                    ExplorerCore.LogError($"Error while searching for singletons in {type.FullName}!  {e.Message}");
                }
            }
        }

        return instances.Distinct().ToList();
    }
}
