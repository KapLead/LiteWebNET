namespace LiteWeb
{
    public partial class LiteWebControl
    {
        /// <summary> Ищет элемент по ID </summary>
        public async Task<WebElement> FindElementById(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || _isInitializing || _webView.CoreWebView2 == null)
                return new WebElement { Exists = false };

            var script = $"(function() {{ var el = document.getElementById('{EscapeJsString(id)}'); " +
                         $"return el ? {{ exists: true, id: el.id, tagName: el.tagName, innerText: el.innerText, href: el.href, src: el.src }} : {{ exists: false }}; }})();";

            return await ExecuteFindScript(script);
        }

        /// <summary> Ищет элементы по name (возвращает первый) </summary>
        public async Task<WebElement> FindElementByName(string name)
        {
            if (string.IsNullOrWhiteSpace(name) || _isInitializing || _webView.CoreWebView2 == null)
                return new WebElement { Exists = false };

            var script = $"(function() {{ var els = document.getElementsByName('{EscapeJsString(name)}'); " +
                         $"if (els.length === 0) return {{ exists: false }}; " +
                         $"var el = els[0]; " +
                         $"return {{ exists: true, id: el.id, tagName: el.tagName, innerText: el.innerText, href: el.href, src: el.src }}; }})();";

            return await ExecuteFindScript(script);
        }

        /// <summary> Ищет элементы по CSS стилю (например, 'display: none')
        /// Примечание: полное совпадение стиля редко бывает — лучше использовать contains </summary>
        public async Task<List<WebElement>> FindElementsByStyle(string style)
        {
            if (string.IsNullOrWhiteSpace(style) || _isInitializing || _webView.CoreWebView2 == null)
                return new List<WebElement>();

            var script = $"(function() {{ " +
                         $"  var results = []; " +
                         $"  var els = document.querySelectorAll('*'); " +
                         $"  for (var i = 0; i < els.length; i++) {{ " +
                         $"    var el = els[i]; " +
                         $"    if (el.style.cssText.includes('{EscapeJsString(style)}')) {{ " +
                         $"      results.push({{ id: el.id, tagName: el.tagName, innerText: el.innerText, href: el.href, src: el.src }}); " +
                         $"    }} " +
                         $"  }} " +
                         $"  return results; " +
                         $"}})();";

            var result = await _webView.CoreWebView2.ExecuteScriptAsync(script);
            return ParseElementList(result);
        }

        /// <summary> Ищет элемент по XPath </summary>
        public async Task<WebElement> FindElementByXPath(string xpath)
        {
            if (string.IsNullOrWhiteSpace(xpath) || _isInitializing || _webView.CoreWebView2 == null)
                return new WebElement { Exists = false };

            var escapedXpath = EscapeJsString(xpath);
            var script = $"(function() {{ " +
                         $"  var snapshot = document.evaluate('{escapedXpath}', document, null, XPathResult.ORDERED_NODE_SNAPSHOT_TYPE, null); " +
                         $"  var el = snapshot.snapshotItem(0); " +
                         $"  if (!el) return {{ exists: false }}; " +
                         $"  return {{ exists: true, id: el.id, tagName: el.tagName, innerText: el.innerText, href: el.href, src: el.src }}; " +
                         $"}})();";

            return await ExecuteFindScript(script);
        }

        private string EscapeJsString(string input)
        {
            return input?.Replace("\\", "\\\\")
                       .Replace("\"", "\\\"")
                       .Replace("'", "\\'")
                       .Replace("\n", "\\n")
                       .Replace("\r", "\\r")
                       .Replace("\t", "\\t")
                   ?? "";
        }

        private async Task<WebElement> ExecuteFindScript(string script)
        {
            try
            {
                var json = await _webView.CoreWebView2.ExecuteScriptAsync(script);
                return ParseElement(json);
            }
            catch
            {
                return new WebElement { Exists = false };
            }
        }

        private WebElement ParseElement(string json)
        {
            json = json?.Trim();
            if (string.IsNullOrEmpty(json) || json == "null")
                return new WebElement { Exists = false };

            try
            {
                // Упрощённый парсинг (так как WebView2 возвращает JSON в кавычках)
                // Ответ: "{\"exists\":true,\"id\":\"myId\",...}"
                var realJson = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(json);

                if (realJson != null && realJson.ContainsKey("exists") && (bool)realJson["exists"])
                {
                    return new WebElement
                    {
                        Exists = true,
                        Id = realJson.ContainsKey("id") ? realJson["id"]?.ToString() : "",
                        TagName = realJson.ContainsKey("tagName") ? realJson["tagName"]?.ToString() : "",
                        InnerText = realJson.ContainsKey("innerText") ? realJson["innerText"]?.ToString() : "",
                        Href = realJson.ContainsKey("href") ? realJson["href"]?.ToString() : "",
                        Src = realJson.ContainsKey("src") ? realJson["src"]?.ToString() : ""
                    };
                }
            }
            catch { }

            return new WebElement { Exists = false };
        }

        private List<WebElement> ParseElementList(string json)
        {
            var list = new List<WebElement>();
            if (string.IsNullOrEmpty(json) || json == "null") return list;

            try
            {
                var jsonArray = System.Text.Json.JsonSerializer.Deserialize<List<Dictionary<string, object>>>(json);
                foreach (var item in jsonArray)
                {
                    list.Add(new WebElement
                    {
                        Exists = true,
                        Id = item.ContainsKey("id") ? item["id"]?.ToString() : "",
                        TagName = item.ContainsKey("tagName") ? item["tagName"]?.ToString() : "",
                        InnerText = item.ContainsKey("innerText") ? item["innerText"]?.ToString() : "",
                        Href = item.ContainsKey("href") ? item["href"]?.ToString() : "",
                        Src = item.ContainsKey("src") ? item["src"]?.ToString() : ""
                    });
                }
            }
            catch { }

            return list;
        }

        /// <summary> Получает значение атрибута у элемента по ID </summary>
        public async Task<string> GetAttributeById(string id, string attribute)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(attribute) ||
                _isInitializing || _webView.CoreWebView2 == null)
                return null;

            var script = $"(function() {{ " +
                         $"  var el = document.getElementById('{EscapeJsString(id)}'); " +
                         $"  return el ? el.getAttribute('{EscapeJsString(attribute)}') : null; " +
                         $"}})();";

            try
            {
                var result = await _webView.CoreWebView2.ExecuteScriptAsync(script);
                // Результат приходит в кавычках: "\"value\"" или "null"
                if (result == "null") return null;
                return System.Text.Json.JsonSerializer.Deserialize<string>(result);
            }
            catch
            {
                return null;
            }
        }

        /// <summary> Выполняет произвольный JavaScript и возвращает результат как строку </summary>
        public async Task<string> ExecuteScriptAsync(string script)
        {
            if (_isInitializing || _webView.CoreWebView2 == null) return null;
            try
            {
                return await _webView.CoreWebView2.ExecuteScriptAsync(script);
            }
            catch
            {
                return null;
            }
        }
    }
}
