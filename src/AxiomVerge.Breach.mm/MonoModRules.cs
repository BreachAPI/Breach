using System;
using System.Runtime.CompilerServices;
using Mono.Cecil;
using MonoMod.InlineRT;
using MonoMod.Utils;

namespace MonoMod
{
    public static class MonoModRules
    {
        static MonoModRules()
        {
            var mod = MonoModRule.Modder.Module;
            var main = mod.GetType("OuterBeyond.Program").FindMethod("Main");
            main.Attributes = (main.Attributes & ~MethodAttributes.MemberAccessMask) | MethodAttributes.Assembly;

            var ctor = typeof(InternalsVisibleToAttribute).GetConstructor(new Type[] { typeof(string) });
            var attribConstructor = mod.ImportReference(ctor);

            var attribute = new CustomAttribute(attribConstructor);
            attribute.ConstructorArguments.Add(new CustomAttributeArgument(mod.ImportReference(typeof(string)), (object)"Breach.API"));
            mod.Assembly.CustomAttributes.Add(attribute);

            MonoModRule.Modder.ShouldCleanupAttrib = IsUselessAttrib;
        }

        /// <summary>
        /// Supresses MonoMod attributes based on varying rules.  At the very least, we are supressing the "Modding" namespace from getting MonoMod Attributes.
        /// <br />
        /// Copied from the Hollow Knight installer
        /// </summary>
        /// <param name="holder"></param>
        /// <param name="attribType"></param>
        /// <returns></returns>
        public static bool IsUselessAttrib(ICustomAttributeProvider holder, TypeReference attribType)
        {
            // If the attribute isn't a MonoMod attribute, it's "useful."
            return attribType.Namespace.StartsWith("MonoMod") && attribType.Name.StartsWith("MonoMod") || attribType.Namespace.StartsWith("Modding.Patches");
        }
    }
}
