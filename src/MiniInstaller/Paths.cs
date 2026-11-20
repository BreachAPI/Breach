using System;
using System.IO;

namespace Breach.MiniInstaller
{
    public static class Paths
    {
        public static string installDirectory { get; private set; }
        public static string vanillaExe { get; private set; }
        public static string vanillaMdb { get; private set; }
        public static string vanillaPdb { get; private set; }
        public static string backupExe { get; private set; }
        public static string strippedExe { get; private set; }
        public static string pubbedExe { get; private set; }
        public static string moddedExe { get; private set; }
        public static string moddedPdb { get; private set; }
        public static string moddedMdb { get; private set; }
        public static string hooksDll { get; private set; }
        public static string backupDirectory { get; private set; }
        public static string modsDirectory { get; private set; }
        public static string breachDirectory { get; private set; }
        public static string binDirectory { get; private set; }
        public static string patchDirectory { get; private set; }
        public static string stripDirectory { get; private set; }
        public static string tempDirectory { get; private set; }

        private static readonly string[] _uninstallerFiles = new string[]
        {
            "AxiomVerge.Breach.mm.dll",
            "AxiomVerge.Breach.mm.pdb",
            "Breach.API.dll",
            "Breach.API.pdb",
            "MonoMod.RuntimeDetour.dll",
            "MonoMod.Utils.dll",
            "Mono.Cecil.Rocks.dll",
            "Mono.Cecil.Pdb.dll",
            "Mono.Cecil.Mdb.dll",
            "Mono.Cecil.dll",
            "NuGet.Versioning.dll",
            "LogAppender.Breach.xml",
        };
        public static string[] uninstallerFiles { get; private set; }

        public static void SetPaths(DirectoryInfo folder) {
            var folderPath = folder.FullName;

            installDirectory = folderPath;
            backupDirectory = Path.Combine(folderPath, "Orig");
            modsDirectory = Path.Combine(folderPath, "Mods");
            breachDirectory = Path.Combine(folderPath, "Breach");
            binDirectory = Path.Combine(breachDirectory, "Bin");
            patchDirectory = Path.Combine(breachDirectory, "Patch");
            stripDirectory = Path.Combine(breachDirectory, "Refs");
            tempDirectory = Path.Combine(breachDirectory, "Temp");
            vanillaExe = Path.Combine(folderPath, "AxiomVerge.exe");
            vanillaPdb = Path.Combine(folderPath, "AxiomVerge.exe.pdb");
            vanillaMdb = Path.Combine(folderPath, "AxiomVerge.exe.mdb");
            backupExe = Path.Combine(backupDirectory, "AxiomVerge.exe");
            strippedExe = Path.Combine(stripDirectory, "strip_AxiomVerge.exe");
            pubbedExe = Path.Combine(stripDirectory, "pub_AxiomVerge.exe");
            moddedExe = Path.Combine(folderPath, "MONOMODDED_AxiomVerge.exe");
            moddedPdb = Path.Combine(folderPath, "MONOMODDED_AxiomVerge.exe.pdb");
            moddedMdb = Path.Combine(folderPath, "MONOMODDED_AxiomVerge.exe.mdb");
            hooksDll = Path.Combine(folderPath, "MMHOOK_AxiomVerge.dll");

            uninstallerFiles = new string[_uninstallerFiles.Length];
            for (int i = 0; i < _uninstallerFiles.Length; i++)
            {
                uninstallerFiles[i] = Path.Combine(folderPath, _uninstallerFiles[i]);
            }
        }

        public static bool IsInDirOrSubdir(string folder, string path) {
            var absoluteFolder = Path.GetFullPath(folder);
            absoluteFolder = AppendDirectorySeparatorChar(absoluteFolder);

            var absolutePath = Path.GetFullPath(path);
            return
                absolutePath.Length > absoluteFolder.Length &&
                absolutePath.StartsWith(absoluteFolder, StringComparison.InvariantCulture);
        }

        /// <summary>
        /// Creates a relative path from one file or folder to another.
        /// </summary>
        /// <param name="fromPath">Contains the directory that defines the start of the relative path.</param>
        /// <param name="toPath">Contains the path that defines the endpoint of the relative path.</param>
        /// <returns>The relative path from the start directory to the end path.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="fromPath"/> or <paramref name="toPath"/> is <c>null</c>.</exception>
        /// <exception cref="UriFormatException"></exception>
        /// <exception cref="InvalidOperationException"></exception>
        public static string GetRelativePath(string fromPath, string toPath)
        {
            // TODO: replace with call to Path.GetRelativePath(), when not targeting .Net Framework
            if (string.IsNullOrEmpty(fromPath))
            {
                throw new ArgumentNullException(nameof(fromPath));
            }

            if (string.IsNullOrEmpty(toPath))
            {
                throw new ArgumentNullException(nameof(toPath));
            }

            Uri fromUri = new Uri(AppendDirectorySeparatorChar(fromPath));
            Uri toUri = new Uri(toPath);

            if (fromUri.Scheme != toUri.Scheme)
            {
                return toPath;
            }

            Uri relativeUri = fromUri.MakeRelativeUri(toUri);
            string relativePath = Uri.UnescapeDataString(relativeUri.ToString());

            if (string.Equals(toUri.Scheme, Uri.UriSchemeFile, StringComparison.OrdinalIgnoreCase))
            {
                relativePath = relativePath.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);
            }

            return relativePath;
        }

        public static string AppendDirectorySeparatorChar(string path)
        {
            if (!path.EndsWith(Path.DirectorySeparatorChar.ToString()))
            {
                return path + Path.DirectorySeparatorChar;
            }

            return path;
        }
    }
}
