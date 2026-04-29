namespace LiteWeb
{
    public class BrowserFingerprint
    {
        public string UserAgent { get; set; }
        public int ScreenWidth { get; set; } = 1920;
        public int ScreenHeight { get; set; } = 1080;
        public int AvailableScreenWidth { get; set; } = 1920;
        public int AvailableScreenHeight { get; set; } = 1040;
        public string Language { get; set; } = "en-US";
        public string Languages { get; set; } = "en-US,en";
        public int HardwareConcurrency { get; set; } = 8;
        public double DeviceMemory { get; set; } = 8;
        public string TimeZone { get; set; } = "America/New_York";
        public bool TouchSupport { get; set; } = false;
        public string WebGLVendor { get; set; } = "Google Inc.";
        public string WebGLRenderer { get; set; } = "ANGLE (Intel(R) HD Graphics 630 Direct3D11 vs_5_0 ps_5_0)";
        public string CanvasImageBase64 { get; set; } = "";

        // Скрипт, который подменяет fingerprint
        public string GetInjectionScript()
        {
            return $@"
(() => {{
    const originalNavigator = navigator;
    const fakeNavigator = {{

        get userAgent() {{ return '{UserAgent}'; }},

        get language() {{ return '{Language}'; }},
        get languages() {{ return ['{Languages}']; }},
        get hardwareConcurrency() {{ return {HardwareConcurrency}; }},
        get deviceMemory() {{ return {DeviceMemory}; }},

        get maxTouchPoints() {{ return {(TouchSupport ? 5 : 0)}; }}
    }};

    // Подмена navigator
    Object.defineProperty(window, 'navigator', {{
        value: new Proxy(originalNavigator, {{
            get: (target, key) => fakeNavigator[key] !== undefined ? fakeNavigator[key] : target[key]
        }}),
        writable: false,
        configurable: false
    }});

    // Подмена screen
    Object.defineProperty(window, 'screen', {{
        value: new Proxy(screen, {{
            get: (target, key) => {{
                switch (key) {{
                    case 'width': return {ScreenWidth};
                    case 'height': return {ScreenHeight};
                    case 'availWidth': return {AvailableScreenWidth};
                    case 'availHeight': return {AvailableScreenHeight};
                    default: return target[key];
                }}
            }}
        }}),
        writable: false
    }});

    // Подмена window.screen.availTop и других свойств
    // Подмена timezone (через toLocaleString)
    const originalToLocaleString = Date.prototype.toLocaleString;
    Date.prototype.toLocaleString = function(locale, options) {{
        if (!locale) locale = '{Language}';
        return originalToLocaleString.call(this, locale, options);
    }};

    // Mock WebGL
    const getParameterOrig = WebGLRenderingContext.prototype.getParameter;
    WebGLRenderingContext.prototype.getParameter = function(parameter) {{
        if (parameter === 37445) return '{WebGLVendor}';
        if (parameter === 37446) return '{WebGLRenderer}';
        return getParameterOrig.apply(this, arguments);
    }};

    // Подмена Canvas
    const originalToDataURL = HTMLCanvasElement.prototype.toDataURL;
    HTMLCanvasElement.prototype.toDataURL = function(type, encoderOptions) {{
        // Если вызвано для фингерпринтинга — возвращаем поддельное изображение
        if (this.width === 200 && this.height === 50 || this.width > 100) {{
            return '{CanvasImageBase64}';
        }}
        return originalToDataURL.call(this, type, encoderOptions);
    }};

    // Подмена getContext (частичная)
    const originalGetContext = HTMLCanvasElement.prototype.getContext;
    HTMLCanvasElement.prototype.getContext = function(contextId, ...args) {{
        const ctx = originalGetContext.call(this, contextId, ...args);
        if (ctx && contextId === '2d') {{
            // Подмена методов, влияющих на вывод
            const fillTextOrig = ctx.fillText;
            ctx.fillText = function(text, x, y, maxWidth) {{
                // Меняем текст на рандомный
                const fakeText = Math.random().toString(36).substring(2, 10).toUpperCase();
                fillTextOrig.call(this, fakeText, x, y, maxWidth);
            }};
        }}
        return ctx;
    }};
}})();
";
        }

    }
}
