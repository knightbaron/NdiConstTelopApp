using System;
using System.Collections.Generic;
using System.Windows.Media.Imaging;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace NdiCtTelopApp
{
    /// <summary>
    /// テロップ情報
    /// </summary>
    public class TelopInfo
    {
        /// <summary>
        /// 有効性
        /// </summary>
        public bool Availability { get; set; } = false;

        /// <summary>
        /// 素材データ
        /// </summary>
        public List<Bitmap> Data { get; set; } = new List<Bitmap>();

        /// <summary>
        /// 最終フレーム
        /// </summary>
        public Bitmap LastBmp { get; set; } = null;

        /// <summary>
        /// サムネイル用画像
        /// </summary>
        public BitmapImage Thumnail { get; set; } = null;

        /// <summary>
        /// リピートON
        /// </summary>
        public TelopSetting Setting { get; set; } = null;

        /// <summary>
        /// 素材なし
        /// </summary>
        public TelopInfo() 
        {
            Availability = false;
            Data = new List<Bitmap>();
            LastBmp = null;
            Thumnail = MainWindow.ResourceNoneSampleImage;
            Setting = null;
        }

        /// <summary>
        /// 素材有効
        /// </summary>
        /// <param name="data"></param>
        /// <param name="bmp"></param>
        /// <param name="thumnail"></param>
        /// <param name="repeat"></param>
        public TelopInfo(List<Bitmap> data,Bitmap bmp,BitmapImage thumnail, TelopSetting setting)
        {
            Availability = true;
            Data = data;
            LastBmp = bmp;
            Thumnail = thumnail;
            Setting = setting;
        }
    }


    /// <summary>
    /// 画像色情報
    /// </summary>
    public class ColorInfo
    {
        /// <summary>Alpha</summary>
        [XmlAttribute("A")]
        public int A { get; set; } = 255;

        /// <summary>Red</summary>
        [XmlAttribute("R")]
        public int R { get; set; } = 255;

        /// <summary>Green</summary>
        [XmlAttribute("G")]
        public int G { get; set; } = 255;

        /// <summary>Blue</summary>
        [XmlAttribute("B")]
        public int B { get; set; } = 255;

        public ColorInfo()
        {
            A = -10;
            R = -10;
            G = -10;
            B = -10;
        }

        public ColorInfo(int alpha, int red, int green, int blue)
        {
            A = alpha;
            R = red;
            G = green;
            B = blue;
        }
    }
}
