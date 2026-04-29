namespace LiteWeb
{
    public partial class LiteWebControl
    {
        public async Task<string> GetAllCookies()
        {
            if (_isInitializing || _webView.CoreWebView2 == null) return null;
            try
            {
                return await _webView.CoreWebView2.ExecuteScriptAsync("document.cookie");
            }
            catch { return null; }
        }

        public async Task<bool> SetCookie(string name, string value, string domain = "", string path = "/")
        {
            if (_isInitializing || _webView.CoreWebView2 == null) return false;
            try
            {
                var script = $"document.cookie = \"{EscapeJsString(name)}={EscapeJsString(value)}; domain={domain}; path={path}; SameSite=None; Secure\";";
                await _webView.CoreWebView2.ExecuteScriptAsync(script);
                return true;
            }
            catch { return false; }
        }
    }
}
