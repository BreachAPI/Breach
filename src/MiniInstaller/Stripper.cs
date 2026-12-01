using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
using ModuleDefinition = Mono.Cecil.ModuleDefinition;
using StripConfig = System.Collections.Generic.List<(string SourceFile, string DestFile, bool PublicizeMembers, bool PublicizeType)>;

namespace Breach.MiniInstaller
{
    public static partial class Program
    {
        private static StripConfig stripConfig = new StripConfig() {
            ("AxiomVerge.exe", "pub_AxiomVerge.exe", true, true),
            ("AxiomVerge.exe", "AxiomVerge.exe", false, true),
            ("AxiomVerge.Hooks.dll", "AxiomVerge.Hooks.dll", false, false),
            ("Newtonsoft.Json.dll", "Newtonsoft.Json.dll", false, false),
            ("log4net.dll", "log4net.dll", false, false),
            ("FNA.dll", "FNA.dll", false, false),
        };

        public static bool Strip(DirectoryInfo folder, bool force = false)
        {
            Paths.SetPaths(folder);
            Directory.SetCurrentDirectory(folder.FullName);
            Log($"Stripping Axiom Verge binaries in '{folder.FullName}'...");

            // Check if already installed
            var input = Paths.GameExe;
            if (Tools.IsModded(input) && !force)
            {
                if (File.Exists(Paths.BackupExe)) {
                    Log("Breach is already installed. Using backup to generate stripped binaries.");
                    input = Paths.BackupExe;
                }
                else {
                    Log("This version of Axiom Verge is already modded. You need a clean install of Axiom Verge to generate stripped binaries.");
                    return false;
                }
            }

            try {
                return DoStrip(folder);
            }
            catch (Exception e)
            {
                Log(e.ToString());
                return false;
            }
        }

        private static bool DoStrip(DirectoryInfo path) {
            var targetDir = new DirectoryInfo(Paths.StripDirectory);
            if (!targetDir.Exists) targetDir.Create();

            foreach (var file in path.EnumerateFiles("*.exe").Concat(path.EnumerateFiles("*.dll")))
            {
                var source = file.FullName;
                var dest = Path.Combine(Paths.StripDirectory, file.Name);

                ModuleDefinition module;
                try {
                    module = ModuleDefinition.ReadModule(source, new ReaderParameters(ReadingMode.Immediate));
                }
                catch (Exception e) {
                    Log($"Could not strip '{file.Name}': likely not a .Net assembly.");
                    continue;
                }

                Log($"Stripping '{source}' -> '{dest}'");
                bool publicize = file.Name.EndsWith("AxiomVerge.exe");
                PublicizeAndStripAssembly(module, dest, members: publicize, strip: true, types: publicize);
            }

            Log("Stripping completed successfully. Find the stripped assemblies in the 'Refs' folder.");

            return true;
        }
    }
}
