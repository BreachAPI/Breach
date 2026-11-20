using System;
using System.IO;

namespace Breach.MiniInstaller
{
    public static partial class Program
    {
        public static bool Reinstall(DirectoryInfo folder)
        {
            Paths.SetPaths(folder);

            Log($"Starting Breach reinstallation in '{folder.FullName}'");

            try {
                bool success;

                // Check if already installed
                if (!Tools.IsModded(Paths.vanillaExe))
                {
                    Log("Breach is not installed, performing fresh install...");
                    success = DoInstall(folder, force: false);
                }
                else {
                    success = DoUninstall(folder, true);

                    if (success) {
                        success = DoInstall(folder, true);
                    }
                }

                if (success) {
                    Log("Reinstallation completed successfully.");
                }
                else {
                    Log("Reinstallation failed. You might have to perform a clean installation of Axiom Verge.");
                }

                return success;
            }
            catch (Exception e)
            {
                Log($"Reinstallation failed: {e}");
                return false;
            }
        }
    }
}
