using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace NdiCtTelopApp
{
    /// <summary>
    /// TelopUI.xaml の相互作用ロジック
    /// </summary>
    public partial class TelopUI : UserControl
    {
        public TelopUI()
        {
            InitializeComponent();
        }

        private int Index = 0;

        /// <summary>
        /// 有効なリソース
        /// </summary>
        public bool IsEnableThumnail = true;
        public event EventHandler<ThumnailTouchEvArg> TouchEv;

        private Brush DEFAULT_COLOR = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));
        private Brush SELECT_COLOR = new SolidColorBrush(Color.FromArgb(255, 255, 0, 0));

        public void Init(int index , bool IsEnable, string title, BitmapImage thumnail)
        {
            try
            {
                Index = index;
                IsEnableThumnail = IsEnable;

                this.Title.Content = title;
                this.ThumnailImage.Source = thumnail;
                this.SelectBorder.BorderBrush = DEFAULT_COLOR;

                this.Width = 260;
                this.Height = 186;
            }
            catch (Exception e)
            {
                Debug.Print("TelopUI Set Exception\n{0}", e.ToString());
            }
        }

        private void MouseLeftButtonUp_Event(object sender, MouseButtonEventArgs e)
        {
            Debug.Print("Index : {0}",Index);
            if (!IsEnableThumnail) return;

            ThumnailTouchEvArg args = new ThumnailTouchEvArg(Index);
            TouchEv?.Invoke(this, args);
        }

        public void Selected()
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                SelectBorder.BorderBrush = SELECT_COLOR;
            }));
        }

        public void UnSelected()
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                SelectBorder.BorderBrush = DEFAULT_COLOR;
            }));
        }
    }
}
