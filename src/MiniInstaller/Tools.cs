using System.IO;
using System.Linq;
using System.Reflection;

namespace Breach.MiniInstaller
{
    public static class Tools
    {
        public static MethodInfo patcher { get; private set; }
        public static MethodInfo hookgen { get; private set; }

        /// <summary>
        /// Loads the patcher and hook generator assemblies
        /// </summary>
        public static void LoadMonoMod()
        {
            // God bless
            // TODO: Assembly and reflection error handling

            var currentFolder = new FileInfo(Assembly.GetExecutingAssembly().Location).Directory!;

            if (patcher is null)
            {
                var patcherExe = Path.Combine(currentFolder.FullName, "MonoMod.exe");
                // TODO: Upgrade to MonoMod.Patcher (v25 I believe)
                var patcherDll = Path.Combine(currentFolder.FullName, "MonoMod.dll");
                var patcherContents = File.Exists(patcherExe) ? File.ReadAllBytes(patcherExe) : File.ReadAllBytes(patcherDll);
                patcher = Assembly.Load(patcherContents).GetType("MonoMod.Program")!.GetMethod("Main");
            }

            if (hookgen is null)
            {
                var hookgenExe = Path.Combine(currentFolder.FullName, "MonoMod.RuntimeDetour.HookGen.exe");
                var hookgenDll = Path.Combine(currentFolder.FullName, "MonoMod.RuntimeDetour.HookGen.dll");
                var hookgenContents = File.Exists(hookgenExe) ? File.ReadAllBytes(hookgenExe) : File.ReadAllBytes(hookgenDll);
                hookgen = Assembly.Load(hookgenContents).GetType("MonoMod.RuntimeDetour.HookGen.Program")!.GetMethod("Main", BindingFlags.NonPublic | BindingFlags.Static);
            }
        }

        public static bool IsModded(string executable) {
            var assembly = Mono.Cecil.AssemblyDefinition.ReadAssembly(executable);
            bool isModded = assembly.Modules.Any(m => m.Types.Any(t => t.FullName is "MonoMod.WasHere"));
            assembly.Dispose();
            return isModded;
        }
    }
}