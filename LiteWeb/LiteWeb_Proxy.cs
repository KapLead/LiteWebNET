using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace LiteWeb
{
    public partial class LiteWebControl
    {
        // === Свойство зависимости: Proxy (например, "127.0.0.1:8888") ===
        public static readonly DependencyProperty ProxyProperty = DependencyProperty.Register(nameof(Proxy), typeof(string), typeof(LiteWebControl), new PropertyMetadata(null, OnProxyChanged));

        public string Proxy { get => (string)GetValue(ProxyProperty); set => SetValue(ProxyProperty, value); }

        private static void OnProxyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var ctrl = (LiteWebControl)d;
            // Пересоздаём WebView2 с новым прокси
            ctrl.ReinitializeWebView();
        }
    }
}
