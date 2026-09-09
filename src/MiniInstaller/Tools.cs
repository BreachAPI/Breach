using System.IO;
using System.Linq;
using System.Reflection;

namespace Breach.MiniInstaller
{
    public static class Tools
    {
        public static bool IsModded(string executable) {
            using var stream = File.OpenRead(executable);
            return IsModded(stream);
        }

        public static bool IsModded(Stream executable) {
            var assembly = Mono.Cecil.AssemblyDefinition.ReadAssembly(executable);
            bool isModded = assembly.Modules.Any(m => m.Types.Any(t => t.FullName is "MonoMod.WasHere"));
            assembly.Dispose();
            return isModded;
        }

        public static string HashFile(string path) {
            using var file = File.OpenRead(path);
            return HashFile(file);
        }

        public static string HashFile(Stream file) {
            var hash = System.Security.Cryptography.SHA512.Create().ComputeHash(file);
            return string.Join("", hash.Select(c => c.ToString("X2")));
        }

        public static string HashData(byte[] data) {
            var hash = System.Security.Cryptography.SHA512.Create().ComputeHash(data);
            return string.Join("", hash.Select(c => c.ToString("X2")));
        }
    }
}
