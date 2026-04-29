namespace LiteWeb
{
    public partial class LiteWebControl
    {
        /// <summary> Кликает по элементу с указанным ID </summary>
        public async Task<bool> ClickElementById(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || _isInitializing || _webView.CoreWebView2 == null)
                return false;

            var script = $"(function() {{ " +
                         $"  var el = document.getElementById('{EscapeJsString(id)}'); " +
                         $"  if (el) {{ el.click(); return true; }} " +
                         $"  return false; " +
                         $"}})();";

            try
            {
                var result = await _webView.CoreWebView2.ExecuteScriptAsync(script);
                return result == "true";
            }
            catch
            {
                return false;
            }
        }

        /// <summary> Вводит текст в элемент с указанным ID </summary>
        public async Task<bool> TypeTextById(string id, string text)
        {
            if (string.IsNullOrWhiteSpace(id) || _isInitializing || _webView.CoreWebView2 == null)
                return false;

            var escapedText = EscapeJsString(text);
            var script = $"(function() {{ " +
                         $"  var el = document.getElementById('{EscapeJsString(id)}'); " +
                         $"  if (el && ('value' in el)) {{ " +
                         $"    el.value = '{escapedText}'; " +
                         $"    el.dispatchEvent(new Event('input', {{ bubbles: true }})); " +
                         $"    el.dispatchEvent(new Event('change', {{ bubbles: true }})); " +
                         $"    return true; " +
                         $"  }} " +
                         $"  return false; " +
                         $"}})();";

            try
            {
                var result = await _webView.CoreWebView2.ExecuteScriptAsync(script);
                return result == "true";
            }
            catch
            {
                return false;
            }
        }
    }

}
