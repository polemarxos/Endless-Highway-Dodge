using UnityEngine;

namespace Highway
{
    public enum MKind { Distance, CoinsRun, NearMiss, Fuel, PowerUps, Night, Rain, Overtake, CoinsTotal, NoFuelStretch }

    /// <summary>Three missions are active at a time. Finishing one pays coins and draws a harder one.</summary>
    public static class Missions
    {
        public const int Slots = 3;

        // per-run missions reset at the start of each run; the others add up across runs
        static bool PerRun(MKind k) => k == MKind.Distance || k == MKind.CoinsRun || k == MKind.NearMiss || k == MKind.NoFuelStretch;

        public static MKind Kind(int slot) => (MKind)PlayerPrefs.GetInt("m_kind_" + slot, slot);
        public static int Tier(int slot) => PlayerPrefs.GetInt("m_tier_" + slot, 0);
        public static int Progress(int slot) => PlayerPrefs.GetInt("m_prog_" + slot, 0);
        public static int Done => PlayerPrefs.GetInt("m_done", 0);

        public static int Target(int slot)
        {
            int t = Tier(slot);
            switch (Kind(slot))
            {
                case MKind.Distance: return 1000 + 750 * t;
                case MKind.CoinsRun: return 40 + 25 * t;
                case MKind.NearMiss: return 5 + 4 * t;
                case MKind.Fuel: return 8 + 6 * t;
                case MKind.PowerUps: return 4 + 3 * t;
                case MKind.Night: return 1500 + 1000 * t;
                case MKind.Rain: return 800 + 600 * t;
                case MKind.Overtake: return 60 + 40 * t;
                case MKind.CoinsTotal: return 300 + 250 * t;
                case MKind.NoFuelStretch: return 600 + 300 * t;
            }
            return 1;
        }

        public static int Reward(int slot) => 100 + 60 * Tier(slot) + (PerRun(Kind(slot)) ? 40 : 0);

        public static string Text(int slot)
        {
            int n = Target(slot);
            switch (Kind(slot))
            {
                case MKind.Distance: return "Drive " + n + " m in one run";
                case MKind.CoinsRun: return "Grab " + n + " coins in one run";
                case MKind.NearMiss: return "Make " + n + " near misses in one run";
                case MKind.Fuel: return "Pick up " + n + " fuel cans";
                case MKind.PowerUps: return "Use " + n + " power-ups";
                case MKind.Night: return "Drive " + n + " m at night";
                case MKind.Rain: return "Drive " + n + " m in the rain";
                case MKind.Overtake: return "Overtake " + n + " cars";
                case MKind.CoinsTotal: return "Collect " + n + " coins";
                case MKind.NoFuelStretch: return "Drive " + n + " m without a fuel can";
            }
            return "";
        }

        public static void Ensure()
        {
            if (PlayerPrefs.GetInt("m_init", 0) == 1) return;
            PlayerPrefs.SetInt("m_init", 1);
            PlayerPrefs.SetInt("m_kind_0", (int)MKind.Distance);
            PlayerPrefs.SetInt("m_kind_1", (int)MKind.Fuel);
            PlayerPrefs.SetInt("m_kind_2", (int)MKind.NearMiss);
            PlayerPrefs.Save();
        }

        public static void StartRun()
        {
            for (int i = 0; i < Slots; i++) if (PerRun(Kind(i))) PlayerPrefs.SetInt("m_prog_" + i, 0);
        }

        /// <summary>Adds progress. For "best in a run" missions pass the run's current value with absolute = true.</summary>
        public static void Add(MKind k, int amount, bool absolute = false)
        {
            for (int i = 0; i < Slots; i++)
            {
                if (Kind(i) != k || Progress(i) >= Target(i)) continue;
                int p = absolute ? Mathf.Max(Progress(i), amount) : Progress(i) + amount;
                PlayerPrefs.SetInt("m_prog_" + i, Mathf.Min(p, Target(i)));
                if (p >= Target(i)) GameManager.Instance?.Toast("Mission done: " + Text(i));
            }
        }

        public static bool Complete(int slot) => Progress(slot) >= Target(slot);

        /// <summary>Pays a finished mission and draws a new one.</summary>
        public static int Claim(int slot)
        {
            if (!Complete(slot)) return 0;
            int r = Reward(slot);
            Save.Coins += r;
            PlayerPrefs.SetInt("m_done", Done + 1);
            var used = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; i < Slots; i++) if (i != slot) used.Add((int)Kind(i));
            int kinds = System.Enum.GetValues(typeof(MKind)).Length;
            int k;
            do k = Random.Range(0, kinds); while (used.Contains(k) || k == (int)Kind(slot));
            PlayerPrefs.SetInt("m_kind_" + slot, k);
            PlayerPrefs.SetInt("m_tier_" + slot, Mathf.Min(Done / 2, 12));
            PlayerPrefs.SetInt("m_prog_" + slot, 0);
            PlayerPrefs.Save();
            Achievements.Check("missions");
            return r;
        }

        public static int Claimable { get { int n = 0; for (int i = 0; i < Slots; i++) if (Complete(i)) n++; return n; } }
    }
}
