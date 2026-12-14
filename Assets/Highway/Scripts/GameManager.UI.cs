using System.Collections.Generic;
using UnityEngine;

namespace Highway
{
    /// <summary>All screens and the HUD (IMGUI, laid out on a 720-wide virtual portrait canvas).</summary>
    public partial class GameManager
    {
        float ui = 1f;
        float VW => Screen.width / ui;
        float VH => Screen.height / ui;
        float TopInset => (Screen.height - Screen.safeArea.yMax) / ui;
        float BotInset => Screen.safeArea.yMin / ui;

        Texture2D tWhite, tRound;
        readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();
        int garageTab;
        int previewCar = -1;
        int dailyDay, dailyCoins;
        float overT;

        static readonly Color Panel = new Color(0.07f, 0.09f, 0.14f, 0.88f);
        static readonly Color Accent = Pal.H("FFB300"), Good = Pal.H("43A047"), Bad = Pal.H("E53935"), Blue = Pal.H("1E88E5"), Grey = Pal.H("546E7A");

        void InitUI()
        {
            tWhite = new Texture2D(1, 1); tWhite.SetPixel(0, 0, Color.white); tWhite.Apply();
            // rounded rectangle texture for 9-slice style drawing
            int s = 32;
            tRound = new Texture2D(s, s) { wrapMode = TextureWrapMode.Clamp };
            float rad = 12f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Max(rad - x - 0.5f, x + 0.5f - (s - rad))), dy = Mathf.Max(0, Mathf.Max(rad - y - 0.5f, y + 0.5f - (s - rad)));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    tRound.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(rad - d + 0.5f)));
                }
            tRound.Apply();
            dailyDay = Save.ClaimDaily(out dailyCoins);
        }

        GUIStyle S(int size, TextAnchor a = TextAnchor.MiddleCenter, bool bold = true)
        {
            int key = size * 100 + (int)a * 2 + (bold ? 1 : 0);
            if (!styles.TryGetValue(key, out var st))
            {
                st = new GUIStyle(GUI.skin.label) { fontSize = size, alignment = a, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, wordWrap = true, clipping = TextClipping.Overflow };
                st.normal.textColor = Color.white;
                styles[key] = st;
            }
            return st;
        }

        void Box(Rect r, Color c)
        {
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(r, tRound, ScaleMode.StretchToFill, true, 0, c, 0, 14f);
            GUI.color = old;
        }

        void Fill(Rect r, Color c)
        {
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(r, tWhite);
            GUI.color = old;
        }

        void Text(Rect r, string t, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter, bool bold = true, bool shadow = true)
        {
            var st = S(size, a, bold);
            if (shadow)
            {
                st.normal.textColor = new Color(0, 0, 0, 0.55f * c.a);
                GUI.Label(new Rect(r.x + 2, r.y + 3, r.width, r.height), t, st);
            }
            st.normal.textColor = c;
            GUI.Label(r, t, st);
            st.normal.textColor = Color.white;
        }

        bool Btn(Rect r, string t, Color bg, int size = 34, bool enabled = true)
        {
            Color c = enabled ? bg : Color.Lerp(bg, Grey, 0.7f);
            Box(new Rect(r.x, r.y + 5, r.width, r.height), c * 0.6f + new Color(0, 0, 0, 0.4f));
            bool held = enabled && r.Contains(Event.current.mousePosition) && Input.GetMouseButton(0);
            Box(held ? new Rect(r.x, r.y + 4, r.width, r.height) : r, c);
            Text(held ? new Rect(r.x, r.y + 4, r.width, r.height) : r, t, size, enabled ? Color.white : new Color(1, 1, 1, 0.6f));
            if (GUI.Button(r, GUIContent.none, GUIStyle.none) && enabled) { Sfx.I.Play("click"); return true; }
            return false;
        }

        void CoinsBadge(float y, int coins)
        {
            var r = new Rect(VW - 250, y, 230, 64);
            Box(r, Panel);
            DrawCoin(new Vector2(r.x + 36, r.y + 32), 20);
            Text(new Rect(r.x + 60, r.y, r.width - 72, r.height), coins.ToString("N0"), 34, Accent, TextAnchor.MiddleRight);
        }

        void DrawCoin(Vector2 c, float rad)
        {
            Box(new Rect(c.x - rad, c.y - rad, rad * 2, rad * 2), Pal.H("FFA000"));
            Box(new Rect(c.x - rad * 0.68f, c.y - rad * 0.68f, rad * 1.36f, rad * 1.36f), Pal.H("FFD54F"));
        }

        void Bar(Rect r, float k, Color c, Color back)
        {
            Box(r, back);
            if (k > 0.001f) Box(new Rect(r.x, r.y, Mathf.Max(r.height, r.width * Mathf.Clamp01(k)), r.height), c);
        }

        void OnGUI()
        {
            ui = Mathf.Min(Screen.width / 720f, Screen.height / 1280f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(ui, ui, 1f));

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
            float top = TopInset + 20;
            CoinsBadge(top, Save.Coins);
            Text(new Rect(0, top + 110, VW, 90), "ENDLESS", 78, Accent);
            Text(new Rect(0, top + 185, VW, 90), "HIGHWAY DODGE", 64, Color.white);
            Text(new Rect(0, top + 262, VW, 50), GameInfo.Tagline, 28, new Color(1, 1, 1, 0.85f), TextAnchor.MiddleCenter, false);
            if (Save.Best > 0) Text(new Rect(0, top + 315, VW, 44), "Best: " + Save.Best.ToString("N0") + " m", 30, Color.white);

            float y = VH - BotInset - 470;
            if (Btn(new Rect(VW * 0.5f - 240, y, 480, 120), "DRIVE", Good, 56)) StartRun();
            y += 150;
            if (Btn(new Rect(VW * 0.5f - 240, y, 230, 96), "GARAGE", Blue, 34)) { screen = Screen2.Garage; garageTab = 0; previewCar = Save.Car; }
            int cl = Missions.Claimable;
            if (Btn(new Rect(VW * 0.5f + 10, y, 230, 96), "MISSIONS", Pal.H("8E24AA"), 34)) screen = Screen2.Missions;
            if (cl > 0)
            {
                var b = new Rect(VW * 0.5f + 205, y - 16, 48, 48);
                Box(b, Bad);
                Text(b, cl.ToString(), 28, Color.white);
            }
            y += 120;
            if (Btn(new Rect(VW * 0.5f - 120, y, 240, 80), "SETTINGS", Grey, 30)) screen = Screen2.Settings;

            if (dailyDay > 0) DailyPopup();
        }

        void DailyPopup()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0, 0, 0, 0.6f));
            var r = new Rect(VW * 0.5f - 300, VH * 0.5f - 230, 600, 460);
            Box(r, Panel);
            Text(new Rect(r.x, r.y + 30, r.width, 60), "DAILY REWARD", 46, Accent);
            int d = (dailyDay - 1) % 7 + 1;
            Text(new Rect(r.x, r.y + 95, r.width, 44), "Day " + d + " of 7" + (dailyDay > 7 ? "  (streak " + dailyDay + ")" : ""), 30, Color.white, TextAnchor.MiddleCenter, false);
            for (int i = 0; i < 7; i++)
            {
                var c = new Rect(r.x + 40 + i * 76, r.y + 160, 64, 64);
                Box(c, i < d ? Accent : new Color(1, 1, 1, 0.15f));
                Text(c, (i + 1).ToString(), 28, i < d ? Color.black : Color.white, TextAnchor.MiddleCenter, true, false);
            }
            DrawCoin(new Vector2(r.x + r.width * 0.5f - 90, r.y + 285), 26);
            Text(new Rect(r.x + r.width * 0.5f - 50, r.y + 255, 200, 60), "+" + dailyCoins, 48, Accent, TextAnchor.MiddleLeft);
            if (Btn(new Rect(r.x + 150, r.y + 350, 300, 84), "COLLECT", Good, 36)) { dailyDay = 0; Sfx.I.Play("buy"); }
        }

        // ---------- garage ----------

        void TopBar(string title)
        {
            float top = TopInset + 20;
            if (Btn(new Rect(20, top, 120, 64), "BACK", Grey, 28)) BackFromGarage();
            Text(new Rect(150, top, VW - 420, 64), title, 40, Color.white);
            CoinsBadge(top, Save.Coins);
        }

        void BackFromGarage()
        {
            screen = Screen2.Title;
            if (previewCar >= 0 && previewCar != Save.Car) { previewCar = Save.Car; }
            RefreshPlayerCar();
        }

        void GarageUI()
        {
            TopBar("GARAGE");
            float y0 = VH * 0.44f;
            string[] tabs = { "UPGRADES", "CARS", "PAINT" };
            float tw = (VW - 60) / 3f;
            for (int i = 0; i < 3; i++)
                if (Btn(new Rect(20 + i * (tw + 10), y0, tw, 70), tabs[i], garageTab == i ? Accent : Grey, 28)) garageTab = i;
            var panel = new Rect(20, y0 + 90, VW - 40, VH - y0 - 110 - BotInset);
            Box(panel, Panel);
            if (garageTab == 0) UpgradesTab(panel);
            else if (garageTab == 1) CarsTab(panel);
            else PaintTab(panel);
        }

        void UpgradesTab(Rect p)
        {
            float rowH = Mathf.Min(118, (p.height - 20) / 6f);
            for (int i = 0; i < 6; i++)
            {
                var u = (Up)i;
                int lvl = Save.Level(u);
                var r = new Rect(p.x + 16, p.y + 10 + i * rowH, p.width - 32, rowH - 8);
                Text(new Rect(r.x + 8, r.y + 4, 360, 40), Upgrades.Names[i], 32, Color.white, TextAnchor.MiddleLeft);
                Text(new Rect(r.x + 8, r.y + 42, 380, 34), Upgrades.Info[i], 22, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, false, false);
                for (int k = 0; k < Upgrades.Max; k++)
                    Box(new Rect(r.x + 8 + k * 46, r.y + r.height - 22, 38, 14), k < lvl ? Accent : new Color(1, 1, 1, 0.18f));
                var b = new Rect(r.xMax - 210, r.y + (r.height - 76) * 0.5f, 200, 76);
                if (lvl >= Upgrades.Max) { Box(b, new Color(1, 1, 1, 0.1f)); Text(b, "MAX", 32, Accent); }
                else
                {
                    int cost = Upgrades.Cost(u, lvl);
                    if (Btn(b, cost.ToString("N0"), Good, 32, Save.Coins >= cost))
                    {
                        Save.Coins -= cost; Save.SetLevel(u, lvl + 1); Sfx.I.Play("buy");
                    }
                }
            }
        }

        void CarsTab(Rect p)
        {
            int n = Cars.All.Length;
            float rowH = Mathf.Min(130, (p.height - 20) / n);
            for (int i = 0; i < n; i++)
            {
                var def = Cars.All[i];
                var r = new Rect(p.x + 12, p.y + 10 + i * rowH, p.width - 24, rowH - 8);
                if (previewCar == i) Box(r, new Color(1, 0.7f, 0.1f, 0.18f));
                if (GUI.Button(new Rect(r.x, r.y, r.width - 220, r.height), GUIContent.none, GUIStyle.none))
                {
                    previewCar = i; PreviewCar(i); Sfx.I.Play("click");
                }
                Box(new Rect(r.x + 10, r.y + 14, 22, r.height - 28), Save.PaintColor(i));
                Text(new Rect(r.x + 46, r.y + 6, 380, 42), def.name, 34, Color.white, TextAnchor.MiddleLeft);
                Text(new Rect(r.x + 46, r.y + 46, r.width - 280, r.height - 50), def.perkText, 22, new Color(1, 1, 1, 0.75f), TextAnchor.UpperLeft, false, false);
                var b = new Rect(r.xMax - 200, r.y + (r.height - 76) * 0.5f, 190, 76);
                if (Save.Car == i) { Box(b, new Color(1, 1, 1, 0.1f)); Text(b, "DRIVING", 28, Accent); }
                else if (Save.Owned(i)) { if (Btn(b, "SELECT", Blue, 30)) { Save.Car = i; previewCar = i; RefreshPlayerCar(); } }
                else if (Btn(b, def.price.ToString("N0"), Good, 30, Save.Coins >= def.price))
                {
                    Save.Coins -= def.price; Save.Own(i); Save.Car = i; previewCar = i; RefreshPlayerCar(); Sfx.I.Play("buy");
                    Toast(def.name + " is yours!");
                }
            }
        }

        void PreviewCar(int i)
        {
            var mb = new MB();
            CarArt.Build(mb, Cars.All[i].body, Save.PaintColor(i));
            playerMF.sharedMesh = mb.Build("preview");
        }

        void PaintTab(Rect p)
        {
            int car = Save.Car;
            Text(new Rect(p.x, p.y + 12, p.width, 44), "Paint for " + Cars.All[car].name, 30, Color.white);
            int cols = 4;
            float cell = (p.width - 40) / cols;
            int total = Cars.Paints.Length + 1;
            for (int i = 0; i < total; i++)
            {
                int paint = i - 1; // -1 = factory
                float x = p.x + 20 + (i % cols) * cell, y = p.y + 70 + (i / cols) * (cell * 0.78f);
                var r = new Rect(x + 8, y, cell - 16, cell * 0.78f - 16);
                Color col = paint < 0 ? Cars.All[car].defaultPaint : Cars.Paints[paint];
                bool sel = Save.Paint(car) == paint;
                if (sel) Box(new Rect(r.x - 6, r.y - 6, r.width + 12, r.height + 12), Accent);
                Box(r, col);
                bool owned = paint < 0 || Save.PaintOwned(paint);
                Color tc = col.grayscale > 0.6f ? Color.black : Color.white;
                Text(new Rect(r.x, r.y + r.height - 44, r.width, 40), paint < 0 ? "FACTORY" : owned ? "" : Cars.PaintPrice.ToString(), 24, tc, TextAnchor.MiddleCenter, true, false);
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
            Text(new Rect(p.x, p.yMax - 60, p.width, 44), "Bought paints work on every car.", 22, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter, false, false);
        }

        // ---------- missions ----------

        void MissionsUI()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0, 0, 0, 0.35f));
            float top = TopInset + 20;
            if (Btn(new Rect(20, top, 120, 64), "BACK", Grey, 28)) screen = Screen2.Title;
            Text(new Rect(150, top, VW - 420, 64), "MISSIONS", 40, Color.white);
            CoinsBadge(top, Save.Coins);

            float y = top + 120;
            for (int i = 0; i < Missions.Slots; i++)
            {
                var r = new Rect(30, y, VW - 60, 210);
                Box(r, Panel);
                Text(new Rect(r.x + 24, r.y + 18, r.width - 48, 80), Missions.Text(i), 34, Color.white, TextAnchor.UpperLeft);
                int prog = Missions.Progress(i), tgt = Missions.Target(i);
                Bar(new Rect(r.x + 24, r.y + 110, r.width - 290, 30), prog / (float)tgt, Good, new Color(1, 1, 1, 0.15f));
                Text(new Rect(r.x + 24, r.y + 146, r.width - 290, 40), prog.ToString("N0") + " / " + tgt.ToString("N0"), 26, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleLeft, false, false);
                var b = new Rect(r.xMax - 240, r.y + 96, 216, 90);
                if (Missions.Complete(i))
                {
                    if (Btn(b, "CLAIM " + Missions.Reward(i), Accent, 30)) { int got = Missions.Claim(i); Sfx.I.Play("buy"); Toast("+" + got + " coins"); }
                }
                else
                {
                    DrawCoin(new Vector2(b.x + 50, b.center.y), 20);
                    Text(new Rect(b.x + 80, b.y, 140, b.height), Missions.Reward(i).ToString(), 34, Accent, TextAnchor.MiddleLeft);
                }
                y += 235;
            }
            Text(new Rect(0, y + 10, VW, 44), "Missions completed: " + Missions.Done, 28, new Color(1, 1, 1, 0.8f));
            Text(new Rect(40, y + 60, VW - 80, 80), "Each one you finish is replaced by a slightly harder one with a bigger reward.", 24, new Color(1, 1, 1, 0.6f), TextAnchor.UpperCenter, false);
        }

        // ---------- settings ----------

        void SettingsUI()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0, 0, 0, 0.35f));
            float top = TopInset + 20;
            if (Btn(new Rect(20, top, 120, 64), "BACK", Grey, 28)) screen = Screen2.Title;
            Text(new Rect(150, top, VW - 300, 64), "SETTINGS", 40, Color.white);
            float y = top + 140;
            if (Btn(new Rect(VW * 0.5f - 250, y, 500, 96), "Sound: " + (Save.Sound ? "ON" : "OFF"), Save.Sound ? Good : Grey, 34)) { Save.Sound = !Save.Sound; Sfx.I.ApplySettings(); }
            y += 120;
            if (Btn(new Rect(VW * 0.5f - 250, y, 500, 96), "Engine sound: " + (Save.Music ? "ON" : "OFF"), Save.Music ? Good : Grey, 34)) Save.Music = !Save.Music;
            y += 120;
            if (Btn(new Rect(VW * 0.5f - 250, y, 500, 96), "Vibration: " + (Save.Vibrate ? "ON" : "OFF"), Save.Vibrate ? Good : Grey, 34)) Save.Vibrate = !Save.Vibrate;
            y += 150;
            Text(new Rect(0, y, VW, 40), "Runs: " + Save.Runs + "    Total driven: " + (Save.TotalMeters / 1000f).ToString("0.0") + " km", 26, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleCenter, false);
            Text(new Rect(0, VH - BotInset - 70, VW, 40), GameInfo.Name + "  v" + Application.version, 24, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter, false);
        }

        // ---------- HUD ----------

        bool OverPauseButton(Vector2 screenPos)
        {
            // screenPos is in pixels, origin bottom-left
            float x = screenPos.x / ui, y = (Screen.height - screenPos.y) / ui;
            return PauseRect.Contains(new Vector2(x, y));
        }
        Rect PauseRect => new Rect(VW - 110, TopInset + 20, 90, 90);

        void HudUI()
        {
            float top = TopInset + 20;
            // distance
            Text(new Rect(0, top, VW, 70), ((int)dist).ToString("N0") + " m", 60, Color.white);
            // coins
            var cr = new Rect(20, top + 8, 200, 60);
            Box(cr, Panel);
            DrawCoin(new Vector2(cr.x + 34, cr.center.y), 18);
            Text(new Rect(cr.x + 58, cr.y, 130, cr.height), Mathf.FloorToInt(coinsRun).ToString(), 32, Accent, TextAnchor.MiddleLeft);
            // pause
            if (screen == Screen2.Run && !crashed && Btn(PauseRect, "II", Grey, 40)) screen = Screen2.Pause;
            // speed
            Text(new Rect(0, top + 66, VW, 40), Mathf.RoundToInt(speed * 3.6f) + " km/h", 28, new Color(1, 1, 1, 0.85f));

            // fuel bar
            float fk = tank > 0 ? fuel / tank : 0f;
            var fr = new Rect(90, top + 120, VW - 180, 34);
            bool low = fk < 0.25f;
            Color fc = low ? (Mathf.Repeat(Time.time, 0.5f) < 0.25f ? Bad : Pal.H("FF8A65")) : Color.Lerp(Pal.H("FFA726"), Pal.H("66BB6A"), fk);
            Bar(fr, fk, fc, new Color(0, 0, 0, 0.45f));
            Text(new Rect(fr.x - 80, fr.y - 4, 74, 42), "FUEL", 22, Color.white, TextAnchor.MiddleRight);
            if (low && !outOfFuel) Text(new Rect(0, fr.yMax + 6, VW, 40), "LOW FUEL!", 30, Bad);

            // power-up timers
            float py = top + 210;
            if (shieldT > 0f) { PowerBar(py, "SHIELD", shieldT / Upgrades.ShieldTime, Pal.H("42A5F5")); py += 52; }
            if (magnetT > 0f) { PowerBar(py, "MAGNET", magnetT / Upgrades.MagnetTime, Pal.H("EF5350")); py += 52; }
            if (nitroT > 0f) { PowerBar(py, "NITRO", nitroT / Upgrades.NitroTime, Pal.H("29B6F6")); py += 52; }
            if (combo >= 2) Text(new Rect(0, py + 10, VW, 50), "COMBO x" + combo, 38, Pal.H("FFEB3B"));

            // floating popups
            foreach (var p in popups)
            {
                Vector3 sp = cam.WorldToScreenPoint(p.pos);
                if (sp.z < 0) continue;
                float a = 1f - Mathf.Clamp01((p.t - 0.7f) / 0.4f);
                float sc = 1f + Mathf.Max(0f, 0.25f - p.t) * 2f;
                var c = p.col; c.a = a;
                Text(new Rect(sp.x / ui - 300, (Screen.height - sp.y) / ui - 30, 600, 60), p.text, Mathf.RoundToInt(36 * sc), c);
            }

            if (tutorialT > 0f && !crashed)
            {
                float a = Mathf.Clamp01(tutorialT);
                var r = new Rect(60, VH * 0.58f, VW - 120, 190);
                Box(r, new Color(0, 0, 0, 0.55f * a));
                Text(new Rect(r.x, r.y + 20, r.width, 60), "SWIPE  <  >  TO CHANGE LANES", 34, new Color(1, 1, 1, a));
                Text(new Rect(r.x + 20, r.y + 90, r.width - 40, 80), "Grab the red fuel cans before your tank runs dry. Pass cars close for bonus coins!", 26, new Color(1, 0.9f, 0.6f, a), TextAnchor.UpperCenter, false);
            }

            if (outOfFuel && !crashed) Text(new Rect(0, VH * 0.45f, VW, 80), "OUT OF FUEL", 60, Bad);
            if (crashed) Text(new Rect(0, VH * 0.45f, VW, 80), "CRASH!", 70, Bad);
        }

        void PowerBar(float y, string name, float k, Color c)
        {
            var r = new Rect(VW * 0.5f - 170, y, 340, 40);
            Box(r, new Color(0, 0, 0, 0.45f));
            Box(new Rect(r.x, r.y, Mathf.Max(r.height, r.width * Mathf.Clamp01(k)), r.height), c);
            Text(r, name, 24, Color.white);
        }

        void PauseUI()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0, 0, 0, 0.55f));
            Text(new Rect(0, VH * 0.3f, VW, 90), "PAUSED", 70, Color.white);
            if (Btn(new Rect(VW * 0.5f - 210, VH * 0.45f, 420, 110), "RESUME", Good, 44)) screen = Screen2.Run;
            if (Btn(new Rect(VW * 0.5f - 210, VH * 0.45f + 140, 420, 96), "END RUN", Bad, 36)) { endReason = "You stopped"; EndRun(); }
        }

        // ---------- game over ----------

        void OverUI()
        {
            overT += Time.deltaTime;
            Fill(new Rect(0, 0, VW, VH), new Color(0, 0, 0, 0.45f));
            float top = TopInset + 60;
            Text(new Rect(0, top, VW, 80), endReason.ToUpper(), 60, endReason == "Crashed" ? Bad : Accent);
            Text(new Rect(0, top + 100, VW, 100), ((int)dist).ToString("N0") + " m", 92, Color.white);
            if (NewBest) Text(new Rect(0, top + 200, VW, 50), "NEW BEST!", 40, Pal.H("FFEB3B"));
            else Text(new Rect(0, top + 200, VW, 50), "Best: " + Save.Best.ToString("N0") + " m", 32, new Color(1, 1, 1, 0.8f));

            var r = new Rect(60, top + 280, VW - 120, 330);
            Box(r, Panel);
            DrawCoin(new Vector2(r.x + r.width * 0.5f - 110, r.y + 60), 30);
            Text(new Rect(r.x + r.width * 0.5f - 66, r.y + 22, 300, 80), "+" + earned, 64, Accent, TextAnchor.MiddleLeft);
            string[] lines =
            {
                "Near misses: " + nearMisses,
                "Cars overtaken: " + overtakes,
                "Fuel cans: " + fuelCans + "     Power-ups: " + powerUsed,
            };
            for (int i = 0; i < lines.Length; i++)
                Text(new Rect(r.x, r.y + 130 + i * 52, r.width, 46), lines[i], 30, Color.white, TextAnchor.MiddleCenter, false);

            int cl = Missions.Claimable;
            if (cl > 0) Text(new Rect(0, r.yMax + 16, VW, 46), cl + (cl == 1 ? " mission" : " missions") + " ready to claim!", 30, Pal.H("CE93D8"));

            float y = VH - BotInset - 340;
            if (Btn(new Rect(VW * 0.5f - 250, y, 500, 116), "DRIVE AGAIN", Good, 48)) { overT = 0f; StartRun(); }
            y += 140;
            if (Btn(new Rect(VW * 0.5f - 250, y, 240, 90), "GARAGE", Blue, 32)) { overT = 0f; ClearRun(); screen = Screen2.Garage; garageTab = 0; previewCar = Save.Car; }
            if (Btn(new Rect(VW * 0.5f + 10, y, 240, 90), cl > 0 ? "MISSIONS" : "MENU", cl > 0 ? Pal.H("8E24AA") : Grey, 32))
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
            var r = new Rect(60, VH * 0.2f, VW - 120, 76);
            Box(r, new Color(0.05f, 0.05f, 0.1f, 0.8f * a));
            Text(r, toasts[0], 30, new Color(1, 1, 1, a));
        }

        struct Drop { public float x, y, v, s; }
        readonly List<Drop> drops = new List<Drop>();

        void DrawRain()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (rainK < 0.02f) { drops.Clear(); return; }
            int want = (int)(90 * rainK);
            while (drops.Count < want) drops.Add(new Drop { x = Random.value * VW, y = Random.value * VH, v = 1400f + Random.value * 900f, s = 30f + Random.value * 40f });
            var old = GUI.color;
            GUI.color = new Color(0.8f, 0.88f, 1f, 0.35f * rainK);
            float dt = Time.deltaTime;
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i];
                d.y += d.v * dt; d.x -= d.v * dt * 0.12f;
                if (d.y > VH || i >= want) { if (i >= want) { drops.RemoveAt(i); continue; } d.y = -d.s; d.x = Random.value * VW * 1.1f; }
                drops[i] = d;
                GUI.DrawTexture(new Rect(d.x, d.y, 3f, d.s), tWhite);
            }
            GUI.color = old;
        }
    }
}
