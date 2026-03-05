using System;
using System.IO;
using System.Management;
using System.Security.Cryptography;
using System.Text;

namespace RestaurantPOS
{
    /// <summary>
    /// Offline License Manager — HMAC-based key system.
    /// Serial  = SHA256(CPU_ID + ExePath) → 16-digit numeric string
    /// CRC     = CRC32(SerialNo)          → 12-digit numeric string
    /// Password= HMACSHA256(Serial|CRC|ddMMyyyy, SECRET) → 16-char string
    /// </summary>
    public static class LicenseManager
    {
        // ─── SECRET KEY ─────────────────────────────────────────────────────
        // Must match the Android admin app SECRET exactly.
        private static readonly byte[] SECRET = Encoding.UTF8.GetBytes("R3stP0S@EasyTech#2026$Key!");

        // ─── LICENSE FILES ───────────────────────────────────────────────────
        // Screen 1: Hardware activation (one-time)
        private static readonly string LicenseFile =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "license.dat");

        // Screen 2: Date subscription (trial / monthly, renewable)
        private static readonly string DateLicenseFile =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "datelock.dat");

        // ─────────────────────────────────────────────────────────────────────
        //  PUBLIC API
        // ─────────────────────────────────────────────────────────────────────

        public static string GetSerialNumber()
        {
            string raw = GetCpuId() + "|" + AppDomain.CurrentDomain.BaseDirectory.ToUpper();
            byte[] hash = SHA256.Create().ComputeHash(Encoding.UTF8.GetBytes(raw));
            ulong num = BitConverter.ToUInt64(hash, 0) % 10000000000000000UL;
            return num.ToString("D16");
        }

        public static string GetCrcCode(string serialNo)
        {
            uint crc = ComputeCrc32(Encoding.UTF8.GetBytes(serialNo));
            return ((ulong)crc * 99991UL % 1000000000000UL).ToString("D12");
        }

        /// <summary>
        /// Screen 1: Verify one-time hardware activation password.
        /// Password = 16-digit HMAC — no expiry date embedded.
        /// </summary>
        public static bool VerifyPassword(string serialNo, string crcCode, string password)
        {
            if (string.IsNullOrWhiteSpace(password) || password.Length != 16)
                return false;

            string expected = GeneratePassword(serialNo, crcCode);
            return password == expected;
        }

        /// <summary>
        /// Screen 1: Generate one-time hardware activation password (no date).
        /// </summary>
        public static string GeneratePassword(string serialNo, string crcCode)
        {
            string data = serialNo + "|" + crcCode + "|ACTIVATE";
            using (var hmac = new HMACSHA256(SECRET))
            {
                byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
                ulong  num  = BitConverter.ToUInt64(hash, 0) % 10000000000000000UL;
                return num.ToString("D16");   // 16-digit numeric password
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        //  LICENSE FILE
        // ─────────────────────────────────────────────────────────────────────

        /// <summary>Save Screen 1 hardware activation (no expiry).</summary>
        public static void SaveLicense(string serialNo, string crcCode, string password)
        {
            string plain = serialNo + "|" + crcCode + "|" + password;
            File.WriteAllText(LicenseFile, EncryptString(plain));
        }

        public static LicenseStatus LoadLicense()
        {
            if (!File.Exists(LicenseFile))
                return LicenseStatus.NotActivated;

            try
            {
                string   plain  = DecryptString(File.ReadAllText(LicenseFile));
                string[] p      = plain.Split('|');
                if (p.Length < 3) return LicenseStatus.Invalid;

                string savedSerial   = p[0];
                string savedCrc      = p[1];
                string savedPassword = p[2];

                string currentSerial = GetSerialNumber();
                string currentCrc    = GetCrcCode(currentSerial);

                // Machine/path changed → re-activate
                if (savedSerial != currentSerial || savedCrc != currentCrc)
                    return LicenseStatus.MachineChanged;

                // Password tampered?
                if (!VerifyPassword(savedSerial, savedCrc, savedPassword))
                    return LicenseStatus.Invalid;

                // No expiry — permanent once activated on this machine
                return LicenseStatus.Active;
            }
            catch
            {
                return LicenseStatus.Invalid;
            }
        }

        public static DateTime GetExpiryDate()
        {
            if (!File.Exists(LicenseFile)) return DateTime.MinValue;
            try
            {
                string plain = DecryptString(File.ReadAllText(LicenseFile));
                string[] p   = plain.Split('|');
                if (p.Length < 4) return DateTime.MinValue;
                return new DateTime(long.Parse(p[3]));
            }
            catch { return DateTime.MinValue; }
        }

        public static void ClearLicense()
        {
            if (File.Exists(LicenseFile))
                File.Delete(LicenseFile);
        }

        // ─────────────────────────────────────────────────────────────────────
        //  DATE LOCK (Screen 2 — FrmDateLckMaster)
        //  Separate from hardware activation. Renewable on expiry.
        // ─────────────────────────────────────────────────────────────────────

        // Different salt so Screen 2 password ≠ Screen 1 password
        private static readonly byte[] DATE_SECRET =
            Encoding.UTF8.GetBytes("D@t3L0ck#EasyTech!2026*RSS");

        /// <summary>Verify the date-lock password (from Android admin app Screen 2).</summary>
        public static bool VerifyDatePassword(string serialNo, string crcCode,
                                              string password, out DateTime expiryDate)
        {
            expiryDate = DateTime.MinValue;
            if (string.IsNullOrWhiteSpace(password) || password.Length < 16)
                return false;

            string datePart = password.Substring(0, 8);   // ddMMyyyy
            string hmacPart = password.Substring(8);       // 8-digit HMAC suffix

            if (!DateTime.TryParseExact(datePart, "ddMMyyyy",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out expiryDate))
                return false;

            string expected = GenerateDatePassword(serialNo, crcCode, expiryDate);
            if (hmacPart != expected.Substring(8))
            {
                expiryDate = DateTime.MinValue;
                return false;
            }

            if (expiryDate.Date < DateTime.Today)
            {
                expiryDate = DateTime.MinValue;
                return false;
            }

            return true;
        }

        /// <summary>Generate Screen 2 date-lock password (used by Android app).</summary>
        public static string GenerateDatePassword(string serialNo, string crcCode, DateTime expiryDate)
        {
            string datePart  = expiryDate.ToString("ddMMyyyy");
            string data      = serialNo + "|" + crcCode + "|" + datePart + "|DATE";

            using (var hmac = new HMACSHA256(DATE_SECRET))
            {
                byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
                ulong  num  = BitConverter.ToUInt64(hash, 0) % 100000000UL;
                return datePart + num.ToString("D8");
            }
        }

        public static void SaveDateLicense(string serialNo, string crcCode,
                                           string password, DateTime expiryDate)
        {
            string plain = serialNo + "|" + crcCode + "|" + password + "|" + expiryDate.Ticks;
            File.WriteAllText(DateLicenseFile, EncryptString(plain));
        }

        public static DateLicenseStatus LoadDateLicense()
        {
            if (!File.Exists(DateLicenseFile))
                return DateLicenseStatus.NotSet;

            try
            {
                string plain  = DecryptString(File.ReadAllText(DateLicenseFile));
                string[] p    = plain.Split('|');
                if (p.Length < 4) return DateLicenseStatus.Invalid;

                string   savedSerial   = p[0];
                string   savedCrc      = p[1];
                string   savedPassword = p[2];
                DateTime expiryDate    = new DateTime(long.Parse(p[3]));

                // Must match current machine
                string currentSerial = GetSerialNumber();
                string currentCrc    = GetCrcCode(currentSerial);
                if (savedSerial != currentSerial || savedCrc != currentCrc)
                    return DateLicenseStatus.MachineChanged;

                // Verify password integrity
                DateTime dummy;
                if (!VerifyDatePassword(savedSerial, savedCrc, savedPassword, out dummy))
                    return DateLicenseStatus.Invalid;

                // Check expiry
                if (DateTime.Today > expiryDate.Date)
                    return DateLicenseStatus.Expired;

                return DateLicenseStatus.Active;
            }
            catch
            {
                return DateLicenseStatus.Invalid;
            }
        }

        public static DateTime GetDateExpiry()
        {
            if (!File.Exists(DateLicenseFile)) return DateTime.MinValue;
            try
            {
                string plain = DecryptString(File.ReadAllText(DateLicenseFile));
                string[] p   = plain.Split('|');
                if (p.Length < 4) return DateTime.MinValue;
                return new DateTime(long.Parse(p[3]));
            }
            catch { return DateTime.MinValue; }
        }

        public static void ClearDateLicense()
        {
            if (File.Exists(DateLicenseFile))
                File.Delete(DateLicenseFile);
        }

        // ─────────────────────────────────────────────────────────────────────
        //  PRIVATE HELPERS
        // ─────────────────────────────────────────────────────────────────────

        private static string GetCpuId()
        {
            try
            {
                using (var searcher = new ManagementObjectSearcher("select ProcessorId from Win32_Processor"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                        return obj["ProcessorId"]?.ToString() ?? "UNKNOWN";
                }
            }
            catch { }
            return "UNKNOWN_CPU";
        }

        private static uint ComputeCrc32(byte[] data)
        {
            uint crc = 0xFFFFFFFF;
            foreach (byte b in data)
            {
                crc ^= b;
                for (int i = 0; i < 8; i++)
                    crc = (crc >> 1) ^ (0xEDB88320 & (uint)(-(crc & 1)));
            }
            return crc ^ 0xFFFFFFFF;
        }

        private static string EncryptString(string plain)
        {
            byte[] key = SHA256.Create().ComputeHash(SECRET);
            using (var aes = Aes.Create())
            {
                aes.Key = key;
                aes.GenerateIV();
                using (var enc = aes.CreateEncryptor())
                {
                    byte[] plainBytes = Encoding.UTF8.GetBytes(plain);
                    byte[] cipher     = enc.TransformFinalBlock(plainBytes, 0, plainBytes.Length);
                    byte[] result     = new byte[aes.IV.Length + cipher.Length];
                    Buffer.BlockCopy(aes.IV, 0, result, 0, aes.IV.Length);
                    Buffer.BlockCopy(cipher, 0, result, aes.IV.Length, cipher.Length);
                    return Convert.ToBase64String(result);
                }
            }
        }

        private static string DecryptString(string encoded)
        {
            byte[] key = SHA256.Create().ComputeHash(SECRET);
            byte[] all = Convert.FromBase64String(encoded);
            using (var aes = Aes.Create())
            {
                aes.Key = key;
                byte[] iv = new byte[16];
                Buffer.BlockCopy(all, 0, iv, 0, 16);
                aes.IV = iv;
                using (var dec = aes.CreateDecryptor())
                {
                    byte[] cipher = new byte[all.Length - 16];
                    Buffer.BlockCopy(all, 16, cipher, 0, cipher.Length);
                    byte[] plainBytes = dec.TransformFinalBlock(cipher, 0, cipher.Length);
                    return Encoding.UTF8.GetString(plainBytes);
                }
            }
        }
    }

    public enum LicenseStatus
    {
        Active,
        NotActivated,
        Expired,
        MachineChanged,
        Invalid
    }

    public enum DateLicenseStatus
    {
        Active,       // Date valid — run software
        NotSet,       // No date license → show DateLockWindow
        Expired,      // Date passed → show DateLockWindow to renew
        MachineChanged, // Machine changed — show DateLockWindow
        Invalid       // File tampered
    }
}
