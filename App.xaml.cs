using System.Windows;

namespace RestaurantPOS
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // ═══════════════════════════════════════════════════════════
            // STEP 1 — Hardware Activation (Screen 1 — one-time)
            // ═══════════════════════════════════════════════════════════
            LicenseStatus hwStatus = LicenseManager.LoadLicense();

            if (hwStatus != LicenseStatus.Active)
            {
                // Not activated / machine changed / invalid → show Screen 1
                if (hwStatus == LicenseStatus.MachineChanged ||
                    hwStatus == LicenseStatus.Invalid)
                {
                    LicenseManager.ClearLicense();
                    LicenseManager.ClearDateLicense();
                }
                new ActivationWindow().Show();
                return;   // Stop here — ActivationWindow will launch DateLockWindow after
            }

            // ═══════════════════════════════════════════════════════════
            // STEP 2 — Date Subscription (Screen 2 — FrmDateLckMaster)
            // ═══════════════════════════════════════════════════════════
            DateLicenseStatus dateStatus = LicenseManager.LoadDateLicense();

            if (dateStatus != DateLicenseStatus.Active)
            {
                // Trial expired / not set / renewed needed → show Screen 2
                new DateLockWindow().Show();
                return;  // DateLockWindow will launch LoginWindow after
            }

            // ═══════════════════════════════════════════════════════════
            // BOTH VALID → Open normal POS login
            // ═══════════════════════════════════════════════════════════
            new LoginWindow().Show();
        }
    }
}

