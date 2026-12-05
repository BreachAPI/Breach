using System;
using System.IO;
using System.Reflection;

namespace Breach.MiniInstaller
{
    public static partial class Program
    {
        public static void Log(string message)
        {
            // TODO: produce an install.log file
            Console.WriteLine($"[Breach.MiniInstaller] {message}");
        }

        public static void Main(string[] args)
        {
            // Make sure our shared libraries can get resolved
            AppDomain.CurrentDomain.AssemblyResolve += ResolveBreachAssembly;

            Log("---- Starting Installer ----");

            var selfHash = Tools.HashFile(typeof(Program).Assembly.Location);
            Log($"Installer Hash: {selfHash}");

            if (args.Length == 0)
            {
                Log("No arguments provided. Pass 'install', 'reinstall', or 'uninstall' along with the game's folder to perform the corresponding operation.");
                return;
            }

            // TODO: allow path of the AV executable to be passed, instead of install folder
            var dir = new DirectoryInfo(args[0]);
            if (args.Length == 1 && dir.Exists)
            {
                Install(dir);
                return;
            }

            // TODO: allow for passing of 'force' as argument

            if (args.Length == 1)
            {
                Log("Provide the game's folder as the second argument");
            }

            // TODO: allow omission of install folder, if installer is run from vanilla install folder
            dir = new DirectoryInfo(args[1]);

            switch (args[0].ToLowerInvariant())
            {
                case "install":
                case "i":
                    Install(dir);
                    break;
                case "reinstall":
                case "r":
                    Reinstall(dir);
                    break;
                case "uninstall":
                case "u":
                    Uninstall(dir);
                    break;
                case "strip":
                case "s":
                    Strip(dir);
                    break;
                default:
                    Log("Unrecognized operation. Supported operations: 'install', 'reinstall', 'uninstall'");
                    break;
            }
        }


        private static Assembly ResolveBreachAssembly(object sender, ResolveEventArgs resolveArgs) {
            var assemblyName = new AssemblyName(resolveArgs.Name);
            var targetPath = Path.Combine("..", "Lib", $"{assemblyName.Name}.dll");
            if (!File.Exists(targetPath)) return null;

            Console.WriteLine($"Attempting to load assembly '{resolveArgs.Name}' from '{targetPath}'");
            return Assembly.LoadFrom(targetPath);
        }
    }
}
