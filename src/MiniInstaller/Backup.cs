using System;
using System.Collections.Generic;
using System.IO;

namespace Breach.MiniInstaller {
    public static class Backup {
        public enum Result {
            Moved,
            AlreadyExists,
            InsideBackup,
            OutsideInstall,
            NotFound,
            Error,
        }

        public static bool BackUpFiles(IEnumerable<string> files, bool force = false) {
            foreach (var file in files) {
                var fullPath = file;
                if (!Path.IsPathRooted(file)) {
                    fullPath = Path.Combine(Paths.installDirectory, file!);
                }

                if (BackUp(fullPath, force) is not (Result.Moved or Result.NotFound)) return false;
            }

            return true;
        }

        public static void RestoreFiles() {
            foreach (var file in Directory.EnumerateFiles(Paths.backupDirectory, "*", SearchOption.AllDirectories)) {
                Restore(file);
            }
        }

        public static Result BackUp(string file, bool force) {
            if (!File.Exists(file)) {
                Program.Log($"Could not back up '{file}': file does not exist!");
                return Result.NotFound;
            }

            if (!Paths.IsInDirOrSubdir(Paths.installDirectory, file)) {
                Program.Log($"Could not back up '{file}': file is outside the install folder!");
                return Result.OutsideInstall;
            }

            // Keep subdirectory - to avoid name conflicts, and so that backups are easy to restore manually
            var rel = Paths.GetRelativePath(Paths.installDirectory, file);

            // Sanity check - we don't want to accidentally create copies of copies
            if (Paths.IsInDirOrSubdir(Paths.backupDirectory, file)) {
                Program.Log($"Could not back up './{rel}': file is already in backup folder");
                return Result.InsideBackup;
            }

            try {
                Directory.CreateDirectory(Paths.backupDirectory);
                var hashSrc = Tools.HashFile(file);

                var dest = Path.Combine(Paths.backupDirectory, rel);
                if (File.Exists(dest)) {
                    if (force) {
                        Program.Log($"Overwriting backup './{rel}'");
                        File.Delete(dest);
                    }
                    else {
                        var hashDest = Tools.HashFile(dest);
                        if (hashDest == hashSrc) {
                            Program.Log($"File already backed up: './{rel}' # {hashDest}");
                            return Result.Moved;
                        }

                        Program.Log($"Different backup already exists: './{rel}'");
                        Program.Log($"Source '{file}' # {hashSrc}");
                        Program.Log($"Backup '{dest}' # {hashDest}");
                        return Result.AlreadyExists;
                    }
                }

                File.Copy(file, dest);
                Program.Log($"Backed up file: './{rel}' # {hashSrc}");
                return Result.Moved;
            }
            catch (Exception e) {
                Program.Log($"Could not back up './{rel}': error - {e.Message}");
                return Result.Error;
            }
        }

        public static void Restore(string file) {
            var rel = Paths.GetRelativePath(Paths.backupDirectory, file);
            var dest = Path.Combine(Paths.installDirectory, rel);
            Program.Log($"Restoring file: './{rel}'");
            File.Copy(file, dest, overwrite: true);
        }
    }
}
