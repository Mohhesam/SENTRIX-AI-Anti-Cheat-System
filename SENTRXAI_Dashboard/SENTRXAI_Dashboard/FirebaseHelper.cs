using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

public static class FirebaseHelper
{
    private static readonly string firebaseUrl = "https://YOUR_PROJECT_ID.firebaseio.com/players.json";

    public static async Task SendPlayerStats(PlayerStats stats)
    {
        using (var client = new HttpClient())
        {
            string json = JsonConvert.SerializeObject(stats);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            await client.PostAsync(firebaseUrl, content); // POST يضيف سجل جديد
        }
    }
}