using Project1.UI.Controls;

namespace ProjectEye.Views
{
    /// <summary>
    /// TipWindow.xaml 的交互逻辑
    /// </summary>
    public partial class TipWindow : Project1UIWindow
    {
        internal Project1UIButton SnoozeButton { get; set; }

        public TipWindow()
        {
            InitializeComponent();
        }
    }
}
