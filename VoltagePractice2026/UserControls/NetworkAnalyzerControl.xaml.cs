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
    }
}