using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace OptiStrap {
    public enum RendererMode { D3D11, Vulkan, OpenGL }

    public sealed class OptiStrapConfig {
        // Memory & Maintenance
        public bool EnableWsTrim = true;
        public int WsThresholdMb = 350;
        public int WsTickMs = 5000;
        public bool PruneCache = true;
        public bool StripTextures = true;

        // CPU & System Performance
        public int ProcessPriorityIndex = 1; // 0=Normal, 1=AboveNormal, 2=High
        public int CpuAffinityMode = 0; // 0=All, 1=Skip Core 0, 2=Physical Cores
        public bool DisablePowerThrottling = true;
        public bool HighResTimer = true;
        public bool AutoHighPerfPowerPlan = true;
        public bool DisableFullscreenOpt = true;

        // Engine & FPS
        public int TargetFps = 240; // 60..999
        public bool UnlockPast240 = false;
        public RendererMode Renderer = RendererMode.D3D11;
        public bool TextureQualityOverride = true;
        public int TextureQualityLevel = 0; // 0..3
        public bool FrmQualityOverride = true;
        public int FrmQualityLevel = 1; // 1..21
        public int MsaaSamples = 1; // 1, 2, 4
        public int GrassDistance = 0; // 0..100
        public bool PauseVoxelizer = true;
        public bool GraySky = false;
        public bool AltEnterFullscreen = true;
        public bool DisableDpiScale = true;
        public int CsgLodDistance = 0; // 0 = aggressive

        public string CustomFFlagsJson = "{}";

        // Server Region Targeting
        public bool EnableRegionLock = false;
        public string TargetRegion = "Los Angeles, US";
        public bool ShowRegionOverlay = true;
        public int MaxServerScan = 15;
        public bool AutoRegisterWebProtocol = true;
        public string EncryptedCookieBase64 = "";
        public string LastPlaceId = "";

        public bool HasCookie() {
            return !string.IsNullOrWhiteSpace(EncryptedCookieBase64);
        }

        public void SetCookie(string rawCookie) {
            if (string.IsNullOrWhiteSpace(rawCookie)) {
                EncryptedCookieBase64 = "";
                return;
            }
            string trimmed = rawCookie.Trim();
            try {
                byte[] plain = Encoding.UTF8.GetBytes(trimmed);
                byte[] enc = ProtectedData.Protect(plain, null, DataProtectionScope.CurrentUser);
                EncryptedCookieBase64 = Convert.ToBase64String(enc);
            } catch {
                EncryptedCookieBase64 = "";
            }
        }

        public string GetCookie() {
            if (string.IsNullOrWhiteSpace(EncryptedCookieBase64)) return "";
            try {
                byte[] enc = Convert.FromBase64String(EncryptedCookieBase64);
                byte[] plain = ProtectedData.Unprotect(enc, null, DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(plain);
            } catch {
                return "";
            }
        }

        public static string AppDir {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OptiStrap"); }
        }

        public static string ConfigPath {
            get { return Path.Combine(AppDir, "config.json"); }
        }

        public static OptiStrapConfig Load() {
            try {
                if (File.Exists(ConfigPath)) {
                    var ser = new JavaScriptSerializer();
                    var cfg = ser.Deserialize<OptiStrapConfig>(File.ReadAllText(ConfigPath));
                    if (cfg != null) return cfg;
                }
            } catch { }
            return new OptiStrapConfig();
        }

        public void Save() {
            Directory.CreateDirectory(AppDir);
            var ser = new JavaScriptSerializer();
            File.WriteAllText(ConfigPath, ser.Serialize(this));
        }

        public Dictionary<string, object> BuildAllowlistedFFlags() {
            var d = new Dictionary<string, object>();

            if (Renderer == RendererMode.D3D11) d["FFlagDebugGraphicsPreferD3D11"] = "True";
            else if (Renderer == RendererMode.Vulkan) d["FFlagDebugGraphicsPreferVulkan"] = "True";
            else if (Renderer == RendererMode.OpenGL) d["FFlagDebugGraphicsPreferOpenGL"] = "True";

            if (TextureQualityOverride) {
                d["DFFlagTextureQualityOverrideEnabled"] = "True";
                d["DFIntTextureQualityOverride"] = TextureQualityLevel.ToString();
            }
            if (FrmQualityOverride) {
                d["DFIntDebugFRMQualityLevelOverride"] = FrmQualityLevel.ToString();
            }

            d["FIntDebugForceMSAASamples"] = MsaaSamples.ToString();
            d["FIntFRMMaxGrassDistance"] = GrassDistance.ToString();
            d["FIntFRMMinGrassDistance"] = "0";

            if (PauseVoxelizer) d["DFFlagDebugPauseVoxelizer"] = "True";
            if (GraySky) d["FFlagDebugSkyGray"] = "True";
            if (AltEnterFullscreen) d["FFlagHandleAltEnterFullscreenManually"] = "True";
            if (DisableDpiScale) d["DFFlagDisableDPIScale"] = "True";
            if (UnlockPast240 && TargetFps > 240) {
                d["DFIntTaskSchedulerTargetFps"] = TargetFps.ToString();
            }

            if (CsgLodDistance >= 0) {
                string v = CsgLodDistance.ToString();
                d["DFIntCSGLevelOfDetailSwitchingDistance"] = v;
                d["DFIntCSGLevelOfDetailSwitchingDistanceL12"] = v;
                d["DFIntCSGLevelOfDetailSwitchingDistanceL23"] = v;
                d["DFIntCSGLevelOfDetailSwitchingDistanceL34"] = v;
            }

            try {
                if (!string.IsNullOrWhiteSpace(CustomFFlagsJson)) {
                    var ser = new JavaScriptSerializer();
                    var extra = ser.Deserialize<Dictionary<string, object>>(CustomFFlagsJson);
                    if (extra != null) {
                        foreach (var kv in extra) d[kv.Key] = kv.Value;
                    }
                }
            } catch { }

            return d;
        }

        public string BuildFFlagsJsonPretty() {
            var d = BuildAllowlistedFFlags();
            var lines = new List<string>();
            foreach (var kv in d) {
                string val = kv.Value == null ? "" : kv.Value.ToString().Replace("\"", "\\\"");
                lines.Add("  \"" + kv.Key + "\": \"" + val + "\"");
            }
            return "{\r\n" + string.Join(",\r\n", lines.ToArray()) + "\r\n}";
        }
    }
}
