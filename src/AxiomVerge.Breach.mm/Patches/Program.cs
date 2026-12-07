extern alias vanilla;

using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using Breach;

namespace OuterBeyond
{
    internal static class patch_Program {
        extern static void orig_Main(string[] args);

        private static readonly string _runDir = Path.GetDirectoryName(typeof(Program).Assembly.Location);

        internal static void Main(string[] args) {
            // TODO: Smarter error handling
            AppDomain.CurrentDomain.UnhandledException += (_, e) => HandleException((Exception)e.ExceptionObject);
            // Make sure Breach and its libraries can get resolved
            AppDomain.CurrentDomain.AssemblyResolve += ResolveBreachAssembly;

            try {
                MainBreach(args);
            }
            catch (Exception e) {
                HandleException(e);
            }
        }

        private static Assembly ResolveBreachAssembly(object sender, ResolveEventArgs resolveArgs) {
            var assemblyName = new AssemblyName(resolveArgs.Name);
            using var log = File.AppendText("./Log/assembly_resolution.log");
            log.WriteLine($"Trying to resolve '{assemblyName.FullName}'");
            Console.WriteLine($"Trying to resolve '{assemblyName.FullName}'");
            var targetPath = Path.Combine(_runDir, "Breach", "Bin", $"{assemblyName.Name}.dll");
            if (!File.Exists(targetPath)) {
                targetPath = Path.Combine(_runDir, "Breach", "Lib", $"{assemblyName.Name}.dll");
                if (!File.Exists(targetPath)) return null;
            }

            log.WriteLine($"Attempting to load assembly '{resolveArgs.Name}' from '{targetPath}'");
            Console.WriteLine($"Attempting to load assembly '{resolveArgs.Name}' from '{targetPath}'");
            return Assembly.LoadFrom(targetPath);
        }

        // We want to place Breach and all of its dependencies
        // in a subfolder, but the default assembly resolver
        // can't find it there.
        // So we need to keep any reference to Breach out of
        // our entrypoint, in order to have time to register a
        // resolver before dotnet starts looking for the assembly.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void MainBreach(string[] args) {
            patch_THDebug._Initialize();
            Loader.Load();

            try {
                Directory.SetCurrentDirectory(_runDir);

                orig_Main(args);
            }
            finally
            {
                Loader.Unload();
            }
        }

        private static void HandleException(Exception e) {
            Console.WriteLine(e);
            try
            {
                vanilla::OuterBeyond.THDebug.PrintException(THLogPriority.FATAL, "Uncaught exception occurred while running the game.", e);
            }
            catch { }

            Debugger.Break();
            Environment.Exit(1);
        }
    }
}
