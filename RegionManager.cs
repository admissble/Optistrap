using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace OptiStrap {
    public sealed class GeoInfo {
        public string Ip = "";
        public string City = "";
        public string Region = "";
        public string CountryCode = "";

        public string DisplayLabel {
            get {
                if (string.IsNullOrEmpty(City) && string.IsNullOrEmpty(CountryCode)) return Ip;
                if (string.IsNullOrEmpty(City)) return CountryCode;
                return string.IsNullOrEmpty(CountryCode) ? City : (City + ", " + CountryCode);
            }
        }
    }

    public sealed class RegionDefinition {
        public string Name;
        public string ShortCode;
        public string[] CityKeywords;
        public string CountryCode;

        public RegionDefinition(string name, string shortCode, string countryCode, params string[] keywords) {
            Name = name;
            ShortCode = shortCode;
            CountryCode = countryCode;
            CityKeywords = keywords ?? new string[0];
        }
    }

    public static class RegionManager {
        public static readonly RegionDefinition[] AllRegions = new[] {
            new RegionDefinition("Auto (Default)", "AUTO", ""),
            new RegionDefinition("Los Angeles, US", "LAX", "US", "los angeles", "el segundo", "culver city", "inglewood", "hawthorne", "torrance", "santa monica", "burbank", "glendale", "pasadena", "anaheim", "irvine"),
            new RegionDefinition("San Jose, US", "SJC", "US", "san jose", "santa clara", "fremont", "palo alto", "san francisco", "sunnyvale", "mountain view"),
            new RegionDefinition("Seattle, US", "SEA", "US", "seattle", "tukwila", "quincy", "bellevue", "redmond"),
            new RegionDefinition("Dallas, US", "DFW", "US", "dallas", "irving", "richardson", "plano", "fort worth", "carrollton"),
            new RegionDefinition("Chicago, US", "ORD", "US", "chicago", "elk grove", "schaumburg", "aurora"),
            new RegionDefinition("Ashburn, US", "IAD", "US", "ashburn", "reston", "manassas", "sterling", "herndon", "leesburg", "chantilly"),
            new RegionDefinition("New York, US", "NYC", "US", "new york", "newark", "secaucus", "jersey city", "weehawken", "parsippany", "piscataway"),
            new RegionDefinition("Miami, US", "MIA", "US", "miami", "doral", "fort lauderdale", "boca raton"),
            new RegionDefinition("London, UK", "LHR", "GB", "london", "slough", "hayes", "reading", "feltham"),
            new RegionDefinition("Frankfurt, DE", "FRA", "DE", "frankfurt"),
            new RegionDefinition("Amsterdam, NL", "AMS", "NL", "amsterdam", "schiphol", "haarlem"),
            new RegionDefinition("Paris, FR", "CDG", "FR", "paris", "saint-denis", "aubervilliers"),
            new RegionDefinition("Tokyo, JP", "NRT", "JP", "tokyo", "chiba", "saitama", "yokohama"),
            new RegionDefinition("Singapore, SG", "SIN", "SG", "singapore"),
            new RegionDefinition("Sydney, AU", "SYD", "AU", "sydney", "macquarie park", "alexandria"),
            new RegionDefinition("Sao Paulo, BR", "GRU", "BR", "sao paulo", "são paulo", "barueri", "osasco")
        };

        static readonly object CacheLock = new object();
        static Dictionary<string, GeoInfo> _geoCache;

        static string GeoCachePath {
            get { return Path.Combine(OptiStrapConfig.AppDir, "geo_cache.json"); }
        }

        public static string[] GetRegionNames() {
            var list = new string[AllRegions.Length];
            for (int i = 0; i < AllRegions.Length; i++) list[i] = AllRegions[i].Name;
            return list;
        }

        public static RegionDefinition FindRegion(string name) {
            if (!string.IsNullOrEmpty(name)) {
                foreach (var r in AllRegions) {
                    if (r.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) return r;
                }
            }
            return AllRegions[0];
        }

        public static bool MatchesRegion(GeoInfo geo, string targetRegionName) {
            if (geo == null) return false;
            var def = FindRegion(targetRegionName);
            if (def.ShortCode == "AUTO") return true;

            if (!string.IsNullOrEmpty(def.CountryCode) &&
                !string.Equals(geo.CountryCode, def.CountryCode, StringComparison.OrdinalIgnoreCase)) {
                return false;
            }

            string cityLower = (geo.City ?? "").ToLowerInvariant();
            string regLower = (geo.Region ?? "").ToLowerInvariant();
            foreach (string kw in def.CityKeywords) {
                if (cityLower.Contains(kw) || regLower.Contains(kw)) return true;
            }
            return false;
        }

        static void EnsureTls12() {
            try {
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
            } catch { }
        }

        static void LoadGeoCache() {
            if (_geoCache != null) return;
            _geoCache = new Dictionary<string, GeoInfo>(StringComparer.OrdinalIgnoreCase);
            try {
                if (File.Exists(GeoCachePath)) {
                    var ser = new JavaScriptSerializer();
                    var raw = ser.Deserialize<Dictionary<string, Dictionary<string, object>>>(File.ReadAllText(GeoCachePath));
                    if (raw != null) {
                        foreach (var kv in raw) {
                            var g = new GeoInfo { Ip = kv.Key };
                            object o;
                            if (kv.Value.TryGetValue("City", out o) && o != null) g.City = o.ToString();
                            if (kv.Value.TryGetValue("Region", out o) && o != null) g.Region = o.ToString();
                            if (kv.Value.TryGetValue("CountryCode", out o) && o != null) g.CountryCode = o.ToString();
                            _geoCache[kv.Key] = g;
                        }
                    }
                }
            } catch { }
        }

        static void SaveGeoCache() {
            try {
                Directory.CreateDirectory(OptiStrapConfig.AppDir);
                var ser = new JavaScriptSerializer();
                File.WriteAllText(GeoCachePath, ser.Serialize(_geoCache));
            } catch { }
        }

        public static GeoInfo GeolocateIp(string ip) {
            if (string.IsNullOrWhiteSpace(ip)) return null;
            ip = ip.Trim();

            lock (CacheLock) {
                LoadGeoCache();
                GeoInfo cached;
                if (_geoCache.TryGetValue(ip, out cached)) return cached;
            }

            EnsureTls12();
            try {
                var req = (HttpWebRequest)WebRequest.Create("http://ip-api.com/json/" + Uri.EscapeDataString(ip) + "?fields=status,countryCode,regionName,city");
                req.Timeout = 3500;
                req.UserAgent = "OptiStrap/2.0";
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var sr = new StreamReader(resp.GetResponseStream())) {
                    string json = sr.ReadToEnd();
                    var ser = new JavaScriptSerializer();
                    var map = ser.Deserialize<Dictionary<string, object>>(json);
                    if (map != null && map.ContainsKey("status") && string.Equals(map["status"] + "", "success", StringComparison.OrdinalIgnoreCase)) {
                        var info = new GeoInfo {
                            Ip = ip,
                            City = map.ContainsKey("city") && map["city"] != null ? map["city"].ToString() : "",
                            Region = map.ContainsKey("regionName") && map["regionName"] != null ? map["regionName"].ToString() : "",
                            CountryCode = map.ContainsKey("countryCode") && map["countryCode"] != null ? map["countryCode"].ToString() : ""
                        };
                        lock (CacheLock) {
                            LoadGeoCache();
                            _geoCache[ip] = info;
                            SaveGeoCache();
                        }
                        return info;
                    }
                }
            } catch { }
            return null;
        }

        static string FetchCsrfToken(string url, string cookie) {
            EnsureTls12();
            try {
                var req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "POST";
                req.ContentLength = 0;
                req.Timeout = 5000;
                req.UserAgent = "Roblox/WinInet";
                req.Headers.Add("Cookie", ".ROBLOSECURITY=" + cookie);
                using (var resp = (HttpWebResponse)req.GetResponse()) {
                    return resp.Headers["x-csrf-token"] ?? "";
                }
            } catch (WebException wex) {
                if (wex.Response != null) {
                    string tok = wex.Response.Headers["x-csrf-token"];
                    wex.Response.Close();
                    return tok ?? "";
                }
            } catch { }
            return "";
        }

        public static string GetAuthTicket(string cookie) {
            if (string.IsNullOrWhiteSpace(cookie)) return "";
            EnsureTls12();
            string url = "https://auth.roblox.com/v1/authentication-ticket";
            string csrf = FetchCsrfToken(url, cookie);
            if (string.IsNullOrEmpty(csrf)) return "";

            try {
                var req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "POST";
                req.ContentLength = 0;
                req.Timeout = 6000;
                req.UserAgent = "Roblox/WinInet";
                req.Referer = "https://www.roblox.com/";
                req.Headers.Add("Cookie", ".ROBLOSECURITY=" + cookie);
                req.Headers.Add("X-CSRF-TOKEN", csrf);
                using (var resp = (HttpWebResponse)req.GetResponse()) {
                    return resp.Headers["rbx-authentication-ticket"] ?? "";
                }
            } catch { }
            return "";
        }

        public static string BuildPlayUriFromPlaceId(string placeId, string cookie) {
            if (string.IsNullOrWhiteSpace(placeId)) return "";
            string ticket = GetAuthTicket(cookie);
            if (string.IsNullOrEmpty(ticket)) return "";

            long ts = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds;
            string placeLauncher = "https://assetgame.roblox.com/game/PlaceLauncher.ashx?request=RequestGame&browserTrackerId=0&placeId="
                + Uri.EscapeDataString(placeId.Trim()) + "&isPlayTogetherGame=false";
            return "roblox-player:1+launchmode:play+gameinfo:" + Uri.EscapeDataString(ticket)
                + "+launchtime:" + ts
                + "+placelauncherurl:" + Uri.EscapeDataString(placeLauncher)
                + "+browsertrackerid:0+robloxLocale:en_us+gameLocale:en_us";
        }

        static List<string> FetchPublicServerIds(string placeId) {
            EnsureTls12();
            var candidates = new List<string>();
            try {
                string url = "https://games.roblox.com/v1/games/" + Uri.EscapeDataString(placeId) + "/servers/Public?sortOrder=Desc&limit=100";
                var req = (HttpWebRequest)WebRequest.Create(url);
                req.Timeout = 6000;
                req.UserAgent = "OptiStrap/2.0";
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var sr = new StreamReader(resp.GetResponseStream())) {
                    var ser = new JavaScriptSerializer();
                    var root = ser.Deserialize<Dictionary<string, object>>(sr.ReadToEnd());
                    if (root != null && root.ContainsKey("data")) {
                        var arr = root["data"] as System.Collections.ArrayList;
                        if (arr != null) {
                            foreach (var item in arr) {
                                var srv = item as Dictionary<string, object>;
                                if (srv == null) continue;
                                int playing = srv.ContainsKey("playing") ? Convert.ToInt32(srv["playing"]) : 0;
                                int maxPlayers = srv.ContainsKey("maxPlayers") ? Convert.ToInt32(srv["maxPlayers"]) : 0;
                                if (maxPlayers > 0 && playing >= maxPlayers) continue;
                                if (srv.ContainsKey("id") && srv["id"] != null) {
                                    candidates.Add(srv["id"].ToString());
                                }
                            }
                        }
                    }
                }
            } catch { }
            return candidates;
        }

        static string PeekServerIp(string placeId, string jobId, string cookie, ref string csrf) {
            EnsureTls12();
            string endpoint = "https://gamejoin.roblox.com/v1/join-game-instance";
            if (string.IsNullOrEmpty(csrf)) csrf = FetchCsrfToken(endpoint, cookie);

            for (int attempt = 0; attempt < 2; attempt++) {
                try {
                    var ser = new JavaScriptSerializer();
                    string body = ser.Serialize(new Dictionary<string, object> {
                        { "placeId", long.Parse(placeId) },
                        { "gameId", jobId },
                        { "gameJoinAttemptId", Guid.NewGuid().ToString() },
                        { "isTeleport", false }
                    });
                    byte[] bytes = Encoding.UTF8.GetBytes(body);
                    var req = (HttpWebRequest)WebRequest.Create(endpoint);
                    req.Method = "POST";
                    req.ContentType = "application/json";
                    req.ContentLength = bytes.Length;
                    req.Timeout = 5000;
                    req.UserAgent = "Roblox/WinInet";
                    req.Headers.Add("Cookie", ".ROBLOSECURITY=" + cookie);
                    if (!string.IsNullOrEmpty(csrf)) req.Headers.Add("X-CSRF-TOKEN", csrf);
                    using (var st = req.GetRequestStream()) st.Write(bytes, 0, bytes.Length);

                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var sr = new StreamReader(resp.GetResponseStream())) {
                        var root = ser.Deserialize<Dictionary<string, object>>(sr.ReadToEnd());
                        if (root != null && root.ContainsKey("joinScript")) {
                            var js = root["joinScript"] as Dictionary<string, object>;
                            if (js != null) {
                                if (js.ContainsKey("UdmuxEndpoints")) {
                                    var eps = js["UdmuxEndpoints"] as System.Collections.ArrayList;
                                    if (eps != null && eps.Count > 0) {
                                        var ep0 = eps[0] as Dictionary<string, object>;
                                        if (ep0 != null && ep0.ContainsKey("Address") && ep0["Address"] != null) {
                                            return ep0["Address"].ToString();
                                        }
                                    }
                                }
                                if (js.ContainsKey("MachineAddress") && js["MachineAddress"] != null) {
                                    return js["MachineAddress"].ToString();
                                }
                            }
                        }
                    }
                    return "";
                } catch (WebException wex) {
                    if (wex.Response != null) {
                        string newTok = wex.Response.Headers["x-csrf-token"];
                        wex.Response.Close();
                        if (!string.IsNullOrEmpty(newTok) && attempt == 0) {
                            csrf = newTok;
                            continue;
                        }
                    }
                    return "";
                } catch {
                    return "";
                }
            }
            return "";
        }

        public static string TryResolveRegionalUri(string uriArg, OptiStrapConfig cfg, Action<string, int> statusCallback) {
            if (string.IsNullOrWhiteSpace(uriArg) || cfg == null || !cfg.EnableRegionLock) return uriArg;
            if (FindRegion(cfg.TargetRegion).ShortCode == "AUTO") return uriArg;

            string cookie = cfg.GetCookie();
            if (string.IsNullOrWhiteSpace(cookie)) return uriArg;

            try {
                // Extract placelauncherurl:... from roblox-player:1+...+placelauncherurl:<encoded>+...
                var mLauncher = Regex.Match(uriArg, @"placelauncherurl:([^+]+)", RegexOptions.IgnoreCase);
                if (!mLauncher.Success) return uriArg;

                string encodedLauncher = mLauncher.Groups[1].Value;
                string launcherUrl = Uri.UnescapeDataString(encodedLauncher);

                // Respect explicit server joins
                if (launcherUrl.IndexOf("RequestGameJob", StringComparison.OrdinalIgnoreCase) >= 0) return uriArg;

                var mPlace = Regex.Match(launcherUrl, @"[?&]placeId=(\d+)", RegexOptions.IgnoreCase);
                if (!mPlace.Success) return uriArg;
                string placeId = mPlace.Groups[1].Value;

                if (statusCallback != null) statusCallback("Scanning servers for " + cfg.TargetRegion + "...", 72);
                var servers = FetchPublicServerIds(placeId);
                if (servers.Count == 0) return uriArg;

                int maxScan = Math.Max(3, Math.Min(40, cfg.MaxServerScan));
                int limit = Math.Min(maxScan, servers.Count);
                string csrf = "";

                for (int i = 0; i < limit; i++) {
                    int pct = 74 + (int)((i + 1) * 20.0 / limit);
                    if (statusCallback != null) {
                        statusCallback("Checking server " + (i + 1) + "/" + limit + " for " + FindRegion(cfg.TargetRegion).ShortCode + "...", pct);
                    }
                    string ip = PeekServerIp(placeId, servers[i], cookie, ref csrf);
                    if (string.IsNullOrEmpty(ip)) continue;
                    GeoInfo geo = GeolocateIp(ip);
                    if (MatchesRegion(geo, cfg.TargetRegion)) {
                        string updatedLauncher = Regex.Replace(launcherUrl, @"request=RequestGame(?:WithTicket)?\b", "request=RequestGameJob", RegexOptions.IgnoreCase);
                        if (Regex.IsMatch(updatedLauncher, @"[?&]gameId=", RegexOptions.IgnoreCase)) {
                            updatedLauncher = Regex.Replace(updatedLauncher, @"([?&]gameId=)[^&]*", "${1}" + servers[i], RegexOptions.IgnoreCase);
                        } else {
                            updatedLauncher += (updatedLauncher.Contains("?") ? "&" : "?") + "gameId=" + Uri.EscapeDataString(servers[i]);
                        }
                        if (statusCallback != null) statusCallback("Locked " + geo.DisplayLabel + " server!", 98);
                        return uriArg.Replace("placelauncherurl:" + encodedLauncher, "placelauncherurl:" + Uri.EscapeDataString(updatedLauncher));
                    }
                }
            } catch { }
            return uriArg;
        }

        public static string ExportWebUserscript(string targetRegion) {
            Directory.CreateDirectory(OptiStrapConfig.AppDir);
            string path = Path.Combine(OptiStrapConfig.AppDir, "OptiStrap_Web.user.js");
            string safeReg = (targetRegion ?? "Los Angeles, US").Replace("'", "");
            string js = "// ==UserScript==\r\n"
                + "// @name         OptiStrap Web Region Helper\r\n"
                + "// @namespace    https://optistrap.local/\r\n"
                + "// @version      1.0\r\n"
                + "// @description  Shows active OptiStrap region lock status on Roblox game pages and lets you copy Place IDs.\r\n"
                + "// @match        https://www.roblox.com/games/*\r\n"
                + "// @grant        none\r\n"
                + "// ==/UserScript==\r\n\r\n"
                + "(function() {\r\n"
                + "  'use strict';\r\n"
                + "  const m = location.pathname.match(/\\/games\\/(\\d+)/);\r\n"
                + "  if (!m) return;\r\n"
                + "  const placeId = m[1];\r\n"
                + "  const pill = document.createElement('button');\r\n"
                + "  pill.textContent = 'OptiStrap: " + safeReg + " (Place ' + placeId + ')';\r\n"
                + "  pill.style.cssText = 'position:fixed;bottom:18px;right:18px;z-index:99999;padding:9px 15px;border-radius:999px;background:#15151a;color:#f5f5f8;border:1px solid #2c2c36;font:600 12px Segoe UI,sans-serif;cursor:pointer;box-shadow:0 6px 20px rgba(0,0,0,0.45);';\r\n"
                + "  pill.onclick = () => {\r\n"
                + "    navigator.clipboard && navigator.clipboard.writeText(placeId);\r\n"
                + "    pill.textContent = 'Copied Place ID: ' + placeId;\r\n"
                + "    setTimeout(() => { pill.textContent = 'OptiStrap: " + safeReg + " (Place ' + placeId + ')'; }, 1800);\r\n"
                + "  };\r\n"
                + "  document.body.appendChild(pill);\r\n"
                + "})();\r\n";
            File.WriteAllText(path, js);
            return path;
        }

        public static void StartLogRegionMonitor(DateTime launchTimeUtc, OptiStrapConfig cfg, Action<GeoInfo> onRegionDetected, Func<bool> shouldStop) {
            if (cfg == null || !cfg.ShowRegionOverlay) return;
            var t = new Thread(() => {
                try {
                    string logsDir = Path.Combine(Optimizer.RobloxDir, "logs");
                    string lastReportedIp = "";
                    long lastPos = 0;
                    string activeLog = null;

                    while (!shouldStop()) {
                        if (Directory.Exists(logsDir)) {
                            string newest = null;
                            DateTime newestTime = launchTimeUtc.AddSeconds(-5);
                            foreach (string f in Directory.GetFiles(logsDir, "*.log")) {
                                DateTime wt = File.GetLastWriteTimeUtc(f);
                                if (wt > newestTime) {
                                    newestTime = wt;
                                    newest = f;
                                }
                            }
                            if (newest != null && newest != activeLog) {
                                activeLog = newest;
                                lastPos = 0;
                            }
                            if (activeLog != null && File.Exists(activeLog)) {
                                using (var fs = new FileStream(activeLog, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) {
                                    if (fs.Length > lastPos) {
                                        fs.Seek(lastPos, SeekOrigin.Begin);
                                        using (var sr = new StreamReader(fs)) {
                                            string chunk = sr.ReadToEnd();
                                            lastPos = fs.Position;
                                            var m = Regex.Match(chunk, @"(?:UDMUX Address\s*=\s*|Server Address\s*[:=]\s*|Connecting to\s+|Connection accepted from\s+)(\d+\.\d+\.\d+\.\d+)");
                                            if (m.Success) {
                                                string ip = m.Groups[1].Value;
                                                if (ip != lastReportedIp && !ip.StartsWith("127.") && !ip.StartsWith("10.") && !ip.StartsWith("192.168.")) {
                                                    lastReportedIp = ip;
                                                    GeoInfo geo = GeolocateIp(ip);
                                                    if (geo != null && onRegionDetected != null) {
                                                        onRegionDetected(geo);
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        Thread.Sleep(900);
                    }
                } catch { }
            });
            t.IsBackground = true;
            t.Start();
        }
    }
}
