using System;
using System.IO;

namespace Breach.MiniInstaller
{
    public static partial class Program
    {
        public static bool Uninstall(DirectoryInfo folder, bool partial = false)
        {
            Directory.SetCurrentDirectory(folder.FullName);
            if (!partial) Log($"Starting Breach uninstallation in '{folder.FullName}'");

            Paths.SetPaths(folder);

            try
            {
                if (!Tools.IsModded(Paths.vanillaExe))
                {
                    Log("Breach is already not installed.");
                    if (!File.Exists(Paths.backupExe)) {
                        Log("No backup to restore, aborting.");
                        return false;
                    }
                }

                Log($"Removing modded files...");
                if (File.Exists(Paths.vanillaExe)) File.Delete(Paths.vanillaExe);
                if (File.Exists(Paths.vanillaMdb)) File.Delete(Paths.vanillaMdb);
                if (File.Exists(Paths.vanillaPdb)) File.Delete(Paths.vanillaPdb);
                if (File.Exists(Paths.hooksDll)) File.Delete(Paths.hooksDll);
                if (Directory.Exists(Paths.stripDirectory)) Directory.Delete(Paths.stripDirectory, true);

                if (!partial)
                {
                    if (Directory.Exists(Paths.backupDirectory)) Directory.Delete(Paths.backupDirectory, true);

                    foreach (var uninstallerFile in Paths.uninstallerFiles)
                        if (File.Exists(uninstallerFile)) File.Delete(uninstallerFile);
                }

                Log($"Restoring original exe: '{Paths.backupExe}' -> '{Paths.vanillaExe}'");
                File.Move(Paths.backupExe, Paths.vanillaExe);

                Log("Uninstallation completed successfully. Mods folder has not been deleted.");

                return true;
            }
            catch (Exception e)
            {
                Log(e.ToString());
                return false;
            }
        }
    }
}
