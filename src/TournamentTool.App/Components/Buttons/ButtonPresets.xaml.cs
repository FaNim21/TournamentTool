using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace TournamentTool.App.Components.Buttons
{
    public partial class ButtonPresets : UserControl
    {
        private static readonly Type _typeofThis = typeof(ButtonPresets);
        
        public static readonly DependencyProperty ButtonTextProperty = DependencyProperty.Register(nameof(ButtonText), typeof(string), _typeofThis, new PropertyMetadata(""));
        public string ButtonText
        {
            get => (string)GetValue(ButtonTextProperty);
            set => SetValue(ButtonTextProperty, value);
        }
        
        public static readonly DependencyProperty TextFontSizeProperty = DependencyProperty.Register(nameof(TextFontSize), typeof(int), _typeofThis, new PropertyMetadata(12));
        public int TextFontSize
        {
            get => (int)GetValue(TextFontSizeProperty);
            set => SetValue(TextFontSizeProperty, value);
        }
        
        public static readonly DependencyProperty ButtonTextMarginProperty = DependencyProperty.Register(nameof(ButtonTextMargin), typeof(Thickness), _typeofThis, new PropertyMetadata(new Thickness(0, -12, 0, 0)));
        public Thickness ButtonTextMargin
        {
            get => (Thickness)GetValue(ButtonTextMarginProperty);
            set => SetValue(ButtonTextMarginProperty, value);
        }
        
        public static readonly DependencyProperty OnConsoleCommandProperty = DependencyProperty.Register(nameof(OnConsoleCommand), typeof(ICommand), _typeofThis, new PropertyMetadata(null));
        public ICommand OnConsoleCommand
        {
            get => (ICommand)GetValue(OnConsoleCommandProperty);
            set => SetValue(OnConsoleCommandProperty, value);
        }
        
        public static readonly DependencyProperty OnConsoleCommandParameterProperty = DependencyProperty.Register(nameof(OnConsoleCommandParameter), typeof(object), _typeofThis, new PropertyMetadata(null));
        public object OnConsoleCommandParameter
        {
            get => GetValue(OnConsoleCommandParameterProperty);
            set => SetValue(OnConsoleCommandParameterProperty, value);
        }


        public ButtonPresets()
        {
            InitializeComponent();
        }
    }
}
