using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace LiteWeb
{
    public partial class LiteWebControl
    {

        private async void InitializeWebView()
        {
            try
            {
                var options = new Microsoft.Web.WebView2.Core.CoreWebView2EnvironmentOptions();

                if (!string.IsNullOrWhiteSpace(Proxy))
                {
                    options.AdditionalBrowserArguments = $"--proxy-server={Proxy}";
                }

                // 📁 Указываем папку для данных браузера
                string userDataFolder = !string.IsNullOrWhiteSpace(UserDataFolder)
                    ? UserDataFolder
                    : Path.Combine(Path.GetTempPath(), "LiteWebNET", Guid.NewGuid().ToString());

                Directory.CreateDirectory(userDataFolder);

                // Создаём окружение с папкой пользователя
                var env = await Microsoft.Web.WebView2.Core.CoreWebView2Environment.CreateAsync(userDataFolder, options.AdditionalBrowserArguments);

                await _webView.EnsureCoreWebView2Async(env);

                // 🔥 Генерируем или загружаем fingerprint
                _currentFingerprint = GenerateRandomFingerprint();

                // Вставляем скрипт подмены до загрузки страницы
                await _webView.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(_currentFingerprint.GetInjectionScript());

                _isInitializing = false;
                UpdateSource();
                UpdateScriptState();
                HookWebViewEvents();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка инициализации WebView2: {ex.Message}");
            }
        }

        private async void ReinitializeWebView()
        {
            if (_webView == null) return;

            try
            {
                // Очищаем предыдущее состояние
                if (_webView.CoreWebView2 != null)
                {
                    _webView.CoreWebView2.NavigationStarting -= (s, e) => UpdateNavigationState();
                    _webView.CoreWebView2.NavigationCompleted -= (s, e) => UpdateNavigationState();
                    _webView.CoreWebView2.HistoryChanged -= (s, e) => UpdateNavigationState();
                }

                var options = new Microsoft.Web.WebView2.Core.CoreWebView2EnvironmentOptions();

                if (!string.IsNullOrWhiteSpace(Proxy))
                {
                    options.AdditionalBrowserArguments = $"--proxy-server={Proxy}";
                }

                var env = await Microsoft.Web.WebView2.Core.CoreWebView2Environment.CreateAsync(options.AdditionalBrowserArguments);

                await _webView.EnsureCoreWebView2Async(env);
               
                // Вставляем скрипт через CDP — самый ранний момент
                string cdpScript = $@"
({{
  source: `{_currentFingerprint.GetInjectionScript()}`,
  worldName: 'ISOLATED_WORLD'
}});"; 
                await _webView.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(cdpScript);
                
                // 🔥 Включаем CDP spoofing
                await EnableCanvasSpoofing();
               
                _isInitializing = false;
                UpdateScriptState();
                UpdateSource();
                HookWebViewEvents();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка инициализации WebView2 с прокси: {ex.Message}");
            }
        }

        private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var ctrl = (LiteWebControl)d;
            ctrl.UpdateSource();
        }


        private void UpdateSource()
        {
            if (_isInitializing) return;

            if (!string.IsNullOrEmpty(Source))
            {
                _webView.Source = new Uri(Source);
            }
        }
    }
}
