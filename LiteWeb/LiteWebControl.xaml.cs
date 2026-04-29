using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Wpf;

namespace LiteWeb
{
    public partial class LiteWebControl : UserControl
    {
        private bool _isInitializing = true;

        private WebView2 _webView => webView;
       
        // === Свойство зависимости: Source (URL) ===
        public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(nameof(Source), typeof(string), typeof(LiteWebControl), new PropertyMetadata(null, OnSourceChanged));
        // === Свойство зависимости: IsScriptEnabled ===
        public static readonly DependencyProperty IsScriptEnabledProperty = DependencyProperty.Register(nameof(IsScriptEnabled), typeof(bool), typeof(LiteWebControl), new PropertyMetadata(true, OnIsScriptEnabledChanged));
        // === Свойство зависимости: CanGoBack (только для чтения) ===
        public static readonly DependencyPropertyKey CanGoBackPropertyKey = DependencyProperty.RegisterReadOnly(nameof(CanGoBack), typeof(bool), typeof(LiteWebControl), new PropertyMetadata(false));
        // === Свойство зависимости: CanGoForward (только для чтения) ===
        public static readonly DependencyPropertyKey CanGoForwardPropertyKey = DependencyProperty.RegisterReadOnly(nameof(CanGoForward), typeof(bool), typeof(LiteWebControl), new PropertyMetadata(false));
        // === Свойство зависимости: IsLoading (только для чтения) ===
        public static readonly DependencyPropertyKey IsLoadingPropertyKey = DependencyProperty.RegisterReadOnly(nameof(IsLoading), typeof(bool), typeof(LiteWebControl), new PropertyMetadata(false));
        // === Свойство зависимости: UserDataFolder ===
        public static readonly DependencyProperty UserDataFolderProperty = DependencyProperty.Register(nameof(UserDataFolder), typeof(string), typeof(LiteWebControl), new PropertyMetadata(null));

        public static readonly DependencyProperty CanGoBackProperty = CanGoBackPropertyKey.DependencyProperty;
        public static readonly DependencyProperty CanGoForwardProperty = CanGoForwardPropertyKey.DependencyProperty;
        public static readonly DependencyProperty IsLoadingProperty = IsLoadingPropertyKey.DependencyProperty;

        public string Source { get => (string)GetValue(SourceProperty); set => SetValue(SourceProperty, value); }
        public bool IsScriptEnabled { get => (bool)GetValue(IsScriptEnabledProperty); set => SetValue(IsScriptEnabledProperty, value); }
        public bool CanGoBack { get => (bool)GetValue(CanGoBackProperty); private set => SetValue(CanGoBackPropertyKey, value); }
        public bool CanGoForward { get => (bool)GetValue(CanGoForwardProperty); private set => SetValue(CanGoForwardPropertyKey, value); }
        public bool IsLoading { get => (bool)GetValue(IsLoadingProperty); private set => SetValue(IsLoadingPropertyKey, value); }
        public string UserDataFolder { get => (string)GetValue(UserDataFolderProperty); set => SetValue(UserDataFolderProperty, value); }

        public LiteWebControl()
        {
            InitializeComponent();
            // Не инициализируем сразу
            Unloaded += (s, e) => _webView?.Dispose(); // Очистка
        }

        private static void OnIsScriptEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var ctrl = (LiteWebControl)d;
            ctrl.UpdateScriptState();
        }

        private void UpdateScriptState()
        {
            if (_webView.CoreWebView2 != null)
            {
                _webView.CoreWebView2.Settings.IsScriptEnabled = IsScriptEnabled;
            }
        }

        private void WebView_CoreWebView2InitializationCompleted(object sender, Microsoft.Web.WebView2.Core.CoreWebView2InitializationCompletedEventArgs e)
        {
            if (e.IsSuccess)
            {
                _isInitializing = false;
                UpdateScriptState();
                UpdateSource();
                HookWebViewEvents();
            }
        }
        // === Обработчики событий CoreWebView2 для обновления свойств ===
        private void UpdateNavigationState()
        {
            CanGoBack = _webView.CanGoBack;
            CanGoForward = _webView.CanGoForward;
            IsLoading = _webView.IsLoaded;// CoreWebView2?.ProcessState != CoreWebView2ProcessState.Running;
        }

        private void HookWebViewEvents()
        {
            _webView.CoreWebView2.NavigationStarting += (s, e) =>
            {
                IsLoading = true; // Началась загрузка
                UpdateNavigationState();
            };

            _webView.CoreWebView2.NavigationCompleted += (s, e) =>
            {
                IsLoading = false; // Загрузка завершена
                UpdateNavigationState();
            };

            _webView.CoreWebView2.HistoryChanged += (s, e) => UpdateNavigationState();
        }
    }
}
