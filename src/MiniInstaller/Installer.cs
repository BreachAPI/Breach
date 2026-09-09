using System;
using System.IO;

namespace Breach.MiniInstaller
{
    public static partial class Program
    {
        // TODO: Don't assmume dependencies are there, verify dependencies
        public static bool Install(DirectoryInfo folder, bool force = false)
        {
            Tools.LoadMonoMod();
            Directory.SetCurrentDirectory(folder.FullName);
            Log($"Starting Breach installation in '{folder.FullName}'");

            Paths.SetPaths(folder);

            try {
                return DoInstall(folder, force);
            }
            catch (Exception e)
            {
                Log(e.ToString());
                return false;
            }
        }

        private static bool DoInstall(DirectoryInfo folder, bool force) {
            // Check if already installed
            if (Tools.IsModded(Paths.vanillaExe) && !force)
            {
                if (File.Exists(Paths.backupExe)) {
                    Log("Breach is already installed. Use 'reinstall', if you want to upgrade your installation.");
                }
                else {
                    Log("This version of Axiom Verge is already modded. You need a clean install of Axiom Verge to mod it.");
                }

                return false;
            }

            Log($"Backing up original exe: '{Paths.vanillaExe}' -> '{Paths.backupExe}'");
            Backup.BackUpFiles([Paths.vanillaExe, Paths.vanillaPdb, Paths.vanillaMdb]);

            Log("Publicizing game classes...");
            var stats = PublicizeAssembly(Paths.backupExe, Paths.pubbedExe, false, false);
            File.Copy(Paths.pubbedExe, Paths.vanillaExe);
            Log($"Publicized {stats.TypeCount} types.");

            Log("Creating stripped game for mod dev...");
            PublicizeAssembly(Paths.backupExe, Paths.strippedExe, false, true);

            try
            {
                Log("Running HookGen to generate hooks...");
                Tools.hookgen.Invoke(null, new object[]
                {
                    new[]
                    {
                        "--namespace", "On",
                        "--namespace-il", "OnIL",
                        "AxiomVerge.exe"
                    }
                });
                Log("HookGen completed.");
            }
            catch (Exception ex)
            {
                Log($"HookGen failed: {ex}");
                return false;
            }

            try
            {
                Log("Running MonoMod patcher...");
                Tools.patcher.Invoke(null, new object[]
                {
                    new[]
                    {
                        "AxiomVerge.exe"
                    }
                });
                Log("MonoMod patcher completed.");
            }
            catch (Exception ex)
            {
                Log($"MonoMod patcher failed: {ex}");
                return false;
            }

            Log($"Replacing files...");
            File.Delete(Paths.vanillaExe);
            if (File.Exists(Paths.vanillaMdb)) File.Delete(Paths.vanillaMdb);
            if (File.Exists(Paths.vanillaPdb)) File.Delete(Paths.vanillaPdb);
            File.Move(Paths.moddedExe, Paths.vanillaExe);
            if (File.Exists(Paths.moddedMdb)) File.Move(Paths.moddedMdb, Paths.vanillaMdb);
            if (File.Exists(Paths.moddedPdb)) File.Move(Paths.moddedPdb, Paths.vanillaPdb);
            Directory.CreateDirectory(Paths.modsDirectory);

            Log("Installation completed successfully. Insert your mods in the Mods folder.");

            return true;
        }
    }
}
