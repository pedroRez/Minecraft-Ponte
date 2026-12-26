using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Minecraft_Ponte
{
    internal sealed class AutoClickConfig
    {
        public const int MinCps = 1;
        public const int MaxCps = 40;
        public const int DefaultXButton1Cps = 12;
        public const int DefaultXButton2Cps = 10;

        private const string ConfigFileName = "config.json";

        private static readonly Regex XButton1Regex = new Regex(
            "\"xButton1Cps\"\\s*:\\s*(-?\\d+)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex XButton2Regex = new Regex(
            "\"xButton2Cps\"\\s*:\\s*(-?\\d+)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public int XButton1Cps { get; set; }
        public int XButton2Cps { get; set; }
        public string ActiveFilePath { get; private set; }
        public bool IsPortableStorage { get; private set; }

        public AutoClickConfig()
        {
            XButton1Cps = DefaultXButton1Cps;
            XButton2Cps = DefaultXButton2Cps;
            ActiveFilePath = GetPortableFilePath();
            IsPortableStorage = true;
        }

        public static string GetPortableFilePath()
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ConfigFileName);
        }

        public static string GetFallbackFilePath()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(appData, "Minecraft Ponte", ConfigFileName);
        }

        public static AutoClickConfig LoadOrCreate()
        {
            string portablePath = GetPortableFilePath();
            string fallbackPath = GetFallbackFilePath();

            AutoClickConfig loaded;
            if (TryReadFromFile(portablePath, true, out loaded))
            {
                return loaded;
            }

            if (TryReadFromFile(fallbackPath, false, out loaded))
            {
                // Migrate into portable folder when writable so the folder stays self-contained.
                loaded.Save();
                return loaded;
            }

            AutoClickConfig defaults = new AutoClickConfig();
            defaults.Save();
            return defaults;
        }

        public bool Save()
        {
            XButton1Cps = Clamp(XButton1Cps, MinCps, MaxCps);
            XButton2Cps = Clamp(XButton2Cps, MinCps, MaxCps);

            string content = Serialize();
            string portablePath = GetPortableFilePath();

            if (TryAtomicWrite(portablePath, content))
            {
                ActiveFilePath = portablePath;
                IsPortableStorage = true;
                return true;
            }

            string fallbackPath = GetFallbackFilePath();
            if (TryAtomicWrite(fallbackPath, content))
            {
                ActiveFilePath = fallbackPath;
                IsPortableStorage = false;
                return true;
            }

            return false;
        }

        private string Serialize()
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                "{{\r\n  \"xButton1Cps\": {0},\r\n  \"xButton2Cps\": {1}\r\n}}\r\n",
                XButton1Cps,
                XButton2Cps);
        }

        private static bool TryReadFromFile(string filePath, bool isPortable, out AutoClickConfig config)
        {
            config = null;

            try
            {
                if (!File.Exists(filePath))
                {
                    return false;
                }

                string content = File.ReadAllText(filePath, Encoding.UTF8);
                int x1 = ParseField(content, XButton1Regex, DefaultXButton1Cps);
                int x2 = ParseField(content, XButton2Regex, DefaultXButton2Cps);

                config = new AutoClickConfig
                {
                    XButton1Cps = Clamp(x1, MinCps, MaxCps),
                    XButton2Cps = Clamp(x2, MinCps, MaxCps),
                    ActiveFilePath = filePath,
                    IsPortableStorage = isPortable
                };

                return true;
            }
            catch
            {
                return false;
            }
        }

        private static int ParseField(string content, Regex pattern, int fallbackValue)
        {
            Match match = pattern.Match(content);
            if (!match.Success)
            {
                return fallbackValue;
            }

            int parsed;
            if (int.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
            {
                return parsed;
            }

            return fallbackValue;
        }

        private static bool TryAtomicWrite(string targetPath, string content)
        {
            string tempPath = targetPath + ".tmp";

            try
            {
                string directory = Path.GetDirectoryName(targetPath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                byte[] bytes = Encoding.UTF8.GetBytes(content);
                using (FileStream fs = new FileStream(
                    tempPath,
                    FileMode.Create,
                    FileAccess.Write,
                    FileShare.None,
                    4096,
                    FileOptions.WriteThrough))
                {
                    fs.Write(bytes, 0, bytes.Length);
                    fs.Flush(true);
                }

                if (File.Exists(targetPath))
                {
                    File.Replace(tempPath, targetPath, null, true);
                }
                else
                {
                    File.Move(tempPath, targetPath);
                }

                return true;
            }
            catch
            {
                TryDeleteQuietly(tempPath);
                return false;
            }
        }

        private static void TryDeleteQuietly(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
                // Ignore cleanup errors for temporary file.
            }
        }

        public static int Clamp(int value, int min, int max)
        {
            return Math.Max(min, Math.Min(max, value));
        }
    }
}
