using System.Windows;
using System.Windows.Controls;
using VoltagePractice2026.Models;

namespace VoltagePractice2026.UserControls
{
    public partial class NetworkAnalyzerControl : UserControl
    {
        public NetworkAnalyzerControl()
        {
            InitializeComponent();
            OnTitleChanged();
        }

        private void OnTitleChanged()
        {
            title_element.Text = Title;
        }

        public string Title
        {
            get;
            set
            {
                field = value;
                OnTitleChanged();
            }
        }

        public NetworkAnalizerState DisplayState
        {
            get => (NetworkAnalizerState)GetValue(DisplayStateProperty);
            set => SetValue(DisplayStateProperty, value);
        }

        public static readonly DependencyProperty DisplayStateProperty = DependencyProperty.Register(
                nameof(DisplayState),
                typeof(NetworkAnalizerState),
                typeof(NetworkAnalyzerControl),
                new PropertyMetadata(null));

        public double TitleFontSize
        {
            get => title_element.FontSize;
            set => title_element.FontSize = value;
        }
    }
}