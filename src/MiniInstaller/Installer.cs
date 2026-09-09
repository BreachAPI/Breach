using System;
using System.IO;
using Mono.Cecil;
using Mono.Cecil.Cil;
using MonoMod;
using MonoMod.InlineRT;
using MonoMod.RuntimeDetour.HookGen;

namespace Breach.MiniInstaller
{
    public static partial class Program
    {
        // TODO: Don't assmume dependencies are there, verify dependencies
        public static bool Install(DirectoryInfo folder, bool force = false)
        {
            Paths.SetPaths(folder);
            Directory.SetCurrentDirectory(folder.FullName);
            Log($"Starting Breach installation in '{folder.FullName}'");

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
            Log($"Backing up original files...");
            //TODO: abort, if backup fails
            Backup.BackUpFiles([Paths.vanillaExe, Paths.vanillaPdb, Paths.vanillaMdb]);

            Log("Publicizing game classes...");
            var stats = PublicizeAndStripAssembly(Paths.backupExe, Paths.pubbedExe, false, false);
            Log($"Publicized {stats.TypeCount} types.");
            //We don't need to replace the vanilla exe
            //File.Copy(Paths.pubbedExe, Paths.vanillaExe);

            //TODO: make separate sub-command for setting up mod dev
            Log("Creating stripped game for mod dev...");
            PublicizeAndStripAssembly(Paths.backupExe, Paths.strippedExe, false, true);

            Directory.Delete(Paths.tempDirectory, true);
            var tempDir = Directory.CreateDirectory(Paths.tempDirectory);
            var avExe = Path.Combine(tempDir.FullName, "AxiomVerge.exe");
            File.Copy(Paths.pubbedExe, avExe);

            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("MONOMOD_DEPENDENCY_MISSING_THROW")))
            {
                Environment.SetEnvironmentVariable("MONOMOD_DEPENDENCY_MISSING_THROW", "0");
            }

            try
            {
                Log("Running HookGen to generate hooks...");

                Environment.SetEnvironmentVariable("MONOMOD_HOOKGEN_NAMESPACE", "On");
                Environment.SetEnvironmentVariable("MONOMOD_HOOKGEN_NAMESPACE_IL", "OnIL");

                var hooksDll = Path.Combine(tempDir.FullName, "MMHOOK_AxiomVerge.dll");
                using MonoModder monoModder = new MonoModder {
                    InputPath = avExe,
                    OutputPath = hooksDll,
                    //ReadingMode = ReadingMode.Deferred
                };
                monoModder.Read();
                monoModder.MapDependencies();
                if (File.Exists(hooksDll))
                {
                    monoModder.Log("[HookGen] Clearing " + hooksDll);
                    File.Delete(hooksDll);
                }
                monoModder.Log("[HookGen] Starting HookGenerator");
                HookGenerator hookGenerator = new HookGenerator(monoModder, Path.GetFileName(hooksDll));
                using (ModuleDefinition moduleDefinition = hookGenerator.OutputModule)
                {
                    hookGenerator.Generate();
                    moduleDefinition.Write(hooksDll);
                }
                monoModder.Log("[HookGen] Done.");

                Log("HookGen completed.");
            }
            catch (Exception ex)
            {
                Log($"HookGen failed: {ex}");
                return false;
            }

            foreach (var reference in Directory.EnumerateFiles(Paths.installDirectory, "*.dll")) {
                var referenceFile = new FileInfo(reference);
                Log($"Copying patch: {referenceFile.Name}");
                var patchHash = Tools.HashFile(referenceFile.FullName);
                Log($"Patch Hash: {patchHash}");
                File.Copy(referenceFile.FullName, Path.Combine(tempDir.FullName, referenceFile.Name));
            }

            var patchDir = Path.GetDirectoryName(typeof(Program).Assembly.Location);
            foreach (var patch in Directory.EnumerateFiles(patchDir, "AxiomVerge*.mm.dll")) {
                var patchFile = new FileInfo(patch);
                Log($"Copying patch: {patchFile.Name}");
                var patchHash = Tools.HashFile(patchFile.FullName);
                Log($"Patch Hash: {patchHash}");
                File.Copy(patchFile.FullName, Path.Combine(tempDir.FullName, patchFile.Name));
            }

            try
            {
                Log("Running MonoMod patcher...");
                var moddedExe = Path.Combine(tempDir.FullName, "MONOMODDED_AxiomVerge.exe");
                using MonoModder monoModder = new MonoModder
                {
                    InputPath = avExe,
                    OutputPath = moddedExe
                };
                monoModder.Read();
                monoModder.Log("[Main] Scanning for mods in directory.");
                monoModder.ReadMod(Directory.GetParent(avExe).FullName);
                monoModder.MapDependencies();
                monoModder.Log("[Main] mm.AutoPatch();");
                monoModder.AutoPatch();
                monoModder.Write();
                monoModder.Log("[Main] Done.");

                Log("MonoMod patcher completed.");
            }
            catch (Exception ex)
            {
                Log($"MonoMod patcher failed: {ex}");
                return false;
            }

            Log($"Replacing files...");
            // File.Move(Paths.moddedExe, Paths.vanillaExe);
            // if (File.Exists(Paths.moddedMdb)) File.Move(Paths.moddedMdb, Paths.vanillaMdb);
            // if (File.Exists(Paths.moddedPdb)) File.Move(Paths.moddedPdb, Paths.vanillaPdb);
            Directory.CreateDirectory(Paths.modsDirectory);

            Log($"Cleaning up...");
            //Directory.Delete(Paths.tempDirectory);

            Log("Installation completed successfully. Insert your mods in the Mods folder.");

            return true;
        }
    }
}
