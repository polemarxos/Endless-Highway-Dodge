using UnityEngine;

namespace Highway
{
    /// <summary>
    /// A guided first run in five short steps: lanes, fuel, near misses, the oncoming side, events.
    /// Traffic is light, there are no events, and crashes don't end the run until the oncoming step.
    /// It can be skipped, and replayed from Settings.
    /// </summary>
    public partial class GameManager
    {
        int tutStep = -1;       // -1 = off
        float tutT;
        int tutLanes, tutBase;
        const int TutSteps = 5;

        static readonly string[] TutTitle = { "SWIPE TO CHANGE LANES", "GRAB THE FUEL CANS", "PASS CARS CLOSE", "THE LEFT SIDE IS ONCOMING", "WATCH FOR EVENTS" };
        static readonly string[] TutText =
        {
            "One swipe = one lane. Try it twice.",
            "The tank drains as you drive. Red cans refill it. One is coming up.",
            "A near miss pays bonus coins, and they combo.",
            "Three lanes come towards you on the left: double coins, but a crash ends the run.",
            "Banners warn you about police cameras, toll booths, rivals, roadworks and weather. Good luck!",
        };

        void StartTutorial(bool on)
        {
            tutStep = on ? 0 : -1;
            tutT = 0f; tutLanes = 0; tutBase = 0;
        }

        void TutorialTick(float dt)
        {
            if (tutStep < 0 || crashed) return;
            tutT += dt;
            bool next = false;
            switch (tutStep)
            {
                case 0: next = tutLanes >= 2 || tutT > 12f; break;
                case 1:
                    if (tutT < dt * 1.5f) { tutBase = fuelCans; nextFuel = Mathf.Min(nextFuel, dist + 20f); }
                    next = fuelCans > tutBase || tutT > 12f; break;
                case 2:
                    if (tutT < dt * 1.5f) tutBase = nearMisses;
                    next = nearMisses > tutBase || tutT > 11f; break;
                case 3: next = tutT > 8f; break;
                case 4: next = tutT > 6f; break;
            }
            if (!next) return;
            tutStep++; tutT = 0f;
            Sfx.I.Play("click");
            if (tutStep >= TutSteps) EndTutorial(true);
        }

        void EndTutorial(bool finished)
        {
            tutStep = -1;
            Save.Tutorial = true;
            nextEvent = dist + 400f;
            Toast(finished ? "Tutorial done. Drive safe!" : "Tutorial skipped (replay it in Settings)");
        }

        /// <summary>Tutorial steps 0-2 forgive crashes.</summary>
        bool TutorialForgives => tutStep >= 0 && tutStep < 3;

        void TutorialUI()
        {
            if (tutStep < 0 || crashed) return;
            var r = new Rect(36, VH * 0.5f, VW - 72, 250);
            Panel(r, 28, 0.96f);
            // step dots
            for (int i = 0; i < TutSteps; i++)
                RR(new Rect(r.x + 30 + i * 30, r.y + 24, 20, 8), i <= tutStep ? Primary : new Color(1, 1, 1, 0.18f), 4);
            Txt(new Rect(r.x + 30 + TutSteps * 30 + 10, r.y + 10, 200, 36), "TUTORIAL " + (tutStep + 1) + "/" + TutSteps, 18, Muted, TextAnchor.MiddleLeft, F.Bold, 0f);
            if (Btn(new Rect(r.xMax - 150, r.y + 12, 126, 48), "SKIP", Slate, null, 20, true, 14)) EndTutorial(false);
            Txt(new Rect(r.x + 24, r.y + 70, r.width - 48, 50), TutTitle[tutStep], 34, Color.white, TextAnchor.MiddleCenter, F.Title, 0.3f);
            Txt(new Rect(r.x + 36, r.y + 124, r.width - 72, 110), TutText[tutStep], 24, new Color(0.75f, 0.79f, 0.86f), TextAnchor.UpperCenter, F.Semi, 0f);
            float a = 0.6f + Mathf.Sin(Time.time * 6f) * 0.4f;
            switch (tutStep)
            {
                case 0:
                {
                    float sw = Mathf.Sin(Time.time * 3f) * 120f;
                    Icon(new Rect(VW * 0.5f - 45 + sw, r.yMax + 30, 90, 90), "hand", Color.white);
                    break;
                }
                case 1: // point at the fuel gauge
                    Icon(new Rect(120, TopInset + 128, 56, 56), "fuel", new Color(1f, 0.55f, 0.35f, a));
                    RRLine(new Rect(20, TopInset + 118, VW * 0.62f, 74), new Color(1f, 0.55f, 0.35f, a), 37, 4f);
                    break;
                case 3: // arrows to the left
                    for (int k = 0; k < 3; k++)
                        Icon(new Rect(40 + k * 60 - Mathf.Repeat(Time.time * 60f, 60f), r.yMax + 40, 56, 56), "back", new Color(1f, 0.6f, 0.2f, 0.5f + k * 0.2f));
                    break;
            }
        }
    }
}
