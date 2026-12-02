using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Web.Script.Serialization;

namespace OptiStrap {
    public static class Deployer {
        static readonly string[] SetupMirrors = new[] {
            "https://setup.rbxcdn.com",
            "https://setup-aws.rbxcdn.com",
            "https://s3.amazonaws.com/setup.roblox.com"
        };

        static readonly Dictionary<string, string> PackageMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
            { "RobloxApp.zip", @"" },
            { "Libraries.zip", @"" },
            { "redist.zip", @"" },
            { "shaders.zip", @"shaders\" },
            { "ssl.zip", @"ssl\" },
            { "WebView2.zip", @"" },
            { "content-avatar.zip", @"content\avatar\" },
            { "content-configs.zip", @"content\configs\" },
            { "content-fonts.zip", @"content\fonts\" },
            { "content-sky.zip", @"content\sky\" },
            { "content-sounds.zip", @"content\sounds\" },
            { "content-textures2.zip", @"content\textures\" },
            { "content-models.zip", @"content\models\" },
            { "content-textures3.zip", @"PlatformContent\pc\textures\" },
            { "content-terrain.zip", @"PlatformContent\pc\terrain\" },
            { "content-platform-fonts.zip", @"PlatformContent\pc\fonts\" },
            { "content-platform-dictionaries.zip", @"PlatformContent\pc\shared_compression_dictionaries\" },
            { "extracontent-luapackages.zip", @"ExtraContent\LuaPackages\" },
            { "extracontent-translations.zip", @"ExtraContent\translations\" },
            { "extracontent-models.zip", @"ExtraContent\models\" },
            { "extracontent-textures.zip", @"ExtraContent\textures\" },
            { "extracontent-places.zip", @"ExtraContent\places\" }
        };

        const string AppSettingsXml =
            "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\r\n" +
            "<Settings>\r\n" +
            "\t<ContentFolder>content</ContentFolder>\r\n" +
            "\t<BaseUrl>http://www.roblox.com</BaseUrl>\r\n" +
            "</Settings>\r\n";

        public static string VersionsRoot {
            get { return Path.Combine(OptiStrapConfig.AppDir, "Versions"); }
        }

        public static string GetInstalledVersionDir() {
            if (!Directory.Exists(VersionsRoot)) return null;
            string marker = Path.Combine(OptiStrapConfig.AppDir, "current_version.txt");
            if (File.Exists(marker)) {
                string guid = File.ReadAllText(marker).Trim();
                string dir = Path.Combine(VersionsRoot, guid);
                if (File.Exists(Path.Combine(dir, "RobloxPlayerBeta.exe"))) return dir;
            }
            foreach (string d in Directory.GetDirectories(VersionsRoot, "version-*")) {
                if (File.Exists(Path.Combine(d, "RobloxPlayerBeta.exe"))) return d;
            }
            return null;
        }

        public static string FetchLatestVersionGuid() {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
            using (var wc = new WebClient()) {
                wc.Headers[HttpRequestHeader.UserAgent] = "OptiStrap/1.0";
                string json;
                try {
                    json = wc.DownloadString("https://clientsettingscdn.roblox.com/v2/client-version/WindowsPlayer");
                } catch {
                    json = wc.DownloadString("https://clientsettings.roblox.com/v2/client-version/WindowsPlayer");
                }
                var ser = new JavaScriptSerializer();
                var obj = ser.Deserialize<Dictionary<string, object>>(json);
                return obj["clientVersionUpload"].ToString();
            }
        }

        public static string EnsureLatestClient(Action<string, int> onProgress) {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
            string currentDir = GetInstalledVersionDir();
            string latestGuid = null;

            try {
                if (onProgress != null) onProgress("Checking latest Roblox build...", 5);
                latestGuid = FetchLatestVersionGuid();
            } catch {
                if (!string.IsNullOrEmpty(currentDir)) return currentDir;
                throw;
            }

            string targetDir = Path.Combine(VersionsRoot, latestGuid);
            if (File.Exists(Path.Combine(targetDir, "RobloxPlayerBeta.exe")) &&
                File.Exists(Path.Combine(targetDir, "AppSettings.xml"))) {
                File.WriteAllText(Path.Combine(OptiStrapConfig.AppDir, "current_version.txt"), latestGuid);
                return targetDir;
            }

            // Clean old versions
            if (Directory.Exists(VersionsRoot)) {
                foreach (string old in Directory.GetDirectories(VersionsRoot)) {
                    if (!string.Equals(old, targetDir, StringComparison.OrdinalIgnoreCase)) {
                        try { Directory.Delete(old, true); } catch { }
                    }
                }
            }
            Directory.CreateDirectory(targetDir);

            string mirror = SetupMirrors[0];
            string manifestText = null;
            using (var wc = new WebClient()) {
                wc.Headers[HttpRequestHeader.UserAgent] = "OptiStrap/1.0";
                foreach (string m in SetupMirrors) {
                    try {
                        manifestText = wc.DownloadString(m + "/" + latestGuid + "-rbxPkgManifest.txt");
                        mirror = m;
                        break;
                    } catch { }
                }
            }
            if (string.IsNullOrEmpty(manifestText))
                throw new Exception("Failed to download rbxPkgManifest.txt for " + latestGuid);

            var packages = ParseManifest(manifestText);
            string pkgCache = Path.Combine(OptiStrapConfig.AppDir, "PkgCache");
            Directory.CreateDirectory(pkgCache);

            using (var wc = new WebClient()) {
                wc.Headers[HttpRequestHeader.UserAgent] = "OptiStrap/1.0";
                for (int i = 0; i < packages.Count; i++) {
                    string pkg = packages[i];
                    string subDir;
                    if (!PackageMap.TryGetValue(pkg, out subDir)) continue; // skip WebView2RuntimeInstaller.zip etc.

                    int pct = 10 + (int)((i + 1) * 85.0 / packages.Count);
                    if (onProgress != null)
                        onProgress("Downloading " + pkg + " (" + (i + 1) + "/" + packages.Count + ")...", pct);

                    string zipPath = Path.Combine(pkgCache, pkg);
                    wc.DownloadFile(mirror + "/" + latestGuid + "-" + pkg, zipPath);

                    string destDir = Path.Combine(targetDir, subDir);
                    Directory.CreateDirectory(destDir);
                    ExtractOverwrite(zipPath, destDir);
                    try { File.Delete(zipPath); } catch { }
                }
            }

            File.WriteAllText(Path.Combine(targetDir, "AppSettings.xml"), AppSettingsXml);
            File.WriteAllText(Path.Combine(OptiStrapConfig.AppDir, "current_version.txt"), latestGuid);
            if (onProgress != null) onProgress("Ready.", 100);
            return targetDir;
        }

        static List<string> ParseManifest(string data) {
            var list = new List<string>();
            using (var sr = new StringReader(data)) {
                string header = sr.ReadLine();
                if (header != "v0") throw new Exception("Unsupported manifest: " + header);
                while (true) {
                    string name = sr.ReadLine();
                    string sig = sr.ReadLine();
                    string packed = sr.ReadLine();
                    string size = sr.ReadLine();
                    if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(sig) ||
                        string.IsNullOrEmpty(packed) || string.IsNullOrEmpty(size))
                        break;
                    if (name == "RobloxPlayerLauncher.exe") break;
                    if (name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                        list.Add(name);
                }
            }
            return list;
        }

        static void ExtractOverwrite(string zipPath, string destDir) {
            using (var archive = ZipFile.OpenRead(zipPath)) {
                foreach (var entry in archive.Entries) {
                    if (string.IsNullOrEmpty(entry.Name)) continue;
                    string fullOut = Path.GetFullPath(Path.Combine(destDir, entry.FullName));
                    Directory.CreateDirectory(Path.GetDirectoryName(fullOut));
                    entry.ExtractToFile(fullOut, true);
                }
            }
        }
    }
}
