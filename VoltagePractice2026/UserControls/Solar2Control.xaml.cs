
using System.Windows;
using System.Windows.Controls;
using VoltagePractice2026.Models;

namespace VoltagePractice2026.UserControls
{
    public partial class Solar2Control : UserControl
    {
        public Solar2Control()
        {
            InitializeComponent();
        }

        public NetworkAnalizerState? DisplayState
        {
            get => (NetworkAnalizerState?)GetValue(DisplayStateProperty);
            set => SetValue(DisplayStateProperty, value);
        }

        public static readonly DependencyProperty DisplayStateProperty =
            DependencyProperty.Register(
                nameof(DisplayState),
                typeof(NetworkAnalizerState),
                typeof(Solar2Control),
                new PropertyMetadata(null));
    }
}
