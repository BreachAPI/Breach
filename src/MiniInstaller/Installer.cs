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
            foreach (var filePath in Directory.EnumerateFiles(Paths.installDirectory)) {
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
            var stats = PublicizeAndStripAssembly(Paths.backupExe, Paths.pubbedExe, members: false, strip: false, types: true);
            Log($"Publicized {stats.TypeCount} types.");

            //TODO: make separate sub-command for setting up mod dev
            Log("Creating stripped game for mod dev...");
            PublicizeAndStripAssembly(Paths.backupExe, Paths.strippedExe, members: false, strip: true, types: true);

            Log("Creating temp directory...");
            if (Directory.Exists(Paths.tempDirectory))
                Directory.Delete(Paths.tempDirectory, true);

            var tempDir = Directory.CreateDirectory(Paths.tempDirectory);
            var vanillaExe = Path.Combine(tempDir.FullName, "AxiomVerge.exe");
            File.Copy(Paths.pubbedExe, vanillaExe);

            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("MONOMOD_DEPENDENCY_MISSING_THROW")))
            {
                Environment.SetEnvironmentVariable("MONOMOD_DEPENDENCY_MISSING_THROW", "0");
            }

            foreach (var reference in Directory.EnumerateFiles(Paths.installDirectory, "*.dll")) {
                var referenceFile = new FileInfo(reference);
                var patchHash = Tools.HashFile(referenceFile.FullName);
                Log($"Reference '{referenceFile.Name}' # {patchHash}");
                //File.Copy(referenceFile.FullName, Path.Combine(tempDir.FullName, referenceFile.Name));
            }

            var hooksDll = Path.Combine(Paths.breachDirectory, "AxiomVerge.Hooks.dll");
            try
            {
                Log("Running hook generation...");

                GenerateHooks(vanillaExe, hooksDll);

                Log("Hook generation completed.");
            }
            catch (Exception e)
            {
                Log($"HookGen failed: {e}");
                return false;
            }

            var patchDir = Paths.patchDirectory;
            bool anyPatches = false;
            foreach (var patch in Directory.EnumerateFiles(patchDir /*, "AxiomVerge*.mm.dll"*/)) {
                var patchFile = new FileInfo(patch);
                var patchHash = Tools.HashFile(patchFile.FullName);

                if (patchFile.Name.EndsWith(".mm.dll")) {
                    Log($"Patch '{patchFile.Name}' # {patchHash}");
                }
                else {
                    Log($"Dependency '{patchFile.Name}' # {patchHash}");
                }

                File.Copy(patchFile.FullName, Path.Combine(tempDir.FullName, patchFile.Name));
                anyPatches = true;
            }

            if (!anyPatches) {
                Log("No patches found - aborting!");
                return false;
            }

            var moddedExe = Path.Combine(Paths.breachDirectory, "AxiomVerge.Breach.exe");
            try
            {
                Log("Running MonoMod patcher...");

                PatchAssembly(vanillaExe, moddedExe);

                Log("MonoMod patcher completed.");
            }
            catch (Exception e)
            {
                Log($"MonoMod patcher failed: {e}");
                return false;
            }

            //Log($"Replacing files...");
            // File.Move(Paths.moddedExe, Paths.vanillaExe);
            // if (File.Exists(Paths.moddedMdb)) File.Move(Paths.moddedMdb, Paths.vanillaMdb);
            // if (File.Exists(Paths.moddedPdb)) File.Move(Paths.moddedPdb, Paths.vanillaPdb);
            Directory.CreateDirectory(Paths.modsDirectory);

            Log($"Cleaning up...");
            Directory.Delete(Paths.tempDirectory, recursive: true);

            return true;
        }

        private static void GenerateHooks(string inputPath, string outputPath) {
            Environment.SetEnvironmentVariable("MONOMOD_HOOKGEN_NAMESPACE", "On");
            Environment.SetEnvironmentVariable("MONOMOD_HOOKGEN_NAMESPACE_IL", "OnIL");

            using var monoModder = new MonoModder {
                InputPath = inputPath,
                OutputPath = outputPath,
                ReadingMode = ReadingMode.Deferred
            };

            monoModder.Read();
            if (monoModder.AssemblyResolver is BaseAssemblyResolver assemblyResolver) {
                assemblyResolver.AddSearchDirectory(Paths.installDirectory);
                assemblyResolver.AddSearchDirectory(Paths.binDirectory);
            }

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

            monoModder.Read();
            if (monoModder.AssemblyResolver is BaseAssemblyResolver assemblyResolver) {
                assemblyResolver.AddSearchDirectory(Paths.installDirectory);
                assemblyResolver.AddSearchDirectory(Paths.binDirectory);
            }
            var modsDir = Directory.GetParent(inputPath).FullName;
            monoModder.Log($"[Patcher] Scanning for mods in directory '{modsDir}'.");
            monoModder.ReadMod(modsDir);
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
