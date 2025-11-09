using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace NdiCtTelopApp
{
    [XmlType("Setting")]
    public class Setting
    {
        /// <summary>PGM NDI出力名称</summary>
        [XmlElement("SendResoureName")]
        public string SendResoureName { get; set; } = string.Empty;

        /// <summary>制御用IPアドレス</summary>
        [XmlElement("IpAddr")]
        public string IpAddr { get; set; } = string.Empty;

        /// <summary>制御用ポート番号</summary>
        [XmlElement("PortNo")]
        public int PortNo { get; set; } = 0;

        /// <summary>クロマキー用ベースカラー</summary>
        [XmlElement("ChromaKey")]
        public ColorInfo ChromaKey { get; set; } = new ColorInfo();

        /// <summary>素材設定</summary>
        [XmlElement("TelopSetting")]
        public List<TelopSetting> TelopSetting { get; set; } = new List<TelopSetting>();
    }

    [XmlType("TelopSetting")]
    public class TelopSetting
    {
        /// <summary>表示名称</summary>
        [XmlElement("Title")]
        public string Title { get; set; } = String.Empty;

        /// <summary>保存箇所</summary>
        [XmlElement("FolderPath")]
        public string FolderPath { get; set; } = String.Empty;

        /// <summary>Xpt</summary>
        [XmlElement("Xpt")]
        public string Xpt { get; set; } = String.Empty;

        /// <summary>リピートON</summary>
        [XmlElement("RepeatOn")]
        public bool RepeatOn { get; set; } = false;
    }
}
