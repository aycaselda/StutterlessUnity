using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Stutterless
{
    [Serializable]
    public class SessionRecord
    {
        public string date;          // ISO 8601, yerel saat
        public string game;          // balon, mum, yelken, melodi
        public float duration;       // sn
        public int breaths;
        public int goodBreaths;      // karın nefesi (bahçeye su)
        public float avgRatio;       // ortalama karın oranı 0..1
        public float longestExhale;  // sn
        public float avgExhale;      // sn
        public int score;
        public int stars;

        public DateTime Date
        {
            get
            {
                DateTime d;
                return DateTime.TryParse(date, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out d)
                    ? d : DateTime.MinValue;
            }
        }
    }

    [Serializable]
    public class Profile
    {
        public string id;
        public string name;
        public int color;
        public List<SessionRecord> sessions = new List<SessionRecord>();

        public string Initial
        {
            get { return string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1).ToUpper(new CultureInfo("tr-TR")); }
        }
    }

    [Serializable]
    public class Settings
    {
        public int mode;               // InputMode
        public string port = "";
        public bool useMic = true;
        public float volume = 0.8f;
        public string pin = "1234";
    }

    [Serializable]
    public class Calib
    {
        public float abdRest, abdPeak, chestRest, chestPeak;
        public bool valid;
        public string date = "";
    }

    [Serializable]
    public class SaveData
    {
        public List<Profile> profiles = new List<Profile>();
        public string lastProfile = "";
        public Settings settings = new Settings();
        public Calib calib = new Calib();
    }

    /// <summary>Tüm veriler tek bir JSON dosyasında: Application.persistentDataPath/stutterless_save.json</summary>
    public static class Store
    {
        public static SaveData Data = new SaveData();

        public static string FilePath { get { return Path.Combine(Application.persistentDataPath, "stutterless_save.json"); } }

        public static Profile Current
        {
            get { return Data.profiles.Find(p => p.id == Data.lastProfile); }
        }

        public static void Load()
        {
            try
            {
                if (File.Exists(FilePath))
                    Data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath)) ?? new SaveData();
            }
            catch (Exception e)
            {
                Debug.LogWarning("Kayıt dosyası okunamadı, yeni dosya açılıyor: " + e.Message);
                Data = new SaveData();
            }
            if (Data.profiles == null) Data.profiles = new List<Profile>();
            if (Data.settings == null) Data.settings = new Settings();
            if (Data.calib == null) Data.calib = new Calib();
            foreach (var p in Data.profiles)
                if (p.sessions == null) p.sessions = new List<SessionRecord>();
        }

        public static void Save()
        {
            try
            {
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(Data, true));
                File.Copy(tmp, FilePath, true);
                File.Delete(tmp);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Kayıt yazılamadı: " + e.Message);
            }
        }
    }

    /// <summary>Bir oyun boyunca tamamlanan nefesleri toplar; bitince profile kaydeder.</summary>
    public class SessionTracker
    {
        readonly string game;
        readonly float start;
        readonly List<BreathInfo> breaths = new List<BreathInfo>();
        bool closed;

        public int ExtraWater;
        public List<BreathInfo> Breaths { get { return breaths; } }

        public SessionTracker(string game)
        {
            this.game = game;
            start = Time.time;
            App.I.Sensor.BreathCompleted += OnBreath;
        }

        void OnBreath(BreathInfo b)
        {
            if (b.Depth >= 0.3f) breaths.Add(b);
        }

        public void Cancel()
        {
            if (closed) return;
            closed = true;
            App.I.Sensor.BreathCompleted -= OnBreath;
        }

        public SessionRecord Finish(int score, int stars)
        {
            Cancel();
            var r = new SessionRecord
            {
                date = DateTime.Now.ToString("o", CultureInfo.InvariantCulture),
                game = game,
                duration = Time.time - start,
                breaths = breaths.Count,
                score = score,
                stars = stars
            };
            float sumRatio = 0f, sumExhale = 0f;
            foreach (var b in breaths)
            {
                sumRatio += b.Ratio;
                sumExhale += b.Exhale;
                if (b.Good) r.goodBreaths++;
                r.longestExhale = Mathf.Max(r.longestExhale, b.Exhale);
            }
            if (breaths.Count > 0)
            {
                r.avgRatio = sumRatio / breaths.Count;
                r.avgExhale = sumExhale / breaths.Count;
            }
            r.goodBreaths += ExtraWater;

            var p = Store.Current;
            if (p != null)
            {
                p.sessions.Add(r);
                Store.Save();
            }
            return r;
        }
    }

    public class Badge
    {
        public readonly string Id, Title, Desc;
        public readonly Func<Profile, bool> Test;

        public Badge(string id, string title, string desc, Func<Profile, bool> test)
        {
            Id = id; Title = title; Desc = desc; Test = test;
        }
    }

    public static class Progress
    {
        public const int WaterPerFlower = 8;
        public const int MaxPlants = 10;

        public static readonly Badge[] Badges =
        {
            new Badge("ilk", "İlk Adım", "İlk alıştırmanı tamamla", p => p.sessions.Count > 0),
            new Badge("karin", "Karın Nefesi", "Bir oyunda karın oranını %65'in üstüne çıkar", p => p.sessions.Exists(s => s.breaths >= 4 && s.avgRatio >= 0.65f)),
            new Badge("uzun", "Uzun Nefes", "Nefesini 6 saniye boyunca ver", p => p.sessions.Exists(s => s.longestExhale >= 6f)),
            new Badge("pilot", "Balon Pilotu", "Sıcak Hava Balonu'nda 3 yıldız al", p => Has(p, "balon", 3)),
            new Badge("mum", "Mum Bekçisi", "Mum oyununda 3 yıldız al", p => Has(p, "mum", 3)),
            new Badge("kaptan", "Kaptan", "Yelkenli oyununda 3 yıldız al", p => Has(p, "yelken", 3)),
            new Badge("melodi", "Şarkıcı", "Melodiden Konuşmaya'yı bitir", p => Has(p, "melodi", 1)),
            new Badge("seri3", "Üç Gün Seri", "Üç gün üst üste alıştırma yap", p => LongestStreak(p) >= 3),
            new Badge("seri7", "Bir Hafta", "Yedi gün üst üste alıştırma yap", p => LongestStreak(p) >= 7),
            new Badge("bahce", "Bahçıvan", "50 karın nefesiyle bahçeni sula", p => Water(p) >= 50),
        };

        static bool Has(Profile p, string game, int stars)
        {
            return p.sessions.Exists(s => s.game == game && s.stars >= stars);
        }

        public static HashSet<string> Unlocked(Profile p)
        {
            var set = new HashSet<string>();
            if (p == null) return set;
            foreach (var b in Badges) if (b.Test(p)) set.Add(b.Id);
            return set;
        }

        public static int Water(Profile p)
        {
            int w = 0;
            if (p != null) foreach (var s in p.sessions) w += s.goodBreaths;
            return w;
        }

        public static int PlantCount(int water)
        {
            return Mathf.Clamp(water / WaterPerFlower + 1, 1, MaxPlants);
        }

        static List<DateTime> Days(Profile p)
        {
            var set = new HashSet<DateTime>();
            foreach (var s in p.sessions)
            {
                var d = s.Date;
                if (d != DateTime.MinValue) set.Add(d.Date);
            }
            var list = new List<DateTime>(set);
            list.Sort();
            return list;
        }

        public static int CurrentStreak(Profile p)
        {
            if (p == null) return 0;
            var days = new HashSet<DateTime>(Days(p));
            var d = DateTime.Now.Date;
            if (!days.Contains(d)) d = d.AddDays(-1);
            int n = 0;
            while (days.Contains(d)) { n++; d = d.AddDays(-1); }
            return n;
        }

        public static int LongestStreak(Profile p)
        {
            var days = Days(p);
            int best = 0, run = 0;
            for (int i = 0; i < days.Count; i++)
            {
                run = i > 0 && (days[i] - days[i - 1]).TotalDays < 1.5 ? run + 1 : 1;
                best = Mathf.Max(best, run);
            }
            return best;
        }

        public static string GameName(string id)
        {
            switch (id)
            {
                case "balon": return "Sıcak Hava Balonu";
                case "mum": return "Mum";
                case "yelken": return "Yelkenli";
                case "melodi": return "Melodiden Konuşmaya";
                default: return id;
            }
        }
    }
}
