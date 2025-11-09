using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace NdiCtTelopApp
{
    public static class XmlFileTool
    {
        /// <summary>
        /// ＸＭＬデータ読み込み
        /// </summary>
        /// <remarks>
        /// 指定された型でＸＭＬファイルをロードを行います</remarks>
        /// <returns>
        /// 読み込みされたオブジェクト（失敗時はnull）</returns>
        /// <param name="sFileName"> ファイル名称</param>
        /// <param name="Data"> 型判定のためのオブジェクト</param>
        static public object XmlFileRead(string sFileName, object Data)
        {
            Type t = Data.GetType();

            //  XmlSerializerオブジェクトの作成
            XmlSerializer serializer = new XmlSerializer(t);
            //  ファイルを開く
            try
            {
                using (FileStream fs = new FileStream(sFileName, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    //  XMLファイルから読み込み、逆シリアル化する
                    try
                    {
                        Data = serializer.Deserialize(fs);
                    }
                    catch (Exception e)
                    {
                        Debug.WriteLine(e.Message);
                        Data = null;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.WriteLine(e.Message);
                Data = null;
            }
            return Data;
        }

        /// <summary>
        /// ＸＭＬデータ書き込み
        /// </summary>
        /// <remarks>
        /// 指定された型でＸＭＬファイルへ書き込みを行います</remarks>
        /// <returns>
        /// true : 正常終了 false : 異常終了</returns>
        /// <param name="sFileName"> ファイル名称</param>
        /// <param name="Data"> 型判定のためのオブジェクト</param>
        static public bool XmlFileWrite(string sFileName, object Data)
        {
            bool bRet = true;

            Type t = Data.GetType();

            //  XmlSerializerオブジェクトの作成
            XmlSerializer serializer = new XmlSerializer(t);
            //  ファイルを開く
            try
            {
                using (FileStream fs = new FileStream(sFileName, FileMode.Create, FileAccess.Write, FileShare.Write))
                {
                    try
                    {
                        //  シリアル化し、XMLファイルに保存する
                        serializer.Serialize(fs, Data);
                    }
                    catch (Exception e)
                    {
                        Debug.WriteLine(e.Message);
                        bRet = false;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.WriteLine(e.Message);
                bRet = false;
            }

            return bRet;
        }
    }
}
