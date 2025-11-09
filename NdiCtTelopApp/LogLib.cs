using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace NdiCtTelopApp
{
    public class LogLib
    {

        private bool IsInitialized = false;
        private ConcurrentQueue<bool> EndAppQueue = new ConcurrentQueue<bool>();

        private string LogDir = String.Empty;
        private string LogName = String.Empty;

        private Thread WriterThread = null;
        private ConcurrentQueue<LogInfo> WriteQueue = new ConcurrentQueue<LogInfo>();

        public bool Init(string Dir, string Name)
        {
            try
            {
                LogDir = Dir;
                LogName = Name;
                if (!Directory.Exists(LogDir))
                {
                    return false;
                }
                FileWrite("APP START\n");

                if (WriterThread == null)
                {
                    WriterThread = new Thread(new ThreadStart(WriteThreadProc));
                    WriterThread.Start();
                }

                FileWrite("Initialize Success");
                IsInitialized = true;
            }
            catch (Exception e)
            {
                Debug.Print("Init Exception\n{0}", e.ToString());
            }

            return IsInitialized;
        }

        public void End()
        {
            try
            {
                FileWrite("End Accept");
                IsInitialized = false;
                EndAppQueue.Enqueue(true);
                Task.Delay(200).Wait();

                try
                {
                    if (WriterThread != null)
                    {
                        WriterThread.Abort();
                    }
                }
                catch { }

                FileWrite("APP END\n\n");
            }
            catch (Exception e)
            {
                FileWrite("End Exception\n{0}", e.ToString());
            }
        }

        private void WriteThreadProc()
        {
            LogInfo info = null;
            try
            {
                FileWrite("WriteThread Activate");

                while (EndAppQueue.IsEmpty)
                {
                    if (WriteQueue.IsEmpty)
                    {
                        Task.Delay(50).Wait();
                        continue;
                    }

                    if (!WriteQueue.TryDequeue(out info))
                    {
                        continue;
                    }

                    if ((info == null) || (info.Path == null) || (info.Content == null))
                    {
                        continue;
                    }

                    FileWrite(info);
                }
            }
            catch (Exception e)
            {
                if (EndAppQueue.IsEmpty)
                {
                    FileWrite("WriteThread Exception\n{0}", e.ToString());
                }
            }

            FileWrite("WriteThread DeActivate");
        }

        /// <summary>
        /// ファイル書き込み
        /// </summary>
        /// <param name="info"></param>
        private void FileWrite(LogInfo info)
        {
            try
            {
                File.AppendAllText(info.Path, info.Content);
                Debug.Print(info.Content);
            }
            catch (Exception e)
            {
                Debug.Print("FileWrite Exception\n{0}", e.ToString());
            }
        }

        /// <summary>
        /// ファイル書き込み
        /// </summary>
        /// <param name="fmt"></param>
        private void FileWrite(string fmt)
        {
            try
            {
                if (fmt == null) { return; }

                string log = string.Format("{0:yyyy/MM/dd HH:mm:ss.fff},{1}\r\n", DateTime.Now, fmt);
                File.AppendAllText(GetLogPath(), log);
                Debug.Print(log);
            }
            catch (Exception e)
            {
                Debug.Print("FileWrite Exception\n{0}", e.ToString());
            }
        }

        /// <summary>
        /// ログ書き込み
        /// </summary>
        /// <param name="fmt"></param>
        /// <param name="args"></param>
        public void FileWrite(string fmt, params object[] args)
        {
            try
            {
                if (fmt == null) { return; }

                string log = string.Format("{0:yyyy/MM/dd HH:mm:ss.fff},{1}\r\n", DateTime.Now, String.Format(fmt, args));
                File.AppendAllText(GetLogPath(), log);
                Debug.Print(log);
            }
            catch (Exception e)
            {
                Debug.Print("LogWrite Exception\n{0}", e.ToString());
            }
        }

        /// <summary>
        /// ログファイル名称作成
        /// （1時間ごとに更新）
        /// </summary>
        /// <returns></returns>
        private string GetLogPath()
        {
            DateTime date = DateTime.Now;
            string path = "";

            path = String.Format("{0}{1}_{2}{3}{4}{5}.txt",
                LogDir,
                LogName,
                date.Year.ToString("0000"), date.Month.ToString("00"), date.Day.ToString("00"), date.Hour.ToString("00"));
            return path;
        }

        #region 公開関数
        /// <summary>
        /// ログ書き込み
        /// </summary>
        /// <param name="fmt"></param>
        /// <param name="args"></param>
        public void LogWrite(string fmt, params object[] args)
        {
            try
            {
                if (fmt == null) { return; }

                if (!IsInitialized) { return; }

                string log = string.Format("{0:yyyy/MM/dd HH:mm:ss.fff},{1}\r\n", DateTime.Now, String.Format(fmt, args));
                WriteQueue.Enqueue(new LogInfo(GetLogPath(), log));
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
        public void LogWrite(string fmt)
        {
            try
            {
                if (fmt == null) { return; }

                if (!IsInitialized) { return; }

                string log = string.Format("{0:yyyy/MM/dd HH:mm:ss.fff},{1}\r\n", DateTime.Now, fmt);
                WriteQueue.Enqueue(new LogInfo(GetLogPath(), log));
            }
            catch (Exception e)
            {
                Debug.Print("LogWrite Exception\n{0}", e.ToString());
            }
        }
        #endregion

        internal class LogInfo
        {
            public string Path { get; set; } = String.Empty;
            public string Content { get; set; } = String.Empty;

            public LogInfo(string path, string content)
            {
                Path = path;
                Content = content;
            }
        }

    }
}
