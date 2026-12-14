using System.Collections.Generic;
using UnityEngine;

namespace Highway
{
    /// <summary>All screens and the HUD (IMGUI on a 720-wide virtual portrait canvas).</summary>
    public partial class GameManager
    {
        float ui = 1f;
        float VW => Screen.width / ui;
        float VH => Screen.height / ui;
        float TopInset => (Screen.height - Screen.safeArea.yMax) / ui;
        float BotInset => Screen.safeArea.yMin / ui;

        Texture2D tWhite, tGrad, tShade;
        Font fTitle, fBold, fSemi;
        readonly Dictionary<long, GUIStyle> styles = new Dictionary<long, GUIStyle>();
        int garageTab;
        int previewCar = -1;
        int dailyDay, dailyCoins;
        float overT, screenT;
        Screen2 lastScreen = Screen2.Title;

        // ---------- design tokens ----------
        static readonly Color Ink = new Color(0.055f, 0.07f, 0.1f, 0.9f);
        static readonly Color Ink2 = new Color(0.11f, 0.135f, 0.18f, 0.95f);
        static readonly Color Line = new Color(1f, 1f, 1f, 0.09f);
        static readonly Color Muted = Pal.H("A3AEC0");
        static readonly Color Gold = Pal.H("FFC531");
        static readonly Color Primary = Pal.H("FF6A2B"), Blue = Pal.H("2F80ED"), Purple = Pal.H("8B5CF6"), Green = Pal.H("22C55E"), Red = Pal.H("EF4444"), Slate = Pal.H("2C3545"), Cyan = Pal.H("22D3EE");
        enum F { Title, Bold, Semi }

        void InitUI()
        {
            tWhite = new Texture2D(1, 1); tWhite.SetPixel(0, 0, Color.white); tWhite.Apply();
            tGrad = new Texture2D(1, 32) { wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < 32; i++) { float k = i / 31f; tGrad.SetPixel(0, i, new Color(1, 1, 1, Mathf.Lerp(0f, 0.22f, k * k))); }
            tGrad.Apply();
            tShade = new Texture2D(1, 64) { wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < 64; i++) { float k = i / 63f; tShade.SetPixel(0, i, new Color(0, 0, 0, Mathf.SmoothStep(0.85f, 0f, k))); }
            tShade.Apply();
            fTitle = Resources.Load<Font>("Fonts/RussoOne-Regular");
            fBold = Resources.Load<Font>("Fonts/Rajdhani-Bold");
            fSemi = Resources.Load<Font>("Fonts/Rajdhani-SemiBold");
            dailyDay = Save.ClaimDaily(out dailyCoins);
        }

        GUIStyle St(int size, TextAnchor a, F f)
        {
            long key = size * 1000L + (int)a * 10 + (int)f;
            if (!styles.TryGetValue(key, out var st))
            {
                st = new GUIStyle(GUI.skin.label) { fontSize = size, alignment = a, wordWrap = true, clipping = TextClipping.Overflow, richText = false };
                st.font = f == F.Title ? fTitle : f == F.Bold ? fBold : fSemi;
                if (st.font == null) st.fontStyle = f == F.Semi ? FontStyle.Normal : FontStyle.Bold;
                st.normal.textColor = Color.white;
                st.padding = new RectOffset(0, 0, 0, 0);
                styles[key] = st;
            }
            return st;
        }

        // ---------- primitives ----------

        void RR(Rect r, Color c, float rad) => GUI.DrawTexture(r, tWhite, ScaleMode.StretchToFill, true, 0, c, 0, rad);
        void RRLine(Rect r, Color c, float rad, float w = 2f) => GUI.DrawTexture(r, tWhite, ScaleMode.StretchToFill, true, 0, c, w, rad);
        void Fill(Rect r, Color c) => GUI.DrawTexture(r, tWhite, ScaleMode.StretchToFill, true, 0, c, 0, 0);

        void Panel(Rect r, float rad = 26f, float alpha = 1f)
        {
            RR(new Rect(r.x, r.y + 8, r.width, r.height), new Color(0, 0, 0, 0.28f * alpha), rad + 2);
            RR(r, new Color(Ink.r, Ink.g, Ink.b, Ink.a * alpha), rad);
            RRLine(r, new Color(1, 1, 1, 0.08f * alpha), rad, 2f);
        }

        void Icon(Rect r, string name, Color c) => GUI.DrawTexture(r, Icons.Get(name), ScaleMode.ScaleToFit, true, 0, c, 0, 0);

        void Txt(Rect r, string t, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter, F f = F.Bold, float shadow = 0.5f)
        {
            var st = St(size, a, f);
            if (shadow > 0f)
            {
                st.normal.textColor = new Color(0, 0, 0, shadow * c.a);
                GUI.Label(new Rect(r.x, r.y + Mathf.Max(2f, size * 0.06f), r.width, r.height), t, st);
            }
            st.normal.textColor = c;
            GUI.Label(r, t, st);
            st.normal.textColor = Color.white;
        }

        bool Pressed(Rect r) => r.Contains(Event.current.mousePosition) && (Input.GetMouseButton(0) || Input.touchCount > 0);

        bool Btn(Rect r, string label, Color col, string icon = null, int size = 34, bool enabled = true, float rad = -1f)
        {
            if (rad < 0) rad = Mathf.Min(r.height * 0.5f, 28f);
            Color c = enabled ? col : Color.Lerp(col, Slate, 0.75f);
            bool held = enabled && Pressed(r);
            Rect d = held ? new Rect(r.x + 3, r.y + 5, r.width - 6, r.height - 6) : r;
            RR(new Rect(r.x, r.y + 7, r.width, r.height), new Color(c.r * 0.45f, c.g * 0.45f, c.b * 0.45f, 0.9f), rad);
            RR(d, c, rad);
            GUI.DrawTexture(d, tGrad, ScaleMode.StretchToFill, true, 0, Color.white, 0, rad);
            RRLine(d, new Color(1, 1, 1, 0.12f), rad, 2f);
            Color tc = enabled ? Color.white : new Color(1, 1, 1, 0.55f);
            if (icon != null && !string.IsNullOrEmpty(label))
            {
                var st = St(size, TextAnchor.MiddleLeft, F.Bold);
                float tw = st.CalcSize(new GUIContent(label)).x;
                float isz = size * 1.05f, gap = size * 0.3f;
                float x0 = d.center.x - (isz + gap + tw) * 0.5f;
                Icon(new Rect(x0, d.center.y - isz * 0.5f, isz, isz), icon, tc);
                Txt(new Rect(x0 + isz + gap, d.y, tw + 10, d.height), label, size, tc, TextAnchor.MiddleLeft, F.Bold, 0.35f);
            }
            else if (icon != null)
            {
                float isz = Mathf.Min(d.width, d.height) * 0.5f;
                Icon(new Rect(d.center.x - isz * 0.5f, d.center.y - isz * 0.5f, isz, isz), icon, tc);
            }
            else Txt(d, label, size, tc, TextAnchor.MiddleCenter, F.Bold, 0.35f);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none) && enabled) { Sfx.I.Play("click"); return true; }
            return false;
        }

        void Pill(Rect r, Color bg, string icon, Color iconCol, string text, int size, Color textCol)
        {
            RR(r, bg, r.height * 0.5f);
            RRLine(r, Line, r.height * 0.5f, 2f);
            float isz = r.height * 0.62f;
            if (icon != null) Icon(new Rect(r.x + r.height * 0.22f, r.center.y - isz * 0.5f, isz, isz), icon, iconCol);
            float x = icon != null ? r.x + r.height * 0.3f + isz : r.x + 14;
            Txt(new Rect(x, r.y, r.xMax - x - r.height * 0.35f, r.height), text, size, textCol, icon != null ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter, F.Bold, 0.3f);
        }

        void CoinPill(Rect r, int coins) => Pill(r, Ink, "coin", Gold, coins.ToString("N0"), 34, Gold);

        bool Switch(Rect r, bool on)
        {
            Color bg = on ? Green : new Color(1, 1, 1, 0.16f);
            RR(r, bg, r.height * 0.5f);
            float k = r.height - 8;
            float x = on ? r.xMax - k - 4 : r.x + 4;
            RR(new Rect(x, r.y + 4, k, k), Color.white, k * 0.5f);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { Sfx.I.Play("click"); return !on; }
            return on;
        }

        int Segmented(Rect r, string[] opts, int sel)
        {
            RR(r, new Color(0, 0, 0, 0.35f), r.height * 0.5f);
            float w = (r.width - 8) / opts.Length;
            for (int i = 0; i < opts.Length; i++)
            {
                var c = new Rect(r.x + 4 + i * w, r.y + 4, w, r.height - 8);
                if (i == sel) { RR(c, Primary, c.height * 0.5f); GUI.DrawTexture(c, tGrad, ScaleMode.StretchToFill, true, 0, Color.white, 0, c.height * 0.5f); }
                Txt(c, opts[i], 28, i == sel ? Color.white : Muted, TextAnchor.MiddleCenter, F.Bold, i == sel ? 0.3f : 0f);
                if (GUI.Button(c, GUIContent.none, GUIStyle.none) && i != sel) { Sfx.I.Play("click"); sel = i; }
            }
            return sel;
        }

        void Bar(Rect r, float k, Color c, Color back)
        {
            RR(r, back, r.height * 0.5f);
            if (k > 0.001f)
            {
                var f = new Rect(r.x, r.y, Mathf.Max(r.height, r.width * Mathf.Clamp01(k)), r.height);
                RR(f, c, r.height * 0.5f);
                GUI.DrawTexture(f, tGrad, ScaleMode.StretchToFill, true, 0, Color.white, 0, r.height * 0.5f);
            }
        }

        void Header(string title, System.Action onBack)
        {
            float top = TopInset + 18;
            GUI.DrawTexture(new Rect(0, 0, VW, top + 130), tShade, ScaleMode.StretchToFill, true, 0, new Color(1, 1, 1, 0.75f), 0, 0);
            if (Btn(new Rect(20, top, 84, 84), "", Slate, "back", 30, true, 24)) onBack();
            Txt(new Rect(122, top, VW - 400, 84), title, 46, Color.white, TextAnchor.MiddleLeft, F.Title, 0.5f);
            CoinPill(new Rect(VW - 250, top + 10, 230, 64), Save.Coins);
        }

        // ---------- frame ----------

        void OnGUI()
        {
            ui = Mathf.Min(Screen.width / 720f, Screen.height / 1280f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(ui, ui, 1f));
            if (screen != lastScreen) { lastScreen = screen; screenT = 0f; }
            if (Event.current.type == EventType.Repaint) screenT += Time.unscaledDeltaTime;

            DrawRain();
            switch (screen)
            {
                case Screen2.Title: TitleUI(); break;
                case Screen2.Garage: GarageUI(); break;
                case Screen2.Missions: MissionsUI(); break;
                case Screen2.Settings: SettingsUI(); break;
                case Screen2.Run: HudUI(); break;
                case Screen2.Pause: HudUI(); PauseUI(); break;
                case Screen2.Over: OverUI(); break;
            }
            DrawToasts();
        }

        // ---------- title ----------

        void TitleUI()
        {
            float top = TopInset + 18;
            GUI.DrawTexture(new Rect(0, 0, VW, top + 520), tShade, ScaleMode.StretchToFill, true, 0, new Color(1, 1, 1, 0.55f), 0, 0);
            if (Btn(new Rect(20, top, 84, 84), "", Slate, "gear", 30, true, 24)) screen = Screen2.Settings;
            if (Save.Best > 0) Pill(new Rect(118, top + 10, 230, 64), Ink, "trophy", Gold, Save.Best.ToString("N0") + " m", 30, Color.white);
            CoinPill(new Rect(VW - 250, top + 10, 230, 64), Save.Coins);

            // logo
            float ly = top + 150;
            float slide = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(screenT * 2.5f));
            var c1 = new Color(Primary.r, Primary.g, Primary.b, slide);
            Txt(new Rect(0, ly, VW, 80), "ENDLESS", 62, c1, TextAnchor.MiddleCenter, F.Title, 0.6f);
            Txt(new Rect(0, ly + 64, VW, 110), "HIGHWAY", 96, new Color(1, 1, 1, slide), TextAnchor.MiddleCenter, F.Title, 0.6f);
            Txt(new Rect(0, ly + 158, VW, 90), "DODGE", 78, new Color(1, 1, 1, slide), TextAnchor.MiddleCenter, F.Title, 0.6f);
            RR(new Rect(VW * 0.5f - 90 * slide, ly + 252, 180 * slide, 8), Primary, 4);
            Txt(new Rect(0, ly + 266, VW, 50), GameInfo.Tagline.ToUpper(), 28, new Color(1, 1, 1, 0.85f * slide), TextAnchor.MiddleCenter, F.Semi, 0.6f);

            // bottom card
            float bh = 430;
            var card = new Rect(24, VH - BotInset - bh - 20, VW - 48, bh);
            Panel(card, 32);
            var def = Cars.All[Save.Car];
            Icon(new Rect(card.x + 30, card.y + 26, 44, 44), "car", Save.PaintColor(Save.Car));
            Txt(new Rect(card.x + 86, card.y + 20, 400, 56), def.name.ToUpper(), 36, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
            Txt(new Rect(card.x + 86, card.y + 62, card.width - 120, 40), def.perkText, 24, Muted, TextAnchor.MiddleLeft, F.Semi, 0f);
            if (Btn(new Rect(card.x + 24, card.y + 120, card.width - 48, 130), "DRIVE", Primary, "play", 58)) StartRun();
            float bw = (card.width - 48 - 16) * 0.5f;
            if (Btn(new Rect(card.x + 24, card.y + 276, bw, 110), "GARAGE", Blue, "car", 36)) { screen = Screen2.Garage; garageTab = 0; previewCar = Save.Car; }
            var mr = new Rect(card.x + 24 + bw + 16, card.y + 276, bw, 110);
            if (Btn(mr, "MISSIONS", Purple, "flag", 36)) screen = Screen2.Missions;
            int cl = Missions.Claimable;
            if (cl > 0)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.06f;
                var b = new Rect(mr.xMax - 34 * pulse, mr.y - 16 * pulse, 50 * pulse, 50 * pulse);
                RR(b, Red, b.width * 0.5f);
                RRLine(b, Color.white, b.width * 0.5f, 3f);
                Txt(b, cl.ToString(), 30, Color.white, TextAnchor.MiddleCenter, F.Bold, 0f);
            }

            if (dailyDay > 0) DailyPopup();
        }

        void DailyPopup()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0, 0, 0, 0.65f));
            var r = new Rect(40, VH * 0.5f - 300, VW - 80, 600);
            Panel(r, 34);
            Icon(new Rect(r.center.x - 55, r.y + 34, 110, 110), "gift", Gold);
            Txt(new Rect(r.x, r.y + 150, r.width, 64), "DAILY REWARD", 46, Color.white, TextAnchor.MiddleCenter, F.Title);
            int d = (dailyDay - 1) % 7 + 1;
            Txt(new Rect(r.x, r.y + 210, r.width, 40), "Day " + d + " of 7" + (dailyDay > 7 ? "  ·  streak " + dailyDay : "") + "  ·  come back tomorrow for more", 24, Muted, TextAnchor.MiddleCenter, F.Semi, 0f);
            float cw = (r.width - 60 - 6 * 10) / 7f;
            for (int i = 0; i < 7; i++)
            {
                var c = new Rect(r.x + 30 + i * (cw + 10), r.y + 270, cw, cw * 1.15f);
                bool got = i < d, today = i == d - 1;
                RR(c, today ? Gold : got ? new Color(1f, 0.77f, 0.19f, 0.35f) : new Color(1, 1, 1, 0.07f), 16);
                Txt(new Rect(c.x, c.y + 6, c.width, 30), "DAY " + (i + 1), 20, today ? Color.black : Muted, TextAnchor.MiddleCenter, F.Bold, 0f);
                if (got && !today) Icon(new Rect(c.center.x - 18, c.y + 40, 36, 36), "check", Color.white);
                else Icon(new Rect(c.center.x - 18, c.y + 40, 36, 36), i == 6 ? "gift" : "coin", today ? Color.black : Gold);
            }
            Icon(new Rect(r.center.x - 110, r.y + 405, 56, 56), "coin", Gold);
            Txt(new Rect(r.center.x - 46, r.y + 395, 220, 76), "+" + dailyCoins, 62, Gold, TextAnchor.MiddleLeft, F.Title);
            if (Btn(new Rect(r.x + 60, r.yMax - 120, r.width - 120, 96), "COLLECT", Green, "check", 40)) { dailyDay = 0; Sfx.I.Play("buy"); }
        }

        // ---------- garage ----------

        void BackFromGarage()
        {
            screen = Screen2.Title;
            previewCar = Save.Car;
            RefreshPlayerCar();
        }

        void GarageUI()
        {
            Header("GARAGE", BackFromGarage);
            int shown = previewCar >= 0 ? previewCar : Save.Car;
            float y0 = VH * 0.45f;
            var def = Cars.All[shown];
            Txt(new Rect(30, y0 - 128, VW - 60, 64), def.name.ToUpper(), 50, Color.white, TextAnchor.MiddleLeft, F.Title, 0.7f);
            Txt(new Rect(30, y0 - 72, VW - 60, 40), def.perkText, 26, new Color(1, 1, 1, 0.9f), TextAnchor.MiddleLeft, F.Semi, 0.7f);

            garageTab = Segmented(new Rect(24, y0 - 20, VW - 48, 76), new[] { "UPGRADES", "CARS", "PAINT" }, garageTab);
            var panel = new Rect(24, y0 + 72, VW - 48, VH - y0 - 92 - BotInset);
            Panel(panel, 28);
            if (garageTab == 0) UpgradesTab(panel);
            else if (garageTab == 1) CarsTab(panel);
            else PaintTab(panel);
        }

        static readonly string[] UpIcons = { "fuel", "wrench", "shield", "magnet", "bolt", "fuel" };
        static readonly Color[] UpCols = { Pal.H("F97316"), Pal.H("A3E635"), Pal.H("38BDF8"), Pal.H("F87171"), Pal.H("22D3EE"), Pal.H("FBBF24") };

        void UpgradesTab(Rect p)
        {
            float rowH = Mathf.Min(124, (p.height - 24) / 6f);
            for (int i = 0; i < 6; i++)
            {
                var u = (Up)i;
                int lvl = Save.Level(u);
                var r = new Rect(p.x + 14, p.y + 12 + i * rowH, p.width - 28, rowH - 10);
                RR(r, new Color(1, 1, 1, 0.04f), 18);
                var ic = new Rect(r.x + 12, r.y + (r.height - 64) * 0.5f, 64, 64);
                RR(ic, new Color(UpCols[i].r, UpCols[i].g, UpCols[i].b, 0.18f), 16);
                Icon(new Rect(ic.x + 12, ic.y + 12, 40, 40), UpIcons[i], UpCols[i]);
                Txt(new Rect(r.x + 92, r.y + 6, 330, 40), Upgrades.Names[i].ToUpper(), 30, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
                Txt(new Rect(r.x + 92, r.y + 40, 330, 32), Upgrades.Info[i], 22, Muted, TextAnchor.MiddleLeft, F.Semi, 0f);
                for (int k = 0; k < Upgrades.Max; k++)
                    RR(new Rect(r.x + 92 + k * 46, r.yMax - 24, 38, 10), k < lvl ? UpCols[i] : new Color(1, 1, 1, 0.12f), 5);
                var b = new Rect(r.xMax - 196, r.y + (r.height - 72) * 0.5f, 184, 72);
                if (lvl >= Upgrades.Max) { RR(b, new Color(1, 1, 1, 0.06f), 20); Txt(b, "MAXED", 28, Gold, TextAnchor.MiddleCenter, F.Bold, 0f); }
                else
                {
                    int cost = Upgrades.Cost(u, lvl);
                    if (Btn(b, cost.ToString("N0"), Green, "coin", 30, Save.Coins >= cost, 20))
                    {
                        Save.Coins -= cost; Save.SetLevel(u, lvl + 1); Sfx.I.Play("buy");
                    }
                }
            }
        }

        void CarsTab(Rect p)
        {
            int n = Cars.All.Length;
            float rowH = Mathf.Min(132, (p.height - 24) / n);
            for (int i = 0; i < n; i++)
            {
                var def = Cars.All[i];
                var r = new Rect(p.x + 14, p.y + 12 + i * rowH, p.width - 28, rowH - 10);
                bool sel = previewCar == i;
                RR(r, sel ? new Color(1f, 0.42f, 0.17f, 0.16f) : new Color(1, 1, 1, 0.04f), 18);
                if (sel) RRLine(r, new Color(1f, 0.42f, 0.17f, 0.7f), 18, 2f);
                if (GUI.Button(new Rect(r.x, r.y, r.width - 210, r.height), GUIContent.none, GUIStyle.none))
                {
                    previewCar = i; PreviewCar(i); Sfx.I.Play("click");
                }
                var ic = new Rect(r.x + 12, r.y + (r.height - 64) * 0.5f, 64, 64);
                RR(ic, new Color(0, 0, 0, 0.3f), 16);
                Icon(new Rect(ic.x + 8, ic.y + 8, 48, 48), Save.Owned(i) ? "car" : "lock", Save.Owned(i) ? Save.PaintColor(i) : Muted);
                Txt(new Rect(r.x + 92, r.y + 8, 300, 40), def.name.ToUpper(), 32, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
                Txt(new Rect(r.x + 92, r.y + 46, r.width - 310, r.height - 50), def.perkText, 22, Muted, TextAnchor.UpperLeft, F.Semi, 0f);
                var b = new Rect(r.xMax - 196, r.y + (r.height - 72) * 0.5f, 184, 72);
                if (Save.Car == i) { RR(b, new Color(1, 1, 1, 0.06f), 20); Txt(b, "IN USE", 28, Gold, TextAnchor.MiddleCenter, F.Bold, 0f); }
                else if (Save.Owned(i)) { if (Btn(b, "SELECT", Blue, null, 30, true, 20)) { Save.Car = i; previewCar = i; RefreshPlayerCar(); } }
                else if (Btn(b, def.price.ToString("N0"), Green, "coin", 30, Save.Coins >= def.price, 20))
                {
                    Save.Coins -= def.price; Save.Own(i); Save.Car = i; previewCar = i; RefreshPlayerCar(); Sfx.I.Play("buy");
                    Toast(def.name + " is yours!");
                }
            }
        }

        void PreviewCar(int i)
        {
            var mb = new MB();
            CarArt.Build(mb, Cars.All[i].body, Save.PaintColor(i), false);
            playerMF.sharedMesh = mb.Build("preview");
            BuildWheels(Cars.All[i].body);
        }

        void PaintTab(Rect p)
        {
            int car = Save.Car;
            Txt(new Rect(p.x + 24, p.y + 14, p.width - 48, 44), "PAINT FOR " + Cars.All[car].name.ToUpper(), 28, Muted, TextAnchor.MiddleLeft, F.Bold, 0f);
            int cols = 4;
            float gap = 14, cell = (p.width - 48 - gap * (cols - 1)) / cols;
            float ch = Mathf.Min(cell * 0.8f, (p.height - 130) / 3f - gap);
            int total = Cars.Paints.Length + 1;
            for (int i = 0; i < total; i++)
            {
                int paint = i - 1; // -1 = factory colour
                var r = new Rect(p.x + 24 + (i % cols) * (cell + gap), p.y + 70 + (i / cols) * (ch + gap), cell, ch);
                Color col = paint < 0 ? Cars.All[car].defaultPaint : Cars.Paints[paint];
                bool sel = Save.Paint(car) == paint;
                bool owned = paint < 0 || Save.PaintOwned(paint);
                RR(r, col, 18);
                GUI.DrawTexture(r, tGrad, ScaleMode.StretchToFill, true, 0, Color.white, 0, 18);
                RRLine(r, sel ? Color.white : new Color(1, 1, 1, 0.15f), 18, sel ? 5f : 2f);
                Color tc = col.grayscale > 0.6f ? new Color(0, 0, 0, 0.85f) : Color.white;
                if (sel) Icon(new Rect(r.center.x - 20, r.center.y - 26, 40, 40), "check", tc);
                else if (!owned) Icon(new Rect(r.center.x - 15, r.center.y - 30, 30, 30), "lock", tc);
                Txt(new Rect(r.x, r.yMax - 38, r.width, 32), paint < 0 ? "FACTORY" : owned ? "" : Cars.PaintPrice.ToString(), 22, tc, TextAnchor.MiddleCenter, F.Bold, 0f);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none))
                {
                    if (owned) { Save.SetPaint(car, paint); RefreshPlayerCar(); Sfx.I.Play("click"); }
                    else if (Save.Coins >= Cars.PaintPrice)
                    {
                        Save.Coins -= Cars.PaintPrice; Save.OwnPaint(paint); Save.SetPaint(car, paint); RefreshPlayerCar(); Sfx.I.Play("buy");
                    }
                    else Toast("Not enough coins");
                }
            }
            Txt(new Rect(p.x, p.yMax - 52, p.width, 40), "Bought paints work on every car", 22, Muted, TextAnchor.MiddleCenter, F.Semi, 0f);
        }

        // ---------- missions ----------

        static string MIcon(MKind k)
        {
            switch (k)
            {
                case MKind.Fuel: case MKind.NoFuelStretch: return "fuel";
                case MKind.CoinsRun: case MKind.CoinsTotal: return "coin";
                case MKind.NearMiss: return "bolt";
                case MKind.PowerUps: return "star";
                case MKind.Night: return "eye";
                case MKind.Overtake: return "car";
                default: return "road";
            }
        }

        void MissionsUI()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0.02f, 0.03f, 0.05f, 0.55f));
            Header("MISSIONS", () => screen = Screen2.Title);
            float y = TopInset + 140;
            for (int i = 0; i < Missions.Slots; i++)
            {
                var r = new Rect(24, y, VW - 48, 220);
                Panel(r, 28);
                bool done = Missions.Complete(i);
                var ic = new Rect(r.x + 24, r.y + 24, 76, 76);
                RR(ic, done ? new Color(0.13f, 0.77f, 0.37f, 0.2f) : new Color(0.55f, 0.36f, 0.96f, 0.2f), 20);
                Icon(new Rect(ic.x + 16, ic.y + 16, 44, 44), done ? "check" : MIcon(Missions.Kind(i)), done ? Green : Purple);
                Txt(new Rect(r.x + 120, r.y + 22, r.width - 144, 84), Missions.Text(i), 32, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
                int prog = Missions.Progress(i), tgt = Missions.Target(i);
                Bar(new Rect(r.x + 24, r.y + 128, r.width - 290, 22), prog / (float)tgt, done ? Green : Purple, new Color(1, 1, 1, 0.1f));
                Txt(new Rect(r.x + 24, r.y + 156, r.width - 290, 40), prog.ToString("N0") + " / " + tgt.ToString("N0"), 24, Muted, TextAnchor.MiddleLeft, F.Semi, 0f);
                var b = new Rect(r.xMax - 240, r.y + 120, 216, 80);
                if (done)
                {
                    if (Btn(b, "CLAIM", Gold * 0.95f, "coin", 32, true, 22)) { int got = Missions.Claim(i); Sfx.I.Play("buy"); Toast("+" + got + " coins"); }
                }
                else Pill(b, new Color(0, 0, 0, 0.3f), "coin", Gold, Missions.Reward(i).ToString(), 32, Gold);
                y += 244;
            }
            Txt(new Rect(0, y + 6, VW, 40), "MISSIONS COMPLETED: " + Missions.Done, 26, Color.white, TextAnchor.MiddleCenter, F.Bold);
            Txt(new Rect(60, y + 48, VW - 120, 70), "Each one you finish is replaced by a harder one with a bigger reward.", 24, Muted, TextAnchor.UpperCenter, F.Semi, 0f);
        }

        // ---------- settings ----------

        void SettingsUI()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0.02f, 0.03f, 0.05f, 0.55f));
            Header("SETTINGS", () => screen = Screen2.Title);
            var p = new Rect(24, TopInset + 140, VW - 48, 640);
            Panel(p, 28);
            float y = p.y + 20, rh = 96;
            SettingRow(p, ref y, rh, "sound", "Sound", Save.Sound, v => { Save.Sound = v; Sfx.I.ApplySettings(); });
            SettingRow(p, ref y, rh, "car", "Engine sound", Save.Music, v => Save.Music = v);
            SettingRow(p, ref y, rh, "vibrate", "Vibration", Save.Vibrate, v => Save.Vibrate = v);
            // camera and graphics
            RowLabel(p, y, rh, "camera", "Camera");
            Save.CamMode = Segmented(new Rect(p.xMax - 330, y + 14, 306, rh - 28), new[] { "CHASE", "DRIVER" }, Save.CamMode);
            y += rh;
            Fill(new Rect(p.x + 24, y, p.width - 48, 2), Line);
            RowLabel(p, y, rh, "star", "Graphics");
            int g = Segmented(new Rect(p.xMax - 330, y + 14, 306, rh - 28), new[] { "HIGH", "LOW" }, Save.HighGraphics ? 0 : 1);
            if ((g == 0) != Save.HighGraphics) { Save.HighGraphics = g == 0; Visuals.I.ApplyQuality(); }
            y += rh;
            Txt(new Rect(p.x + 24, y + 6, p.width - 48, 50), "Low graphics turns off shadows, reflections and glow for older phones.", 22, Muted, TextAnchor.UpperLeft, F.Semi, 0f);

            float sy = p.yMax + 30;
            Txt(new Rect(0, sy, VW, 40), "RUNS " + Save.Runs + "   ·   " + (Save.TotalMeters / 1000f).ToString("0.0") + " KM DRIVEN   ·   BEST " + Save.Best.ToString("N0") + " M", 26, Color.white, TextAnchor.MiddleCenter, F.Bold);
            Txt(new Rect(0, VH - BotInset - 100, VW, 36), GameInfo.Name.ToUpper() + "  ·  v" + Application.version + " BETA", 24, Muted, TextAnchor.MiddleCenter, F.Bold, 0f);
            Txt(new Rect(0, VH - BotInset - 64, VW, 32), "Fonts: Russo One, Rajdhani (SIL Open Font License)", 20, new Color(1, 1, 1, 0.4f), TextAnchor.MiddleCenter, F.Semi, 0f);
        }

        void RowLabel(Rect p, float y, float rh, string icon, string label)
        {
            Icon(new Rect(p.x + 28, y + (rh - 40) * 0.5f, 40, 40), icon, Muted);
            Txt(new Rect(p.x + 86, y, 300, rh), label, 32, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
        }

        void SettingRow(Rect p, ref float y, float rh, string icon, string label, bool v, System.Action<bool> changed)
        {
            RowLabel(p, y, rh, icon, label);
            bool nv = Switch(new Rect(p.xMax - 130, y + (rh - 52) * 0.5f, 100, 52), v);
            y += rh;
            Fill(new Rect(p.x + 24, y, p.width - 48, 2), Line);
            if (nv != v) changed(nv);
        }

        // ---------- HUD ----------

        Rect PauseRect => new Rect(VW - 104, TopInset + 18, 84, 84);
        Rect CamRect => new Rect(VW - 104, TopInset + 116, 84, 84);

        bool OverPauseButton(Vector2 screenPos)
        {
            // screenPos is in pixels, origin bottom-left
            var v = new Vector2(screenPos.x / ui, (Screen.height - screenPos.y) / ui);
            return PauseRect.Contains(v) || CamRect.Contains(v);
        }

        void HudUI()
        {
            float top = TopInset + 18;
            GUI.DrawTexture(new Rect(0, 0, VW, top + 230), tShade, ScaleMode.StretchToFill, true, 0, new Color(1, 1, 1, 0.55f), 0, 0);

            // coins
            Pill(new Rect(20, top + 10, 200, 64), Ink, "coin", Gold, Mathf.FloorToInt(coinsRun).ToString("N0"), 34, Gold);
            // distance
            Txt(new Rect(0, top - 4, VW, 84), ((int)dist).ToString("N0"), 70, Color.white, TextAnchor.MiddleCenter, F.Title, 0.6f);
            Txt(new Rect(0, top + 70, VW, 34), "METRES" + (Save.Best > 0 ? "   ·   BEST " + Save.Best.ToString("N0") : ""), 22, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleCenter, F.Bold, 0.5f);
            // buttons
            if (screen == Screen2.Run && !crashed)
            {
                if (Btn(PauseRect, "", Ink, "pause", 30, true, 24)) screen = Screen2.Pause;
                if (Btn(CamRect, "", Ink, FirstPerson ? "car" : "eye", 30, true, 24)) ToggleCamera();
            }

            // fuel gauge
            float fk = tank > 0 ? fuel / tank : 0f;
            bool low = fk < 0.25f;
            var fr = new Rect(120, top + 124, VW - 360, 30);
            Color fc = low ? (Mathf.Repeat(Time.time, 0.5f) < 0.25f ? Red : Pal.H("FB923C")) : Color.Lerp(Pal.H("F59E0B"), Green, Mathf.InverseLerp(0.25f, 0.8f, fk));
            var fb = new Rect(20, top + 110, VW - 236, 58);
            RR(fb, Ink, 29);
            Icon(new Rect(fb.x + 16, fb.y + 11, 36, 36), "fuel", low ? fc : Color.white);
            Bar(new Rect(fb.x + 64, fb.y + 17, fb.width - 150, 24), fk, fc, new Color(1, 1, 1, 0.1f));
            Txt(new Rect(fb.xMax - 84, fb.y, 70, fb.height), Mathf.CeilToInt(fk * 100f) + "%", 28, low ? fc : Color.white, TextAnchor.MiddleRight, F.Bold, 0f);
            if (low && !outOfFuel)
                Pill(new Rect(VW * 0.5f - 120, top + 184, 240, 52), new Color(0.94f, 0.27f, 0.27f, 0.9f), "fuel", Color.white, "LOW FUEL", 28, Color.white);

            Speedo(new Rect(VW - 236, VH - BotInset - 252, 220, 220));

            // power-ups bottom-left
            float py = VH - BotInset - 90;
            if (nitroT > 0f) { PowerChip(py, "bolt", "NITRO", nitroT / Upgrades.NitroTime, Cyan); py -= 76; }
            if (magnetT > 0f) { PowerChip(py, "magnet", "MAGNET", magnetT / Upgrades.MagnetTime, Pal.H("F87171")); py -= 76; }
            if (shieldT > 0f) { PowerChip(py, "shield", "SHIELD", shieldT / Upgrades.ShieldTime, Pal.H("60A5FA")); py -= 76; }

            if (combo >= 2)
            {
                float s = 1f + Mathf.Max(0f, 0.25f - (4f - comboT)) * 1.2f;
                Txt(new Rect(0, top + 240, VW, 70), "COMBO ×" + combo, Mathf.RoundToInt(46 * s), Pal.H("FDE047"), TextAnchor.MiddleCenter, F.Title, 0.6f);
            }

            // floating popups
            foreach (var p in popups)
            {
                Vector3 sp = cam.WorldToScreenPoint(p.pos);
                if (sp.z < 0) continue;
                float a = 1f - Mathf.Clamp01((p.t - 0.7f) / 0.4f);
                float sc = 1f + Mathf.Max(0f, 0.2f - p.t) * 2.5f;
                var c = p.col; c.a = a;
                Txt(new Rect(sp.x / ui - 300, (Screen.height - sp.y) / ui - 30, 600, 60), p.text, Mathf.RoundToInt(40 * sc), c, TextAnchor.MiddleCenter, F.Title, 0.7f);
            }

            if (tutorialT > 0f && !crashed)
            {
                float a = Mathf.Clamp01(tutorialT);
                var r = new Rect(40, VH * 0.52f, VW - 80, 220);
                Panel(r, 28, a);
                float sw = Mathf.Sin(Time.time * 3f) * 70f;
                Icon(new Rect(r.center.x - 40 + sw, r.y + 22, 80, 80), "hand", new Color(1, 1, 1, a));
                Icon(new Rect(r.x + 60, r.y + 40, 44, 44), "back", new Color(1, 1, 1, a * 0.7f));
                GUI.DrawTexture(new Rect(r.xMax - 104, r.y + 40, 44, 44), Icons.Get("play"), ScaleMode.ScaleToFit, true, 0, new Color(1, 1, 1, a * 0.7f), 0, 0);
                Txt(new Rect(r.x, r.y + 110, r.width, 46), "SWIPE TO CHANGE LANES", 34, new Color(1, 1, 1, a), TextAnchor.MiddleCenter, F.Bold, 0f);
                Txt(new Rect(r.x + 30, r.y + 154, r.width - 60, 56), "Grab red fuel cans before the tank runs dry. Pass cars close for bonus coins.", 23, new Color(0.64f, 0.68f, 0.75f, a), TextAnchor.UpperCenter, F.Semi, 0f);
            }

            if (outOfFuel && !crashed) BigBanner("OUT OF FUEL", Pal.H("FB923C"));
            if (crashed) BigBanner("CRASH!", Red);
        }

        void BigBanner(string t, Color c)
        {
            var r = new Rect(0, VH * 0.4f, VW, 120);
            Fill(r, new Color(0, 0, 0, 0.45f));
            Fill(new Rect(0, r.y, VW, 4), c);
            Fill(new Rect(0, r.yMax - 4, VW, 4), c);
            Txt(r, t, 76, c, TextAnchor.MiddleCenter, F.Title, 0.6f);
        }

        void PowerChip(float y, string icon, string name, float k, Color c)
        {
            var r = new Rect(20, y, 240, 62);
            RR(r, Ink, 31);
            var ic = new Rect(r.x + 7, r.y + 7, 48, 48);
            RR(ic, c, 24);
            Icon(new Rect(ic.x + 9, ic.y + 9, 30, 30), icon, Color.black);
            Txt(new Rect(r.x + 66, r.y + 2, 160, 34), name, 24, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
            Bar(new Rect(r.x + 66, r.y + 38, 156, 10), k, c, new Color(1, 1, 1, 0.12f));
        }

        void Speedo(Rect r)
        {
            RR(r, new Color(0.04f, 0.05f, 0.08f, 0.72f), r.width * 0.5f);
            RRLine(r, new Color(1, 1, 1, 0.08f), r.width * 0.5f, 2f);
            var inner = new Rect(r.x + 10, r.y + 10, r.width - 20, r.height - 20);
            GUI.DrawTexture(inner, Icons.Dial(), ScaleMode.ScaleToFit, true, 0, new Color(1, 1, 1, 0.55f), 0, 0);
            float kmh = speed * 3.6f;
            float k = Mathf.Clamp01(kmh / 300f);
            Color acc = nitroT > 0f ? Cyan : Primary;
            // lit arc
            Vector2 c = r.center;
            float rad = inner.width * 0.455f;
            int dots = 54;
            for (int i = 0; i <= dots; i++)
            {
                float t = i / (float)dots;
                if (t > k) break;
                float a = (225f - t * 270f) * Mathf.Deg2Rad;
                var p = c + new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * rad;
                RR(new Rect(p.x - 4, p.y - 4, 8, 8), acc, 4);
            }
            // needle
            float na = (225f - k * 270f) * Mathf.Deg2Rad;
            var nd = new Vector2(Mathf.Cos(na), -Mathf.Sin(na));
            for (int i = 0; i < 14; i++)
            {
                float t = 0.18f + i / 14f * 0.62f;
                float s = Mathf.Lerp(7f, 3.5f, i / 13f);
                var p = c + nd * rad * t;
                RR(new Rect(p.x - s * 0.5f, p.y - s * 0.5f, s, s), acc, s * 0.5f);
            }
            RR(new Rect(c.x - 9, c.y - 9, 18, 18), Color.white, 9);
            Txt(new Rect(r.x, r.y + r.height * 0.52f, r.width, 54), Mathf.RoundToInt(kmh).ToString(), 48, Color.white, TextAnchor.MiddleCenter, F.Title, 0.4f);
            Txt(new Rect(r.x, r.y + r.height * 0.52f + 44, r.width, 30), "KM/H", 20, Muted, TextAnchor.MiddleCenter, F.Bold, 0f);
            int gear = Sfx.I != null ? Sfx.I.Gear : 1;
            var gp = new Rect(c.x - 26, r.y + r.height * 0.24f, 52, 40);
            RR(gp, new Color(1, 1, 1, 0.1f), 12);
            Txt(gp, crashed || outOfFuel && speed < 1f ? "N" : gear.ToString(), 28, acc, TextAnchor.MiddleCenter, F.Title, 0f);
        }

        void PauseUI()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0.02f, 0.03f, 0.05f, 0.7f));
            var r = new Rect(50, VH * 0.5f - 330, VW - 100, 640);
            Panel(r, 34);
            Txt(new Rect(r.x, r.y + 30, r.width, 80), "PAUSED", 64, Color.white, TextAnchor.MiddleCenter, F.Title);
            Txt(new Rect(r.x, r.y + 104, r.width, 36), ((int)dist).ToString("N0") + " m  ·  " + Mathf.FloorToInt(coinsRun) + " coins", 26, Muted, TextAnchor.MiddleCenter, F.Bold, 0f);
            float bx = r.x + 40, bw = r.width - 80;
            if (Btn(new Rect(bx, r.y + 170, bw, 112), "RESUME", Green, "play", 44)) screen = Screen2.Run;
            if (Btn(new Rect(bx, r.y + 306, bw, 92), FirstPerson ? "CHASE CAMERA" : "DRIVER'S VIEW", Blue, "camera", 32)) ToggleCamera();
            if (Btn(new Rect(bx, r.y + 418, bw, 92), Save.Sound ? "SOUND ON" : "SOUND OFF", Slate, "sound", 32)) { Save.Sound = !Save.Sound; Sfx.I.ApplySettings(); }
            if (Btn(new Rect(bx, r.y + 530, bw, 80), "END RUN", Red, null, 30)) { endReason = "You stopped"; EndRun(); }
        }

        // ---------- game over ----------

        void OverUI()
        {
            overT += Time.deltaTime;
            Fill(new Rect(0, 0, VW, VH), new Color(0.02f, 0.03f, 0.05f, 0.6f));
            float top = TopInset + 70;
            bool crash = endReason == "Crashed";
            Color rc = crash ? Red : endReason == "Out of fuel" ? Pal.H("FB923C") : Muted;
            Pill(new Rect(VW * 0.5f - 160, top, 320, 60), new Color(rc.r, rc.g, rc.b, 0.2f), crash ? "car" : "fuel", rc, endReason.ToUpper(), 28, rc);
            float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(overT * 1.5f));
            Txt(new Rect(0, top + 76, VW, 130), Mathf.RoundToInt(dist * k).ToString("N0"), 118, Color.white, TextAnchor.MiddleCenter, F.Title, 0.6f);
            Txt(new Rect(0, top + 196, VW, 40), "METRES", 28, Muted, TextAnchor.MiddleCenter, F.Bold, 0f);
            if (NewBest)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 5f) * 0.04f;
                var b = new Rect(VW * 0.5f - 150 * pulse, top + 246, 300 * pulse, 60 * pulse);
                Pill(b, Gold, "trophy", Color.black, "NEW BEST!", 32, Color.black);
            }
            else Txt(new Rect(0, top + 246, VW, 50), "BEST  " + Save.Best.ToString("N0") + " m", 30, Color.white, TextAnchor.MiddleCenter, F.Bold);

            var r = new Rect(30, top + 340, VW - 60, 380);
            Panel(r, 30);
            Icon(new Rect(r.center.x - 120, r.y + 34, 64, 64), "coin", Gold);
            Txt(new Rect(r.center.x - 44, r.y + 20, 300, 90), "+" + Mathf.RoundToInt(earned * k), 76, Gold, TextAnchor.MiddleLeft, F.Title, 0.4f);
            string[][] rows =
            {
                new[] { "bolt", "Near misses", nearMisses.ToString() },
                new[] { "car", "Cars overtaken", overtakes.ToString() },
                new[] { "fuel", "Fuel cans", fuelCans.ToString() },
                new[] { "star", "Power-ups", powerUsed.ToString() },
            };
            for (int i = 0; i < rows.Length; i++)
            {
                float y = r.y + 130 + i * 60;
                Fill(new Rect(r.x + 30, y, r.width - 60, 2), Line);
                Icon(new Rect(r.x + 40, y + 14, 34, 34), rows[i][0], Muted);
                Txt(new Rect(r.x + 90, y + 2, 300, 58), rows[i][1], 28, Color.white, TextAnchor.MiddleLeft, F.Semi, 0f);
                Txt(new Rect(r.xMax - 240, y + 2, 200, 58), rows[i][2], 32, Color.white, TextAnchor.MiddleRight, F.Bold, 0f);
            }

            int cl = Missions.Claimable;
            if (cl > 0) Pill(new Rect(VW * 0.5f - 230, r.yMax + 18, 460, 56), new Color(0.55f, 0.36f, 0.96f, 0.3f), "flag", Pal.H("C4B5FD"), cl + (cl == 1 ? " MISSION" : " MISSIONS") + " READY TO CLAIM", 26, Color.white);

            float by = VH - BotInset - 250;
            if (Btn(new Rect(30, by, VW - 60, 120), "DRIVE AGAIN", Primary, "play", 50)) { overT = 0f; StartRun(); }
            float bw = (VW - 60 - 16) * 0.5f;
            if (Btn(new Rect(30, by + 140, bw, 92), "GARAGE", Blue, "car", 32)) { overT = 0f; ClearRun(); screen = Screen2.Garage; garageTab = 0; previewCar = Save.Car; }
            if (Btn(new Rect(30 + bw + 16, by + 140, bw, 92), cl > 0 ? "MISSIONS" : "MENU", cl > 0 ? Purple : Slate, cl > 0 ? "flag" : "back", 32))
            {
                overT = 0f; ClearRun();
                screen = cl > 0 ? Screen2.Missions : Screen2.Title;
            }
        }

        // ---------- toasts and rain ----------

        void DrawToasts()
        {
            if (toasts.Count == 0) return;
            float a = Mathf.Clamp01(Mathf.Min(toastT * 6f, (2.4f - toastT) * 3f));
            var st = St(28, TextAnchor.MiddleCenter, F.Bold);
            float w = Mathf.Min(VW - 60, st.CalcSize(new GUIContent(toasts[0])).x + 80);
            var r = new Rect(VW * 0.5f - w * 0.5f, TopInset + 250 - (1f - a) * 20f, w, 66);
            RR(new Rect(r.x, r.y + 6, r.width, r.height), new Color(0, 0, 0, 0.3f * a), 33);
            RR(r, new Color(0.09f, 0.11f, 0.15f, 0.95f * a), 33);
            RRLine(r, new Color(1f, 0.42f, 0.17f, 0.6f * a), 33, 2f);
            Txt(r, toasts[0], 28, new Color(1, 1, 1, a), TextAnchor.MiddleCenter, F.Bold, 0f);
        }

        struct Drop { public float x, y, v, s; }
        readonly List<Drop> drops = new List<Drop>();

        void DrawRain()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (rainK < 0.02f) { drops.Clear(); return; }
            int want = (int)(110 * rainK);
            while (drops.Count < want) drops.Add(new Drop { x = Random.value * VW, y = Random.value * VH, v = 1500f + Random.value * 900f, s = 30f + Random.value * 46f });
            float dt = Time.deltaTime;
            var col = new Color(0.82f, 0.9f, 1f, 0.28f * rainK);
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i];
                d.y += d.v * dt; d.x -= d.v * dt * 0.12f;
                if (i >= want) { drops.RemoveAt(i); continue; }
                if (d.y > VH) { d.y = -d.s; d.x = Random.value * VW * 1.1f; }
                drops[i] = d;
                GUI.DrawTexture(new Rect(d.x, d.y, 2.5f, d.s), tWhite, ScaleMode.StretchToFill, true, 0, col, 0, 1.2f);
            }
        }
    }
}
