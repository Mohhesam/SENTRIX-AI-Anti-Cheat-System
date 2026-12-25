using System.Configuration;
using System.Windows;
using SENTRXAI_Dashboard.Services;

namespace SENTRXAI_Dashboard
{
    public partial class App : Application
    {
        public static UserSession CurrentUser { get; set; }

        public static FirebaseClient Firebase { get; private set; }
        public static ModelApiClient ModelApi { get; private set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            Firebase = new FirebaseClient(Setting("FirebaseApiKey"), Setting("FirebaseDatabaseUrl"));
            ModelApi = new ModelApiClient(Setting("ModelApiUrl"), Setting("ModelApiKey"));
        }

        private static string Setting(string key)
        {
            return ConfigurationManager.AppSettings[key] ?? "";
        }
    }
}
