using System;
using UnityEngine;

namespace CuuChau.Audio
{
    /// <summary>
    /// Kho lưu trữ cài đặt người dùng dùng chung giữa Sảnh Chính và Bàn Đấu (PlayerPrefs):
    /// 3 thanh âm lượng (Tổng / Nhạc nền / Hiệu ứng & Hoạt ảnh), Toàn màn hình không viền,
    /// Giảm chuyển động, Tự bỏ Hóa Giải và Biệt danh Hiệp Khách.
    /// </summary>
    public static class CuuChauUserPreferences
    {
        public const string MasterVolKey = "CuuChau.Settings.MasterVol";
        public const string BgmVolKey = "CuuChau.Settings.BgmVol";
        public const string SfxVolKey = "CuuChau.Settings.SfxVol";
        public const string FullscreenKey = "CuuChau.Settings.Fullscreen";
        public const string ReducedMotionKey = "CuuChau.Settings.ReducedMotion";
        public const string AutoSkipNullKey = "CuuChau.Settings.AutoSkipNull";
        public const string DisplayNameKey = "CuuChau.Lobby.DisplayName";
        public const string DefaultDisplayName = "Hiệp Khách";

        private static readonly int ShaderGlobalReducedMotionId = Shader.PropertyToID("_GlobalReducedMotion");

        public static float GetMasterVolume() => Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolKey, 1.0f));
        public static float GetBgmVolume() => Mathf.Clamp01(PlayerPrefs.GetFloat(BgmVolKey, 0.72f));
        public static float GetSfxVolume() => Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolKey, 0.85f));
        public static bool GetFullscreen() => PlayerPrefs.GetInt(FullscreenKey, 1) != 0;
        public static bool GetReducedMotion() => PlayerPrefs.GetInt(ReducedMotionKey, 0) != 0;
        public static bool GetAutoSkipNullification() => PlayerPrefs.GetInt(AutoSkipNullKey, 0) != 0;

        public static string GetDisplayName()
        {
            string raw = PlayerPrefs.GetString(DisplayNameKey, DefaultDisplayName);
            return NormalizeDisplayName(raw);
        }

        public static void SetMasterVolume(float vol)
        {
            PlayerPrefs.SetFloat(MasterVolKey, Mathf.Clamp01(vol));
            PlayerPrefs.Save();
        }

        public static void SetBgmVolume(float vol)
        {
            PlayerPrefs.SetFloat(BgmVolKey, Mathf.Clamp01(vol));
            PlayerPrefs.Save();
        }

        public static void SetSfxVolume(float vol)
        {
            PlayerPrefs.SetFloat(SfxVolKey, Mathf.Clamp01(vol));
            PlayerPrefs.Save();
        }

        public static void SetFullscreen(bool fullscreen)
        {
            PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
            PlayerPrefs.Save();
            ApplyDisplayMode(fullscreen);
        }

        public static void SetReducedMotion(bool reduced)
        {
            PlayerPrefs.SetInt(ReducedMotionKey, reduced ? 1 : 0);
            PlayerPrefs.Save();
            Shader.SetGlobalFloat(ShaderGlobalReducedMotionId, reduced ? 1f : 0f);
        }

        public static void SetAutoSkipNullification(bool enabled)
        {
            PlayerPrefs.SetInt(AutoSkipNullKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void SetDisplayName(string name)
        {
            PlayerPrefs.SetString(DisplayNameKey, NormalizeDisplayName(name));
            PlayerPrefs.Save();
        }

        public static string NormalizeDisplayName(string raw)
        {
            string trimmed = string.IsNullOrWhiteSpace(raw) ? DefaultDisplayName : raw.Trim();
            if (trimmed.Length < 2) return DefaultDisplayName;
            if (trimmed.Length > 20) trimmed = trimmed.Substring(0, 20).Trim();
            return trimmed.Length < 2 ? DefaultDisplayName : trimmed;
        }

        public static void ApplyDisplayMode(bool fullscreen)
        {
            if (Application.isBatchMode || Application.isEditor)
            {
                return;
            }

            if (fullscreen)
            {
                int w = Display.main != null && Display.main.systemWidth >= 960
                    ? Display.main.systemWidth
                    : Screen.currentResolution.width;
                int h = Display.main != null && Display.main.systemHeight >= 600
                    ? Display.main.systemHeight
                    : Screen.currentResolution.height;
                w = Mathf.Max(960, w);
                h = Mathf.Max(600, h);
                Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow);
            }
            else
            {
                Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            }
        }

        public static void ApplyAllStartupPreferences(CuuChauAudioController audioController, Action<bool> onReducedMotion = null)
        {
            if (audioController != null)
            {
                audioController.SetMasterVolume(GetMasterVolume());
                audioController.SetBgmVolume(GetBgmVolume());
                audioController.SetSfxVolume(GetSfxVolume());
            }

            bool reduced = GetReducedMotion();
            Shader.SetGlobalFloat(ShaderGlobalReducedMotionId, reduced ? 1f : 0f);
            onReducedMotion?.Invoke(reduced);
            ApplyDisplayMode(GetFullscreen());
        }
    }
}
