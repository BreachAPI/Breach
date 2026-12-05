using System;
using System.IO;
using Mono.Cecil;
using MonoMod;
using MonoMod.RuntimeDetour.HookGen;

namespace Breach.MiniInstaller
{
    public static partial class Program
    {
        // TODO: Don't assmume dependencies are there, verify dependencies
        public static bool Install(DirectoryInfo folder, bool force = false)
        {
            Paths.SetPaths(folder);

            Log($"Starting Breach installation in '{folder.FullName}'");

            // Check if already installed
            if (Tools.IsModded(Paths.GameExe) && !force)
            {
                if (File.Exists(Paths.BackupExe)) {
                    Log("Breach is already installed. Use 'reinstall', if you want to upgrade your installation.");
                }
                else {
                    Log("This version of Axiom Verge is already modded. You need a clean install of Axiom Verge to mod it.");
                }

                return false;
            }

            try {
                var success = DoInstall(folder, force);

                if (success) {
                    Log("Installation completed successfully.");
                    Log("To install any mods, simply place them in the Mods folder.");
                }
                else {
                    Log("Installation failed.");
                }

                return success;
            }
            catch (Exception e)
            {
                Log($"Installation failed: {e}");
                return false;
            }
        }

        private static bool DoInstall(DirectoryInfo folder, bool force) {
            Log($"Backing up original files...");
            foreach (var filePath in Directory.EnumerateFiles(Paths.GameDirectory)) {
                var file = new FileInfo(filePath);

                if (file.Extension is not (".exe" or ".dll" or ".pdb" or ".mdb"))
                    continue;

                var result = Backup.BackUp(file.FullName, force);
                if (result is not Backup.Result.Moved) {
                    Log("Back-up process failed. Try running 'install --force'");
                    return false;
                }
            }

            Log("Publicizing game classes...");
            var stats = PublicizeAndStripAssembly(Paths.BackupExe, Paths.PubbedExe, members: false, strip: false, types: true);
            Log($"Publicized {stats.TypeCount} types.");

            //TODO: make separate sub-command for setting up mod dev
            Log("Creating stripped game for mod dev...");
            PublicizeAndStripAssembly(Paths.BackupExe, Paths.StrippedExe, members: false, strip: true, types: true);

            Log("Creating temp directory...");
            if (Directory.Exists(Paths.TempDirectory))
                Directory.Delete(Paths.TempDirectory, true);

            Directory.CreateDirectory(Paths.TempDirectory);

            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("MONOMOD_DEPENDENCY_MISSING_THROW")))
            {
                Environment.SetEnvironmentVariable("MONOMOD_DEPENDENCY_MISSING_THROW", "0");
            }

            foreach (var reference in Directory.EnumerateFiles(Paths.GameDirectory, "*.dll")) {
                var referenceFile = new FileInfo(reference);
                var patchHash = Tools.HashFile(referenceFile.FullName);
                Log($"Reference '{referenceFile.Name}' # {patchHash}");
            }

            try
            {
                Log("Running hook generation...");

                GenerateHooks(Paths.PubbedExe, Paths.HooksDll);

                Log("Hook generation completed.");
            }
            catch (Exception e)
            {
                Log($"HookGen failed: {e}");
                return false;
            }

            bool anyPatches = false;
            foreach (var patch in Directory.EnumerateFiles(Paths.PatchDirectory)) {
                var patchFile = new FileInfo(patch);

                // Same filter as MonoMod's ReadMod
                if (!(patchFile.Name.StartsWith("AxiomVerge") && patchFile.Name.EndsWith(".mm.dll"))) {
                    Log($"Ignoring '{patchFile.Name}': not a patch");
                    continue;
                }

                var patchHash = Tools.HashFile(patchFile.FullName);
                Log($"Patch '{patchFile.Name}' # {patchHash}");
                anyPatches = true;
            }

            if (!anyPatches) {
                Log("No patches found - aborting!");
                return false;
            }

            try
            {
                Log("Running MonoMod patcher...");

                // TODO: Decide where to put the modded assembly
                PatchAssembly(Paths.PubbedExe, Paths.TempExe);

                Log("MonoMod patcher completed.");
            }
            catch (Exception e)
            {
                Log($"MonoMod patcher failed: {e}");
                return false;
            }

            if (File.Exists(Paths.SteamLib) && !File.Exists(Paths.SteamId)) {
                using var steamIdFile = File.CreateText(Paths.SteamId);
                steamIdFile.Write("332200");
            }

            Directory.CreateDirectory(Paths.ModsDirectory);

            // On installe l'installation~

            if (Directory.Exists(Paths.BinDirectory))
                Directory.Delete(Paths.BinDirectory, recursive: true);

            Directory.Move(Paths.TempDirectory, Paths.BinDirectory);
            File.Copy(Paths.ModdedExe, Paths.GameExe, overwrite: true);

            if (!Directory.Exists(Paths.LibDirectory))
                Directory.CreateDirectory(Paths.LibDirectory);
            File.Copy(Paths.HooksDll, Paths.HooksDllLibs, overwrite: true);

            Log($"Cleaning up...");
            if (Directory.Exists(Paths.TempDirectory))
                Directory.Delete(Paths.TempDirectory, recursive: true);


            return true;
        }

        private static void SetupMonoModderDependencies(MonoModder monoModder)
        {
            // Resolve exactly what the patched game sees at runtime: the game root and lib folder
            monoModder.DependencyDirs.Add(Paths.GameDirectory);
            monoModder.DependencyDirs.Add(Paths.BinDirectory);
            monoModder.DependencyDirs.Add(Paths.LibDirectory);
            monoModder.Read();

            // TODO: Does this do anything compared to ^?
            if (monoModder.AssemblyResolver is BaseAssemblyResolver assemblyResolver) {
                assemblyResolver.AddSearchDirectory(Paths.GameDirectory);
                assemblyResolver.AddSearchDirectory(Paths.BinDirectory);
                assemblyResolver.AddSearchDirectory(Paths.LibDirectory);
            }
        }

        private static void GenerateHooks(string inputPath, string outputPath) {
            Environment.SetEnvironmentVariable("MONOMOD_HOOKGEN_NAMESPACE", "On");
            Environment.SetEnvironmentVariable("MONOMOD_HOOKGEN_NAMESPACE_IL", "OnIL");

            using var monoModder = new MonoModder {
                InputPath = inputPath,
                OutputPath = outputPath,
                ReadingMode = ReadingMode.Deferred
            };

            SetupMonoModderDependencies(monoModder);
            monoModder.MapDependencies();

            if (File.Exists(outputPath))
            {
                monoModder.Log($"[HookGen] Clearing '{outputPath}'");
                File.Delete(outputPath);
            }

            monoModder.Log("[HookGen] Running HookGenerator...");
            HookGenerator hookGenerator = new HookGenerator(monoModder, Path.GetFileName(outputPath));

            using var moduleDefinition = hookGenerator.OutputModule;
            hookGenerator.Generate();
            monoModder.Log("[HookGen] Writing result...");
            moduleDefinition.Write(outputPath);
        }

        private static void PatchAssembly(string inputPath, string outputPath) {
            using var monoModder = new MonoModder {
                InputPath = inputPath,
                OutputPath = outputPath
            };

            SetupMonoModderDependencies(monoModder);

            // Look for MM mods under the patches folder
            monoModder.Log($"[Patcher] Scanning for mods in directory '{Paths.PatchDirectory}'.");
            monoModder.ReadMod(Paths.PatchDirectory);
            monoModder.MapDependencies();

            if (File.Exists(outputPath))
            {
                monoModder.Log($"[Patcher] Clearing '{outputPath}'");
                File.Delete(outputPath);
            }

            monoModder.Log("[Patcher] Patching...");
            monoModder.AutoPatch();
            monoModder.Log("[Patcher] Writing result...");
            monoModder.Write();
        }
    }
}
