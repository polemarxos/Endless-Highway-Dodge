using System.Collections;
using System.IO;
using Unity.Collections;
using UnityEngine;

namespace Highway
{
    /// <summary>
    /// Trailer footage, taken by the build server only (branch "video"): the desktop build is started with
    /// "-video &lt;folder&gt;", drives a short staged tour on autopilot and saves every frame (30 a second) as a JPG,
    /// the game's own mixed sound for exactly those frames (Unity's offline audio renderer, audio.raw: float32
    /// interleaved, format in audio.txt) and the start of each scene (marks.txt). Nothing goes online.
    /// </summary>
    public partial class GameManager
    {
        StreamWriter videoMarks;
        FileStream videoAudio;
        bool videoRecording;
        string videoDir;
        int videoFrame;

        bool VideoStart()
        {
            var a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++)
                if (a[i] == "-video")
                {
                    videoDir = a[i + 1];
                    Directory.CreateDirectory(Path.Combine(videoDir, "frames"));
                    shots = true;
                    Time.captureFramerate = 30;
                    videoMarks = new StreamWriter(Path.Combine(videoDir, "marks.txt"));
                    videoAudio = File.Create(Path.Combine(videoDir, "audio.raw"));
                    File.WriteAllText(Path.Combine(videoDir, "audio.txt"),
                        AudioSettings.outputSampleRate + " " + AudioRendererChannels() + "\n");
                    AudioRenderer.Start();
                    videoRecording = true;
                    StartCoroutine(VideoCapture());
                    StartCoroutine(VideoTour());
                    return true;
                }
            return false;
        }

        static int AudioRendererChannels()
        {
            switch (AudioSettings.speakerMode)
            {
                case AudioSpeakerMode.Mono: return 1;
                case AudioSpeakerMode.Quad: return 4;
                case AudioSpeakerMode.Surround: return 5;
                case AudioSpeakerMode.Mode5point1: return 6;
                case AudioSpeakerMode.Mode7point1: return 8;
                default: return 2;
            }
        }

        void Mark(string name)
        {
            videoMarks.WriteLine(videoFrame + " " + name);
            videoMarks.Flush();
        }

        IEnumerator VideoCapture()
        {
            var wait = new WaitForEndOfFrame();
            Texture2D tex = null;
            int ch = AudioRendererChannels();
            while (videoRecording)
            {
                yield return wait;
                if (!videoRecording) break;
                // the sound of this frame
                int n = AudioRenderer.GetSampleCountForCaptureFrame();
                if (n > 0)
                {
                    var buf = new NativeArray<float>(n * ch, Allocator.Temp);
                    AudioRenderer.Render(buf);
                    var bytes = new byte[buf.Length * 4];
                    System.Buffer.BlockCopy(buf.ToArray(), 0, bytes, 0, bytes.Length);
                    videoAudio.Write(bytes, 0, bytes.Length);
                    buf.Dispose();
                }
                if (tex == null || tex.width != Screen.width || tex.height != Screen.height)
                {
                    if (tex != null) Destroy(tex);
                    tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                }
                tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(videoDir, "frames", "f" + videoFrame.ToString("00000") + ".jpg"), tex.EncodeToJPG(90));
                videoFrame++;
            }
        }

        IEnumerator Drive(float secs) => Frames(Mathf.RoundToInt(secs * 30f), true);

        IEnumerator Place(string mark, Region rg, float secs, Wx wx = Wx.None)
        {
            shotWeather = wx;
            shotRoute = Trip.From((int)rg, 0); shotStartM = 400;
            StartRun();
            yield return Drive(0.6f);   // the scene starts once the car is up to speed
            Mark(mark);
            yield return Drive(secs);
            GoTitle();
            shotWeather = Wx.None;
        }

        IEnumerator VideoTour()
        {
            Save.Sound = true;
            Save.Music = false;   // the "Engine sound" switch: the trailer keeps traffic, wind and weather, music is added in the edit
            Sfx.I.ApplySettings();
            Save.Own(3); Save.Car = 3;
            Looks.Set(3, "livery", 1);
            Save.Coins = Mathf.Max(Save.Coins, 4250);
            Save.Tutorial = true;
            Save.CamMode = 0;
            Festival.Force = Fest.None;
            Prefs.SetInt("trip_v2", 1); Prefs.SetInt("trip_pos", 3); Prefs.SetInt("trip_dir", 0);
            for (int i = 0; i <= 3; i++) { Prefs.SetInt("souv_" + i, 1); Prefs.SetInt("trip_" + i, 1); }
            Festival.SetWorld(true);
            world.ResetRoad(Random.Range(1, 100000), Trip.Mine);
            RefreshPlayerCar(Save.Car);
            yield return Frames(30);

            Mark("title");
            yield return Frames(75);

            // swipe between lanes through the traffic
            shotRoute = Trip.From((int)Region.HomeTown, 0); shotStartM = 400;
            StartRun();
            yield return Drive(0.6f);
            Mark("drive");
            yield return Drive(7f);

            // nitro
            Mark("nitro");
            for (int f = 0; f < 105; f++) { nitroT = 3f; yield return Drive(1f / 30f); }

            // driver's view
            Save.CamMode = 1;
            Mark("cockpit");
            yield return Drive(3.5f);
            Save.CamMode = 0;
            GoTitle();

            // the road trip: places, light and weather
            yield return Place("neon", Region.NeonBay, 3.2f);
            yield return Place("frost", Region.FrostPeak, 3.2f);
            yield return Place("canyon", Region.RedCanyon, 3.2f, Wx.Sandstorm);
            yield return Place("storm", Region.HarbourCity, 3.2f, Wx.Storm);
            yield return Place("gold", Region.GoldCoast, 3.2f);

            // a tunnel between two places
            shotRoute = Trip.From(1, 0); shotStartM = (int)shotRoute.Start[1] - 330;
            StartRun();
            yield return Drive(0.6f);
            for (int f = 0; f < 900 && world.TunnelK(70f) < 0.2f; f++) { fuel = tank; dailyDay = 0; Autopilot(); yield return null; }
            Mark("tunnel");
            yield return Drive(4.5f);
            GoTitle();
            shotStartM = -1; shotRoute = null;

            // the garage
            screen = Screen2.Garage; garageTab = 1; previewCar = Save.Car;
            RefreshPlayerCar(Save.Car);
            Mark("garage");
            yield return Frames(90);
            previewCar = Cars.LegendCar;
            RefreshPlayerCar(Cars.LegendCar);
            Mark("legend");
            yield return Frames(75);
            previewCar = -1; RefreshPlayerCar(Save.Car);

            screen = Screen2.Map; mapCentre = true;
            Mark("map");
            yield return Frames(75);
            screen = Screen2.Title;
            Mark("done");

            videoRecording = false;
            yield return null;
            AudioRenderer.Stop();
            videoAudio.Close();
            videoMarks.Close();
            Debug.Log("[Highway] Video done, frames: " + videoFrame);
            Application.Quit();
        }
    }
}
