using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq.Expressions;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using SevenZipExtractor;

namespace IndaLauncherUpdater
{
    public partial class IndaUpdater : Form
    {
        public IndaUpdater()
        {
            InitializeComponent();
            Environment.CurrentDirectory = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
            try { Process.Start("taskkill /f /im inda.exe"); }
            catch { }
            new Thread(() => { Main(); }).Start() ;
        }

        string MD5List = "";
        string DescriptionText = "";
        const string Git_GetVersion = @"https://github.com/maksgranko/Inda2Client/raw/additional/launcherversion";
        const string Git_GetLinks = @"https://raw.githubusercontent.com/maksgranko/Inda2Client/additional/links";
        const string Git_GetMD5 = @"https://github.com/maksgranko/Inda2Client/raw/additional/MD5";
        string RequestInfo(string sendingdata, string HTTPRequest, ushort timeoutms = 30000, bool POST = false, bool isJSON = false)
        {
            string getResponse = "null";
            ushort attempt = 0;

            while (attempt < 10)
            {
                try
                {
                    attempt++;
                    if (string.IsNullOrEmpty(HTTPRequest))
                    {
                        Console.WriteLine("Bad Request.");
                        break;
                    }

                    WebRequest request = WebRequest.Create(HTTPRequest);
                    request.Timeout = timeoutms;

                    if (POST == true)
                    {
                        request.Method = "POST";
                        byte[] data = Encoding.GetEncoding(1251).GetBytes(sendingdata);
                        request.ContentLength = data.Length;

                        if (isJSON)
                        {
                            request.ContentType = "application/json";
                        }
                        else
                        {
                            request.ContentType = "text/html";
                        }

                        using (Stream postStream = request.GetRequestStream())
                        {
                            postStream.Write(data, 0, data.Length);
                        }
                    }
                    else
                    {
                        request.Method = "GET";
                    }

                    using (WebResponse response = request.GetResponse())
                    {
                        using (Stream responseStream = response.GetResponseStream())
                        {
                            using (StreamReader reader = new StreamReader(responseStream))
                            {
                                getResponse = reader.ReadToEnd();
                            }
                        }
                    }

                    break;
                }
                catch (Exception e)
                {
                    Console.WriteLine(e.Message);
                    Thread.Sleep(500);
                }
            }

            return getResponse;
        }
        string[] Links;

        static string GetMD5(string filepath)
        {
            string result = "";
            try
            {
                using (var md5 = MD5.Create())
                {
                    using (var stream = File.OpenRead(filepath))
                    {
                        byte[] MD5 = md5.ComputeHash(stream);
                        result = BitConverter.ToString(MD5);
                        result = result.Replace("-", "").ToLower();
                    }
                }
            }
            catch(Exception e) { Console.WriteLine("Error when getting MD5. Details: " + e.Message); result = "null"; }
            return result;
        }
        public bool IsSoftwareInstalled(string name)
        {
            bool result = false;

            CheckRegistry(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall");
            if (!result) CheckRegistry(@"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall");

            void CheckRegistry(string path)
            {
                using (var key = Registry.LocalMachine.OpenSubKey(path))
                {
                    if (key == null) return;
                    foreach (var subkey_name in key.GetSubKeyNames())
                    {
                        using (var subkey = key.OpenSubKey(subkey_name))
                        {
                            try
                            {
                                if ((bool)(subkey.GetValue("DisplayName")?.ToString().ToLower().Contains(name.ToLower())))
                                {

                                    if (!string.IsNullOrEmpty(subkey.GetValue("EstimatedSize")?.ToString()))
                                    {
                                        Console.WriteLine(name);
                                        Console.WriteLine(subkey.GetValue("EstimatedSize")?.ToString());
                                        Console.WriteLine(subkey.GetValue("DisplayName")?.ToString());
                                        Console.WriteLine(subkey_name);
                                        Console.WriteLine(subkey);
                                        result = true;
                                    }
                                    break;
                                }
                            }
                            catch { }
                        }
                    }
                }
            }
            return result;
        }

        private void ExtractFileFrom7z(string ExtractFile, string ExtractToPath)
        {
            try
            {
                using (ArchiveFile arfile = new ArchiveFile(ExtractFile)) arfile.Extract(ExtractToPath);
            }
            catch (Exception e) { Console.WriteLine(e.Message); }
        }
        private void DownloadFile(string Link, string PathToDownload)
        {
            for (int i = 0; i < 5; i++)
                using (var client = new WebClient())
                {
                    try
                    {
                       if(!Directory.Exists("Temp")) Directory.CreateDirectory("Temp");
                        Console.WriteLine(i + 1 + " attempt to download " + PathToDownload);
                        client.DownloadProgressChanged += Client_DownloadProgressChanged;
                        client.DownloadFileCompleted += Client_DownloadFileCompleted;
                        client.DownloadFileAsync(new Uri(Link), PathToDownload);
                        while (client.IsBusy) { }
                        client.DownloadProgressChanged -= Client_DownloadProgressChanged;
                        client.DownloadFileCompleted -= Client_DownloadFileCompleted;
                        Console.WriteLine("Downloaded " + PathToDownload);
                        break;
                    }
                    catch (Exception e)
                    {
                        Console.WriteLine("Error when trying to download " + PathToDownload);
                        Console.WriteLine(e.Message);
                        Thread.Sleep(3000);
                    }
                }
        }
        private void Client_DownloadFileCompleted(object sender, AsyncCompletedEventArgs e)
        {
            Action A = new Action(() =>
            {
                DownloadValue.Text = $"";
            progressBar.Value = 0;
            });
            if (Description.InvokeRequired) BeginInvoke(A);
            else A();

        }
        private void Client_DownloadProgressChanged(object sender, DownloadProgressChangedEventArgs e)
        {

            Action A = new Action(() =>
            {
            DownloadValue.Text = $"Загружено {e.BytesReceived / 1048576} МБ из {e.TotalBytesToReceive / 1048576} МБ.";
            progressBar.Value = e.ProgressPercentage;
            });
            if (Description.InvokeRequired) BeginInvoke(A);
            else A();
        }

        private void SettingUpMicrosoftRuntime()
        {
            Action A = new Action(() =>
            {
                Description.Text = DescriptionText;
            });
            Process Runtime = new Process();
            Runtime.StartInfo.CreateNoWindow = true;
            Runtime.StartInfo.Arguments = "/install /quiet";
            Runtime.StartInfo.FileName = Environment.CurrentDirectory+ "\\Cache\\Redists" + "\\Runtime.exe";
            try
            {
                if (Environment.Is64BitOperatingSystem)
                {
                    if (!MD5List.Contains(GetMD5("Cache\\Redists\\Runtime.exe")))
                    {
                        DescriptionText = "Загрузка зависимостей(x64).";
                        if (Description.InvokeRequired) BeginInvoke(A);
                        else A();
                        DownloadFile(Links[3], "Temp\\Redists.zip");
                    }
                    DescriptionText = "Распаковка зависимостей(x64).";
                    if (Description.InvokeRequired) BeginInvoke(A);
                    else A();
                    ExtractFileFrom7z("Temp\\Redists.zip", "Cache\\Redists");
                    DescriptionText = "Установка зависимостей(x64).";
                    if (Description.InvokeRequired) BeginInvoke(A);
                    else A();
                }
                else
                {
                    if (!MD5List.Contains(GetMD5("Cache\\Redists\\Runtime.exe")))
                    {
                        DescriptionText = "Загрузка зависимостей(x32).";
                        if (Description.InvokeRequired) BeginInvoke(A);
                        else A();
                        DownloadFile(Links[4], "Temp\\Redists.zip");
                    }
                    DescriptionText = "Распаковка зависимостей(x32).";
                    if (Description.InvokeRequired) BeginInvoke(A);
                    else A();
                    ExtractFileFrom7z("Temp/Redists.zip", "Cache/Redists");
                    DescriptionText = "Установка зависимостей(x32).";
                    if (Description.InvokeRequired) BeginInvoke(A);
                    else A();
                }
                Runtime.Start();
                Runtime.WaitForExit();
            }
            catch { }
        }

        public void Main()
        {
            while (Links == null || Links[0].Length < 10)
            {
                Console.WriteLine("Getting links for download...");
                Links = RequestInfo("", Git_GetLinks, 15000, false, false).Split('|');
            }

            Action A = new Action(() =>
            {
                Description.Text = DescriptionText;
            });

            Console.WriteLine("Getting version...");
            string UpdateVersion = RequestInfo("", Git_GetVersion, 15000, false, false).Trim();
            Console.WriteLine("Getting MD5...");
            MD5List = RequestInfo("", Git_GetMD5, 15000, false, false).Trim();

            if (Convert.ToDouble(Environment.OSVersion.ToString().Split()[3].Substring(0,3).Replace('.',',')) <= 6.1f)
            {
                MessageBox.Show("Установка и запуск данной программы на Windows 7 и ниже недоступна.", "Ошибка установки", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Environment.Exit(0);
            }

            if (!IsSoftwareInstalled("Microsoft .NET Runtime - 7")) { SettingUpMicrosoftRuntime();};
            Thread.Sleep(3000);

            if (!File.Exists("Inda.exe")) Properties.Settings.Default.Version = "null";
            if (Properties.Settings.Default.Version != UpdateVersion)
            {
                DescriptionText = "Обновление лаунчера Inda.";
                if (Description.InvokeRequired) BeginInvoke(A);
                else A();
                DownloadFile(Links[5], "Temp\\inda") ;
                if (!Directory.Exists("Temp")) Directory.CreateDirectory("Temp");
                using (ArchiveFile archiveFile = new ArchiveFile("Temp\\inda"))
                {
                    Console.WriteLine("Роспакоооука нахуй.");
                    archiveFile.Extract("Temp\\Launcher");
                    foreach (string dira in Directory.GetDirectories("Temp\\Launcher\\Inda2Client-Launcher"))
                    {
                        try
                        {
                            Directory.Delete(dira.Split('\\')[dira.Split('\\').Length - 1], true);
                        }
                        catch { }
                        try
                        {
                            Directory.Move(dira, Environment.CurrentDirectory + "\\" + dira.Split('\\')[dira.Split('\\').Length - 1]);
                        }
                        catch { }
                    }
                    foreach (string dira in Directory.GetFiles("Temp\\Launcher\\Inda2Client-Launcher"))
                    {
                        try
                        {
                            File.Delete(dira.Split('\\')[dira.Split('\\').Length - 1]);
                        }
                        catch { }
                        try
                        {
                            File.Move(dira, Environment.CurrentDirectory + "\\" + dira.Split('\\')[dira.Split('\\').Length - 1]);
                        }
                        catch { }
                    }
                }

                Properties.Settings.Default.Version = UpdateVersion;
                Properties.Settings.Default.Save();
            }

            DescriptionText = "Запуск лаунчера Inda.";
            if (Description.InvokeRequired) BeginInvoke(A);
            else A();
            Process Inda = new Process();
            Inda.StartInfo.FileName = "Inda.exe";
            Inda.StartInfo.WindowStyle = ProcessWindowStyle.Normal;
            try
            {
                Inda.Start();
                Environment.Exit(0);
            }
            catch (Exception e){
                MessageBox.Show("Произошла ошибка во время запуска лаунчера: \n\n"+e.Message,"Ошибка запуска лаунчера",MessageBoxButtons.OK,MessageBoxIcon.Error);
                Environment.Exit(111);
            }

        }

        private void Cancel_Click(object sender, EventArgs e)
        {
            Environment.Exit(112);
        }
    }
}
