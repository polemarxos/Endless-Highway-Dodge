using UnityEngine;

namespace Highway
{
    /// <summary>
    /// 0.6 road events: a rival racer to beat to a finish line, and toll plazas where you aim for an open booth.
    /// Both run through the event scheduler in GameManager.Events2.cs (one event at a time).
    /// </summary>
    public partial class GameManager
    {
        // ---------- rival racer ----------
        //
        // A purple supercar comes up from behind on your side of the road. It is a little faster than you
        // but has to get round traffic (it brakes behind cars and waits for a gap), and it never drives
        // through you: sit in its lane and it has to go round. Be ahead of it at the finish banner 1.2 km
        // on for +200 coins. Wrecking it with nitro also counts as a win.

        Car rival;
        float rivalFinishAbs;
        bool rivalFinishShown, rivalDone;
        int runRivals, runTolls;
        Mesh rivalMesh, rivalGlowMesh;

        void ResetEvents3()
        {
            rival = null; rivalDone = false; rivalFinishShown = false;
            runRivals = runTolls = 0;
            tollAbs = -1f; tollMask = 0;
        }

        void StartRival()
        {
            if (rival != null) rival.rival = false;
            if (rivalMesh == null)
            {
                var mb = new MB();
                CarArt.Build(mb, CarArt.Super, Pal.H("6D28D9"), false,
                    new CarArt.Custom { rim = 2, rimColor = 1, spoiler = 2, livery = 1, number = 1, second = Pal.H("22D3EE") });
                rivalMesh = mb.Build("rival");
                var gb = new MB();
                CarArt.Glows(gb, CarArt.Super, true);
                rivalGlowMesh = gb.Build("rivalglow");
            }
            // start behind you, in a lane of your side that is clear behind
            int lane = 4;
            for (int k = 0; k < 6; k++)
            {
                int l = 3 + Random.Range(0, 3);
                if (LaneClear(null, l, -70f, -20f)) { lane = l; break; }
            }
            SpawnCar(lane, -60f, CarArt.Sedan);
            var c = cars[cars.Count - 1];
            c.rival = true;
            c.half = CarArt.HalfSize(CarArt.Super);
            c.t.GetComponent<MeshFilter>().sharedMesh = rivalMesh;
            c.glow.GetComponent<MeshFilter>().sharedMesh = rivalGlowMesh;
            c.glow.SetActive(nightOn);
            c.brake.SetActive(false); c.indL.SetActive(false); c.indR.SetActive(false);
            c.spd = speed + 8f;
            rival = c;
            rivalDone = false;
            rivalFinishAbs = dist + 1200f;
            rivalFinishShown = false;
            Sfx.I.Play("horn", 0.9f, 0.8f);
            ShowEvent("RIVAL! BEAT HIM TO THE FINISH 1.2 KM AHEAD  ·  +200", 3.5f);
        }

        void UpdateRival()
        {
            if (rival == null) return;
            if (!rivalFinishShown && rivalFinishAbs - dist < SpawnZ)
            {
                SpawnStatic(EventArt.Finish(), new Vector3(0, 0, rivalFinishAbs - dist), true, Vector2.one);
                rivalFinishShown = true;
            }
            if (rivalDone) return;
            bool wrecked = rival.flying || !rival.t.gameObject.activeSelf;
            if (wrecked || dist >= rivalFinishAbs)
            {
                rivalDone = true;
                bool won = wrecked || rival.t.position.z < -pHalf.x;
                if (won && !crashed)
                {
                    int v = Mathf.RoundToInt(200 * CoinMul);
                    coinsRun += v; runRivals++;
                    Sfx.I.Play("mission");
                    ShowEvent((wrecked ? "RIVAL WRECKED!" : "YOU BEAT THE RIVAL!") + "  +" + v, 3f);
                }
                else if (!crashed) ShowEvent("THE RIVAL WON. NEXT TIME!", 2.5f);
                if (!wrecked && won) { rival.rival = false; rival.spd = TrafficSpeed; } // he fades back as ordinary traffic
            }
        }

        void RivalAI(Car c, float dt)
        {
            float z = c.t.position.z;
            if (c != rival) { c.rival = false; return; }
            if (rivalDone)
            {
                // the winner speeds off and despawns like any car
                c.spd = Mathf.MoveTowards(c.spd, speed + 14f, dt * 10f);
                return;
            }
            int myLane = c.Changing ? c.laneTo : c.lane;
            if (c.Changing)
            {
                c.laneT += dt / 0.65f;
                if (c.laneT >= 1f) { c.lane = c.laneTo; c.laneTo = -1; c.laneT = 0f; c.t.rotation = Quaternion.identity; }
            }
            // rubber band: a little quicker than you, but never too far away
            float want = z < -30f ? speed + 7f : z > 70f ? speed - 3f : speed + 1.8f;

            bool playerAhead = Mathf.Abs(World.LaneX(myLane) - px) < 2.2f && z < 0f && -z - c.half.x - pHalf.x < 16f;
            bool blocked = !LaneClear(c, myLane, z + c.half.x, z + c.half.x + 20f) || myLane == LaneBlockedAt(z + 20f) || TollClosedAhead(myLane, z, 60f);
            if (!c.Changing && (blocked || playerAhead))
            {
                // look for a way round on your side of the road
                int best = -1;
                for (int d = -1; d <= 1; d += 2)
                {
                    int nl = myLane + d;
                    if (nl < 3 || nl > 5 || nl == LaneBlockedAt(z) || TollClosedAhead(nl, z, 60f)) continue;
                    bool besidePlayer = z > -pHalf.x - c.half.x - 2f && z < pHalf.x + c.half.x + 2f && Mathf.Abs(World.LaneX(nl) - px) < 2.4f;
                    if (besidePlayer) continue;
                    if (!LaneClear(c, nl, z - c.half.x - 5f, z + c.half.x + 24f)) continue;
                    if (best < 0 || Random.value < 0.5f) best = nl;
                }
                if (best >= 0) { c.laneTo = best; c.laneT = 0f; Sfx.I.Play("whoosh", 0.4f, 1.2f); }
                else if (blocked) want = TrafficSpeed;
                else want = speed - 0.5f; // stuck behind you: you're blocking him
            }
            // never drive into you
            if (playerAhead)
            {
                float gap = -z - c.half.x - pHalf.x;
                if (gap < 3f) want = Mathf.Min(want, speed - 2f);
                if (gap < 0.2f) c.t.position = new Vector3(c.t.position.x, 0, -(c.half.x + pHalf.x + 0.2f));
            }
            c.spd = Mathf.MoveTowards(c.spd, want, dt * 14f);
        }

        // ---------- toll plaza ----------
        //
        // A plaza across all six lanes. Each lane has a booth: green (arm up) or red X (arm down).
        // Your side always has one or two open booths; the oncoming side has one. The islands between
        // lanes and the lowered arms are solid, so commit to a lane before the plaza.
        // Through an open booth: +25 coins (x2 on the oncoming side, as usual).

        float tollAbs = -1f;
        int tollMask;            // closed lanes (bit per lane)
        bool tollPaid;

        void StartToll()
        {
            BuildEventMeshes();
            tollAbs = dist + SpawnZ;
            tollPaid = false;
            // your side: close one or two of three; oncoming side: close two of three
            int ours = new[] { 1, 2, 4, 3, 5, 6 }[Random.Range(0, 6)];
            int theirs = new[] { 3, 5, 6 }[Random.Range(0, 3)];
            tollMask = theirs | (ours << 3);
            float zr = SpawnZ;
            SpawnStatic(EventArt.Toll(tollMask), new Vector3(0, 0, zr), true, Vector2.one);
            var isl = EventArt.TollIsland();
            for (int k = 1; k <= 5; k++)
            {
                var c = SpawnStatic(isl, new Vector3((k - 3) * World.Lane, 0, zr), false, new Vector2(3f, 0.45f));
                c.solid = true; c.lane = -1; // between lanes: not in any lane for the traffic checks
            }
            var arm = EventArt.TollArm();
            for (int l = 0; l < World.Lanes; l++)
                if ((tollMask & (1 << l)) != 0)
                {
                    var c = SpawnStatic(arm, new Vector3(World.LaneX(l), 0, zr + 1.5f), false, new Vector2(0.25f, 1.35f));
                    c.solid = true;
                }
            ShowEvent("TOLL PLAZA AHEAD: AIM FOR A GREEN LANE", 3.5f);
        }

        /// <summary>True when a lane is closed at the toll plaza ahead of a point (within range metres).</summary>
        bool TollClosedAhead(int lane, float z, float range)
        {
            if (tollAbs < 0f || lane < 0 || (tollMask & (1 << lane)) == 0) return false;
            float tz = tollAbs - dist;
            return tz > z && tz - z < range;
        }

        void UpdateToll()
        {
            if (tollAbs < 0f) return;
            if (!tollPaid && dist > tollAbs + 2f)
            {
                tollPaid = true;
                if (!crashed)
                {
                    int v = Mathf.RoundToInt(25 * CoinMul);
                    coinsRun += v; runTolls++;
                    Popup(player.transform.position + Vector3.up * 2.4f, "FAST LANE +" + v, Pal.H("A5D6A7"));
                    Sfx.I.Play("coin", 0.9f, 1.2f);
                }
            }
            if (dist > tollAbs + 30f) { tollAbs = -1f; tollMask = 0; }
        }

        /// <summary>Your-side cars heading for a closed booth move over, or queue at the arm.</summary>
        bool TollTraffic(Car c, float dt)
        {
            if (tollAbs < 0f || c.oncoming) return false;
            float z = c.t.position.z, tz = tollAbs - dist;
            int lane = c.Changing ? c.laneTo : c.lane;
            if ((tollMask & (1 << lane)) == 0 || z > tz) return false;
            float room = tz - (z + c.half.x);
            if (room > 90f) return false;
            if (!c.Changing)
            {
                for (int d = -1; d <= 1; d += 2)
                {
                    int nl = c.lane + d;
                    if (nl < 3 || nl > 5 || (tollMask & (1 << nl)) != 0) continue;
                    if (Mathf.Abs(World.LaneX(nl) - px) < 2.2f && z > -10f && z < 10f) continue;
                    if (!LaneClear(c, nl, z - c.half.x - 6f, z + c.half.x + 10f)) continue;
                    c.laneTo = nl; c.laneT = 0f; c.signalT = 0.4f;
                    return false; // the normal AI animates the move
                }
            }
            // no way over: brake and queue at the closed booth
            float want = room < 4f ? 0f : Mathf.Min(TrafficSpeed, room * 0.6f);
            c.spd = Mathf.MoveTowards(c.spd, want, dt * 9f);
            c.brake.SetActive(true);
            return !c.Changing;
        }
    }
}
