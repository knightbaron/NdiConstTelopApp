using NewTek.NDI;
using System;
using Drawing = System.Drawing;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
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
using System.Runtime.InteropServices;
using System.Drawing;
using System.Net.Sockets;
using System.Net;
using NewTek;
using System.Reflection;
using System.Drawing.Drawing2D;

namespace NdiCtTelopApp
{
    /// <summary>
    /// MainWindow.xaml の相互作用ロジック
    /// </summary>
    public partial class MainWindow : Window
    {
        /// <summary>初期化状態</summary>
        private bool IsAppInitialized = false;

        /// <summary>設定</summary>
        private static Setting mSetting = null;

        /// <summary>終了用Queue</summary>
        private ConcurrentQueue<bool> EndAppQueue = new ConcurrentQueue<bool>();

        #region NDI

        /// <summary>送信スレッド</summary>
        private Thread SenderThread = null;

        #endregion

        #region テロップ

        private ConcurrentQueue<TelopInfo> SendQueue = new ConcurrentQueue<TelopInfo>();
        private ConcurrentQueue<bool> OffQueue = new ConcurrentQueue<bool>();

        List<TelopInfo> TELOP_INFO = new List<TelopInfo>();
        List<TelopUI> GUI_LIST = new List<TelopUI>();

        private Drawing.Color BaseFrameColor = new Drawing.Color();

        #endregion

        #region 制御用UDP
        private Thread UdpThread = null;
        private UdpClient UdpClient = null;
        #endregion

        #region リソース検索・表示

        Thread FindThread = null;
        private bool DisplayFlag = false;

        #endregion

        #region ログ
        private static LogLib mLog = null;
        #endregion

        private string AppSettingPath = "AppSetting.xml";

        private string DeveloperDir = "Developer/";
        private string TelopNoneImageFileName = "NoneImage.png";

        ///<summary>表示なし用画像</summary>
        public static BitmapImage ResourceNoneSampleImage = null;

        public MainWindow()
        {
            InitializeComponent();
        }

        #region 初期化
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            IsAppInitialized = Init();
            if (!IsAppInitialized)
            {
                this.Close();
                return;
            }
        }

        /// <summary>
        /// アプリ初期化
        /// </summary>
        /// <returns></returns>
        private bool Init()
        {
            try
            {
                mSetting = new Setting();

                if (!File.Exists(AppSettingPath))
                {
                    MessageBox.Show("アプリ設定ファイルが存在しません。", "初期化エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }

                mSetting = (Setting)XmlFileTool.XmlFileRead(AppSettingPath, mSetting);
                if (mSetting == null)
                {
                    MessageBox.Show("アプリ設定ファイルの読み込みに失敗しました。", "初期化エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }

                string LogDir = "Log/";
                if (!Directory.Exists(LogDir))
                {
                    Directory.CreateDirectory(LogDir);
                }

                mLog = new LogLib();
                if (!mLog.Init(LogDir, "AppLog"))
                {
                    MessageBox.Show("ログの初期化に失敗しました。", "初期化エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }

                if (mSetting.SendResoureName == String.Empty)
                {
                    LogWrite("Invalid SendResoureName ({0})", mSetting.SendResoureName);
                    MessageBox.Show("NDI名称が不正です。", "初期化エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }

                string NonePath = Environment.CurrentDirectory + "/" + DeveloperDir + TelopNoneImageFileName;
                if (File.Exists(NonePath))
                {
                    BitmapImage source = new BitmapImage();
                    source.BeginInit();
                    source.UriSource = new Uri(NonePath);
                    source.EndInit();
                    ResourceNoneSampleImage = source;
                }
                else
                {
                    Debug.Print("TelopNoneImageFileName Not Exist");
                }

                if (!CheckColorInfo(mSetting.ChromaKey, out BaseFrameColor))
                {
                    LogWrite("ChromeKey Color Error");
                    MessageBox.Show("クロマキー用ベースカラーが不正です。", "初期化エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }

                //UI設定
                GUI_LIST = new List<TelopUI>()
                {
                    TLP1,TLP2, TLP3, TLP4,
                    TLP5,TLP6, TLP7,TLP8
                };


                //テロップ情報読み込み
                if (mSetting.TelopSetting.Count <= 0)
                {
                    LogWrite("TelopSetting ZERO");
                    MessageBox.Show("テロップ素材が設定されていません。", "初期化エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
                
                for (int i = 0; i < mSetting.TelopSetting.Count;i++)
                {
                    if (!ReadTelopSetting(mSetting.TelopSetting[i] , out TelopInfo info))
                    {
                        return false;
                    }
                    TELOP_INFO.Add(info);

                    //最大8
                    if (TELOP_INFO.Count >= 8)
                    {
                        break;
                    }
                }
                LogWrite("TelopNum={0}", TELOP_INFO.Count);

                for (int i = 0; i < GUI_LIST.Count; i++)
                {
                    //テロップあり
                    if (TELOP_INFO.Count > i)
                    {
                        GUI_LIST[i].Init(i, true, TELOP_INFO[i].Setting.Title, TELOP_INFO[i].Thumnail);
                        GUI_LIST[i].TouchEv += TelopTouchEv;
                    }

                    //テロップなし
                    else
                    {
                        TelopInfo info = new TelopInfo();
                        TELOP_INFO.Add(info);
                        GUI_LIST[i].Init(i, false, "なし", TELOP_INFO[i].Thumnail);
                    }
                }

                if ((mSetting.IpAddr != String.Empty) && (mSetting.PortNo > 0) && (mSetting.PortNo <= 65535))
                {
                    try
                    {
                        if (IPAddress.TryParse(mSetting.IpAddr, out IPAddress address))
                        {
                            IPEndPoint EndPoint = new IPEndPoint(address, mSetting.PortNo);
                            UdpClient = new UdpClient(EndPoint);

                            UdpThread = new Thread(new ThreadStart(UdpRecvThreadProc));
                            UdpThread.Start();
                        }
                        else
                        {
                            LogWrite("Invalid IpAddr Setting");
                            MessageBox.Show("IPアドレスが不正です。", "初期化エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                            return false;
                        }
                    }
                    catch (Exception e)
                    {
                        LogWrite("UdpSocket Create Exception\n{0}", e.ToString());
                        MessageBox.Show("Udpの初期化に失敗しました。", "初期化エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                        return false;
                    }
                }
                else
                {
                    LogWrite("UdpSocket Setting Error (IpAddr={0},PortNo={1})", mSetting.IpAddr, mSetting.PortNo);
                    MessageBox.Show("Udpの設定が不正です。", "初期化エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }

                //NDIリソース検索スレッド起動
                FindThread = new Thread(new ThreadStart(FindThreadProc));
                FindThread.Start();

                SenderThread = new Thread(new ThreadStart(SenderThreadProc));
                SenderThread.Start();

                LogWrite("Initialize Success");
                return true;
            }
            catch (Exception e)
            {
                LogWrite("Init Exception\n{0}", e.ToString());
                MessageBox.Show("初期化にて例外が発生しました。");
                return false;
            }
        }

        #endregion

        #region 終了

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (IsAppInitialized)
            {
                MessageBoxResult res = MessageBox.Show("アプリケーションを終了しますか？", "終了確認", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (res != MessageBoxResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }
            }
        }

        private void Window_Closed(object sender, System.EventArgs e)
        {
            End();
        }

        private void End()
        {
            try
            {
                LogWrite("End Accpet");
                EndAppQueue.Enqueue(true);
                Task.Delay(200).Wait();

                try
                {
                    if (SenderThread != null)
                    {
                        SenderThread.Abort();
                    }
                }
                catch { }

                try
                {
                    if (FindThread != null)
                    {
                        FindThread.Abort();
                    }
                }
                catch { }

                try
                {
                    if (UdpThread != null)
                    {
                        UdpThread.Abort();
                    }
                }
                catch { }

                try
                {
                    if (UdpClient != null)
                    {
                        UdpClient.Close();
                        UdpClient.Dispose();
                    }
                }
                catch { }

                try
                {
                    if (mLog != null)
                    {
                        mLog.End();
                    }
                }
                catch { }
            }
            catch (Exception e)
            {
                LogWrite("End Exception\n{0}", e.ToString());
            }
        }

        #endregion

        #region ファイル情報取得

        private bool ReadTelopSetting(TelopSetting setting , out TelopInfo Info)
        {
            Info = null;

            try
            {
                if (!Directory.Exists(setting.FolderPath))
                {
                    LogWrite("ReadTelopSetting Directory Not Exist ({0})", setting.FolderPath);
                    MessageBox.Show("指定されたパスが存在しません。", "素材設定エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }

                string[] files = Directory.GetFiles(setting.FolderPath);

                if (files.Length <= 0)
                {
                    LogWrite("Resource Not Exist ({0})", setting.FolderPath);
                    MessageBox.Show("指定されたパスに素材が存在しません。", "素材設定エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }

                //番号順に昇順並べ替え
                Array.Sort(files);

                List<Bitmap> Data = new List<Bitmap>();
                foreach (string path in files)
                {
                    Bitmap bmp = new Bitmap(path);
                    Data.Add(bmp);
                }

                if (Data.Count <= 0)
                {
                    LogWrite("Bmp Source None");
                    return false;
                }

                string LastFilePath = files[files.Length - 1];

                BitmapImage thumnail = new BitmapImage();
                try
                {
                    thumnail.BeginInit();
                    thumnail.UriSource = new Uri(LastFilePath);
                    thumnail.EndInit();
                }
                catch(Exception e)
                {
                    LogWrite("ReadTelopSetting Thumnail Exception\n{0}", e.ToString());
                    thumnail = ResourceNoneSampleImage;
                }
                Bitmap lastbmp = Data[Data.Count - 1];

                Info = new TelopInfo(Data, lastbmp,thumnail,setting);

                return true;
            }
            catch(Exception e)
            {
                LogWrite("ReadTelopSetting Exception\n{0}", e.ToString());
                return false;
            }
        }

        #endregion

        #region NDI送信
        private void SenderThreadProc()
        {
            try
            {
                LogWrite("SenderThreadProc Activate");

                int SendIndex = 0;

                Drawing.Bitmap Telop = new Drawing.Bitmap(1920, 1080);
                Drawing.Bitmap LastBmp = new Drawing.Bitmap(1920, 1080);
                List<Drawing.Bitmap> SendData = new List<Drawing.Bitmap>();
                bool IsRepeatOn = false;

                String failoverName = String.Format("{0} ({1})", System.Net.Dns.GetHostName(), mSetting.SendResoureName);

                bool IsNeeded = false;

                TelopInfo SendInfo = new TelopInfo();


                // .Net interop doesn't handle UTF-8 strings, so do it manually
                // These must be freed later
                IntPtr sourceNamePtr = UTF.StringToUtf8(mSetting.SendResoureName);

                IntPtr groupsNamePtr = IntPtr.Zero;

                // Create an NDI source description using sourceNamePtr and it's clocked to the video.
                NDIlib.send_create_t createDesc = new NDIlib.send_create_t()
                {
                    p_ndi_name = sourceNamePtr,
                    p_groups = groupsNamePtr,
                    clock_video = true,
                    clock_audio = false
                };

                // We create the NDI finder instance
                IntPtr sendInstancePtr = NDIlib.send_create(ref createDesc);

                // free the strings we allocated
                Marshal.FreeHGlobal(sourceNamePtr);
                Marshal.FreeHGlobal(groupsNamePtr);

                // did it succeed?
                if (sendInstancePtr == IntPtr.Zero)
                {
                    Console.WriteLine("Failed to create send instance");
                    return;
                }

                // define our bitmap properties
                int xres = 1920;
                int yres = 1080;
                int stride = (xres * 32/*BGRA bpp*/ + 7) / 8;
                int bufferSize = yres * stride;

                // allocate some memory for a video buffer
                IntPtr bufferPtr = Marshal.AllocHGlobal((int)bufferSize);

                // We are going to create a 1920x1080 progressive frame at 29.97Hz.
                NDIlib.video_frame_v2_t videoFrame = new NDIlib.video_frame_v2_t()
                {
                    // Resolution
                    xres = xres,
                    yres = yres,
                    // Use BGRA video
                    FourCC = NDIlib.FourCC_type_e.FourCC_type_BGRX,
                    // The frame-eate
                    frame_rate_N = 30000,
                    frame_rate_D = 1001,
                    // The aspect ratio (16:9)
                    picture_aspect_ratio = (16.0f / 9.0f),
                    // This is a progressive frame
                    frame_format_type = NDIlib.frame_format_type_e.frame_format_type_progressive,
                    // Timecode.
                    timecode = NDIlib.send_timecode_synthesize,
                    // The video memory used for this frame
                    p_data = bufferPtr,
                    // The line to line stride of this image
                    line_stride_in_bytes = stride,
                    // no metadata
                    p_metadata = IntPtr.Zero,
                    // only valid on received frames
                    timestamp = 0
                };

                // set up an audio frame
                NDIlib.audio_frame_v2_t audioFrame = new NDIlib.audio_frame_v2_t()
                {
                    // 48kHz in our example
                    sample_rate = 48000,
                    // Lets submit stereo although there is nothing limiting us
                    no_channels = 2,
                    // There can be up to 1602 samples at 29.97fps, we'll change this on the fly
                    no_samples = 1602,
                    // Timecode (synthesized for us !)
                    timecode = NDIlib.send_timecode_synthesize,
                    // The inter channel stride - this will also change on the fly
                    channel_stride_in_bytes = sizeof(float) * 1602,
                    // no metadata
                    p_metadata = IntPtr.Zero,
                    // only valid on received frames
                    timestamp = 0

                };

                // allocate some unmanaged memory for an audio buffer
                // we're allocating more than needed for any number of samples we might need
                audioFrame.p_data = Marshal.AllocHGlobal((int)audioFrame.no_channels * 2000 * sizeof(float));

                // get a compatible bitmap and graphics context
                Bitmap bmp = new Bitmap((int)xres, (int)yres, (int)stride, System.Drawing.Imaging.PixelFormat.Format32bppPArgb, bufferPtr);
                Graphics graphics = Graphics.FromImage(bmp);
                graphics.SmoothingMode = SmoothingMode.AntiAlias;

                while (EndAppQueue.IsEmpty)
                {
                    try
                    {
                        // are we connected to anyone?
                        if (NDIlib.send_get_no_connections(sendInstancePtr,10000) < 1)
                        {
                            if (IsNeeded)
                            {
                                LogWrite("Anyone Need Not Resource");
                                IsNeeded = false;
                            }
                            Task.Delay(100).Wait();
                            continue;
                        }

                        //受信あり
                        if (!IsNeeded)
                        {
                            LogWrite("Someone Need Resource");
                            IsNeeded = true;
                        }

                        //無音音声送信
                        FillAudioBuffer(audioFrame, false);
                        NDIlib.send_send_audio_v2(sendInstancePtr,ref audioFrame);


                        //映像初期化（設定ファイルにて設定した色：クロマキー用ベースカラー）
                        graphics.Clear(BaseFrameColor);

                        //素材再選択
                        if (!SendQueue.IsEmpty)
                        {
                            //送信データをすべてクリアする
                            SendInfo = new TelopInfo();
                            SendIndex = 0;

                            GC.Collect();

                            //PGMの情報取得
                            if (!SendQueue.TryDequeue(out SendInfo))
                            {
                                LogWrite("Fail to Get SendData");
                                continue;
                            }

                            LogWrite("Send Data Update");

                            //テロップ情報更新
                            SendData = new List<Drawing.Bitmap>(SendInfo.Data);
                            LastBmp = SendInfo.LastBmp;
                            IsRepeatOn = SendInfo.Setting.RepeatOn;
                        }

                        //OFF要求
                        if (!OffQueue.IsEmpty)
                        {
                            OffQueue.TryDequeue(out _);

                            //送信データをすべてクリアする
                            SendInfo = new TelopInfo();
                            SendIndex = 0;
                            SendData.Clear();

                            GC.Collect();

                            //初期化フレームを送るため、処理なし
                            LogWrite("Send Data Clear");
                        }

                        //送信実施

                        //送信データを保持している場合が該当
                        if (SendData.Count > 0)
                        {
                            //リスト内に送信データあり
                            if (SendIndex < SendData.Count)
                            {
                                Telop = SendData[SendIndex];
                                SendIndex++;
                            }
                            else
                            {
                                Telop = LastBmp;
                            }

                            //最終フレームに到達したとき
                            if (SendIndex == SendData.Count)
                            {
                                //リピートあり
                                if (IsRepeatOn)
                                {
                                    //インデックスを先頭に戻す
                                    SendIndex = 0;
                                }

                                //リピートなし
                                else
                                {
                                    //送信データなしにして、最終フレームを出すようにインデックス更新
                                    SendIndex++;
                                }
                            }

                            graphics.DrawImage(Telop, 0, 0, 1920, 1080);
                        }

                        //送信
                        NDIlib.send_send_video_v2(sendInstancePtr, ref videoFrame);

                    }
                    catch (Exception e)
                    {
                        if (EndAppQueue.IsEmpty)
                        {
                            LogWrite("SenderThreadProc Send Exception\n{0}", e.ToString());
                        }
                    }

                }

                #region OLD
                //// this will show up as a source named "Example" with all other settings at their defaults
                //using (Sender sendInstance = new Sender(mSetting.SendResoureName, true, false, null, failoverName))
                //{
                //    int fps = 0;
                //    fps = 30000;

                //    using (VideoFrame videoFrame = new VideoFrame(1920, 1080, (16.0f / 9.0f), fps, 1001))
                //    using (AudioFrame audioFrame = new AudioFrame(1700, 48000, 2))
                //    {
                //        using (Drawing.Bitmap bmp = new Drawing.Bitmap(videoFrame.Width, videoFrame.Height, videoFrame.Stride, System.Drawing.Imaging.PixelFormat.Format32bppPArgb, videoFrame.BufferPtr))
                //        using (Drawing.Graphics graphics = Drawing.Graphics.FromImage(bmp))
                //        {
                //            while (EndAppQueue.IsEmpty)
                //            {
                //                try
                //                {
                //                    // are we connected to anyone?
                //                    if (sendInstance.GetConnections(10000) < 1)
                //                    {
                //                        if (IsNeeded)
                //                        {
                //                            LogWrite("Anyone Need Not Resource");
                //                            IsNeeded = false;
                //                        }
                //                        Task.Delay(100).Wait();
                //                        continue;
                //                    }

                //                    //受信あり
                //                    if (!IsNeeded)
                //                    {
                //                        LogWrite("Someone Need Resource");
                //                        IsNeeded = true;
                //                    }

                //                    //無音音声送信
                //                    FillAudioBuffer(audioFrame, false);
                //                    sendInstance.Send(audioFrame);


                //                    //映像初期化（透明）
                //                    graphics.Clear(Drawing.Color.AliceBlue);

                //                    //素材再選択
                //                    if (!SendQueue.IsEmpty)
                //                    {
                //                        //送信データをすべてクリアする
                //                        SendInfo = new TelopInfo();
                //                        SendIndex = 0;

                //                        GC.Collect();

                //                        //PGMの情報取得
                //                        if (!SendQueue.TryDequeue(out SendInfo))
                //                        {
                //                            LogWrite("Fail to Get SendData");
                //                            continue;
                //                        }

                //                        LogWrite("Send Data Update");

                //                        //テロップ情報更新
                //                        SendData = new List<Drawing.Bitmap>(SendInfo.Data);
                //                        LastBmp = SendInfo.LastBmp;
                //                        IsRepeatOn = SendInfo.Setting.RepeatOn;
                //                    }

                //                    //OFF要求
                //                    if (!OffQueue.IsEmpty)
                //                    {
                //                        OffQueue.TryDequeue(out _);

                //                        //送信データをすべてクリアする
                //                        SendInfo = new TelopInfo();
                //                        SendIndex = 0;
                //                        SendData.Clear();

                //                        GC.Collect();

                //                        //初期化フレームを送るため、処理なし
                //                        LogWrite("Send Data Clear");
                //                    }

                //                    //送信実施

                //                    //送信データを保持している場合が該当
                //                    if (SendData.Count > 0)
                //                    {
                //                        //リスト内に送信データあり
                //                        if (SendIndex < SendData.Count)
                //                        {
                //                            Telop = SendData[SendIndex];
                //                            SendIndex++;
                //                        }
                //                        else
                //                        {
                //                            Telop = LastBmp;
                //                        }

                //                        //最終フレームに到達したとき
                //                        if (SendIndex == SendData.Count)
                //                        {
                //                            //リピートあり
                //                            if (IsRepeatOn)
                //                            {
                //                                //インデックスを先頭に戻す
                //                                SendIndex = 0;
                //                            }

                //                            //リピートなし
                //                            else
                //                            {
                //                                //送信データなしにして、最終フレームを出すようにインデックス更新
                //                                SendIndex++;
                //                            }
                //                        }

                //                        graphics.DrawImage(Telop, 0, 0, 1920, 1080);
                //                    }

                //                    //送信
                //                    sendInstance.Send(videoFrame);
                //                }
                //                catch (Exception e)
                //                {
                //                    if (EndAppQueue.IsEmpty)
                //                    {
                //                        LogWrite("SenderThreadProc Send Exception\n{0}", e.ToString());
                //                    }
                //                }

                //            }
                //        }
                //    }
                //}
                #endregion
            }
            catch (Exception e)
            {
                if (EndAppQueue.IsEmpty)
                {
                    LogWrite("SenderThreadProc Exception\n{0}", e.ToString());
                }
            }

            LogWrite("SenderThreadProc DeActivate");
        }

        static void FillAudioBuffer(NDIlib.audio_frame_v2_t audioFrame, bool doTone)
        {
            // should never happen
            if (audioFrame.p_data == IntPtr.Zero)
                return;

            // temp space for floats
            float[] floatBuffer = new float[audioFrame.no_samples];

            // make the tone or silence
            double cycleLength = (double)audioFrame.sample_rate / 1000.0;
            int sampleNumber = 0;
            for (int i = 0; i < audioFrame.no_samples; i++)
            {
                double time = sampleNumber++ / cycleLength;
                floatBuffer[i] = doTone ? (float)(Math.Sin(2.0f * Math.PI * time) * 0.1) : 0.0f;
            }

            // fill each channel with our floats...
            for (int ch = 0; ch < audioFrame.no_channels; ch++)
            {
                // scary pointer math ahead...
                // where does this channel start in the unmanaged buffer?
                IntPtr destStart = new IntPtr(audioFrame.p_data.ToInt64() + (ch * audioFrame.channel_stride_in_bytes));

                // copy the float array into the channel
                Marshal.Copy(floatBuffer, 0, destStart, (int)audioFrame.no_samples);
            }
        }

        #endregion

        #region 素材変更

        /// <summary>
        /// 選択テロップ変更
        /// </summary>
        /// <param name="index"></param>
        private void SelectProcess(int index)
        {
            try
            {
                LogWrite("SelectProcess Accept(Index={0})", index);

                if (index >= TELOP_INFO.Count)
                {
                    LogWrite("SelectProcess Out Of Range(Index={0})", index);
                    return;
                }

                if (!TELOP_INFO[index].Availability)
                {
                    LogWrite("SelectTelop Is Not Availability Resource");
                    return;
                }

                //選択素材変更
                for (int i = 0; i < TELOP_INFO.Count; i++)
                {
                    //選択素材
                    if (i == index)
                    {
                        GUI_LIST[i].Selected();

                        LogWrite("SelectTelop Change to Index={0}", index);
                        SendQueue.Enqueue(TELOP_INFO[i]);
                    }

                    //選択されたもの以外
                    else
                    {
                        GUI_LIST[i].UnSelected();
                    }
                }
            }
            catch (Exception e)
            {
                LogWrite("SelectProcess Exception\n{0}", e.ToString());
            }
        }

        #endregion

        #region OFF

        /// <summary>
        /// OFF
        /// </summary>
        private void OffProcess()
        {
            try
            {
                LogWrite("OffProcess Accept");
                OffQueue.Enqueue(true);

                //選択素材変更
                for (int i = 0; i < TELOP_INFO.Count; i++)
                {
                    //すべて未選択に変更
                    GUI_LIST[i].UnSelected();
                }
            }
            catch (Exception e)
            {
                LogWrite("OffProcess Exception\n{0}", e.ToString());
            }
        }

        #endregion

        #region リソース検索
        /// <summary>
        /// NDIリソース名称検索スレッド
        /// </summary>
        private void FindThreadProc()
        {
            LogWrite("FindThreadProc Activate");

            #region 初期化
            IntPtr groupsPtr = IntPtr.Zero;

            IntPtr extraIpsPtr = IntPtr.Zero;

            // how we want our find to operate
            NDIlib.find_create_t findDesc = new NDIlib.find_create_t()
            {
                // optional IntPtr to a UTF-8 string. See above.
                p_groups = groupsPtr,

                // also the ones on this computer - useful for debugging
                show_local_sources = true,

                // optional IntPtr to a UTF-8 string. See above.
                p_extra_ips = extraIpsPtr

            };

            // create our find instance
            IntPtr _findInstancePtr = NDIlib.find_create_v2(ref findDesc);

            // free our UTF-8 buffer if we created one
            if (groupsPtr != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(groupsPtr);
            }

            if (extraIpsPtr != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(extraIpsPtr);
            }

            // did it succeed?
            System.Diagnostics.Debug.Assert(_findInstancePtr != IntPtr.Zero, "Failed to create NDI find instance.");

            #endregion

            #region NDIリソース検索
            try
            {
                List<Source> ResourceList = new List<Source>();
                bool IsExsit = false;

                // Run for End
                while (EndAppQueue.IsEmpty)
                {
                    //すべてのリソースを検索済み、
                    if (IsAllResourceRecvStarted())
                    {
                        LogWrite("All Resource RecvStarted so Close Find Thread");
                        break;
                    }

                    //NDI未受信

                    // Wait up till 5 seconds to check for new sources to be added or removed
                    if (!NDIlib.find_wait_for_sources(_findInstancePtr, 5000))
                    {
                        //新規NDIリソースなし

                        // No new sources added !
                        //Console.WriteLine("No change to the sources found.");
                    }

                    else
                    {
                        //新規NDIリソースあり

                        // Get the updated list of sources
                        uint numSources = 0;
                        IntPtr p_sources = NDIlib.find_get_current_sources(_findInstancePtr, ref numSources);


                        // if sources == 0, then there was no change, keep your list
                        if (numSources > 0)
                        {
                            // the size of an NDIlib_source_t, for pointer offsets
                            int SourceSizeInBytes = Marshal.SizeOf(typeof(NDIlib.source_t));

                            // convert each unmanaged ptr into a managed NDIlib_source_t
                            for (int i = 0; i < numSources; i++)
                            {
                                // source ptr + (index * size of a source)
                                IntPtr p = IntPtr.Add(p_sources, (i * SourceSizeInBytes));

                                // marshal it to a managed source and assign to our list
                                NDIlib.source_t src = (NDIlib.source_t)Marshal.PtrToStructure(p, typeof(NDIlib.source_t));

                                // .Net doesn't handle marshaling UTF-8 strings properly
                                String name = UTF.Utf8ToString(src.p_ndi_name);

                                //Debug.Print("ResourceName : {0}", name);

                                IsExsit = false;
                                for (int s = 0; s < ResourceList.Count; s++)
                                {
                                    if (ResourceList[s].Name == name)
                                    {
                                        IsExsit = true;
                                        break;
                                    }
                                }

                                //新規NDIリソース
                                if (!IsExsit)
                                {
                                    LogWrite("New Resourse Conform : [{0}]", name);
                                    Source NewSource = new Source(src);
                                    ResourceList.Add(NewSource);
                                }
                            }
                        }
                    }

                    if (ResourceList.Count > 0)
                    {
                        string computerName = System.Net.Dns.GetHostName();

                        foreach (Source src in ResourceList)
                        {
                            if (!DisplayFlag)
                            {
                                try
                                {
                                    string Pgm = String.Format("{0} ({1})", computerName, mSetting.SendResoureName);
                                    if (String.Compare(src.Name, Pgm, true) == 0)
                                    {
                                        String PgmUriString = String.Format("ndi://{0}/{1}", computerName, mSetting.SendResoureName);
                                        Uri PgmSourceUri;
                                        if (Uri.TryCreate(PgmUriString, UriKind.Absolute, out PgmSourceUri))
                                        {
                                            Dispatcher.BeginInvoke(new Action(() =>
                                            {
                                                NdiMediaElement.Source = PgmSourceUri;
                                            }));
                                            LogWrite("Display NDI Start");
                                            DisplayFlag = true;
                                        }
                                        else
                                        {
                                            LogWrite("Fail to Create NDIUri");
                                            DisplayFlag = false;
                                        }
                                    }
                                }
                                catch (Exception e)
                                {
                                    LogWrite("NdiMediaElement Set Exception\n{0}", e.ToString());
                                    DisplayFlag = false;
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception e)
            {
                if (EndAppQueue.IsEmpty)
                {
                    LogWrite("FindThreadProc Exception\n{0}", e.ToString());
                }
            }
            finally
            {
                #region 終了処理
                try
                {
                    // Destroy the NDI find instance
                    NDIlib.find_destroy(_findInstancePtr);

                    LogWrite("NDI Finder Destroy Success");
                }
                catch (Exception e)
                {
                    LogWrite("NDI Finder Destroy Exception\n{0}", e.ToString());
                }
                #endregion
            }
            #endregion

            LogWrite("FindThreadProc End");
        }

        private bool IsAllResourceRecvStarted()
        {
            if (DisplayFlag == true) { return true; }
            else return false;
        }

        #endregion


        #region タッチイベント

        private void TelopTouchEv(object sender, ThumnailTouchEvArg e)
        {
            try
            {
                int index = e.Index;
                LogWrite("TelopTouchEv Called(Index={0})", index);
                SelectProcess(index);
            }
            catch(Exception ex)
            {
                LogWrite("TelopTouchEv Exception\n{0}", ex.ToString());
            }
        }

        private void OffButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                LogWrite("OffButton_Click");
                OffProcess();
            }
            catch (Exception ex)
            {
                LogWrite("OffButton_Click Exception\n{0}", ex.ToString());
            }
        }

        #endregion


        #region UDP受信

        private void UdpRecvThreadProc()
        {
            try
            {
                LogWrite("UdpRecvThreadProc Activate");

                while (EndAppQueue.IsEmpty)
                {
                    try
                    {
                        //データを受信する
                        System.Net.IPEndPoint remoteEP = null;
                        byte[] rcvBytes = UdpClient.Receive(ref remoteEP);

                        //データを文字列に変換する
                        string rcvMsg = System.Text.Encoding.UTF8.GetString(rcvBytes);

                        LogWrite("RECV : {0}\n(IpAddr={1},PortNo={2})"
                            , rcvMsg, remoteEP.Address, remoteEP.Port);

                        RecvAnalyze(rcvMsg);
                    }
                    catch (Exception e)
                    {
                        if (EndAppQueue.IsEmpty)
                        {
                            LogWrite("UdpRecv Exception\n{0}", e.ToString());
                        }
                    }
                }
            }
            catch (Exception e)
            {
                if (EndAppQueue.IsEmpty)
                {
                    LogWrite("UdpRecvThreadProc Exception\n{0}", e.ToString());
                }
            }

            LogWrite("UdpRecvThreadProc DeActivate");
        }

        private void RecvAnalyze(string recv)
        {
            try
            {
                if (recv.Length != 26)
                {
                    LogWrite("Cmd Size Error (CmdLength : {0})", recv.Length);
                    return;
                }

                string type = recv.Substring(16, 4);
                string xpt = recv.Substring(22, 4);

                switch (type)
                {
                    case "TLCP":
                        LogWrite("TLCP Recv (Xpt={0})", xpt);
                        int index = -10;
                        for(int i = 0;i < TELOP_INFO.Count;i++)
                        {
                            if (TELOP_INFO[i].Setting.Xpt == xpt)
                            {
                                index = i; break;
                            }
                        }

                        if (index < 0)
                        {
                            LogWrite("CmdXpt Not Exist");
                            return;
                        }

                        LogWrite("TLCP Recv Index={0}", index);
                        SelectProcess(index);

                        return;

                    case "TLOF":
                        OffProcess();
                        return;
                }
            }
            catch (Exception e)
            {
                LogWrite("RecvAnalyze Exception\n{0}", e.ToString());
            }
        }

        #endregion


        #region バリューチェック

        private bool CheckColorInfo(ColorInfo info, out Drawing.Color color)
        {
            color = new Drawing.Color();
            try
            {
                if (info == null) { return false; }

                if ((CheckColorValue(info.A))
                    && (CheckColorValue(info.R))
                    && (CheckColorValue(info.G))
                    && (CheckColorValue(info.B)))
                {

                    color = Drawing.Color.FromArgb(info.A, info.R, info.G, info.B);
                    return true;
                }
                else
                {
                    return false;
                }
            }
            catch (Exception e)
            {
                LogWrite("CheckColorInfo Exception\n{0}", e.ToString());
                return false;
            }
        }

        private bool CheckColorValue(int value)
        {
            if ((value >= 0) || (value <= 255))
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        #endregion

        #region ログ

        /// <summary>
        /// ログ書き込み
        /// </summary>
        /// <param name="fmt"></param>
        /// <param name="args"></param>
        public static void LogWrite(string fmt, params object[] args)
        {
            try
            {
                if (fmt == null) { return; }

                if (mLog == null)
                {
                    Debug.Print(fmt, args);
                    return;
                }

                mLog.LogWrite(fmt, args);
            }
            catch (Exception e)
            {
                Debug.Print("LogWrite Exception\n{0}", e.ToString());
            }
        }

        /// <summary>
        /// ログ書き込み
        /// </summary>
        /// <param name="fmt"></param>
        public static void LogWrite(string fmt)
        {
            try
            {
                if (fmt == null) { return; }

                if (mLog == null)
                {
                    Debug.Print(fmt);
                    return;
                }

                mLog.LogWrite(fmt);
            }
            catch (Exception e)
            {
                Debug.Print("LogWrite Exception\n{0}", e.ToString());
            }
        }
        #endregion
    }
}
