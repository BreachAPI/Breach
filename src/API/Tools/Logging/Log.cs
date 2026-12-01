using System.IO;
using log4net;
using log4net.Config;

namespace Breach.Tools
{
    public static partial class Log
    {
        private static ILog Vanilla;
        internal static ILog Breach;
        public static ILog Debug;

        public static ILog Initialize()
        {
            // Resolve config relative to Breach.API.dll
            var configPath = Path.Combine(Path.GetDirectoryName(typeof(Log).Assembly.Location), "LogAppender.Breach.xml");
            XmlConfigurator.ConfigureAndWatch(new FileInfo(configPath));

            Vanilla = LogManager.GetLogger("VANILLA");
            Breach = LogManager.GetLogger("BREACH");
            Debug = LogManager.GetLogger("DEBUG");

            return Vanilla;
        }
    }
}