using System.Drawing;
using System.IO;
using System.Windows.Media;
using static System.Net.Mime.MediaTypeNames;

namespace LiteWeb
{
    public partial class LiteWebControl
    {
        private BrowserFingerprint _currentFingerprint;

        public string CanvasImageBase64 { get; set; } = "";

        public static BrowserFingerprint GenerateRandomFingerprint()
        {
            var rand = new Random();

            var userAgents = new[]
            {
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/114.0.0.0 Safari/537.36",
                "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/114.0.0.0 Safari/537.36",
                "Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/114.0.0.0 Safari/537.36"
            };

            var languages = new[] { "en-US", "en-GB", "fr-FR", "de-DE", "es-ES" };
            var timezones = new[] { "America/New_York", "Europe/London", "Asia/Tokyo", "Australia/Sydney" };

            return new BrowserFingerprint
            {
                UserAgent = userAgents[rand.Next(userAgents.Length)],
                ScreenWidth = rand.Next(1366, 1921),
                ScreenHeight = rand.Next(768, 1081),
                AvailableScreenWidth = rand.Next(1300, 1920),
                AvailableScreenHeight = rand.Next(700, 1040),
                Language = languages[rand.Next(languages.Length)],
                Languages = languages[rand.Next(languages.Length)] + "," + languages[rand.Next(languages.Length)],
                HardwareConcurrency = rand.Next(2, 17),
                DeviceMemory = new[] { 4, 8, 16 }[rand.Next(3)],
                TimeZone = timezones[rand.Next(timezones.Length)],
                TouchSupport = rand.Next(10) > 7,
                WebGLVendor = "Google Inc.",
                WebGLRenderer = "ANGLE (Intel(R) UHD Graphics 620 Direct3D11 vs_5_0 ps_5_0)",
                CanvasImageBase64 = GenerateRandomCanvasBase64()
            };
        }

        private static string GenerateRandomCanvasBase64()
        {
            var rand = new Random();
            System.Drawing.Bitmap bmp = null;
            using (bmp = new System.Drawing.Bitmap(200, 50))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                // Случайный фон
                g.Clear(System.Drawing.Color.FromArgb(rand.Next(256), rand.Next(256), rand.Next(256)));

                // Случайные линии
                for (int i = 0; i < 10; i++)
                {
                    var x1 = rand.Next(200);
                    var y1 = rand.Next(50);
                    var x2 = rand.Next(200);
                    var y2 = rand.Next(50);
                    g.DrawLine(Pens.Black, x1, y1, x2, y2);
                }

                // Текст (похож на рандом)
                var font = new System.Drawing.Font("Arial", 12);
                g.DrawString(Guid.NewGuid().ToString("N").Substring(0, 8), font, System.Drawing.Brushes.White, new PointF(5, 10));
            }

            using (var ms = new MemoryStream())
            {
                bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                byte[] imageBytes = ms.ToArray();
                return $"data:image/png;base64,{Convert.ToBase64String(imageBytes)}";
            }
        }

        private async Task EnableCanvasSpoofing()
        {
            try
            {
                // Включаем домен Page
                await _webView.CoreWebView2.CallDevToolsProtocolMethodAsync("Page.enable", "{}");

                // Вставляем скрипт до загрузки документа
                string script = $@"
(() => {{
    {EscapeCdpString(_currentFingerprint.GetInjectionScript())}
}})();
";

                var json = "\"{\"source\": \"{"+script+"}\"}\"";
                //var json = $@"""{"source": "{{script}}"}""";
                await _webView.CoreWebView2.CallDevToolsProtocolMethodAsync("Page.addScriptToEvaluateOnNewDocument", json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"CDP ошибка: {ex.Message}");
            }
        }

        private string EscapeCdpString(string input)
        {
            return input?.Replace("\\", "\\\\")
                       .Replace("\"", "\\\"")
                       .Replace("\n", "\\n")
                       .Replace("\r", "\\r")
                   ?? "";
        }


        /// <summary> Сохраняет текущий fingerprint в JSON </summary>
        public string SaveSession()
        {
            if (_currentFingerprint == null) return null;
            return System.Text.Json.JsonSerializer.Serialize(_currentFingerprint);
        }

        /// <summary> Загружает fingerprint из строки и применяет </summary>
        public async Task LoadSession(string sessionData)
        {
            if (string.IsNullOrEmpty(sessionData)) return;

            try
            {
                var fp = System.Text.Json.JsonSerializer.Deserialize<BrowserFingerprint>(sessionData);
                _currentFingerprint = fp;

                // Перезагружаем CoreWebView2, чтобы применить новый fingerprint
                await ReinitializeWebViewWithFingerprint(fp);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки сессии: {ex.Message}");
            }
        }

        private async Task ReinitializeWebViewWithFingerprint(BrowserFingerprint fp)
        {
            try
            {
                var options = new Microsoft.Web.WebView2.Core.CoreWebView2EnvironmentOptions();

                if (!string.IsNullOrWhiteSpace(Proxy))
                {
                    options.AdditionalBrowserArguments = $"--proxy-server={Proxy}";
                }

                // 📁 Та же папка — те же cookies
                string userDataFolder = !string.IsNullOrWhiteSpace(UserDataFolder)
                    ? UserDataFolder
                    : Path.Combine(Path.GetTempPath(), "LiteWebNET", Guid.NewGuid().ToString());

                Directory.CreateDirectory(userDataFolder);

                var env = await Microsoft.Web.WebView2.Core.CoreWebView2Environment.CreateAsync(userDataFolder, options.AdditionalBrowserArguments);

                await _webView.EnsureCoreWebView2Async(env);

                // Применяем fingerprint
                await _webView.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(fp.GetInjectionScript());

                _currentFingerprint = fp;
                UpdateSource();
                UpdateScriptState();
                HookWebViewEvents();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка пересоздания сессии: {ex.Message}");
            }
        }
    }
}
