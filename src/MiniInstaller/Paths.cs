using System;
using System.IO;

namespace Breach.MiniInstaller
{
    public static class Paths
    {
        /// <summary>
        /// Path to the root directory containing the game
        /// </summary>
        public static string GameDirectory { get; private set; }

        /// <summary>
        /// Path to the game executable launched by the platform, be it modded or vanilla
        /// <br/>
        /// AxiomVerge.exe
        /// </summary>
        public static string GameExe { get; private set; }

        /// <summary>
        /// Path to the Steamworks.Net library.
        /// If this exists we are probably in a steam installation.
        /// <br/>
        /// Steamworks.NET.dll
        /// </summary>
        public static string SteamLib { get; private set; }

        /// <summary>
        /// Path to the steam app id file.
        /// We create this on installation, when we detect a steam installation.
        /// <br/>
        /// steam_appid.txt
        /// </summary>
        public static string SteamId { get; private set; }

        /// <summary>
        /// Path to the directory containing the vanilla game files backup
        /// <br/>
        /// Orig/
        /// </summary>
        public static string BackupDirectory { get; private set; }

        /// <summary>
        /// Path to the backup of the vanilla game executable
        /// <br/>
        /// Orig/AxiomVerge.exe
        /// </summary>
        public static string BackupExe { get; private set; }

        /// <summary>
        /// Path to the directory containing installed mods
        /// <br/>
        /// Mods/
        /// </summary>
        public static string ModsDirectory { get; private set; }

        /// <summary>
        /// Path to the directory containing all Breach program files
        /// <br/>
        /// Breach/
        /// </summary>
        public static string BreachDirectory { get; private set; }

        /// <summary>
        /// Path to the directory containing the canonical modded game
        /// <br/>
        /// Breach/Bin/
        /// </summary>
        public static string BinDirectory { get; private set; }

        /// <summary>
        /// Path to the canonical modded game executable, copied to the game root
        /// <br/>
        /// Breach/Bin/AxiomVerge.exe
        /// </summary>
        public static string ModdedExe { get; private set; }

        /// <summary>
        /// Path to the directory containing Breach's runtime files, loaded by the modded game
        /// <br/>
        /// Breach/Lib/
        /// </summary>
        public static string LibDirectory { get; private set; }

        /// <summary>
        /// Path to the directory containing the installer and its dependencies
        /// <br/>
        /// Breach/Install/
        /// </summary>
        public static string InstallerDirectory { get; private set; }

        /// <summary>
        /// Path to the directory containing the patch assemblies applied to the game
        /// <br/>
        /// Breach/Patch/
        /// </summary>
        /// <remarks>
        /// No dependencies, only patches here.
        /// <br/>
        /// Dependencies must be resolvable at runtime, so they live in a resolvable folder,
        /// like <see cref="LibDirectory"/>, which MonoMod will resolve correctly at patch time.
        /// </remarks>
        public static string PatchDirectory { get; private set; }

        /// <summary>
        /// Path to the directory containing the reference assemblies for mod development
        /// <br/>
        /// Breach/Refs/
        /// </summary>
        public static string StripDirectory { get; private set; }

        /// <summary>
        /// Path to the stripped and publicized game executable, for compiling against
        /// <br/>
        /// Breach/Refs/strip_AxiomVerge.exe
        /// </summary>
        public static string StrippedExe { get; private set; }

        /// <summary>
        /// Path to the publicized game executable, used as the patch input
        /// <br/>
        /// Breach/Refs/pub_AxiomVerge.exe
        /// </summary>
        public static string PubbedExe { get; private set; }

        /// <summary>
        /// Path to the generated hooks assembly
        /// <br/>
        /// Breach/Refs/AxiomVerge.Hooks.dll
        /// </summary>
        public static string HooksDll { get; private set; }

        /// <summary>
        /// Path to the generated hooks assembly, in libs
        /// <br/>
        /// Breach/Lib/AxiomVerge.Hooks.dll
        /// </summary>
        public static string HooksDllLibs { get; private set; }

        /// <summary>
        /// Path to the installer's work directory, deleted after each run
        /// <br/>
        /// Breach/Temp/
        /// </summary>
        public static string TempDirectory { get; private set; }
        /// <summary>
        /// Path to the game's executable within the installer's work directory
        /// <br/>
        /// Breach/Temp/AxiomVerge.exe
        /// </summary>
        public static string TempExe { get; private set; }

        public static void SetPaths(DirectoryInfo folder)
        {
            var folderPath = folder.FullName;

            GameDirectory = folderPath;
            GameExe = Path.Combine(GameDirectory, "AxiomVerge.exe");
            SteamLib = Path.Combine(GameDirectory, "Steamworks.NET.dll");
            SteamId = Path.Combine(GameDirectory, "steam_appid.txt");
            BackupDirectory = Path.Combine(GameDirectory, "Orig");
            BackupExe = Path.Combine(BackupDirectory, "AxiomVerge.exe");
            ModsDirectory = Path.Combine(GameDirectory, "Mods");

            BreachDirectory = Path.Combine(GameDirectory, "Breach");
            BinDirectory = Path.Combine(BreachDirectory, "Bin");
            ModdedExe = Path.Combine(BinDirectory, "AxiomVerge.exe");
            LibDirectory = Path.Combine(BreachDirectory, "Lib");
            InstallerDirectory = Path.Combine(BreachDirectory, "Install");
            PatchDirectory = Path.Combine(BreachDirectory, "Patch");
            StripDirectory = Path.Combine(BreachDirectory, "Refs");
            StrippedExe = Path.Combine(StripDirectory, "strip_AxiomVerge.exe");
            PubbedExe = Path.Combine(StripDirectory, "pub_AxiomVerge.exe");
            HooksDll = Path.Combine(StripDirectory, "AxiomVerge.Hooks.dll");
            HooksDllLibs = Path.Combine(LibDirectory, "AxiomVerge.Hooks.dll");
            TempDirectory = Path.Combine(BreachDirectory, "Temp");
            TempExe = Path.Combine(TempDirectory, "AxiomVerge.exe");
        }

        public static bool IsInDirOrSubdir(string folder, string path) {
            var absoluteFolder = Path.GetFullPath(folder);
            absoluteFolder = AppendDirectorySeparatorChar(absoluteFolder);

            var absolutePath = Path.GetFullPath(path);
            // TODO: Case insensitivity on Windows, also probably Ordinal?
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
