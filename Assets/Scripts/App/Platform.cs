using System;
using Nyangjari.Core;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using Unity.Notifications.Android;
using UnityEngine.Localization.Settings;
#endif

namespace Nyangjari.App
{
    /// <summary>Short vibrations. Callers pass <c>save.haptics</c>; <see cref="Fired"/> counts the enabled calls (also in the Editor, for tests).</summary>
    public static class Haptics
    {
        public static int Fired;

        /// <summary>A cat was placed.</summary>
        public static void Tick(bool on) => Fire(on, 15);

        /// <summary>A wrong cat (heart lost).</summary>
        public static void Error(bool on) => Fire(on, 60);

        static void Fire(bool on, long ms)
        {
            if (!on) return;
            Fired++;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                if (version.GetStatic<int>("SDK_INT") >= 26)
                {
                    using var effect = new AndroidJavaClass("android.os.VibrationEffect");
                    using var shot = effect.CallStatic<AndroidJavaObject>("createOneShot", ms, -1); // -1 = DEFAULT_AMPLITUDE
                    vibrator.Call("vibrate", shot);
                }
                else vibrator.Call("vibrate", ms);
            }
            catch (Exception e) { Debug.LogWarning($"Haptics failed: {e.Message}"); }
#endif
        }
    }

    /// <summary>One-shot sound effects, the button click and the looping music. <see cref="Play"/> callers pass <c>save.sound</c>;
    /// <see cref="LastPlayed"/> is the last clip name played (tests).</summary>
    public static class Sfx
    {
        public static string LastPlayed;
        static AudioSource source, music;
        static AudioClip click;
        static SaveData settings;

        /// <summary>Boot: the click clip, the save whose <c>sound</c> setting gates <see cref="Click"/>, and starts the music.</summary>
        public static void Init(GameConfigAsset config, SaveData save)
        {
            click = config.sfxClick;
            settings = save;
            Music(config.bgm, save.sound);
        }

        /// <summary>A button press (<see cref="PressScale"/>).</summary>
        public static void Click() => Play(click, settings != null && settings.sound);

        public static void Play(AudioClip clip, bool on)
        {
            if (!on || clip == null) return;
            LastPlayed = clip.name;
            if (source == null) source = NewSource();
            source.PlayOneShot(clip);
        }

        /// <summary>Loops <paramref name="clip"/> while <paramref name="on"/>, else stops; called again when the sound setting changes.</summary>
        public static void Music(AudioClip clip, bool on)
        {
            if (music == null)
            {
                music = NewSource();
                music.loop = true;
                music.volume = .5f; // under the effects
            }
            if (!on || clip == null) music.Stop();
            else if (!music.isPlaying || music.clip != clip)
            {
                music.clip = clip;
                music.Play();
            }
        }

        static AudioSource NewSource()
        {
            var go = GameObject.Find("Sfx") ?? new GameObject("Sfx");
            UnityEngine.Object.DontDestroyOnLoad(go);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            return s;
        }
    }

    /// <summary>Daily 19:00 and streak 20:00 reminders (<see cref="Reminders.Plan"/>), rescheduled on pause/quit and when the setting toggles.</summary>
    public static class LocalNotifications
    {
        /// <summary>How many reminders the last <see cref="Reschedule"/> scheduled (0 when off). Counted in the Editor too.</summary>
        public static int Scheduled;

        const string Channel = "reminders";

        /// <summary>Cancels everything, then schedules the plan (empty when <c>save.notifications</c> is off).</summary>
        public static void Reschedule(SaveData save, DateTime now, GameConfig cfg = null)
        {
            var plan = Reminders.Plan(save, now, cfg);
            Scheduled = plan.Count;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                AndroidNotificationCenter.CancelAllScheduledNotifications();
                if (plan.Count == 0) return;
                AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel
                {
                    Id = Channel, Name = Text("app_name"), Description = Text("app_name"), Importance = Importance.Default,
                });
                foreach (var r in plan)
                {
                    var key = r.type == ReminderType.Daily ? "notif_daily" : "notif_streak";
                    AndroidNotificationCenter.SendNotification(new AndroidNotification(Text(key + "_title"), Text(key + "_body"), r.time), Channel);
                }
            }
            catch (Exception e) { Debug.LogWarning($"Notifications failed: {e.Message}"); }
#endif
        }

        /// <summary>Android 13+ POST_NOTIFICATIONS prompt. Call only when the toggle turns on or after the tutorial (never at launch or while solving).</summary>
        public static void RequestPermission(bool on)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (on && AndroidNotificationCenter.UserPermissionToPost == PermissionStatus.NotRequested) _ = new PermissionRequest();
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        // The UI table is preloaded, so this resolves synchronously.
        static string Text(string key) => LocalizationSettings.StringDatabase.GetLocalizedString("UI", key);
#endif
    }
}
