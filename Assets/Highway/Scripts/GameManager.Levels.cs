using UnityEngine;

namespace Highway
{
    /// <summary>The car level card: what each of a car's 10 levels needs and gives.</summary>
    public partial class GameManager
    {
        int levelCard = -1;

        static string LevelReward(int l)
        {
            int pct = 2 * (l - 1);
            if (l == 1) return "Starting level";
            string s = "+" + pct + "% coins";
            if (l == 5) s += "  ·  signature paint";
            if (l == Mastery.MaxLevel) s += "  ·  chrome rims  ·  1,000 coins";
            return s;
        }

        void LevelCardUI()
        {
            int car = levelCard;
            Fill(new Rect(0, 0, VW, VH), new Color(0, 0, 0, 0.72f));
            var def = Cars.All[car];
            int lv = Mastery.Level(car), m = Mastery.Metres(car);
            float rowH = 58f;
            var r = new Rect(28, VH * 0.5f - 410, VW - 56, 814);
            Panel(r, 30);
            Icon(new Rect(r.x + 26, r.y + 24, 44, 44), "car", Save.PaintColor(car));
            Txt(new Rect(r.x + 82, r.y + 16, r.width - 200, 60), def.name.ToUpper() + "  ·  LV " + lv, 36, Color.white, TextAnchor.MiddleLeft, F.Title, 0f);
            if (Btn(new Rect(r.xMax - 84, r.y + 18, 64, 64), "", Slate, "back", 26, true, 20)) levelCard = -1;

            // where you are now
            string now = lv >= Mastery.MaxLevel ? "Top level reached!  " + (m / 1000f).ToString("0.0") + " km driven with this car."
                : (m / 1000f).ToString("0.0") + " / " + (Mastery.Need(lv + 1) / 1000f).ToString("0") + " km  ·  " + ((Mastery.Need(lv + 1) - m) / 1000f).ToString("0.0") + " km to LV " + (lv + 1);
            Txt(new Rect(r.x + 28, r.y + 88, r.width - 56, 34), now, 21, Gold, TextAnchor.MiddleLeft, F.Bold, 0f);
            Bar(new Rect(r.x + 28, r.y + 128, r.width - 56, 14), Mastery.Progress(car), Gold, new Color(1, 1, 1, 0.1f));
            Txt(new Rect(r.x + 28, r.y + 150, r.width - 56, 56), "Every metre you drive with this car counts. Each level gives +2% coins from everything with this car.", 18, Muted, TextAnchor.UpperLeft, F.Semi, 0f);

            float y = r.y + 214;
            for (int l = 1; l <= Mastery.MaxLevel; l++)
            {
                var row = new Rect(r.x + 18, y, r.width - 36, rowH - 6);
                bool got = lv >= l, next = l == lv + 1;
                bool big = l == 5 || l == Mastery.MaxLevel;
                RR(row, got ? new Color(1f, 0.8f, 0.2f, 0.12f) : next ? new Color(1, 1, 1, 0.08f) : new Color(1, 1, 1, 0.03f), 14);
                if (next) RRLine(row, new Color(1f, 0.8f, 0.2f, 0.6f), 14, 2f);
                Txt(new Rect(row.x + 16, row.y, 80, row.height), "LV " + l, 21, got ? Gold : Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
                Txt(new Rect(row.x + 96, row.y, 100, row.height), l == 1 ? "0 km" : (Mastery.Need(l) / 1000) + " km", 18, Muted, TextAnchor.MiddleLeft, F.Semi, 0f);
                Txt(new Rect(row.x + 196, row.y, row.width - 250, row.height), LevelReward(l), 18, big ? Color.white : new Color(1, 1, 1, 0.85f), TextAnchor.MiddleLeft, big ? F.Bold : F.Semi, 0f);
                Icon(new Rect(row.xMax - 40, row.center.y - 13, 26, 26), got ? "check" : "lock", got ? Gold : new Color(1, 1, 1, 0.3f));
                y += rowH;
            }
            // tap outside the card closes it
            if (Event.current.type == EventType.MouseUp && !r.Contains(Event.current.mousePosition)) { levelCard = -1; Event.current.Use(); }
        }
    }
}
