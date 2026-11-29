using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;

namespace HOI4AutoSave
{
    public sealed class AppConfig
    {
        public int MaxBackups { get; set; }
        public bool WatchAllSaves { get; set; }
        public bool AutoWatchEnabled { get; set; }

        public AppConfig()
        {
            MaxBackups = 99;
            WatchAllSaves = false;
            AutoWatchEnabled = true;
        }
    }

    public sealed class SettingsCheckResult
    {
        public bool Exists { get; set; }
        public bool SaveAsBinaryNo { get; set; }
        public bool AutosaveEnabled { get; set; }
        public string AutosaveValue { get; set; }
        public string SummaryText { get; set; }

        public SettingsCheckResult()
        {
            AutosaveValue = "";
            SummaryText = "";
        }
    }

    public sealed class SaveHeaderInfo
    {
        public bool IsBinary { get; set; }
        public string PlayerTag { get; set; }
        public string GameDate { get; set; }

        public SaveHeaderInfo()
        {
            PlayerTag = "UNK";
            GameDate = "未知日期";
        }
    }

    public sealed class CountryMeta
    {
        public string Name { get; set; }
        public string ColorHex { get; set; }

        public CountryMeta(string name, string colorHex)
        {
            Name = name;
            ColorHex = colorHex;
        }
    }

    public sealed class SaveBackupItem
    {
        public string IndexText { get; set; }
        public string FileName { get; set; }
        public string FullPath { get; set; }
        public string PlayerTag { get; set; }
        public string CountryName { get; set; }
        public Brush BadgeBrush { get; set; }
        public string GameDateRaw { get; set; }
        public string GameDateDisplay { get; set; }
        public long Timestamp { get; set; }
        public long FileLastWriteTicks { get; set; }
        public string BackupTimeDisplay { get; set; }
        public long FileSizeBytes { get; set; }
        public string FileSizeDisplay { get; set; }
        public bool IsBinary { get; set; }
        public string SearchKey { get; set; }
    }

    public sealed class ConsoleCmdItem
    {
        public string Category { get; set; }
        public string Command { get; set; }
        public string Description { get; set; }
        public string Example { get; set; }
    }

    public sealed class BackupEventArgs : EventArgs
    {
        public string FileName { get; set; }
        public string Message { get; set; }
    }

    public static class CountryCatalog
    {
        private static readonly Dictionary<string, CountryMeta> Map = BuildMap();

        private static Dictionary<string, CountryMeta> BuildMap()
        {
            var d = new Dictionary<string, CountryMeta>(StringComparer.OrdinalIgnoreCase);

            // 主要国家与常见剧本国
            d["GER"] = new CountryMeta("德国", "#4A5568");
            d["SOV"] = new CountryMeta("苏联", "#B83232");
            d["USA"] = new CountryMeta("美国", "#2B6CB0");
            d["ENG"] = new CountryMeta("英国", "#C05621");
            d["FRA"] = new CountryMeta("法国", "#3182CE");
            d["ITA"] = new CountryMeta("意大利", "#2F855A");
            d["JAP"] = new CountryMeta("日本", "#C53030");
            d["CHI"] = new CountryMeta("中华民国", "#2B6CB0");
            d["PRC"] = new CountryMeta("中国共产党", "#C53030");
            d["POL"] = new CountryMeta("波兰", "#D53F8C");
            d["ROM"] = new CountryMeta("罗马尼亚", "#D69E2E");
            d["HUN"] = new CountryMeta("匈牙利", "#B7791F");
            d["BUL"] = new CountryMeta("保加利亚", "#38A169");
            d["TUR"] = new CountryMeta("土耳其", "#9B2C2C");
            d["GRE"] = new CountryMeta("希腊", "#3182CE");
            d["YUG"] = new CountryMeta("南斯拉夫", "#4C51BF");
            d["CZE"] = new CountryMeta("捷克斯洛伐克", "#319795");
            d["FIN"] = new CountryMeta("芬兰", "#4299E1");
            d["SWE"] = new CountryMeta("瑞典", "#2B6CB0");
            d["NOR"] = new CountryMeta("挪威", "#805AD5");
            d["DEN"] = new CountryMeta("丹麦", "#9B2C2C");
            d["HOL"] = new CountryMeta("荷兰", "#DD6B20");
            d["BEL"] = new CountryMeta("比利时", "#B7791F");
            d["LUX"] = new CountryMeta("卢森堡", "#38B2AC");
            d["SWI"] = new CountryMeta("瑞士", "#C53030");
            d["AUS"] = new CountryMeta("奥地利", "#718096");
            d["SPR"] = new CountryMeta("西班牙", "#D69E2E");
            d["SPA"] = new CountryMeta("西班牙国", "#B7791F");
            d["SPD"] = new CountryMeta("西班牙共和国", "#805AD5");
            d["POR"] = new CountryMeta("葡萄牙", "#2F855A");
            d["IRE"] = new CountryMeta("爱尔兰", "#38A169");

            // 中国军阀与周边
            d["MAN"] = new CountryMeta("满洲国", "#D69E2E");
            d["MEN"] = new CountryMeta("蒙疆", "#975A16");
            d["SHX"] = new CountryMeta("晋系", "#5A67D8");
            d["GXC"] = new CountryMeta("桂系", "#4A5568");
            d["YUN"] = new CountryMeta("滇系", "#6B46C1");
            d["XSM"] = new CountryMeta("马家军", "#744210");
            d["SIK"] = new CountryMeta("新疆", "#9C4221");
            d["TIB"] = new CountryMeta("西藏", "#B7791F");
            d["MON"] = new CountryMeta("蒙古", "#C05621");
            d["TAN"] = new CountryMeta("唐努图瓦", "#9B2C2C");
            d["KOR"] = new CountryMeta("韩国", "#3182CE");
            d["SIA"] = new CountryMeta("暹罗", "#805AD5");

            // 英联邦与美洲
            d["CAN"] = new CountryMeta("加拿大", "#C53030");
            d["AST"] = new CountryMeta("澳大利亚", "#319795");
            d["NZL"] = new CountryMeta("新西兰", "#2C7A7B");
            d["SAF"] = new CountryMeta("南非", "#38A169");
            d["RAJ"] = new CountryMeta("英属印度", "#DD6B20");
            d["MAL"] = new CountryMeta("英属马来亚", "#B7791F");
            d["INS"] = new CountryMeta("荷属东印度", "#C05621");
            d["PHI"] = new CountryMeta("菲律宾", "#3182CE");
            d["MEX"] = new CountryMeta("墨西哥", "#2F855A");
            d["BRA"] = new CountryMeta("巴西", "#38A169");
            d["ARG"] = new CountryMeta("阿根廷", "#4299E1");
            d["CHL"] = new CountryMeta("智利", "#E53E3E");
            d["COL"] = new CountryMeta("哥伦比亚", "#D69E2E");
            d["VEN"] = new CountryMeta("委内瑞拉", "#B7791F");
            d["PER"] = new CountryMeta("秘鲁", "#C53030");
            d["BOL"] = new CountryMeta("玻利维亚", "#38A169");
            d["ECU"] = new CountryMeta("厄瓜多尔", "#D69E2E");
            d["PAR"] = new CountryMeta("巴拉圭", "#3182CE");
            d["URG"] = new CountryMeta("乌拉圭", "#4299E1");
            d["CUB"] = new CountryMeta("古巴", "#3182CE");
            d["HAI"] = new CountryMeta("海地", "#4C51BF");
            d["DOM"] = new CountryMeta("多米尼加", "#3182CE");
            d["GUA"] = new CountryMeta("危地马拉", "#4299E1");
            d["HON"] = new CountryMeta("洪都拉斯", "#4299E1");
            d["ELS"] = new CountryMeta("萨尔瓦多", "#3182CE");
            d["NIC"] = new CountryMeta("尼加拉瓜", "#3182CE");
            d["COS"] = new CountryMeta("哥斯达黎加", "#3182CE");
            d["PAN"] = new CountryMeta("巴拿马", "#3182CE");

            // 东欧、波罗的海、中东与非洲
            d["EST"] = new CountryMeta("爱沙尼亚", "#3182CE");
            d["LAT"] = new CountryMeta("拉脱维亚", "#9B2C2C");
            d["LIT"] = new CountryMeta("立陶宛", "#B7791F");
            d["SLO"] = new CountryMeta("斯洛伐克", "#4C51BF");
            d["CRO"] = new CountryMeta("克罗地亚", "#C53030");
            d["ALB"] = new CountryMeta("阿尔巴尼亚", "#9B2C2C");
            d["IRQ"] = new CountryMeta("伊拉克", "#744210");
            d["PER_OLD"] = new CountryMeta("伊朗", "#2F855A");
            d["AFG"] = new CountryMeta("阿富汗", "#4A5568");
            d["SAU"] = new CountryMeta("沙特阿拉伯", "#2F855A");
            d["YEM"] = new CountryMeta("也门", "#9B2C2C");
            d["OMA"] = new CountryMeta("阿曼", "#C53030");
            d["ETH"] = new CountryMeta("埃塞俄比亚", "#38A169");
            d["LIB"] = new CountryMeta("利比里亚", "#3182CE");
            d["EGY"] = new CountryMeta("埃及", "#D69E2E");
            d["SYR"] = new CountryMeta("叙利亚", "#2F855A");
            d["LEB"] = new CountryMeta("黎巴嫩", "#C53030");
            d["JOR"] = new CountryMeta("约旦", "#744210");
            d["PAL"] = new CountryMeta("巴勒斯坦", "#2F855A");
            d["ISR"] = new CountryMeta("以色列", "#3182CE");
            d["UKR"] = new CountryMeta("乌克兰", "#D69E2E");
            d["BLR"] = new CountryMeta("白俄罗斯", "#2F855A");
            d["GEO"] = new CountryMeta("格鲁吉亚", "#C53030");
            d["ARM"] = new CountryMeta("亚美尼亚", "#DD6B20");
            d["AZR"] = new CountryMeta("阿塞拜疆", "#319795");
            d["KAZ"] = new CountryMeta("哈萨克斯坦", "#38B2AC");
            d["DDR"] = new CountryMeta("东德", "#9B2C2C");
            d["WGR"] = new CountryMeta("西德", "#4A5568");
            d["VIE"] = new CountryMeta("越南", "#C53030");
            d["CAM"] = new CountryMeta("柬埔寨", "#3182CE");
            d["LAO"] = new CountryMeta("老挝", "#C53030");
            d["PAK"] = new CountryMeta("巴基斯坦", "#2F855A");
            d["BAN"] = new CountryMeta("孟加拉国", "#2F855A");
            d["BRM"] = new CountryMeta("缅甸", "#38A169");
            d["NEP"] = new CountryMeta("尼泊尔", "#C53030");
            d["BHU"] = new CountryMeta("不丹", "#DD6B20");
            d["ICE"] = new CountryMeta("冰岛", "#3182CE");
            d["COG"] = new CountryMeta("比属刚果", "#D69E2E");

            // 特殊标记
            d["BIN"] = new CountryMeta("二进制存档", "#5A657D");
            d["SAV"] = new CountryMeta("自定义存档", "#5A657D");
            d["UNK"] = new CountryMeta("未知国家", "#5A657D");

            return d;
        }

        public static CountryMeta Resolve(string tag)
        {
            if (string.IsNullOrEmpty(tag))
            {
                return new CountryMeta("未知国家", "#5A657D");
            }
            CountryMeta meta;
            if (Map.TryGetValue(tag.Trim(), out meta))
            {
                return meta;
            }
            return new CountryMeta(tag.ToUpperInvariant(), "#4A6FA5");
        }
    }

    public sealed class SaveManagerEngine : IDisposable
    {
        private static readonly DateTime UnixEpochUtc = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        private static readonly Regex PlayerRegex = new Regex(@"^\s*player\s*=\s*""([^""]+)""", RegexOptions.Compiled);
        private static readonly Regex DateRegex = new Regex(@"^\s*date\s*=\s*""([^""]+)""", RegexOptions.Compiled);
        private static readonly Regex SaveAsBinaryRegex = new Regex(@"(?im)^(\s*save_as_binary\s*=).*$", RegexOptions.Compiled);
        private static readonly Regex AutosaveLineRegex = new Regex(@"(?im)^(\s*autosave\s*=\s*""?)([^""\r\n]+)(""?).*$", RegexOptions.Compiled);
        private static readonly Regex BackupNameRegex = new Regex(@"^([A-Za-z0-9_]+)-([^-]+)-(\d+)\.hoi4$", RegexOptions.Compiled);

        private readonly object _syncLock = new object();
        private readonly Dictionary<string, string> _lastSignatures = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private FileSystemWatcher _watcher;
        private Timer _pollTimer;
        private int _scanInProgress;
        private bool _disposed;
        private long _lastBackupTs;

        public string Hoi4Dir { get; private set; }
        public string SaveGamesDir { get; private set; }
        public string SettingsFilePath { get; private set; }
        public string LocalDir { get; private set; }
        public string ConfigPath { get; private set; }
        public AppConfig Config { get; private set; }

        public event EventHandler<BackupEventArgs> BackupCreated;
        public event EventHandler<BackupEventArgs> ErrorOccurred;

        public SaveManagerEngine()
            : this(null, null, null)
        {
        }

        public SaveManagerEngine(string hoi4DirOverride, string localDirOverride, string configPathOverride)
        {
            if (!string.IsNullOrEmpty(hoi4DirOverride))
            {
                Hoi4Dir = hoi4DirOverride;
            }
            else
            {
                Hoi4Dir = ResolveDefaultHoi4Dir();
            }

            SaveGamesDir = Path.Combine(Hoi4Dir, "save games");
            SettingsFilePath = Path.Combine(Hoi4Dir, "settings.txt");

            if (!string.IsNullOrEmpty(localDirOverride))
            {
                LocalDir = localDirOverride;
            }
            else
            {
                LocalDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "local");
            }

            if (!string.IsNullOrEmpty(configPathOverride))
            {
                ConfigPath = configPathOverride;
            }
            else
            {
                ConfigPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json");
            }

            EnsureLocalDir();
            Config = LoadConfig();
        }

        private static string ResolveDefaultHoi4Dir()
        {
            string myDocs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (!string.IsNullOrEmpty(myDocs))
            {
                string candidate = Path.Combine(myDocs, @"Paradox Interactive\Hearts of Iron IV");
                if (Directory.Exists(candidate))
                {
                    return candidate;
                }
            }

            string userProfile = Environment.GetEnvironmentVariable("USERPROFILE");
            if (!string.IsNullOrEmpty(userProfile))
            {
                string candidate = Path.Combine(userProfile, @"Documents\Paradox Interactive\Hearts of Iron IV");
                if (Directory.Exists(candidate))
                {
                    return candidate;
                }
            }

            if (!string.IsNullOrEmpty(myDocs))
            {
                return Path.Combine(myDocs, @"Paradox Interactive\Hearts of Iron IV");
            }
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"Paradox Interactive\Hearts of Iron IV");
        }

        public void EnsureLocalDir()
        {
            if (!Directory.Exists(LocalDir))
            {
                Directory.CreateDirectory(LocalDir);
            }
        }

        public bool SaveGamesDirExists()
        {
            return Directory.Exists(SaveGamesDir);
        }

        public bool IsHoi4Running()
        {
            try
            {
                Process[] procs = Process.GetProcessesByName("hoi4");
                if (procs == null)
                {
                    return false;
                }
                bool running = procs.Length > 0;
                for (int i = 0; i < procs.Length; i++)
                {
                    procs[i].Dispose();
                }
                return running;
            }
            catch
            {
                return false;
            }
        }

        public AppConfig LoadConfig()
        {
            var cfg = new AppConfig();
            try
            {
                if (!File.Exists(ConfigPath))
                {
                    return cfg;
                }
                string text = File.ReadAllText(ConfigPath, Encoding.UTF8);
                Match mMax = Regex.Match(text, @"""MaxBackups""\s*:\s*(\d+)");
                if (mMax.Success)
                {
                    int val;
                    if (int.TryParse(mMax.Groups[1].Value, out val) && val >= 1 && val <= 9999)
                    {
                        cfg.MaxBackups = val;
                    }
                }
                Match mAll = Regex.Match(text, @"""WatchAllSaves""\s*:\s*(true|false)", RegexOptions.IgnoreCase);
                if (mAll.Success)
                {
                    cfg.WatchAllSaves = string.Equals(mAll.Groups[1].Value, "true", StringComparison.OrdinalIgnoreCase);
                }
                Match mAuto = Regex.Match(text, @"""AutoWatchEnabled""\s*:\s*(true|false)", RegexOptions.IgnoreCase);
                if (mAuto.Success)
                {
                    cfg.AutoWatchEnabled = string.Equals(mAuto.Groups[1].Value, "true", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                // 配置读取失败时使用默认值
            }
            return cfg;
        }

        public void SaveConfig()
        {
            try
            {
                string dir = Path.GetDirectoryName(ConfigPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                var sb = new StringBuilder();
                sb.AppendLine("{");
                sb.AppendLine(string.Format("  \"MaxBackups\": {0},", Config.MaxBackups));
                sb.AppendLine(string.Format("  \"WatchAllSaves\": {0},", Config.WatchAllSaves ? "true" : "false"));
                sb.AppendLine(string.Format("  \"AutoWatchEnabled\": {0}", Config.AutoWatchEnabled ? "true" : "false"));
                sb.AppendLine("}");
                File.WriteAllText(ConfigPath, sb.ToString(), new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                RaiseError("保存配置失败：" + ex.Message);
            }
        }

        public SettingsCheckResult CheckSettings()
        {
            var res = new SettingsCheckResult();
            if (!File.Exists(SettingsFilePath))
            {
                res.Exists = false;
                res.SummaryText = "未找到 settings.txt";
                return res;
            }

            res.Exists = true;
            try
            {
                string content = File.ReadAllText(SettingsFilePath, Encoding.UTF8);
                Match mBin = Regex.Match(content, @"(?im)^\s*save_as_binary\s*=\s*([^\s\r\n]+)");
                if (mBin.Success)
                {
                    res.SaveAsBinaryNo = string.Equals(mBin.Groups[1].Value.Trim(), "no", StringComparison.OrdinalIgnoreCase);
                }

                Match mAuto = AutosaveLineRegex.Match(content);
                if (mAuto.Success)
                {
                    string val = mAuto.Groups[2].Value.Trim();
                    res.AutosaveValue = val;
                    res.AutosaveEnabled = !string.IsNullOrEmpty(val)
                        && !string.Equals(val, "NONE", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(val, "NEVER", StringComparison.OrdinalIgnoreCase);
                }

                string binText = res.SaveAsBinaryNo ? "明文存档(正常)" : "二进制存档(建议修复)";
                string autoText = res.AutosaveEnabled ? ("自动存档:" + res.AutosaveValue) : "自动存档未开启";
                res.SummaryText = binText + " · " + autoText;
            }
            catch (Exception ex)
            {
                res.SummaryText = "读取设置失败: " + ex.Message;
            }
            return res;
        }

        public bool FixSettingsToPlaintext(out string message)
        {
            if (!File.Exists(SettingsFilePath))
            {
                message = "未找到 settings.txt：" + SettingsFilePath;
                return false;
            }

            try
            {
                string backupPath = SettingsFilePath + ".bak";
                File.Copy(SettingsFilePath, backupPath, true);

                string content = File.ReadAllText(SettingsFilePath, Encoding.UTF8);
                if (SaveAsBinaryRegex.IsMatch(content))
                {
                    content = SaveAsBinaryRegex.Replace(content, "save_as_binary=no");
                }
                else
                {
                    if (!content.EndsWith("\n") && content.Length > 0)
                    {
                        content += Environment.NewLine;
                    }
                    content += "save_as_binary=no" + Environment.NewLine;
                }

                Match mAuto = AutosaveLineRegex.Match(content);
                if (mAuto.Success)
                {
                    string curVal = mAuto.Groups[2].Value.Trim();
                    if (string.IsNullOrEmpty(curVal)
                        || string.Equals(curVal, "NONE", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(curVal, "NEVER", StringComparison.OrdinalIgnoreCase))
                    {
                        content = AutosaveLineRegex.Replace(content, "autosave=\"MONTHLY\"");
                    }
                }
                else
                {
                    if (!content.EndsWith("\n") && content.Length > 0)
                    {
                        content += Environment.NewLine;
                    }
                    content += "autosave=\"MONTHLY\"" + Environment.NewLine;
                }

                File.WriteAllText(SettingsFilePath, content, new UTF8Encoding(false));
                message = "已修复 settings.txt（原文件已备份至 settings.txt.bak）";
                return true;
            }
            catch (Exception ex)
            {
                message = "修复 settings.txt 失败：" + ex.Message;
                return false;
            }
        }

        public SaveHeaderInfo ParseSaveHeader(string filePath)
        {
            var info = new SaveHeaderInfo();
            try
            {
                using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var sr = new StreamReader(fs, Encoding.UTF8, true))
                {
                    string firstLine = sr.ReadLine();
                    if (firstLine == null)
                    {
                        info.IsBinary = true;
                        info.PlayerTag = "BIN";
                        info.GameDate = "二进制存档";
                        return info;
                    }

                    string trimmedFirst = firstLine.Trim().TrimStart('\uFEFF');
                    if (!string.Equals(trimmedFirst, "HOI4txt", StringComparison.OrdinalIgnoreCase))
                    {
                        info.IsBinary = true;
                        info.PlayerTag = InferTagFromFileName(filePath, "BIN");
                        info.GameDate = "二进制存档";
                        return info;
                    }

                    string foundPlayer = null;
                    string foundDate = null;
                    for (int i = 0; i < 80; i++)
                    {
                        string line = sr.ReadLine();
                        if (line == null)
                        {
                            break;
                        }
                        if (foundPlayer == null)
                        {
                            Match mp = PlayerRegex.Match(line);
                            if (mp.Success)
                            {
                                foundPlayer = mp.Groups[1].Value.Trim().ToUpperInvariant();
                            }
                        }
                        if (foundDate == null)
                        {
                            Match md = DateRegex.Match(line);
                            if (md.Success)
                            {
                                foundDate = md.Groups[1].Value.Trim();
                            }
                        }
                        if (foundPlayer != null && foundDate != null)
                        {
                            break;
                        }
                    }

                    if (foundPlayer == null && foundDate == null)
                    {
                        info.IsBinary = true;
                        info.PlayerTag = InferTagFromFileName(filePath, "BIN");
                        info.GameDate = "二进制存档";
                    }
                    else
                    {
                        info.IsBinary = false;
                        info.PlayerTag = string.IsNullOrEmpty(foundPlayer) ? "UNK" : SanitizeToken(foundPlayer);
                        info.GameDate = string.IsNullOrEmpty(foundDate) ? "未知日期" : SanitizeToken(foundDate);
                    }
                }
            }
            catch
            {
                info.IsBinary = true;
                info.PlayerTag = InferTagFromFileName(filePath, "BIN");
                info.GameDate = "二进制存档";
            }
            return info;
        }

        private static string InferTagFromFileName(string filePath, string fallback)
        {
            string stem = Path.GetFileNameWithoutExtension(filePath);
            if (!string.IsNullOrEmpty(stem))
            {
                Match m = Regex.Match(stem, @"^([A-Z]{2,4})_");
                if (m.Success)
                {
                    return m.Groups[1].Value;
                }
            }
            return fallback;
        }

        private static string SanitizeToken(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "UNK";
            }
            char[] invalid = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder(value.Length);
            for (int i = 0; i < value.Length; i++)
            {
                char ch = value[i];
                if (ch == '-' || Array.IndexOf(invalid, ch) >= 0)
                {
                    sb.Append('_');
                }
                else
                {
                    sb.Append(ch);
                }
            }
            return sb.ToString();
        }

        private static long GetUnixSeconds(DateTime utcTime)
        {
            if (utcTime.Kind != DateTimeKind.Utc)
            {
                utcTime = utcTime.ToUniversalTime();
            }
            return (long)(utcTime - UnixEpochUtc).TotalSeconds;
        }

        private static DateTime UnixSecondsToLocal(long unixSeconds)
        {
            return UnixEpochUtc.AddSeconds(unixSeconds).ToLocalTime();
        }

        public void StartWatching()
        {
            lock (_syncLock)
            {
                if (_disposed)
                {
                    return;
                }
                StopWatchingInternal();
                SeedInitialSignatures();

                if (SaveGamesDirExists())
                {
                    try
                    {
                        _watcher = new FileSystemWatcher(SaveGamesDir, "*.hoi4");
                        _watcher.NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.CreationTime;
                        _watcher.IncludeSubdirectories = false;
                        _watcher.Changed += OnWatcherEvent;
                        _watcher.Created += OnWatcherEvent;
                        _watcher.Renamed += OnWatcherRenamed;
                        _watcher.EnableRaisingEvents = true;
                    }
                    catch (Exception ex)
                    {
                        RaiseError("启动目录监听失败：" + ex.Message);
                    }
                }

                _pollTimer = new Timer(OnPollTimerTick, null, 2000, 2000);
            }
        }

        public void StopWatching()
        {
            lock (_syncLock)
            {
                StopWatchingInternal();
            }
        }

        private void StopWatchingInternal()
        {
            if (_watcher != null)
            {
                try
                {
                    _watcher.EnableRaisingEvents = false;
                    _watcher.Changed -= OnWatcherEvent;
                    _watcher.Created -= OnWatcherEvent;
                    _watcher.Renamed -= OnWatcherRenamed;
                    _watcher.Dispose();
                }
                catch { }
                _watcher = null;
            }
            if (_pollTimer != null)
            {
                try
                {
                    _pollTimer.Dispose();
                }
                catch { }
                _pollTimer = null;
            }
        }

        private void SeedInitialSignatures()
        {
            if (!SaveGamesDirExists())
            {
                return;
            }
            try
            {
                string[] files = Directory.GetFiles(SaveGamesDir, "*.hoi4");
                for (int i = 0; i < files.Length; i++)
                {
                    var fi = new FileInfo(files[i]);
                    if (fi.Exists && fi.Length > 0)
                    {
                        _lastSignatures[fi.Name] = BuildSignature(fi);
                    }
                }
            }
            catch { }
        }

        private static string BuildSignature(FileInfo fi)
        {
            return fi.Length.ToString(CultureInfo.InvariantCulture) + "|" + fi.LastWriteTimeUtc.Ticks.ToString(CultureInfo.InvariantCulture);
        }

        private void OnWatcherEvent(object sender, FileSystemEventArgs e)
        {
            if (!Config.AutoWatchEnabled || string.IsNullOrEmpty(e.FullPath))
            {
                return;
            }
            if (!ShouldWatchFile(Path.GetFileName(e.FullPath)))
            {
                return;
            }
            ThreadPool.QueueUserWorkItem(delegate { TryProcessFileChange(e.FullPath); });
        }

        private void OnWatcherRenamed(object sender, RenamedEventArgs e)
        {
            if (!Config.AutoWatchEnabled || string.IsNullOrEmpty(e.FullPath))
            {
                return;
            }
            if (!ShouldWatchFile(Path.GetFileName(e.FullPath)))
            {
                return;
            }
            ThreadPool.QueueUserWorkItem(delegate { TryProcessFileChange(e.FullPath); });
        }

        private void OnPollTimerTick(object state)
        {
            if (!Config.AutoWatchEnabled || _disposed || !SaveGamesDirExists())
            {
                return;
            }
            if (Interlocked.CompareExchange(ref _scanInProgress, 1, 0) != 0)
            {
                return;
            }
            try
            {
                if (Config.WatchAllSaves)
                {
                    string[] files = Directory.GetFiles(SaveGamesDir, "*.hoi4");
                    for (int i = 0; i < files.Length; i++)
                    {
                        string name = Path.GetFileName(files[i]);
                        if (ShouldWatchFile(name))
                        {
                            TryProcessFileChange(files[i]);
                        }
                    }
                }
                else
                {
                    string autoPath = Path.Combine(SaveGamesDir, "autosave.hoi4");
                    if (File.Exists(autoPath))
                    {
                        TryProcessFileChange(autoPath);
                    }
                }
            }
            catch { }
            finally
            {
                Interlocked.Exchange(ref _scanInProgress, 0);
            }
        }

        private bool ShouldWatchFile(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
            {
                return false;
            }
            if (!fileName.EndsWith(".hoi4", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            if (fileName.StartsWith("myw-", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            if (Config.WatchAllSaves)
            {
                return true;
            }
            return string.Equals(fileName, "autosave.hoi4", StringComparison.OrdinalIgnoreCase);
        }

        private void TryProcessFileChange(string filePath)
        {
            string dummyErr;
            BackupFileIfNeeded(filePath, false, out dummyErr);
        }

        public string BackupNow(string sourceFilePath, bool force)
        {
            string err;
            string result = BackupFileIfNeeded(sourceFilePath, force, out err);
            if (!string.IsNullOrEmpty(err))
            {
                throw new InvalidOperationException(err);
            }
            return result;
        }

        private string BackupFileIfNeeded(string sourceFilePath, bool force, out string errorMsg)
        {
            errorMsg = null;
            if (string.IsNullOrEmpty(sourceFilePath) || !File.Exists(sourceFilePath))
            {
                if (force)
                {
                    errorMsg = "未找到存档文件：" + sourceFilePath;
                }
                return null;
            }

            string srcFileName = Path.GetFileName(sourceFilePath);
            if (srcFileName.StartsWith("myw-", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            // 等待文件写入稳定（约 500ms）
            if (!WaitForFileStable(sourceFilePath))
            {
                if (force)
                {
                    errorMsg = "存档正在被游戏写入中，请稍后再试";
                }
                return null;
            }

            lock (_syncLock)
            {
                if (!File.Exists(sourceFilePath))
                {
                    return null;
                }

                var fi = new FileInfo(sourceFilePath);
                if (fi.Length == 0)
                {
                    if (force)
                    {
                        errorMsg = "存档文件为空，跳过备份";
                    }
                    return null;
                }

                string sig = BuildSignature(fi);
                string lastSig;
                if (!force && _lastSignatures.TryGetValue(fi.Name, out lastSig) && string.Equals(lastSig, sig, StringComparison.Ordinal))
                {
                    return null;
                }

                try
                {
                    EnsureLocalDir();
                    SaveHeaderInfo header = ParseSaveHeader(sourceFilePath);

                    string tagPart = header.PlayerTag;
                    string datePart = header.GameDate;
                    if (!string.Equals(srcFileName, "autosave.hoi4", StringComparison.OrdinalIgnoreCase) && header.IsBinary)
                    {
                        string stem = SanitizeToken(Path.GetFileNameWithoutExtension(srcFileName));
                        if (!string.IsNullOrEmpty(stem))
                        {
                            tagPart = stem.Length > 24 ? stem.Substring(0, 24) : stem;
                        }
                    }

                    long nowTs = GetUnixSeconds(DateTime.UtcNow);
                    long ts = nowTs > _lastBackupTs ? nowTs : (_lastBackupTs + 1);
                    string targetName = string.Format("{0}-{1}-{2}.hoi4", tagPart, datePart, ts);
                    string targetPath = Path.Combine(LocalDir, targetName);
                    while (File.Exists(targetPath))
                    {
                        ts++;
                        targetName = string.Format("{0}-{1}-{2}.hoi4", tagPart, datePart, ts);
                        targetPath = Path.Combine(LocalDir, targetName);
                    }

                    string tempPath = targetPath + ".tmp";
                    CopyFileStreaming(sourceFilePath, tempPath);
                    if (File.Exists(targetPath))
                    {
                        File.Delete(targetPath);
                    }
                    File.Move(tempPath, targetPath);

                    _lastBackupTs = ts;
                    _lastSignatures[fi.Name] = sig;
                    EnforceRetentionLimit();

                    var handler = BackupCreated;
                    if (handler != null)
                    {
                        handler(this, new BackupEventArgs
                        {
                            FileName = targetName,
                            Message = "已自动备份：" + targetName
                        });
                    }
                    return targetName;
                }
                catch (Exception ex)
                {
                    errorMsg = "备份存档失败：" + ex.Message;
                    RaiseError(errorMsg);
                    return null;
                }
            }
        }

        private static bool WaitForFileStable(string filePath)
        {
            try
            {
                long prevLen = -1;
                long prevTicks = -1;
                for (int attempt = 0; attempt < 6; attempt++)
                {
                    if (!File.Exists(filePath))
                    {
                        return false;
                    }
                    var fi = new FileInfo(filePath);
                    long len = fi.Length;
                    long ticks = fi.LastWriteTimeUtc.Ticks;

                    if (len > 0 && len == prevLen && ticks == prevTicks)
                    {
                        try
                        {
                            using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                            {
                                if (fs.Length > 0)
                                {
                                    return true;
                                }
                            }
                        }
                        catch
                        {
                            // 游戏可能仍持有独占写锁，继续等待
                        }
                    }

                    prevLen = len;
                    prevTicks = ticks;
                    Thread.Sleep(250);
                }

                // 兜底：若能以共享读打开且非空，则允许备份
                var finalInfo = new FileInfo(filePath);
                if (finalInfo.Exists && finalInfo.Length > 0)
                {
                    using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        return fs.Length > 0;
                    }
                }
            }
            catch
            {
                return false;
            }
            return false;
        }

        private static void CopyFileStreaming(string srcPath, string dstPath)
        {
            using (var src = new FileStream(srcPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var dst = new FileStream(dstPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                src.CopyTo(dst, 81920);
                dst.Flush();
            }
        }

        public void EnforceRetentionLimit()
        {
            EnsureLocalDir();
            int limit = Config.MaxBackups > 0 ? Config.MaxBackups : 99;
            List<SaveBackupItem> list = ListBackups();
            if (list.Count <= limit)
            {
                return;
            }
            for (int i = limit; i < list.Count; i++)
            {
                try
                {
                    if (File.Exists(list[i].FullPath))
                    {
                        File.Delete(list[i].FullPath);
                    }
                }
                catch { }
            }
        }

        public List<SaveBackupItem> ListBackups()
        {
            EnsureLocalDir();
            var result = new List<SaveBackupItem>();
            string[] files = Directory.GetFiles(LocalDir, "*.hoi4");

            for (int i = 0; i < files.Length; i++)
            {
                var fi = new FileInfo(files[i]);
                if (!fi.Exists)
                {
                    continue;
                }

                string tag = "SAV";
                string rawDate = Path.GetFileNameWithoutExtension(fi.Name);
                long ts = GetUnixSeconds(fi.LastWriteTimeUtc);
                bool isBin = false;

                Match m = BackupNameRegex.Match(fi.Name);
                if (m.Success)
                {
                    tag = m.Groups[1].Value.ToUpperInvariant();
                    rawDate = m.Groups[2].Value;
                    long parsedTs;
                    if (long.TryParse(m.Groups[3].Value, out parsedTs))
                    {
                        ts = parsedTs;
                    }
                    if (string.Equals(tag, "BIN", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(rawDate, "二进制存档", StringComparison.Ordinal))
                    {
                        isBin = true;
                    }
                }

                CountryMeta meta = CountryCatalog.Resolve(tag);
                var brush = ParseBrush(meta.ColorHex);
                string dateDisplay = FormatGameDate(rawDate);
                string sizeDisplay = FormatFileSize(fi.Length);
                string timeDisplay = UnixSecondsToLocal(ts).ToString("yy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

                result.Add(new SaveBackupItem
                {
                    FileName = fi.Name,
                    FullPath = fi.FullName,
                    PlayerTag = tag,
                    CountryName = meta.Name,
                    BadgeBrush = brush,
                    GameDateRaw = rawDate,
                    GameDateDisplay = dateDisplay,
                    Timestamp = ts,
                    FileLastWriteTicks = fi.LastWriteTimeUtc.Ticks,
                    BackupTimeDisplay = timeDisplay,
                    FileSizeBytes = fi.Length,
                    FileSizeDisplay = sizeDisplay,
                    IsBinary = isBin,
                    SearchKey = (tag + " " + meta.Name + " " + rawDate + " " + dateDisplay + " " + fi.Name).ToLowerInvariant()
                });
            }

            result.Sort(delegate(SaveBackupItem a, SaveBackupItem b)
            {
                int cmp = b.Timestamp.CompareTo(a.Timestamp);
                if (cmp != 0) return cmp;
                cmp = b.FileLastWriteTicks.CompareTo(a.FileLastWriteTicks);
                if (cmp != 0) return cmp;
                return string.Compare(b.FileName, a.FileName, StringComparison.OrdinalIgnoreCase);
            });

            for (int i = 0; i < result.Count; i++)
            {
                result[i].IndexText = (i + 1).ToString("D2", CultureInfo.InvariantCulture);
            }

            return result;
        }

        private static Brush ParseBrush(string hex)
        {
            try
            {
                var color = (Color)ColorConverter.ConvertFromString(hex);
                var b = new SolidColorBrush(color);
                b.Freeze();
                return b;
            }
            catch
            {
                return Brushes.SteelBlue;
            }
        }

        public static string FormatGameDate(string raw)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return "未知日期";
            }
            string[] parts = raw.Split('.');
            if (parts.Length >= 3)
            {
                int y, m, d;
                if (int.TryParse(parts[0], out y) && int.TryParse(parts[1], out m) && int.TryParse(parts[2], out d))
                {
                    if (parts.Length >= 4)
                    {
                        int h;
                        if (int.TryParse(parts[3], out h))
                        {
                            return string.Format("{0}年{1:D2}月{2:D2}日 {3:D2}时", y, m, d, h);
                        }
                    }
                    return string.Format("{0}年{1:D2}月{2:D2}日", y, m, d);
                }
            }
            return raw;
        }

        private static string FormatFileSize(long bytes)
        {
            if (bytes < 1024L * 1024L)
            {
                return string.Format("{0:F0} KB", Math.Max(1.0, bytes / 1024.0));
            }
            return string.Format("{0:F1} MB", bytes / (1024.0 * 1024.0));
        }

        public string ImportBackup(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
            {
                throw new ArgumentException("存档名称不能为空");
            }
            string srcPath = Path.Combine(LocalDir, Path.GetFileName(fileName));
            if (!File.Exists(srcPath))
            {
                throw new FileNotFoundException("本地备份文件不存在：" + fileName);
            }
            if (!Directory.Exists(SaveGamesDir))
            {
                Directory.CreateDirectory(SaveGamesDir);
            }

            string safeName = Path.GetFileName(fileName);
            string targetFileName = safeName.StartsWith("myw-", StringComparison.OrdinalIgnoreCase)
                ? safeName
                : ("myw-" + safeName);
            string dstPath = Path.Combine(SaveGamesDir, targetFileName);
            string tmpPath = dstPath + ".tmp";

            CopyFileStreaming(srcPath, tmpPath);
            if (File.Exists(dstPath))
            {
                File.Delete(dstPath);
            }
            File.Move(tmpPath, dstPath);
            return targetFileName;
        }

        public bool DeleteBackup(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
            {
                return false;
            }
            string path = Path.Combine(LocalDir, Path.GetFileName(fileName));
            if (!File.Exists(path))
            {
                return false;
            }
            File.Delete(path);
            return true;
        }

        public int ClearAllBackups()
        {
            EnsureLocalDir();
            string[] files = Directory.GetFiles(LocalDir, "*.hoi4");
            int count = 0;
            for (int i = 0; i < files.Length; i++)
            {
                try
                {
                    File.Delete(files[i]);
                    count++;
                }
                catch { }
            }
            return count;
        }

        private void RaiseError(string msg)
        {
            var handler = ErrorOccurred;
            if (handler != null)
            {
                handler(this, new BackupEventArgs { Message = msg });
            }
        }

        public void Dispose()
        {
            _disposed = true;
            StopWatching();
        }
    }

    public sealed class MainWindow
    {
        private static readonly string WindowXaml =
@"<Window xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
        xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml""
        Title=""HOI4 自动存档助手（纯本地离线版）""
        Width=""1080"" Height=""700""
        MinWidth=""900"" MinHeight=""560""
        WindowStartupLocation=""CenterScreen""
        Background=""#12161F""
        Foreground=""#E6EDF5""
        FontFamily=""Microsoft YaHei UI"">
  <Window.Resources>
    <Style TargetType=""ScrollBar"">
      <Setter Property=""Background"" Value=""#12161F""/>
      <Setter Property=""Width"" Value=""8""/>
      <Setter Property=""MinWidth"" Value=""8""/>
    </Style>
    <Style x:Key=""NavBtn"" TargetType=""Button"">
      <Setter Property=""Background"" Value=""Transparent""/>
      <Setter Property=""Foreground"" Value=""#9BA7BC""/>
      <Setter Property=""BorderThickness"" Value=""0""/>
      <Setter Property=""Padding"" Value=""14,7""/>
      <Setter Property=""FontSize"" Value=""13""/>
      <Setter Property=""FontWeight"" Value=""SemiBold""/>
      <Setter Property=""Cursor"" Value=""Hand""/>
      <Setter Property=""Template"">
        <Setter.Value>
          <ControlTemplate TargetType=""Button"">
            <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" CornerRadius=""6"" Padding=""{TemplateBinding Padding}"">
              <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property=""IsMouseOver"" Value=""True"">
                <Setter TargetName=""bd"" Property=""Background"" Value=""#252D3F""/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
    <Style x:Key=""PrimaryBtn"" TargetType=""Button"">
      <Setter Property=""Background"" Value=""#D4A853""/>
      <Setter Property=""Foreground"" Value=""#12161F""/>
      <Setter Property=""BorderThickness"" Value=""0""/>
      <Setter Property=""Padding"" Value=""12,7""/>
      <Setter Property=""FontSize"" Value=""12.5""/>
      <Setter Property=""FontWeight"" Value=""Bold""/>
      <Setter Property=""Cursor"" Value=""Hand""/>
      <Setter Property=""Template"">
        <Setter.Value>
          <ControlTemplate TargetType=""Button"">
            <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" CornerRadius=""6"" Padding=""{TemplateBinding Padding}"">
              <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property=""IsMouseOver"" Value=""True"">
                <Setter TargetName=""bd"" Property=""Background"" Value=""#E5BA67""/>
              </Trigger>
              <Trigger Property=""IsEnabled"" Value=""False"">
                <Setter TargetName=""bd"" Property=""Opacity"" Value=""0.5""/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
    <Style x:Key=""GhostBtn"" TargetType=""Button"">
      <Setter Property=""Background"" Value=""#212938""/>
      <Setter Property=""Foreground"" Value=""#D8E1EE""/>
      <Setter Property=""BorderBrush"" Value=""#313C52""/>
      <Setter Property=""BorderThickness"" Value=""1""/>
      <Setter Property=""Padding"" Value=""10,6""/>
      <Setter Property=""FontSize"" Value=""12""/>
      <Setter Property=""Cursor"" Value=""Hand""/>
      <Setter Property=""Template"">
        <Setter.Value>
          <ControlTemplate TargetType=""Button"">
            <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}"" BorderThickness=""{TemplateBinding BorderThickness}"" CornerRadius=""6"" Padding=""{TemplateBinding Padding}"">
              <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property=""IsMouseOver"" Value=""True"">
                <Setter TargetName=""bd"" Property=""Background"" Value=""#2B3548""/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
    <Style x:Key=""DangerBtn"" TargetType=""Button"">
      <Setter Property=""Background"" Value=""#3B2026""/>
      <Setter Property=""Foreground"" Value=""#F59696""/>
      <Setter Property=""BorderBrush"" Value=""#633039""/>
      <Setter Property=""BorderThickness"" Value=""1""/>
      <Setter Property=""Padding"" Value=""10,6""/>
      <Setter Property=""FontSize"" Value=""12""/>
      <Setter Property=""Cursor"" Value=""Hand""/>
      <Setter Property=""Template"">
        <Setter.Value>
          <ControlTemplate TargetType=""Button"">
            <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}"" BorderThickness=""{TemplateBinding BorderThickness}"" CornerRadius=""6"" Padding=""{TemplateBinding Padding}"">
              <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property=""IsMouseOver"" Value=""True"">
                <Setter TargetName=""bd"" Property=""Background"" Value=""#522931""/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
  </Window.Resources>

  <Grid>
    <Grid.RowDefinitions>
      <RowDefinition Height=""56""/>
      <RowDefinition Height=""*""/>
      <RowDefinition Height=""34""/>
    </Grid.RowDefinitions>

    <!-- 顶部栏 -->
    <Border Grid.Row=""0"" Background=""#181E2A"" BorderBrush=""#283144"" BorderThickness=""0,0,0,1"" Padding=""18,0"">
      <Grid>
        <Grid.ColumnDefinitions>
          <ColumnDefinition Width=""*""/>
          <ColumnDefinition Width=""Auto""/>
        </Grid.ColumnDefinitions>
        <StackPanel Orientation=""Horizontal"" VerticalAlignment=""Center"">
          <Border Background=""#D4A853"" CornerRadius=""5"" Padding=""7,3"" Margin=""0,0,10,0"">
            <TextBlock Text=""HOI4"" FontWeight=""Bold"" FontSize=""12"" Foreground=""#12161F""/>
          </Border>
          <TextBlock Text=""钢铁雄心IV 自动存档助手"" FontSize=""15"" FontWeight=""Bold"" Foreground=""#F2F5FA"" VerticalAlignment=""Center""/>
          <Border Background=""#1F2B3D"" BorderBrush=""#2E3E56"" BorderThickness=""1"" CornerRadius=""4"" Padding=""6,2"" Margin=""10,0,0,0"" VerticalAlignment=""Center"">
            <TextBlock Text=""纯本地离线版"" FontSize=""11"" Foreground=""#8BB4E7""/>
          </Border>
          <Border x:Name=""StatusPill"" Background=""#282024"" BorderBrush=""#5A3238"" BorderThickness=""1"" CornerRadius=""12"" Padding=""10,3"" Margin=""16,0,0,0"" VerticalAlignment=""Center"">
            <StackPanel Orientation=""Horizontal"">
              <Ellipse x:Name=""StatusDot"" Width=""8"" Height=""8"" Fill=""#E05A5A"" Margin=""0,0,6,0"" VerticalAlignment=""Center""/>
              <TextBlock x:Name=""TxtGameStatus"" Text=""钢铁雄心IV - 未运行"" FontSize=""12"" Foreground=""#F5B5B5""/>
            </StackPanel>
          </Border>
        </StackPanel>

        <StackPanel Grid.Column=""1"" Orientation=""Horizontal"" VerticalAlignment=""Center"">
          <Button x:Name=""BtnTabSaves"" Content=""存档管理"" Style=""{StaticResource NavBtn}"" Background=""#263044"" Foreground=""#D4A853"" Margin=""0,0,6,0""/>
          <Button x:Name=""BtnTabCommands"" Content=""控制台指令"" Style=""{StaticResource NavBtn}""/>
        </StackPanel>
      </Grid>
    </Border>

    <!-- 页面1：存档管理 -->
    <Grid x:Name=""PanelSaves"" Grid.Row=""1"" Margin=""16"">
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width=""340""/>
        <ColumnDefinition Width=""14""/>
        <ColumnDefinition Width=""*""/>
      </Grid.ColumnDefinitions>

      <!-- 左栏 -->
      <ScrollViewer Grid.Column=""0"" VerticalScrollBarVisibility=""Auto"">
        <StackPanel>
          <!-- 设置与状态卡片 -->
          <Border Background=""#1A202D"" BorderBrush=""#283144"" BorderThickness=""1"" CornerRadius=""8"" Padding=""14"" Margin=""0,0,0,12"">
            <StackPanel>
              <TextBlock Text=""环境与存档设置"" FontSize=""13.5"" FontWeight=""Bold"" Foreground=""#D4A853"" Margin=""0,0,0,10""/>
              <TextBlock x:Name=""TxtSettingsStatus"" Text=""正在检测 settings.txt ..."" FontSize=""12"" Foreground=""#C7D2E0"" TextWrapping=""Wrap""/>
              <TextBlock x:Name=""TxtSavesDirStatus"" Text="""" FontSize=""11.5"" Foreground=""#8896AB"" TextWrapping=""Wrap"" Margin=""0,6,0,0""/>
              <Button x:Name=""BtnFixSettings"" Content=""一键设为明文并开启月度自动存档"" Style=""{StaticResource GhostBtn}"" Margin=""0,10,0,0"" Visibility=""Collapsed""/>
            </StackPanel>
          </Border>

          <!-- 监听与备份控制 -->
          <Border Background=""#1A202D"" BorderBrush=""#283144"" BorderThickness=""1"" CornerRadius=""8"" Padding=""14"" Margin=""0,0,0,12"">
            <StackPanel>
              <TextBlock Text=""自动备份控制"" FontSize=""13.5"" FontWeight=""Bold"" Foreground=""#D4A853"" Margin=""0,0,0,10""/>
              <CheckBox x:Name=""ChkAutoWatch"" Content=""开启后台自动监听并备份"" Foreground=""#E6EDF5"" FontSize=""12.5"" IsChecked=""True"" Margin=""0,0,0,8""/>
              <CheckBox x:Name=""ChkWatchAll"" Content=""同时备份铁人/其他 .hoi4 存档"" Foreground=""#B5C2D4"" FontSize=""12"" IsChecked=""False"" Margin=""0,0,0,10""/>

              <Grid Margin=""0,0,0,12"">
                <Grid.ColumnDefinitions>
                  <ColumnDefinition Width=""*""/>
                  <ColumnDefinition Width=""110""/>
                </Grid.ColumnDefinitions>
                <TextBlock Text=""最多保留快照数量"" FontSize=""12.5"" Foreground=""#C7D2E0"" VerticalAlignment=""Center""/>
                <ComboBox x:Name=""CmbMaxBackups"" Grid.Column=""1"" Height=""26"" FontSize=""12"" VerticalContentAlignment=""Center"">
                  <ComboBoxItem Content=""50"" Tag=""50""/>
                  <ComboBoxItem Content=""99"" Tag=""99""/>
                  <ComboBoxItem Content=""200"" Tag=""200""/>
                  <ComboBoxItem Content=""500"" Tag=""500""/>
                </ComboBox>
              </Grid>

              <Button x:Name=""BtnBackupNow"" Content=""立即备份当前 autosave.hoi4"" Style=""{StaticResource PrimaryBtn}"" Height=""34"" Margin=""0,0,0,8""/>

              <Grid>
                <Grid.ColumnDefinitions>
                  <ColumnDefinition Width=""*""/>
                  <ColumnDefinition Width=""8""/>
                  <ColumnDefinition Width=""*""/>
                </Grid.ColumnDefinitions>
                <Button x:Name=""BtnOpenLocal"" Grid.Column=""0"" Content=""打开本地备份目录"" Style=""{StaticResource GhostBtn}""/>
                <Button x:Name=""BtnOpenSaves"" Grid.Column=""2"" Content=""打开游戏存档目录"" Style=""{StaticResource GhostBtn}""/>
              </Grid>
            </StackPanel>
          </Border>

          <!-- 使用说明 -->
          <Border Background=""#1A202D"" BorderBrush=""#283144"" BorderThickness=""1"" CornerRadius=""8"" Padding=""14"">
            <StackPanel>
              <TextBlock Text=""使用说明"" FontSize=""13.5"" FontWeight=""Bold"" Foreground=""#D4A853"" Margin=""0,0,0,8""/>
              <TextBlock Text=""[1] 在启动游戏前（或游戏运行中）打开本程序"" FontSize=""12"" Foreground=""#A9B6C9"" TextWrapping=""Wrap"" Margin=""0,0,0,5""/>
              <TextBlock Text=""[2] 游戏每次写入 autosave.hoi4 后会自动备份到右侧列表，按时间倒序排列"" FontSize=""12"" Foreground=""#A9B6C9"" TextWrapping=""Wrap"" Margin=""0,0,0,5""/>
              <TextBlock Text=""[3] 需要回档时，在右侧找到对应游戏内时间的快照，点击【导入】"" FontSize=""12"" Foreground=""#A9B6C9"" TextWrapping=""Wrap"" Margin=""0,0,0,5""/>
              <TextBlock Text=""[4] 在游戏内点击【菜单】→【载入游戏】，即可看到以【myw-*】开头的存档"" FontSize=""12"" Foreground=""#A9B6C9"" TextWrapping=""Wrap"" Margin=""0,0,0,5""/>
              <TextBlock Text=""[5] 备份存于本程序同级 local 文件夹，重装或离线均可长期使用"" FontSize=""12"" Foreground=""#A9B6C9"" TextWrapping=""Wrap""/>
            </StackPanel>
          </Border>
        </StackPanel>
      </ScrollViewer>

      <!-- 右栏 -->
      <Border Grid.Column=""2"" Background=""#1A202D"" BorderBrush=""#283144"" BorderThickness=""1"" CornerRadius=""8"" Padding=""14"">
        <Grid>
          <Grid.RowDefinitions>
            <RowDefinition Height=""Auto""/>
            <RowDefinition Height=""*""/>
          </Grid.RowDefinitions>

          <Grid Grid.Row=""0"" Margin=""0,0,0,12"">
            <Grid.ColumnDefinitions>
              <ColumnDefinition Width=""*""/>
              <ColumnDefinition Width=""180""/>
              <ColumnDefinition Width=""Auto""/>
              <ColumnDefinition Width=""Auto""/>
            </Grid.ColumnDefinitions>
            <TextBlock x:Name=""TxtBackupCount"" Text=""自动存档：0 / 99"" FontSize=""14"" FontWeight=""Bold"" Foreground=""#F2F5FA"" VerticalAlignment=""Center""/>
            <Grid Grid.Column=""1"" Margin=""0,0,8,0"">
              <TextBox x:Name=""TxtSearch"" Height=""28"" Background=""#12161F"" Foreground=""#E6EDF5"" BorderBrush=""#313C52"" BorderThickness=""1"" Padding=""8,4"" VerticalContentAlignment=""Center"" FontSize=""12""/>
              <TextBlock x:Name=""TxtSearchHint"" Text=""搜索国家/年份/标签..."" Foreground=""#5C6A80"" FontSize=""12"" Margin=""10,0,0,0"" VerticalAlignment=""Center"" IsHitTestVisible=""False""/>
            </Grid>
            <Button x:Name=""BtnRefresh"" Grid.Column=""2"" Content=""刷新"" Style=""{StaticResource GhostBtn}"" Margin=""0,0,8,0""/>
            <Button x:Name=""BtnClearAll"" Grid.Column=""3"" Content=""清空全部"" Style=""{StaticResource DangerBtn}""/>
          </Grid>

          <Grid Grid.Row=""1"">
            <ScrollViewer VerticalScrollBarVisibility=""Auto"">
              <ItemsControl x:Name=""LstSaves"">
                <ItemsControl.ItemTemplate>
                  <DataTemplate>
                    <Border Background=""#141923"" BorderBrush=""#252E40"" BorderThickness=""1"" CornerRadius=""6"" Padding=""10,8"" Margin=""0,0,4,7"">
                      <Grid>
                        <Grid.ColumnDefinitions>
                          <ColumnDefinition Width=""28""/>
                          <ColumnDefinition Width=""54""/>
                          <ColumnDefinition Width=""110""/>
                          <ColumnDefinition Width=""*""/>
                          <ColumnDefinition Width=""170""/>
                          <ColumnDefinition Width=""Auto""/>
                        </Grid.ColumnDefinitions>

                        <TextBlock Grid.Column=""0"" Text=""{Binding IndexText}"" FontSize=""12"" Foreground=""#6E7C94"" VerticalAlignment=""Center""/>
                        <Border Grid.Column=""1"" Background=""{Binding BadgeBrush}"" CornerRadius=""4"" Padding=""4,3"" Margin=""0,0,8,0"" VerticalAlignment=""Center"">
                          <TextBlock Text=""{Binding PlayerTag}"" FontSize=""11"" FontWeight=""Bold"" Foreground=""#FFFFFF"" HorizontalAlignment=""Center""/>
                        </Border>
                        <TextBlock Grid.Column=""2"" Text=""{Binding CountryName}"" FontSize=""13"" FontWeight=""SemiBold"" Foreground=""#E6EDF5"" VerticalAlignment=""Center"" TextTrimming=""CharacterEllipsis""/>
                        <TextBlock Grid.Column=""3"" Text=""{Binding GameDateDisplay}"" FontSize=""13"" Foreground=""#D4A853"" VerticalAlignment=""Center"" Margin=""8,0""/>
                        <StackPanel Grid.Column=""4"" VerticalAlignment=""Center"" Margin=""0,0,8,0"">
                          <TextBlock Text=""{Binding BackupTimeDisplay}"" FontSize=""11.5"" Foreground=""#95A3B8"" HorizontalAlignment=""Right""/>
                          <TextBlock Text=""{Binding FileSizeDisplay}"" FontSize=""11"" Foreground=""#67748A"" HorizontalAlignment=""Right""/>
                        </StackPanel>
                        <StackPanel Grid.Column=""5"" Orientation=""Horizontal"" VerticalAlignment=""Center"">
                          <Button x:Name=""BtnImport"" Content=""导入"" Tag=""{Binding FileName}"" Style=""{StaticResource PrimaryBtn}"" Padding=""12,5"" Margin=""0,0,6,0""/>
                          <Button x:Name=""BtnDelete"" Content=""删除"" Tag=""{Binding FileName}"" Style=""{StaticResource DangerBtn}"" Padding=""10,5""/>
                        </StackPanel>
                      </Grid>
                    </Border>
                  </DataTemplate>
                </ItemsControl.ItemTemplate>
              </ItemsControl>
            </ScrollViewer>

            <TextBlock x:Name=""TxtEmptyState"" Text=""暂无自动存档快照。游戏触发自动保存或点击左侧【立即备份】后会在此显示。"" FontSize=""13"" Foreground=""#6E7C94"" HorizontalAlignment=""Center"" VerticalAlignment=""Center"" TextWrapping=""Wrap"" Visibility=""Collapsed""/>
          </Grid>
        </Grid>
      </Border>
    </Grid>

    <!-- 页面2：控制台指令 -->
    <Grid x:Name=""PanelCommands"" Grid.Row=""1"" Margin=""16"" Visibility=""Collapsed"">
      <Border Background=""#1A202D"" BorderBrush=""#283144"" BorderThickness=""1"" CornerRadius=""8"" Padding=""16"">
        <Grid>
          <Grid.RowDefinitions>
            <RowDefinition Height=""Auto""/>
            <RowDefinition Height=""*""/>
          </Grid.RowDefinitions>
          <StackPanel Grid.Row=""0"" Margin=""0,0,0,12"">
            <TextBlock Text=""常用控制台指令（非铁人模式下按 ~ 键打开控制台，点击指令即可复制）"" FontSize=""13.5"" FontWeight=""Bold"" Foreground=""#D4A853""/>
          </StackPanel>
          <ScrollViewer Grid.Row=""1"" VerticalScrollBarVisibility=""Auto"">
            <ItemsControl x:Name=""LstCommands"">
              <ItemsControl.ItemTemplate>
                <DataTemplate>
                  <Border Background=""#141923"" BorderBrush=""#252E40"" BorderThickness=""1"" CornerRadius=""6"" Padding=""12,8"" Margin=""0,0,4,6"">
                    <Grid>
                      <Grid.ColumnDefinitions>
                        <ColumnDefinition Width=""96""/>
                        <ColumnDefinition Width=""180""/>
                        <ColumnDefinition Width=""*""/>
                        <ColumnDefinition Width=""Auto""/>
                      </Grid.ColumnDefinitions>
                      <Border Grid.Column=""0"" Background=""#232C3E"" CornerRadius=""4"" Padding=""6,2"" Margin=""0,0,10,0"" VerticalAlignment=""Center"">
                        <TextBlock Text=""{Binding Category}"" FontSize=""11"" Foreground=""#8BB4E7"" HorizontalAlignment=""Center""/>
                      </Border>
                      <TextBlock Grid.Column=""1"" Text=""{Binding Command}"" FontFamily=""Consolas"" FontSize=""13"" FontWeight=""Bold"" Foreground=""#D4A853"" VerticalAlignment=""Center""/>
                      <TextBlock Grid.Column=""2"" Text=""{Binding Description}"" FontSize=""12.5"" Foreground=""#C7D2E0"" VerticalAlignment=""Center"" TextWrapping=""Wrap"" Margin=""8,0""/>
                      <Button x:Name=""BtnCopyCmd"" Grid.Column=""3"" Content=""复制"" Tag=""{Binding Command}"" Style=""{StaticResource GhostBtn}"" Padding=""10,4""/>
                    </Grid>
                  </Border>
                </DataTemplate>
              </ItemsControl.ItemTemplate>
            </ItemsControl>
          </ScrollViewer>
        </Grid>
      </Border>
    </Grid>

    <!-- 底部状态栏 -->
    <Border Grid.Row=""2"" Background=""#161C27"" BorderBrush=""#283144"" BorderThickness=""0,1,0,0"" Padding=""18,0"">
      <Grid>
        <Grid.ColumnDefinitions>
          <ColumnDefinition Width=""*""/>
          <ColumnDefinition Width=""Auto""/>
        </Grid.ColumnDefinitions>
        <TextBlock x:Name=""TxtToast"" Text=""就绪：正在本地离线运行，监听 autosave.hoi4"" FontSize=""12"" Foreground=""#9BA7BC"" VerticalAlignment=""Center""/>
        <TextBlock x:Name=""TxtLocalPath"" Grid.Column=""1"" Text="""" FontSize=""11.5"" Foreground=""#64728A"" VerticalAlignment=""Center""/>
      </Grid>
    </Border>
  </Grid>
</Window>";

        private readonly SaveManagerEngine _engine;
        private readonly Window _window;
        private readonly DispatcherTimer _uiTimer;
        private readonly ObservableCollection<SaveBackupItem> _visibleSaves = new ObservableCollection<SaveBackupItem>();
        private List<SaveBackupItem> _allSaves = new List<SaveBackupItem>();
        private bool _isInitializingControls;

        // 控件引用
        private Border _statusPill;
        private System.Windows.Shapes.Ellipse _statusDot;
        private TextBlock _txtGameStatus;
        private Button _btnTabSaves;
        private Button _btnTabCommands;
        private Grid _panelSaves;
        private Grid _panelCommands;
        private TextBlock _txtSettingsStatus;
        private TextBlock _txtSavesDirStatus;
        private Button _btnFixSettings;
        private CheckBox _chkAutoWatch;
        private CheckBox _chkWatchAll;
        private ComboBox _cmbMaxBackups;
        private Button _btnBackupNow;
        private Button _btnOpenLocal;
        private Button _btnOpenSaves;
        private TextBlock _txtBackupCount;
        private TextBox _txtSearch;
        private TextBlock _txtSearchHint;
        private Button _btnRefresh;
        private Button _btnClearAll;
        private ItemsControl _lstSaves;
        private TextBlock _txtEmptyState;
        private ItemsControl _lstCommands;
        private TextBlock _txtToast;
        private TextBlock _txtLocalPath;

        public MainWindow(SaveManagerEngine engine)
        {
            _engine = engine;
            _window = (Window)XamlReader.Parse(WindowXaml);

            BindControls();
            InitCommandsList();
            LoadConfigToControls();
            WireEvents();

            _lstSaves.ItemsSource = _visibleSaves;
            _txtLocalPath.Text = "本地备份目录：" + _engine.LocalDir;

            RefreshStatus();
            RefreshBackupList();

            _uiTimer = new DispatcherTimer();
            _uiTimer.Interval = TimeSpan.FromSeconds(2);
            _uiTimer.Tick += delegate { RefreshStatus(); };
            _uiTimer.Start();
        }

        private void BindControls()
        {
            _statusPill = (Border)_window.FindName("StatusPill");
            _statusDot = (System.Windows.Shapes.Ellipse)_window.FindName("StatusDot");
            _txtGameStatus = (TextBlock)_window.FindName("TxtGameStatus");
            _btnTabSaves = (Button)_window.FindName("BtnTabSaves");
            _btnTabCommands = (Button)_window.FindName("BtnTabCommands");
            _panelSaves = (Grid)_window.FindName("PanelSaves");
            _panelCommands = (Grid)_window.FindName("PanelCommands");
            _txtSettingsStatus = (TextBlock)_window.FindName("TxtSettingsStatus");
            _txtSavesDirStatus = (TextBlock)_window.FindName("TxtSavesDirStatus");
            _btnFixSettings = (Button)_window.FindName("BtnFixSettings");
            _chkAutoWatch = (CheckBox)_window.FindName("ChkAutoWatch");
            _chkWatchAll = (CheckBox)_window.FindName("ChkWatchAll");
            _cmbMaxBackups = (ComboBox)_window.FindName("CmbMaxBackups");
            _btnBackupNow = (Button)_window.FindName("BtnBackupNow");
            _btnOpenLocal = (Button)_window.FindName("BtnOpenLocal");
            _btnOpenSaves = (Button)_window.FindName("BtnOpenSaves");
            _txtBackupCount = (TextBlock)_window.FindName("TxtBackupCount");
            _txtSearch = (TextBox)_window.FindName("TxtSearch");
            _txtSearchHint = (TextBlock)_window.FindName("TxtSearchHint");
            _btnRefresh = (Button)_window.FindName("BtnRefresh");
            _btnClearAll = (Button)_window.FindName("BtnClearAll");
            _lstSaves = (ItemsControl)_window.FindName("LstSaves");
            _txtEmptyState = (TextBlock)_window.FindName("TxtEmptyState");
            _lstCommands = (ItemsControl)_window.FindName("LstCommands");
            _txtToast = (TextBlock)_window.FindName("TxtToast");
            _txtLocalPath = (TextBlock)_window.FindName("TxtLocalPath");
        }

        private void InitCommandsList()
        {
            var cmds = new List<ConsoleCmdItem>
            {
                new ConsoleCmdItem { Category = "查询信息", Command = "tdebug", Description = "显示 Debug 信息，用于查询国家 TAG 与省份 ID" },
                new ConsoleCmdItem { Category = "资源数值", Command = "pp 500", Description = "增加政治点数（可自行修改数值）" },
                new ConsoleCmdItem { Category = "资源数值", Command = "cp 100", Description = "增加指挥点数" },
                new ConsoleCmdItem { Category = "资源数值", Command = "st 100", Description = "增加稳定度" },
                new ConsoleCmdItem { Category = "资源数值", Command = "ws 100", Description = "增加战争支持度" },
                new ConsoleCmdItem { Category = "资源数值", Command = "manpower 100000", Description = "增加人力" },
                new ConsoleCmdItem { Category = "资源数值", Command = "xp 500", Description = "增加三军经验" },
                new ConsoleCmdItem { Category = "资源数值", Command = "ale 10000", Description = "增加所有高级装备库存" },
                new ConsoleCmdItem { Category = "国策科技", Command = "fa", Description = "国策瞬间完成（再次输入关闭）" },
                new ConsoleCmdItem { Category = "国策科技", Command = "Focus.nochecks", Description = "国策可无视前置条件点亮" },
                new ConsoleCmdItem { Category = "国策科技", Command = "research all", Description = "瞬间完成所有科技研发" },
                new ConsoleCmdItem { Category = "国策科技", Command = "research_on_icon_click", Description = "在科技树上点击图标即可瞬间研发完成" },
                new ConsoleCmdItem { Category = "外交指令", Command = "yesman", Description = "AI 无条件同意所有外交请求" },
                new ConsoleCmdItem { Category = "外交指令", Command = "instant_wargoal", Description = "瞬间完成正当化战争目标" },
                new ConsoleCmdItem { Category = "外交指令", Command = "whitepeace", Description = "无条件白和（例：whitepeace eth ita）" },
                new ConsoleCmdItem { Category = "建造训练", Command = "ic", Description = "瞬间建造建筑（补给点与铁路除外）" },
                new ConsoleCmdItem { Category = "建造训练", Command = "it", Description = "瞬间训练完成（需推进到下一天生效）" },
                new ConsoleCmdItem { Category = "部队地区", Command = "fow", Description = "关闭/打开战争迷雾" },
                new ConsoleCmdItem { Category = "部队地区", Command = "tp", Description = "传送选中的部队到鼠标指向省份" },
                new ConsoleCmdItem { Category = "部队地区", Command = "setowner", Description = "设置选中地区的拥有者（例：setowner CHI）" }
            };
            _lstCommands.ItemsSource = cmds;
        }

        private void LoadConfigToControls()
        {
            _isInitializingControls = true;
            try
            {
                _chkAutoWatch.IsChecked = _engine.Config.AutoWatchEnabled;
                _chkWatchAll.IsChecked = _engine.Config.WatchAllSaves;

                string targetTag = _engine.Config.MaxBackups.ToString(CultureInfo.InvariantCulture);
                bool matched = false;
                for (int i = 0; i < _cmbMaxBackups.Items.Count; i++)
                {
                    var item = _cmbMaxBackups.Items[i] as ComboBoxItem;
                    if (item != null && string.Equals(Convert.ToString(item.Tag), targetTag, StringComparison.Ordinal))
                    {
                        _cmbMaxBackups.SelectedIndex = i;
                        matched = true;
                        break;
                    }
                }
                if (!matched)
                {
                    _cmbMaxBackups.SelectedIndex = 1; // 默认 99
                }
            }
            finally
            {
                _isInitializingControls = false;
            }
        }

        private void WireEvents()
        {
            _btnTabSaves.Click += delegate { SwitchTab(true); };
            _btnTabCommands.Click += delegate { SwitchTab(false); };

            _btnFixSettings.Click += delegate
            {
                string msg;
                bool ok = _engine.FixSettingsToPlaintext(out msg);
                ShowToast(msg, !ok);
                RefreshStatus();
            };

            _chkAutoWatch.Checked += OnWatchSettingsChanged;
            _chkAutoWatch.Unchecked += OnWatchSettingsChanged;
            _chkWatchAll.Checked += OnWatchSettingsChanged;
            _chkWatchAll.Unchecked += OnWatchSettingsChanged;

            _cmbMaxBackups.SelectionChanged += delegate
            {
                if (_isInitializingControls) return;
                var item = _cmbMaxBackups.SelectedItem as ComboBoxItem;
                if (item != null)
                {
                    int val;
                    if (int.TryParse(Convert.ToString(item.Tag), out val))
                    {
                        _engine.Config.MaxBackups = val;
                        _engine.SaveConfig();
                        _engine.EnforceRetentionLimit();
                        RefreshBackupList();
                        ShowToast("已更新最大快照保留数量为 " + val, false);
                    }
                }
            };

            _btnBackupNow.Click += delegate
            {
                try
                {
                    string autoPath = Path.Combine(_engine.SaveGamesDir, "autosave.hoi4");
                    string created = _engine.BackupNow(autoPath, true);
                    RefreshBackupList();
                    if (!string.IsNullOrEmpty(created))
                    {
                        ShowToast("手动备份成功：" + created, false);
                    }
                }
                catch (Exception ex)
                {
                    ShowToast(ex.Message, true);
                }
            };

            _btnOpenLocal.Click += delegate { OpenFolder(_engine.LocalDir); };
            _btnOpenSaves.Click += delegate { OpenFolder(_engine.SaveGamesDir); };

            _txtSearch.TextChanged += delegate
            {
                _txtSearchHint.Visibility = string.IsNullOrEmpty(_txtSearch.Text)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
                ApplySearchFilter();
            };

            _btnRefresh.Click += delegate
            {
                RefreshStatus();
                RefreshBackupList();
                ShowToast("已刷新列表与游戏状态", false);
            };

            _btnClearAll.Click += delegate
            {
                if (_allSaves.Count == 0)
                {
                    ShowToast("当前没有可清空的备份存档", false);
                    return;
                }
                MessageBoxResult res = MessageBox.Show(
                    _window,
                    string.Format("确定要清空 local 目录下的全部 {0} 个自动备份存档吗？\n此操作不可撤销（游戏目录内已导入的存档不受影响）。", _allSaves.Count),
                    "确认清空",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);
                if (res == MessageBoxResult.Yes)
                {
                    int removed = _engine.ClearAllBackups();
                    RefreshBackupList();
                    ShowToast("已清空 " + removed + " 个本地备份存档", false);
                }
            };

            _lstSaves.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnSaveListButtonClick));
            _lstCommands.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnCommandListButtonClick));

            _engine.BackupCreated += delegate(object sender, BackupEventArgs e)
            {
                _window.Dispatcher.BeginInvoke(new Action(delegate
                {
                    RefreshBackupList();
                    ShowToast(e.Message, false);
                }));
            };

            _engine.ErrorOccurred += delegate(object sender, BackupEventArgs e)
            {
                _window.Dispatcher.BeginInvoke(new Action(delegate
                {
                    ShowToast(e.Message, true);
                }));
            };

            _window.Closed += delegate
            {
                _uiTimer.Stop();
                _engine.Dispose();
            };
        }

        private void OnWatchSettingsChanged(object sender, RoutedEventArgs e)
        {
            if (_isInitializingControls) return;
            _engine.Config.AutoWatchEnabled = (_chkAutoWatch.IsChecked == true);
            _engine.Config.WatchAllSaves = (_chkWatchAll.IsChecked == true);
            _engine.SaveConfig();
            ShowToast(
                _engine.Config.AutoWatchEnabled
                    ? (_engine.Config.WatchAllSaves ? "已开启监听全部 .hoi4 存档" : "已开启监听 autosave.hoi4")
                    : "已暂停自动备份监听",
                false);
        }

        private void SwitchTab(bool showSaves)
        {
            _panelSaves.Visibility = showSaves ? Visibility.Visible : Visibility.Collapsed;
            _panelCommands.Visibility = showSaves ? Visibility.Collapsed : Visibility.Visible;

            if (showSaves)
            {
                _btnTabSaves.Background = ParseBrush("#263044");
                _btnTabSaves.Foreground = ParseBrush("#D4A853");
                _btnTabCommands.Background = Brushes.Transparent;
                _btnTabCommands.Foreground = ParseBrush("#9BA7BC");
            }
            else
            {
                _btnTabCommands.Background = ParseBrush("#263044");
                _btnTabCommands.Foreground = ParseBrush("#D4A853");
                _btnTabSaves.Background = Brushes.Transparent;
                _btnTabSaves.Foreground = ParseBrush("#9BA7BC");
            }
        }

        private void OnSaveListButtonClick(object sender, RoutedEventArgs e)
        {
            Button btn = FindAncestorButton(e.OriginalSource as DependencyObject);
            if (btn == null) return;
            string fileName = btn.Tag as string;
            if (string.IsNullOrEmpty(fileName)) return;

            if (string.Equals(btn.Name, "BtnImport", StringComparison.Ordinal))
            {
                try
                {
                    string importedName = _engine.ImportBackup(fileName);
                    ShowToast("已导入 [" + importedName + "]！请在游戏内【载入游戏】读取", false);
                }
                catch (Exception ex)
                {
                    ShowToast("导入失败：" + ex.Message, true);
                }
            }
            else if (string.Equals(btn.Name, "BtnDelete", StringComparison.Ordinal))
            {
                try
                {
                    if (_engine.DeleteBackup(fileName))
                    {
                        RefreshBackupList();
                        ShowToast("已删除备份：" + fileName, false);
                    }
                }
                catch (Exception ex)
                {
                    ShowToast("删除失败：" + ex.Message, true);
                }
            }
        }

        private void OnCommandListButtonClick(object sender, RoutedEventArgs e)
        {
            Button btn = FindAncestorButton(e.OriginalSource as DependencyObject);
            if (btn == null) return;
            string cmd = btn.Tag as string;
            if (string.IsNullOrEmpty(cmd)) return;

            if (string.Equals(btn.Name, "BtnCopyCmd", StringComparison.Ordinal))
            {
                try
                {
                    Clipboard.SetText(cmd);
                    ShowToast("已复制指令：" + cmd, false);
                }
                catch (Exception ex)
                {
                    ShowToast("复制失败：" + ex.Message, true);
                }
            }
        }

        private static Button FindAncestorButton(DependencyObject obj)
        {
            while (obj != null)
            {
                var btn = obj as Button;
                if (btn != null)
                {
                    return btn;
                }
                obj = VisualTreeHelper.GetParent(obj);
            }
            return null;
        }

        public void RefreshStatus()
        {
            bool running = _engine.IsHoi4Running();
            bool dirExists = _engine.SaveGamesDirExists();

            if (!dirExists)
            {
                _statusPill.Background = ParseBrush("#242730");
                _statusPill.BorderBrush = ParseBrush("#3F4657");
                _statusDot.Fill = ParseBrush("#8B95A8");
                _txtGameStatus.Text = "未找到存档目录";
                _txtGameStatus.Foreground = ParseBrush("#B0BACB");
            }
            else if (running)
            {
                _statusPill.Background = ParseBrush("#1B2E26");
                _statusPill.BorderBrush = ParseBrush("#2E6B4F");
                _statusDot.Fill = ParseBrush("#48BB78");
                _txtGameStatus.Text = "钢铁雄心IV - 运行中";
                _txtGameStatus.Foreground = ParseBrush("#9AE6B4");
            }
            else
            {
                _statusPill.Background = ParseBrush("#282024");
                _statusPill.BorderBrush = ParseBrush("#5A3238");
                _statusDot.Fill = ParseBrush("#E05A5A");
                _txtGameStatus.Text = "钢铁雄心IV - 未运行";
                _txtGameStatus.Foreground = ParseBrush("#F5B5B5");
            }

            SettingsCheckResult sr = _engine.CheckSettings();
            _txtSettingsStatus.Text = "配置文件：" + sr.SummaryText;
            _txtSavesDirStatus.Text = dirExists
                ? ("存档目录：" + _engine.SaveGamesDir)
                : ("未检测到存档目录：" + _engine.SaveGamesDir);

            bool needFix = sr.Exists && (!sr.SaveAsBinaryNo || !sr.AutosaveEnabled);
            _btnFixSettings.Visibility = needFix ? Visibility.Visible : Visibility.Collapsed;
        }

        public void RefreshBackupList()
        {
            _allSaves = _engine.ListBackups();
            ApplySearchFilter();
        }

        private void ApplySearchFilter()
        {
            string query = (_txtSearch.Text ?? "").Trim().ToLowerInvariant();
            _visibleSaves.Clear();
            for (int i = 0; i < _allSaves.Count; i++)
            {
                var item = _allSaves[i];
                if (string.IsNullOrEmpty(query) || item.SearchKey.Contains(query))
                {
                    _visibleSaves.Add(item);
                }
            }

            _txtBackupCount.Text = string.Format("自动存档：{0} / {1}", _allSaves.Count, _engine.Config.MaxBackups);
            _txtEmptyState.Visibility = _visibleSaves.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void OpenFolder(string path)
        {
            try
            {
                if (!Directory.Exists(path))
                {
                    ShowToast("目录不存在：" + path, true);
                    return;
                }
                Process.Start("explorer.exe", "\"" + path + "\"");
            }
            catch (Exception ex)
            {
                ShowToast("无法打开目录：" + ex.Message, true);
            }
        }

        private void ShowToast(string msg, bool isError)
        {
            _txtToast.Text = msg;
            _txtToast.Foreground = isError ? ParseBrush("#F59696") : ParseBrush("#D4A853");
        }

        private static Brush ParseBrush(string hex)
        {
            try
            {
                var color = (Color)ColorConverter.ConvertFromString(hex);
                var b = new SolidColorBrush(color);
                b.Freeze();
                return b;
            }
            catch
            {
                return Brushes.Gray;
            }
        }

        public void Show()
        {
            _engine.StartWatching();
            var app = new Application();
            app.Run(_window);
        }

        public void CloseWithoutShow()
        {
            _uiTimer.Stop();
            _window.Close();
        }
    }

    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (string.Equals(args[i], "--self-test", StringComparison.OrdinalIgnoreCase))
                    {
                        return RunSelfTest();
                    }
                }
            }

            bool createdNew;
            using (var mutex = new Mutex(true, "Local\\HOI4AutoSave_Offline_SingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show("HOI4 自动存档助手已在运行中，请勿重复启动。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return 0;
                }

                try
                {
                    using (var engine = new SaveManagerEngine())
                    {
                        var win = new MainWindow(engine);
                        win.Show();
                    }
                    return 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("程序发生异常：\n" + ex.Message, "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    return 1;
                }
            }
        }

        private static void AssertTrue(bool cond, string label)
        {
            if (!cond)
            {
                throw new InvalidOperationException("自检断言失败: " + label);
            }
        }

        private static int RunSelfTest()
        {
            string tempRoot = Path.Combine(Path.GetTempPath(), "HOI4AutoSaveSelfTest_" + Guid.NewGuid().ToString("N"));
            string fakeHoi4 = Path.Combine(tempRoot, "HOI4");
            string fakeSaves = Path.Combine(fakeHoi4, "save games");
            string fakeLocal = Path.Combine(tempRoot, "local");
            string fakeConfig = Path.Combine(tempRoot, "config.json");

            try
            {
                Directory.CreateDirectory(fakeSaves);
                Directory.CreateDirectory(fakeLocal);

                string settingsPath = Path.Combine(fakeHoi4, "settings.txt");
                File.WriteAllText(settingsPath, "language=\"l_simp_chinese\"\nsave_as_binary=yes\nautosave=\"NONE\"\n", new UTF8Encoding(false));

                string txtSavePath = Path.Combine(fakeSaves, "autosave.hoi4");
                string txtContent = "HOI4txt\nplayer=\"ROM\"\nideology=communism\ndate=\"1939.3.1.1\"\ndifficulty=\"normal\"\n";
                File.WriteAllText(txtSavePath, txtContent, new UTF8Encoding(false));

                using (var engine = new SaveManagerEngine(fakeHoi4, fakeLocal, fakeConfig))
                {
                    // 1 & 2. CheckSettings + FixSettingsToPlaintext
                    SettingsCheckResult s1 = engine.CheckSettings();
                    AssertTrue(s1.Exists && !s1.SaveAsBinaryNo && !s1.AutosaveEnabled, "CheckSettings initial state");

                    string fixMsg;
                    bool fixedOk = engine.FixSettingsToPlaintext(out fixMsg);
                    AssertTrue(fixedOk && File.Exists(settingsPath + ".bak"), "FixSettingsToPlaintext & .bak");

                    SettingsCheckResult s2 = engine.CheckSettings();
                    AssertTrue(s2.SaveAsBinaryNo && s2.AutosaveEnabled, "CheckSettings after fix");
                    Console.WriteLine("[PASS] 1-2. settings.txt 检测与修复 + .bak 备份");

                    // 3. ParseSaveHeader (HOI4txt & HOI4bin)
                    SaveHeaderInfo hTxt = engine.ParseSaveHeader(txtSavePath);
                    AssertTrue(!hTxt.IsBinary && hTxt.PlayerTag == "ROM" && hTxt.GameDate == "1939.3.1.1", "ParseSaveHeader HOI4txt");

                    string binSavePath = Path.Combine(fakeSaves, "ironman_test.hoi4");
                    File.WriteAllBytes(binSavePath, new byte[] { 0x48, 0x4F, 0x49, 0x34, 0x62, 0x69, 0x6E, 0x0A, 0x00, 0xFF, 0x12 });
                    SaveHeaderInfo hBin = engine.ParseSaveHeader(binSavePath);
                    AssertTrue(hBin.IsBinary && hBin.PlayerTag == "BIN", "ParseSaveHeader HOI4bin graceful fallback");
                    Console.WriteLine("[PASS] 3. 流式解析明文 HOI4txt 与降级处理 HOI4bin");

                    // 4. BackupNow + deduplication + retention rotation
                    string b1 = engine.BackupNow(txtSavePath, false);
                    AssertTrue(!string.IsNullOrEmpty(b1) && b1.StartsWith("ROM-1939.3.1.1-", StringComparison.Ordinal), "BackupNow first");

                    string bDup = engine.BackupNow(txtSavePath, false);
                    AssertTrue(bDup == null, "BackupNow dedup unchanged file");

                    engine.Config.MaxBackups = 2;
                    engine.SaveConfig();

                    File.WriteAllText(txtSavePath, "HOI4txt\nplayer=\"PRC\"\ndate=\"1939.4.1.1\"\n", new UTF8Encoding(false));
                    string b2 = engine.BackupNow(txtSavePath, false);
                    AssertTrue(!string.IsNullOrEmpty(b2) && b2.StartsWith("PRC-1939.4.1.1-", StringComparison.Ordinal), "BackupNow second");

                    File.WriteAllText(txtSavePath, "HOI4txt\nplayer=\"CHI\"\ndate=\"1939.5.1.1\"\n", new UTF8Encoding(false));
                    string b3 = engine.BackupNow(txtSavePath, false);
                    AssertTrue(!string.IsNullOrEmpty(b3) && b3.StartsWith("CHI-1939.5.1.1-", StringComparison.Ordinal), "BackupNow third");

                    // 5. ListBackups ordering & Chinese mapping
                    List<SaveBackupItem> list = engine.ListBackups();
                    AssertTrue(list.Count == 2, "Retention limit enforced to 2");
                    AssertTrue(list[0].FileName == b3 && list[1].FileName == b2, "ListBackups sorted newest first");
                    AssertTrue(list[0].CountryName == "中华民国" && list[1].CountryName == "中国共产党", "Country Chinese mapping");
                    Console.WriteLine("[PASS] 4-5. 自动备份命名、去重、轮转上限清理、倒序列表与中文国名映射");

                    // 6. ImportBackup
                    string importedName = engine.ImportBackup(b3);
                    string importedPath = Path.Combine(fakeSaves, importedName);
                    AssertTrue(importedName == "myw-" + b3 && File.Exists(importedPath), "ImportBackup file name");
                    AssertTrue(File.ReadAllText(importedPath, Encoding.UTF8) == File.ReadAllText(Path.Combine(fakeLocal, b3), Encoding.UTF8), "ImportBackup content matches");
                    Console.WriteLine("[PASS] 6. 导入为 myw-* 存档且内容一致");

                    // 7. DeleteBackup & ClearAllBackups
                    AssertTrue(engine.DeleteBackup(b2), "DeleteBackup single");
                    AssertTrue(engine.ListBackups().Count == 1, "Count after single delete");
                    int cleared = engine.ClearAllBackups();
                    AssertTrue(cleared == 1 && engine.ListBackups().Count == 0, "ClearAllBackups");
                    Console.WriteLine("[PASS] 7. 删除单条与清空全部备份");

                    // 8. WPF MainWindow instantiation & binding check
                    string bGui = engine.BackupNow(txtSavePath, true);
                    AssertTrue(!string.IsNullOrEmpty(bGui), "Backup for GUI binding check");
                    var win = new MainWindow(engine);
                    win.RefreshBackupList();
                    win.RefreshStatus();
                    win.CloseWithoutShow();
                    Console.WriteLine("[PASS] 8. WPF XAML 解析、控件查找与数据绑定无异常");
                }

                Console.WriteLine("ALL_SELF_TESTS_PASSED");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("SELF_TEST_FAILED: " + ex.ToString());
                return 1;
            }
            finally
            {
                try
                {
                    if (Directory.Exists(tempRoot))
                    {
                        Directory.Delete(tempRoot, true);
                    }
                }
                catch { }
            }
        }
    }
}
