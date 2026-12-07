using System;
using System.IO;

namespace Breach.MiniInstaller
{
    public static partial class Program
    {
        public static bool Uninstall(DirectoryInfo folder, bool partial = false)
        {
            Paths.SetPaths(folder);

            Log($"Starting Breach uninstallation in '{folder.FullName}'");

            if (!Tools.IsModded(Paths.GameExe))
            {
                Log("Breach is already not installed.");
                if (!File.Exists(Paths.BackupExe)) {
                    Log("No backup to restore, aborting.");
                    return false;
                }
            }

            try {
                var success = DoUninstall(folder, partial);

                if (success) {
                    Log("Uninstallation completed successfully. Mods folder has not been deleted.");
                }
                else {
                    Log("Uninstallation failed. You might have to perform a clean installation of Axiom Verge.");
                }

                return success;
            }
            catch (Exception e)
            {
                Log($"Uninstallation failed: {e}");
                return false;
            }
        }

        private static bool DoUninstall(DirectoryInfo folder, bool partial = false)
        {
            Log($"Restoring backups...");
            Backup.RestoreFiles();

            if (!partial)
            {
                Log($"Removing Breach files...");
                if (Directory.Exists(Paths.BackupDirectory)) Directory.Delete(Paths.BackupDirectory, true);

                if (File.Exists(Paths.SteamId)) File.Delete(Paths.SteamId);
                if (File.Exists(Paths.ModdedExe)) File.Delete(Paths.ModdedExe);
            }

            return true;}
    }
}
