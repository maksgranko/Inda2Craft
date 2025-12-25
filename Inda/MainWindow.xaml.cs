using SevenZipExtractor;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>

namespace Inda
{

    public partial class MainWindow : Window
    {
        [DllImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
         static extern bool GetPhysicallyInstalledSystemMemory(out long TotalMemoryInKilobytes);

        public MainWindow()
        {
            GetPhysicallyInstalledSystemMemory(out SystemMemory);
            onStartSettings();
            InitializeComponent();
            SystemMemory /= 1024;
            ConfigInitialize();
            ExitButton.Opacity = 0f;
            SettingsButton.Opacity = 0f;
            HideWindowButton.Opacity = 0f;
            ProgressBarSlider.Value = 0f;
            Main(); CheckingButtonState();
            //ImageSource image = new BitmapImage(new Uri(@"", UriKind.Relative));
            //ImageBehavior.SetAnimatedSource(amogus, image);
        }

        enum ButtonStates
        {
            Update,
            Start,
            Setup,
            StopUpdate,
            UnavailableButton
        }
        enum DownloadStates
        {
            Java,
            Minecraft,
            Mods,
            None
        }

        //Downloader vars

          const string MinecraftCachePath = "Cache\\MinecraftBase.zip";
          const string ModsCachePath = "Cache\\Mods\\mods.zip";
          string MD5List = "";
          string UpdateVersion = "";
          const string Git_GetLinks = @"https://raw.githubusercontent.com/maksgranko/Inda2Client/additional/links";
          const string Git_GetVersion = @"https://github.com/maksgranko/Inda2Client/raw/additional/version";
          const string Git_GetMD5 = @"https://github.com/maksgranko/Inda2Client/raw/additional/MD5";
          static readonly string MinecraftPath = "MinecraftGame\\game\\";
          string[] Links = { "" };
          long SystemMemory;

          (ushort, ushort) resolution = (854, 480);
          string Username = "null";
          string UUID = "null";
          uint MinMemory;
          uint MaxMemory;
          readonly string assetsDir = $"{Environment.CurrentDirectory}\\{MinecraftPath}assets";
          readonly string gameDir = $"{Environment.CurrentDirectory}\\MinecraftGame\\game";
          string Argsm = "";
          string Error = "";

          bool isNeedUpdate = false;
          string ProgressBarText = "";
          bool Ready = false;

        //Launcher vars

        float AnimationSpeed = 0.12f;
          ButtonStates button = ButtonStates.UnavailableButton;
          DownloadStates downloading = DownloadStates.None;

        //Launcher Methods
        private void Main()
        {
            new Thread(() =>
            {
                ushort time = 0;
                while (true)
                {
                    if (time % 5 == 0)
                    {
                        try
                        {
                            if (Application.Current == null) { break; }
                            Application.Current.Dispatcher.Invoke((() =>
                            {
                                ChangeBackground();
                            }));
                        }
                        catch { break; }
                    }

                    if (time % 300 == 0)
                    {
                        while (Links[0].Length < 10)
                        {
                            Console.WriteLine("Getting links for download...");
                            Links = RequestInfo("", Git_GetLinks, 15000, false, false).Split('|');
                        }
                        Console.WriteLine("Getting version...");
                        UpdateVersion = RequestInfo("", Git_GetVersion, 15000, false, false).Trim();
                        Console.WriteLine("Getting MD5 DB...");
                        MD5List = RequestInfo("", Git_GetMD5, 15000, false, false).Trim();
                        if (UpdateVersion != Properties.Settings.Default.Version)
                        {
                            isNeedUpdate = true;
                            Console.WriteLine($"Version is outdated. This version: {Properties.Settings.Default.Version} | Last version: {UpdateVersion}");
                        }
                        else
                        {
                            button = ButtonStates.Start;
                        }
                    }
                    if(time >= 3600)
                    {
                        time = 0;
                    }
                    time++;
                    Thread.Sleep(1000);
                }
            }).Start();

            if (Properties.Settings.Default.firstrun)
            {
                button = ButtonStates.Setup;
            }
            else if (isNeedUpdate)
            {
                button = ButtonStates.Update;
            }
        }

        private void ChangeProgressBarText()
        {
            if (downloading == DownloadStates.Java)
            {
                ProgressBarText = "Загружаем Java. 1/3";
                ProgressBarSlider.Value = 0;
                ProgressBarSlider.UpdateLayout();
            }
            else if (downloading == DownloadStates.Minecraft)
            {
                ProgressBarText = "Загружаем Minecraft. 2/3";
                ProgressBarSlider.Value = 33;
                ProgressBarSlider.UpdateLayout();
            }
            else if (downloading == DownloadStates.Mods)
            {
                ProgressBarText = "Загружаем последнее обновление. 3/3";
                ProgressBarSlider.Value = 66;
                ProgressBarSlider.UpdateLayout();

            }
            else if (downloading == DownloadStates.None)
            {
                ProgressBarText = "";
                ProgressBarSlider.Value = 100;
                ProgressBarSlider.UpdateLayout();
            }


        }
        private void ConfigInitialize()
        {
            Argsm = Properties.Settings.Default.Arguments;
            AnimationSpeed = Properties.Settings.Default.AnimationSpeed;

            if (string.IsNullOrEmpty(Properties.Settings.Default.RamMax.ToString()) || Properties.Settings.Default.RamMax.ToString() == "0")
            {
                MaxMemory = (uint)(SystemMemory * 0.3);
                MinMemory = (uint)(MaxMemory * 0.3);
                Properties.Settings.Default.RamMax = MaxMemory;
                Properties.Settings.Default.RamMin = MinMemory;
            }

            if (string.IsNullOrEmpty(Properties.Settings.Default.UUID))
            {
                Properties.Settings.Default.UUID = Guid.NewGuid().ToString().Replace("-", "");
                UUID = Properties.Settings.Default.UUID;
            }
            else
            {
                UUID = Properties.Settings.Default.UUID;
            }

            if (string.IsNullOrEmpty(Properties.Settings.Default.Username))
            {
                LauncherSettingsGrid.Visibility = Visibility.Hidden;
                SettingsGrid.Visibility = Visibility.Hidden;
                MainGrid.Visibility = Visibility.Hidden;
                FirstrunPanel.Visibility = Visibility.Visible;
            }
            else
            {
                LauncherSettingsGrid.Visibility = Visibility.Hidden;
                SettingsGrid.Visibility = Visibility.Hidden;
                MainGrid.Visibility = Visibility.Visible;
                FirstrunPanel.Visibility = Visibility.Hidden;
            }

            if (!File.Exists($"{Environment.CurrentDirectory}\\MinecraftGame\\jre\\jre-legacy\\windows-x64\\jre-legacy\\bin\\java.exe"))
            {
                Properties.Settings.Default.IsJavaSetupped = false;
                button = ButtonStates.Setup;
            }
            else
            {
                Properties.Settings.Default.IsJavaSetupped = true;
            }
            if (!File.Exists($"{Environment.CurrentDirectory}\\MinecraftGame\\game\\versions\\Forge 1.12.2\\Forge 1.12.2.jar"))
            {
                Properties.Settings.Default.IsGameSetupped = false;
                button = ButtonStates.Setup;
            }
            else
            {
                Properties.Settings.Default.IsGameSetupped = true;
            }
            Properties.Settings.Default.Save();
        }

        private void CheckingButtonState()
        {
            if (button == ButtonStates.Start)
            {
                OpenFolderWithGame.IsEnabled = true;
                FullResetupGame.IsEnabled = true;
                ResetupUpdate.IsEnabled = true;
                ClearCache.IsEnabled = true;
                PlayButton.Source = new BitmapImage(new Uri(@"GUI Images\Play_0.png", UriKind.Relative));
                PlayButton.UpdateLayout();
            }
            else if (button == ButtonStates.Update)
            {
                OpenFolderWithGame.IsEnabled = true;
                FullResetupGame.IsEnabled = true;
                ResetupUpdate.IsEnabled = true;
                ClearCache.IsEnabled = true;
                PlayButton.Source = new BitmapImage(new Uri(@"GUI Images\Update_0.png", UriKind.Relative));
                PlayButton.UpdateLayout();
            }
            else if (button == ButtonStates.Setup)
            {
                OpenFolderWithGame.IsEnabled = false;
                FullResetupGame.IsEnabled = false;
                ResetupUpdate.IsEnabled = false;
                ClearCache.IsEnabled = false;
                PlayButton.Source = new BitmapImage(new Uri(@"GUI Images\Setup_0.png", UriKind.Relative));
                PlayButton.UpdateLayout();
            }
            else if (button == ButtonStates.UnavailableButton)
            {
                OpenFolderWithGame.IsEnabled = false;
                FullResetupGame.IsEnabled = false;
                ResetupUpdate.IsEnabled = false;
                ClearCache.IsEnabled = false;
                PlayButton.Source = new BitmapImage();
                PlayButton.UpdateLayout();
            }
        }


        private void Panel_MouseDown(object sender, MouseButtonEventArgs e)
        {

            DoubleAnimation OpacityWindowAnimation = new()
            {
                From = Opacity,
                To = 0.8,
                Duration = TimeSpan.FromSeconds(AnimationSpeed)
            };
            BeginAnimation(OpacityProperty, OpacityWindowAnimation);
            DragMove();
        }

        private void Panel_MouseUp(object sender, MouseButtonEventArgs e)
        {
            DoubleAnimation OpacityWindowAnimation = new()
            {
                From = Opacity,
                To = 1,
                Duration = TimeSpan.FromSeconds(AnimationSpeed)
            };
            BeginAnimation(OpacityProperty, OpacityWindowAnimation);
        }
        private void ExitButton_MouseEnter(object sender, MouseEventArgs e)
        {
            DoubleAnimation ExitButtonAnimation = new()
            {
                From = ExitButton.Opacity,
                To = 1,
                Duration = TimeSpan.FromSeconds(AnimationSpeed)
            };
            ExitButton.BeginAnimation(Button.OpacityProperty, ExitButtonAnimation);
        }
        private void ExitButton_MouseLeave(object sender, MouseEventArgs e)
        {
            DoubleAnimation ExitButtonAnimation = new()
            {
                From = ExitButton.Opacity,
                To = 0,
                Duration = TimeSpan.FromSeconds(AnimationSpeed)
            };
            ExitButton.BeginAnimation(Button.OpacityProperty, ExitButtonAnimation);
        }
        private void ExitButton_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (downloading != DownloadStates.None)
            {
                MessageBoxResult result = MessageBox.Show("Вы уверены, что хотите закрыть лаунчер? Это к загрузке этапа установки сначала.", "Выход", MessageBoxButton.OKCancel, MessageBoxImage.Warning);
                if (result == MessageBoxResult.OK)
                {
                    Close();
                }
                else
                {
                    return;
                }
            }
            Close();
        }

        private void HideWindowButton_MouseEnter(object sender, MouseEventArgs e)
        {
            DoubleAnimation HideWindowButtonAnimation = new()
            {
                From = HideWindowButton.Opacity,
                To = 1,
                Duration = TimeSpan.FromSeconds(AnimationSpeed)
            };
            HideWindowButton.BeginAnimation(Button.OpacityProperty, HideWindowButtonAnimation);
        }
        private void HideWindowButton_MouseLeave(object sender, MouseEventArgs e)
        {
            DoubleAnimation HideWindowButtonAnimation = new()
            {
                From = HideWindowButton.Opacity,
                To = 0,
                Duration = TimeSpan.FromSeconds(AnimationSpeed)
            };
            HideWindowButton.BeginAnimation(Button.OpacityProperty, HideWindowButtonAnimation);
        }
        private void HideWindowButton_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            bool AnimationPlaying = true;
            DoubleAnimation OpacityWindowAnimation = new()
            {
                From = Opacity,
                To = 0,
                Duration = TimeSpan.FromSeconds(0.15f)
            };
            BeginAnimation(OpacityProperty, OpacityWindowAnimation);
            new Thread(() => {
                Thread.CurrentThread.IsBackground = true;
                while (AnimationPlaying == true) Application.Current.Dispatcher.Invoke(() => { if (Opacity == 0) { this.WindowState = WindowState.Minimized; AnimationPlaying = false; } }); 
            }).Start();
        }

        private void Inda_Activated(object sender, EventArgs e)
        {
            DoubleAnimation OpacityWindowAnimation = new()
            {
                From = 0,
                To = 1,
                Duration = TimeSpan.FromSeconds(0.15f)
            };
            BeginAnimation(OpacityProperty, OpacityWindowAnimation);
        }

        private void SettingsButton_MouseEnter(object sender, MouseEventArgs e)
        {
            DoubleAnimation SettingsButtonAnimation = new()
            {
                From = SettingsButton.Opacity,
                To = 1,
                Duration = TimeSpan.FromSeconds(AnimationSpeed)
            };
            SettingsButton.BeginAnimation(Button.OpacityProperty, SettingsButtonAnimation);
        }
        private void SettingsButton_MouseLeave(object sender, MouseEventArgs e)
        {
            DoubleAnimation SettingsButtonAnimation = new()
            {
                From = SettingsButton.Opacity,
                To = 0,
                Duration = TimeSpan.FromSeconds(AnimationSpeed)
            };
            SettingsButton.BeginAnimation(Button.OpacityProperty, SettingsButtonAnimation);
        }
        private void SettingsButton_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!string.IsNullOrEmpty(Properties.Settings.Default.Username))
            {
                SettingsGrid.Visibility = Visibility.Visible;
                MainGrid.Visibility = Visibility.Hidden;
                LauncherSettingsGrid.Visibility = Visibility.Hidden;

                ArgumentsTextBox.Text = Properties.Settings.Default.Arguments;
                UsernameTextBox.Text = Properties.Settings.Default.Username;
                RAM_TextBox.Text = Properties.Settings.Default.RamMax.ToString();
                MaxMemory = Properties.Settings.Default.RamMax;
                MinMemory = Properties.Settings.Default.RamMin;
                HideMainWindowWhenGameIsStarted_checkbox.IsChecked = Properties.Settings.Default.HideMainWindowWhenGameIsStarted;
                Resolution_TextBox.Text = Properties.Settings.Default.Resolution;
                AnimationSpeedTextBox.Value = Properties.Settings.Default.AnimationSpeed;
                AnimationSpeed = Properties.Settings.Default.AnimationSpeed;
            }
            ChangeBackground();
        }

        private void ChangeBackground()
        {
            ushort hour = (ushort)DateTime.Now.Hour;
            if (hour >= 0 && hour <= 6 || hour >= 21)
            {
                Background.Source = new BitmapImage(new Uri(@"GUI Images\Backgrounds\Night.jpg", UriKind.Relative));
                Background.UpdateLayout();
            }
            else if (hour > 6 && hour <= 10)
            {
                Background.Source = new BitmapImage(new Uri(@"GUI Images\Backgrounds\Morning.jpg", UriKind.Relative));
                Background.UpdateLayout();
            }
            else if (hour >= 11 && hour <= 16)
            {
                Background.Source = new BitmapImage(new Uri(@"GUI Images\Backgrounds\Day.jpg", UriKind.Relative));
                Background.UpdateLayout();
            }
            else if (hour >= 17 && hour < 21)
            {
                Background.Source = new BitmapImage(new Uri(@"GUI Images\Backgrounds\Evening.jpg", UriKind.Relative));
                Background.UpdateLayout();
            }
        }

        // Downloader Methods

          bool StartMinecraft()
        {
            if (!File.Exists($"{Environment.CurrentDirectory}\\MinecraftGame\\jre\\jre-legacy\\windows-x64\\jre-legacy\\bin\\java.exe"))
            {
                Properties.Settings.Default.IsJavaSetupped = false;
                Properties.Settings.Default.Save();
                MessageBox.Show("Ошибка целостности игры. Пожалуйста, переустановите игру.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
            if (!Argsm.ToLower().Contains("-xmx"))
            {
                Argsm += $" -Xmx{Properties.Settings.Default.RamMax}M";
            }
            if (!Argsm.ToLower().Contains("-xms"))
            {
                Argsm += $" -Xms{Properties.Settings.Default.RamMin}M";
            }
            Process Minecraft = new();
            Minecraft.StartInfo.UseShellExecute = false;
            Minecraft.StartInfo.WorkingDirectory = $"{Environment.CurrentDirectory}\\MinecraftGame\\game\\";
            Minecraft.StartInfo.RedirectStandardOutput = true;
            Minecraft.StartInfo.CreateNoWindow = true;
            Minecraft.StartInfo.FileName = $"{Environment.CurrentDirectory}\\MinecraftGame\\jre\\jre-legacy\\windows-x64\\jre-legacy\\bin\\java.exe";
            Minecraft.StartInfo.Arguments = $"{Argsm} " +
                $"-Dfile.encoding=UTF-8 " +
                $"-Dfml.ignoreInvalidMinecraftCertificates=true " +
                $"-Dfml.ignorePatchDiscrepancies=true " +
                $"-Djava.net.useSystemProxies=true " +
                $"-XX:HeapDumpPath=MojangTricksIntelDriversForPerformance_javaw.exe_minecraft.exe.heapdump " +
                $"-Dos.version=10.0 \"" +
                $"-Djava.library.path={Environment.CurrentDirectory}\\{MinecraftPath}versions\\Forge 1.12.2\\natives\" " +
                $"\"" +
                $"-Dminecraft.client.jar={Environment.CurrentDirectory}\\{MinecraftPath}versions\\Forge 1.12.2\\Forge 1.12.2.jar\" " +
                $"-cp \"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\com\\turikhay\\ca-fixer\\1.0\\ca-fixer-1.0.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\net\\minecraftforge\\forge\\1.12.2-14.23.5.2860\\forge-1.12.2-14.23.5.2860.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\org\\ow2\\asm\\asm-debug-all\\5.2\\asm-debug-all-5.2.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\net\\minecraft\\launchwrapper\\1.12\\launchwrapper-1.12.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\org\\jline\\jline\\3.5.1\\jline-3.5.1.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\com\\typesafe\\akka\\akka-actor_2.11\\2.3.3\\akka-actor_2.11-2.3.3.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\com\\typesafe\\config\\1.2.1\\config-1.2.1.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\org\\scala-lang\\scala-actors-migration_2.11\\1.1.0\\scala-actors-migration_2.11-1.1.0.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\org\\scala-lang\\scala-compiler\\2.11.1\\scala-compiler-2.11.1.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\org\\scala-lang\\plugins\\scala-continuations-library_2.11\\1.0.2_mc\\scala-continuations-library_2.11-1.0.2_mc.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\org\\scala-lang\\plugins\\scala-continuations-plugin_2.11.1\\1.0.2_mc\\scala-continuations-plugin_2.11.1-1.0.2_mc.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\org\\scala-lang\\scala-library\\2.11.1\\scala-library-2.11.1.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\org\\scala-lang\\scala-parser-combinators_2.11\\1.0.1\\scala-parser-combinators_2.11-1.0.1.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\org\\scala-lang\\scala-reflect\\2.11.1\\scala-reflect-2.11.1.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\org\\scala-lang\\scala-swing_2.11\\1.0.1\\scala-swing_2.11-1.0.1.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\org\\scala-lang\\scala-xml_2.11\\1.0.2\\scala-xml_2.11-1.0.2.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\lzma\\lzma\\0.0.1\\lzma-0.0.1.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\java3d\\vecmath\\1.5.2\\vecmath-1.5.2.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\net\\sf\\trove4j\\trove4j\\3.0.3\\trove4j-3.0.3.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\org\\apache\\maven\\maven-artifact\\3.5.3\\maven-artifact-3.5.3.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\net\\sf\\jopt-simple\\jopt-simple\\5.0.3\\jopt-simple-5.0.3.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\org\\apache\\logging\\log4j\\log4j-api\\2.15.0\\log4j-api-2.15.0.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\org\\apache\\logging\\log4j\\log4j-core\\2.15.0\\log4j-core-2.15.0.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\ru\\tlauncher\\patchy\\1.0.0\\patchy-1.0.0.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\oshi-project\\oshi-core\\1.1\\oshi-core-1.1.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\net\\java\\dev\\jna\\jna\\4.4.0\\jna-4.4.0.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\net\\java\\dev\\jna\\platform\\3.4.0\\platform-3.4.0.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\com\\ibm\\icu\\icu4j-core-mojang\\51.2\\icu4j-core-mojang-51.2.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\com\\paulscode\\codecjorbis\\20101023\\codecjorbis-20101023.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\com\\paulscode\\codecwav\\20101023\\codecwav-20101023.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\com\\paulscode\\libraryjavasound\\20101123\\libraryjavasound-20101123.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\com\\paulscode\\librarylwjglopenal\\20100824\\librarylwjglopenal-20100824.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\com\\paulscode\\soundsystem\\20120107\\soundsystem-20120107.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\io\\netty\\netty-all\\4.1.9.Final\\netty-all-4.1.9.Final.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\com\\google\\guava\\guava\\21.0\\guava-21.0.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\org\\apache\\commons\\commons-lang3\\3.5\\commons-lang3-3.5.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\commons-io\\commons-io\\2.5\\commons-io-2.5.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\commons-codec\\commons-codec\\1.10\\commons-codec-1.10.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\net\\java\\jinput\\jinput\\2.0.5\\jinput-2.0.5.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\net\\java\\jutils\\jutils\\1.0.0\\jutils-1.0.0.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\com\\google\\code\\gson\\gson\\2.8.0\\gson-2.8.0.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\by\\ely\\authlib\\3.11.49.2\\authlib-3.11.49.2.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\com\\mojang\\realms\\1.10.22\\realms-1.10.22.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\org\\apache\\commons\\commons-compress\\1.8.1\\commons-compress-1.8.1.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\org\\apache\\httpcomponents\\httpclient\\4.3.3\\httpclient-4.3.3.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\commons-logging\\commons-logging\\1.1.3\\commons-logging-1.1.3.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\org\\apache\\httpcomponents\\httpcore\\4.3.2\\httpcore-4.3.2.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\it\\unimi\\dsi\\fastutil\\7.1.0\\fastutil-7.1.0.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\org\\apache\\logging\\log4j\\log4j-api\\2.8.1\\log4j-api-2.8.1.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\org\\apache\\logging\\log4j\\log4j-core\\2.8.1\\log4j-core-2.8.1.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\org\\lwjgl\\lwjgl\\lwjgl\\2.9.4-nightly-20150209\\lwjgl-2.9.4-nightly-20150209.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\org\\lwjgl\\lwjgl\\lwjgl_util\\2.9.4-nightly-20150209\\lwjgl_util-2.9.4-nightly-20150209.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}libraries\\com\\mojang\\text2speech\\1.10.3\\text2speech-1.10.3.jar;" +
                $"{Environment.CurrentDirectory}\\{MinecraftPath}versions\\Forge 1.12.2\\Forge 1.12.2.jar\" net.minecraft.launchwrapper.Launch " +
                $"--username {Username} --version \"Forge 1.12.2\" " +
                $"--gameDir \"{gameDir}\" " +
                $"--assetsDir \"{assetsDir}\" " +
                $"--assetIndex 1.12 --uuid {UUID} --accessToken null " +
                $"--userType legacy --tweakClass net.minecraftforge.fml.common.launcher.FMLTweaker --versionType Forge --width {resolution.Item1} --height {resolution.Item2}\"";
            try { Minecraft.Start(); }
            catch { return false; }
            while (!Minecraft.StandardOutput.EndOfStream)
            {
                Console.WriteLine(Minecraft.StandardOutput.ReadLine());
            }
            // THERE V'EBAT' NUJNO HIDE WINDOW, AND IF GALKA V NASTROYKAH VKLUCHAT LOGI.
            Minecraft.WaitForExit();
            return true;
        }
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

                        using Stream postStream = request.GetRequestStream();
                        postStream.Write(data, 0, data.Length);
                    }
                    else
                    {
                        request.Method = "GET";
                    }

                    using WebResponse response = request.GetResponse();
                    using Stream responseStream = response.GetResponseStream();
                    using StreamReader reader = new(responseStream);
                    getResponse = reader.ReadToEnd();

                    response.Dispose();
                    responseStream.Dispose();
                    reader.Dispose();
                    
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
          void onStartSettings()
        {
            Process[] processlist = Process.GetProcessesByName(System.Reflection.Assembly.GetExecutingAssembly().GetName().Name);
            ushort g = 0;
            foreach (Process process in processlist)
            {
                g++;
                if (g >= 2) Environment.Exit(2);
            }
            Environment.CurrentDirectory = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
            while (Links[0].Length < 10)
            {
                Console.WriteLine("Getting links for download...");
                Links = RequestInfo("", Git_GetLinks, 15000, false, false).Split('|');
            }
            Console.WriteLine("Getting version...");
            UpdateVersion = RequestInfo("", Git_GetVersion, 15000, false, false).Trim();
            MD5List = RequestInfo("", Git_GetMD5, 15000, false, false).Trim();
            if (UpdateVersion != Properties.Settings.Default.Version)
            {
                isNeedUpdate = true;
                Console.WriteLine($"Version is outdated. This version: {Properties.Settings.Default.Version} | Last version: {UpdateVersion}");
            }
            else
            {
                button = ButtonStates.Start;
            }

            if (Directory.Exists("MinecraftGame/jre"))
            {
                Properties.Settings.Default.IsJavaSetupped = true;
            }
            if (Directory.Exists("MinecraftGame/game"))
            {
                Properties.Settings.Default.IsGameSetupped = true;
            }

            try
            {
                string[] temp = Properties.Settings.Default.Resolution.Split('x');
                resolution.Item1 = ushort.Parse(temp[0]);
                resolution.Item2 = ushort.Parse(temp[1]);
            }
            catch
            {
                Properties.Settings.Default.Resolution = "854x480";
                string[] temp = Properties.Settings.Default.Resolution.Split('x');
                resolution.Item1 = ushort.Parse(temp[0]);
                resolution.Item2 = ushort.Parse(temp[1]);
            }
            Properties.Settings.Default.Save();
        }

        private void Client_DownloadFileCompleted(object? sender, System.ComponentModel.AsyncCompletedEventArgs e)
        {
            Application.Current.Dispatcher.Invoke((() =>
            {
                ProgressBarLabel.Content = "";
                ProgressBarSlider.Value = 0f;
            }));
        }
        private void Client_DownloadProgressChanged(object sender, DownloadProgressChangedEventArgs e)
        {
            Application.Current.Dispatcher.Invoke((() =>
                {
                    ProgressBarLabel.Content = $"{ProgressBarText} Загружено: {e.BytesReceived/1048576} МБ. Требуется загрузить: {e.TotalBytesToReceive/ 1048576} МБ.";
                    ProgressBarSlider.Value = e.ProgressPercentage;
                }));
        }
        private void Client_SetProgressBarInfoPerm(string title, double percentage, bool hidden)
        {
            Application.Current.Dispatcher.Invoke((() =>
            {
                ProgressBarLabel.Content = title;
                ProgressBarSlider.Value = percentage;
                if (hidden) ProgressBarGrid.Visibility = Visibility.Hidden;
                else ProgressBarGrid.Visibility = Visibility.Visible;
            }));
        }

        bool DownloadMinecraft(bool DeleteCache)
        {
            download:
            Ready = false;
            if (
                Properties.Settings.Default.IsGameSetupped == true)
            {
                Ready = true;
                return true;
            }
            if (DeleteCache) { try { File.Delete(MinecraftCachePath); } catch { } }
            try { Directory.Delete("Temp\\", true); } catch { }
            if (!Directory.Exists("Cache")) Directory.CreateDirectory("Cache");
            if (!File.Exists(MinecraftCachePath))
            {
                for (int i = 0; i <= 5; i++)
                {
                    if (i == 5)
                    {
                        MessageBox.Show("Ошибка загрузки Minecraft. Пожалуйста, попробуйте позже.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        return false;
                    }
                    using WebClient client = new();
                    try
                    {
                        Console.WriteLine(i + 1 + " attempt to download MinecraftGame.");
                        client.DownloadProgressChanged += Client_DownloadProgressChanged;
                        client.DownloadFileCompleted += Client_DownloadFileCompleted;
                        client.DownloadFileAsync(new Uri(Links[0]), MinecraftCachePath);
                        while (client.IsBusy) { }
                        client.DownloadProgressChanged -= Client_DownloadProgressChanged;
                        client.DownloadFileCompleted -= Client_DownloadFileCompleted;
                        Console.WriteLine("Downloaded MinecraftGame.");
                        break;
                    }
                    catch (Exception e)
                    {
                        Console.WriteLine("Error when trying to download MinecraftGame.");
                        Console.WriteLine(e.Message);
                        Thread.Sleep(3000);
                    }
                    client.Dispose();
                }
            }
            Client_SetProgressBarInfoPerm("Установка Minecraft...", 100, false);

            if (!File.Exists(MinecraftCachePath) || !MD5List.Contains(GetMD5(MinecraftCachePath))) goto download;
            using (ArchiveFile archiveFile = new(MinecraftCachePath))
            {
                if (!Directory.Exists("Temp")) Directory.CreateDirectory("Temp");
                archiveFile.Extract("Temp\\arc");
                if (Directory.Exists(Environment.CurrentDirectory + "\\MinecraftGame\\game")) Directory.Delete(Environment.CurrentDirectory + "\\MinecraftGame\\game", true); Directory.CreateDirectory(MinecraftPath);
                if (!File.Exists("Temp\\arc\\*.zip"))
                {
                    foreach (string folds in Directory.GetDirectories("Temp\\arc"))
                    {
                        string[] folda = folds.Split('\\');
                        Directory.Move($"{Environment.CurrentDirectory}\\{folds}", $"{Environment.CurrentDirectory}\\{MinecraftPath}{folda[folda.Length - 1]}");
                    }
                }
                else
                {
                    foreach (string dir in Directory.GetDirectories("Temp\\arc"))
                        foreach (string file in Directory.GetFiles(dir, "*.zip"))
                        {
                            using ArchiveFile arfile = new(file);
                            try { Directory.Delete("Temp\\arfile", true); } catch { }
                            arfile.Extract(MinecraftPath);
                            arfile.Dispose();
                        }
                }
            }
            try { Directory.Delete("Temp\\", true); } catch { }
            Properties.Settings.Default.IsGameSetupped = true;
            Properties.Settings.Default.Save();
            if (!Properties.Settings.Default.IsJavaSetupped) DownloadJava();
            Ready = true;
            return true;
        }
        bool DownloadModifications(bool force)
        {
            Ready = false;
            if (!force)
            {
                if (Properties.Settings.Default.Version == UpdateVersion)
                {
                    Ready = true;
                    return true;
                }
            }
            if (Properties.Settings.Default.IsGameSetupped == true)
            {
                try { Directory.Delete("Temp\\", true); } catch { }
                if (!Directory.Exists("Cache\\Mods")) Directory.CreateDirectory("Cache\\Mods");
                if (!Directory.Exists("Temp")) Directory.CreateDirectory("Temp");
                for (int i = 0; i <= 5; i++)
                {
                    if (i == 5)
                    {
                        MessageBox.Show("Невозможно скачать последние обновления. Пожалуйста, попробуйте позже.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        return false;
                    }
                    using WebClient client = new();
                    try
                    {
                        Console.WriteLine(i + 1 + " attempt to download Mods.");
                        client.DownloadProgressChanged += Client_DownloadProgressChanged;
                        client.DownloadFileCompleted += Client_DownloadFileCompleted;
                        client.DownloadFileAsync(new Uri(Links[1]), ModsCachePath);
                        while (client.IsBusy) { }
                        client.DownloadProgressChanged -= Client_DownloadProgressChanged;
                        client.DownloadFileCompleted -= Client_DownloadFileCompleted;
                        break;
                    }
                    catch (Exception e)
                    {
                        Console.WriteLine("Error when trying to download Mods.");
                        Console.WriteLine(e.Message);
                        Thread.Sleep(3000);
                    }
                    client.Dispose();
                }
                Client_SetProgressBarInfoPerm("Установка последних обновлений сборки...", 100, false);
                using (ArchiveFile archiveFile = new ArchiveFile(ModsCachePath))
                {
                    if (!Directory.Exists("Temp")) Directory.CreateDirectory("Temp");
                    archiveFile.Extract("Temp");
                    if (!Directory.Exists(Environment.CurrentDirectory + "\\MinecraftGame")) DownloadMinecraft(true);
                    foreach (string dira in Directory.GetDirectories("Temp"))
                    {
                        foreach (string dirb in Directory.GetDirectories(dira))
                        {
                            string[] dirba = dirb.Split('\\');
                            try { Directory.Delete($"{Environment.CurrentDirectory}\\{MinecraftPath}\\{dirba[dirba.Length - 1]}", true); } catch { }
                            Directory.Move($"{Environment.CurrentDirectory}\\{dirb}", $"{Environment.CurrentDirectory}\\{MinecraftPath}\\{dirba[dirba.Length - 1]}");
                        }
                    }
                }
                try { Directory.Delete("Temp\\", true); } catch { }
                Console.WriteLine("Моды установлены.");
                Properties.Settings.Default.Version = UpdateVersion;
                Properties.Settings.Default.Save();
            }
            else
            {
                DownloadMinecraft(false);
                DownloadModifications(true);
            }
            Properties.Settings.Default.firstrun = false;
            Properties.Settings.Default.Save();
            isNeedUpdate = false;
            Ready = true;
            return true;
        }
        bool DownloadJava()
        {
            download:
            Ready = false;
            if (
                Properties.Settings.Default.IsJavaSetupped == true)
            {
                Ready = true;
                return true;
            }
            // if (!File.Exists("Cache\\java.zip"))
            //{
            for (int i = 0; i <= 5; i++)
            {
                if (i == 5)
                {
                    MessageBox.Show("Невозможно скачать компоненты Java. Пожалуйста, попробуйте позже.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
                using WebClient client = new();
                try
                {
                    Console.WriteLine(i + 1 + " attempt to download Java.");

                    client.DownloadProgressChanged += Client_DownloadProgressChanged;
                    client.DownloadFileCompleted += Client_DownloadFileCompleted;
                    client.DownloadFileAsync(new Uri(Links[2]), "Cache\\java.zip");
                    while (client.IsBusy) { }
                    client.DownloadProgressChanged -= Client_DownloadProgressChanged;
                    client.DownloadFileCompleted -= Client_DownloadFileCompleted;
                    Console.WriteLine("Downloaded Java.");
                    break;
                }
                catch (Exception e)
                {
                    Console.WriteLine("Error when trying to download Java.");
                    Console.WriteLine(e.Message);
                    Thread.Sleep(3000);
                }
                client.Dispose();
            }
            //  }

            Client_SetProgressBarInfoPerm("Установка Java...", 100, false);
            Console.WriteLine("Java unpacking...");
            try { Directory.Delete("Temp\\", true); } catch { }
            if (!Directory.Exists("Cache")) Directory.CreateDirectory("Cache");
            if (!File.Exists("Cache\\java.zip") || !MD5List.Contains(GetMD5("Cache\\java.zip"))) goto download;
            using (ArchiveFile archiveFile = new("Cache\\java.zip"))
            {
                if (!Directory.Exists("Temp")) Directory.CreateDirectory("Temp");
                archiveFile.Extract("Temp\\arc");
                if (!File.Exists("Temp\\arc\\*.zip"))
                {
                    try
                    {
                        Directory.Delete($"{Environment.CurrentDirectory}\\MinecraftGame\\jre", true);
                    }
                    catch { }
                    Directory.CreateDirectory($"{Environment.CurrentDirectory}\\MinecraftGame");
                    foreach (string folds in Directory.GetDirectories("Temp\\arc"))
                    {
                        Directory.Move($"{Environment.CurrentDirectory}\\{folds}", $"{Environment.CurrentDirectory}\\MinecraftGame\\jre");
                    }

                }
            }
            Properties.Settings.Default.IsJavaSetupped = true;
            Console.WriteLine("Java установлена.");
            Ready = true;
            return true;
        }

        private void PlayButton_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            Thread PlayButtonPressed = new(() =>
            {
                if (button == ButtonStates.Start)
                {
                    button = ButtonStates.UnavailableButton;
                    Application.Current.Dispatcher.Invoke((() =>
                    {
                        Client_SetProgressBarInfoPerm("Игра запущена",100f,false);
                        ProgressBarGrid.Visibility = Visibility.Visible;
                        CheckingButtonState();
                        if(Properties.Settings.Default.HideMainWindowWhenGameIsStarted) this.Hide();
                        GC.Collect();
                    }));
                    StartMinecraft();
                    button = ButtonStates.Start;
                    Application.Current.Dispatcher.Invoke((() =>
                    {
                        if(Properties.Settings.Default.HideMainWindowWhenGameIsStarted) this.Show();
                        ProgressBarGrid.Visibility = Visibility.Hidden;
                        CheckingButtonState();
                    }));
                }
                else if (button == ButtonStates.Update)
                {
                    button = ButtonStates.UnavailableButton;

                    Application.Current.Dispatcher.Invoke((() =>
                    {
                        ProgressBarGrid.Visibility = Visibility.Visible;
                        CheckingButtonState();
                    }));
                    downloading = DownloadStates.Mods;
                    Application.Current.Dispatcher.Invoke((() =>
                    {
                        ChangeProgressBarText();
                    }));
                    DownloadModifications(true);

                    if (Properties.Settings.Default.Version == UpdateVersion) button = ButtonStates.Start;
                    else { button = ButtonStates.Update; }
                    Application.Current.Dispatcher.Invoke((() =>
                    {
                        ProgressBarGrid.Visibility = Visibility.Hidden;
                        CheckingButtonState();
                    }));
                }
                else if (button == ButtonStates.Setup)
                {
                    button = ButtonStates.UnavailableButton;

                    downloading = DownloadStates.Java;
                    Application.Current.Dispatcher.Invoke((() =>
                    {
                        ChangeProgressBarText();
                        CheckingButtonState();
                        ProgressBarGrid.Visibility = Visibility.Visible;
                    }));
                    DownloadJava();

                    downloading = DownloadStates.Minecraft;
                    Application.Current.Dispatcher.Invoke((() =>
                    {
                        ChangeProgressBarText();
                        CheckingButtonState();
                    }));
                    DownloadMinecraft(true);

                    downloading = DownloadStates.Mods;
                    Application.Current.Dispatcher.Invoke((() =>
                    {
                        ChangeProgressBarText();
                        CheckingButtonState();
                    }));
                    DownloadModifications(true);

                    downloading = DownloadStates.None;
                    Application.Current.Dispatcher.Invoke((() =>
                    {
                        ChangeProgressBarText();
                        ProgressBarGrid.Visibility = Visibility.Hidden;
                    }));

                    if (Properties.Settings.Default.IsJavaSetupped && Properties.Settings.Default.IsGameSetupped && Properties.Settings.Default.Version == UpdateVersion)
                    {
                        button = ButtonStates.Start;
                    }
                    else
                    {
                        button = ButtonStates.Setup;
                    }
                }
                Application.Current.Dispatcher.Invoke((() =>
                {
                    CheckingButtonState();
                }));
            });
            if (PlayButtonPressed.ThreadState != System.Threading.ThreadState.Running)
            {
                PlayButtonPressed.Start();
            }
        }

        private void Settings_DenyButton_Click(object sender, RoutedEventArgs e)
        {
            LauncherSettingsGrid.Visibility = Visibility.Hidden;
            SettingsGrid.Visibility = Visibility.Hidden;
            MainGrid.Visibility = Visibility.Visible;

            Properties.Settings.Default.Reload();
            MaxMemory = Properties.Settings.Default.RamMax;
            MinMemory = Properties.Settings.Default.RamMin;
            AnimationSpeed = Properties.Settings.Default.AnimationSpeed;
            Argsm = Properties.Settings.Default.Arguments;
            Username = Properties.Settings.Default.Username;
            try
            {
                string[] temp = Properties.Settings.Default.Resolution.Split('x');
                resolution.Item1 = ushort.Parse(temp[0]);
                resolution.Item2 = ushort.Parse(temp[1]);
            }
            catch { Properties.Settings.Default.Resolution = "854x480"; Properties.Settings.Default.Save();
                string[] temp = Properties.Settings.Default.Resolution.Split('x');
                resolution.Item1 = ushort.Parse(temp[0]);
                resolution.Item2 = ushort.Parse(temp[1]);
            }
        }
        private void Settings_ApplyButton_Click(object sender, RoutedEventArgs e)
        {
            LauncherSettingsGrid.Visibility = Visibility.Hidden;
            SettingsGrid.Visibility = Visibility.Hidden;

            if (string.IsNullOrEmpty(Properties.Settings.Default.Username))
            {
                FirstrunPanel.Visibility = Visibility.Visible;
                LauncherSettingsGrid.Visibility = Visibility.Hidden;
                MainGrid.Visibility = Visibility.Hidden;
            }
            else
            {
                FirstrunPanel.Visibility = Visibility.Hidden;
                LauncherSettingsGrid.Visibility = Visibility.Hidden;
                MainGrid.Visibility = Visibility.Visible;
            }

            try
            {
                string[] temp = Properties.Settings.Default.Resolution.Split('x');
                resolution.Item1 = ushort.Parse(temp[0]);
                resolution.Item2 = ushort.Parse(temp[1]);
            }
            catch
            {
                Properties.Settings.Default.Resolution = "854x480";
                string[] temp = Properties.Settings.Default.Resolution.Split('x');
                resolution.Item1 = ushort.Parse(temp[0]);
                resolution.Item2 = ushort.Parse(temp[1]);
            }
            Properties.Settings.Default.Save();
        }

        private void UsernameTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if(UsernameTextBox == null) return;

            foreach (char i in UsernameTextBox.Text.Trim())
            {
                if (!Char.IsLetterOrDigit(i) && !i.Equals('_'))
                {
                    UsernameTextBox.Text = "";
                    return;
                }
                else
                {
                    Properties.Settings.Default.Username = UsernameTextBox.Text;
                }
            }
        }
        private void RAM_Slider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (SettingsGrid.IsVisible)
            {
                MaxMemory = (uint)(SystemMemory * 0.8 / RAM_Slider.Maximum * RAM_Slider.Value);

                if (MaxMemory < 256)
                { MaxMemory = 256; }
                MinMemory = (uint)(MaxMemory * 0.3);
                if (RAM_TextBox != null)
                {
                    RAM_TextBox.Text = MaxMemory.ToString();
                }
                Properties.Settings.Default.RamMax = MaxMemory;
                Properties.Settings.Default.RamMin = MinMemory;
            }

        }
        private void RAM_TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (SettingsGrid.IsVisible)
            {
                if (RAM_TextBox.Text.All(Char.IsDigit) && !RAM_TextBox.Text.All(Char.IsSymbol))
                {
                    if (Convert.ToUInt32(RAM_TextBox.Text) < SystemMemory)
                    {
                        MaxMemory = Convert.ToUInt32(RAM_TextBox.Text);
                        MinMemory = (uint)(MaxMemory * 0.3);
                    }
                    else
                    {
                        RAM_TextBox.Text = "";
                    }
                }
                else
                {
                    RAM_TextBox.Text = "";
                }
                if (string.IsNullOrEmpty(RAM_TextBox.Text))
                {

                    MaxMemory = 512;
                    MinMemory = 256;
                }

                Properties.Settings.Default.RamMax = MaxMemory;
                Properties.Settings.Default.RamMin = MinMemory;
            }
        }

        private void ArgumentsTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            Properties.Settings.Default.Arguments = ArgumentsTextBox.Text;
            Argsm = Properties.Settings.Default.Arguments;
        }
        private void ArgumentsTextBox_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
        {
            Argsm = "-XX:+UnlockExperimentalVMOptions -XX:+UseG1GC -XX:G1NewSizePercent=20 -XX:G1ReservePercent=20 -XX:MaxGCPauseMillis=50 -XX:G1HeapRegionSize=32M -XX:+DisableExplicitGC -XX:+AlwaysPreTouch -XX:+ParallelRefProcEnabled";
            ArgumentsTextBox.Text = Argsm;
        }

        private void RAM_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (MaxMemory < 256)
            { MaxMemory = 256; RAM_TextBox.Text = 256.ToString(); }
        }

        private void ApplyUsername_btn_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(Properties.Settings.Default.Username))
            {
                FirstrunPanel.Visibility = Visibility.Hidden;
                LauncherSettingsGrid.Visibility = Visibility.Hidden;
                MainGrid.Visibility = Visibility.Visible;

                Properties.Settings.Default.Save();
            }
        }
        private void UsernameFirstrun_Textbox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (FirstrunPanel.IsVisible)
            {
                foreach (char i in UsernameFirstrun_Textbox.Text.Trim())
                {
                    if (!Char.IsLetterOrDigit(i) && !i.Equals('_'))
                    {
                        UsernameFirstrun_Textbox.Text = "";
                        return;
                    }
                }

                if (!string.IsNullOrEmpty(UsernameFirstrun_Textbox.Text))
                {
                    Properties.Settings.Default.Username = UsernameFirstrun_Textbox.Text;
                }
            }
        }

        private void ProgressBar_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            //ProgressBarLabel.Content = $"{ProgressBarText} {ProgressBarSlider.Value}%";
            //UpdateLayout();
        }
        private void AnimationSpeedTextBox_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (LauncherSettingsGrid.IsVisible)
            {
                Properties.Settings.Default.AnimationSpeed = (float)AnimationSpeedTextBox.Value;
                AnimationSpeed = (float)AnimationSpeedTextBox.Value;
            }
        }

        private void SpeedAnimationLabel_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
        {
            Properties.Settings.Default.AnimationSpeed = 0.12f;
            AnimationSpeed = 0.12f;
            AnimationSpeedTextBox.Value = 0.12f;
        }

          string GetMD5(string filepath)
        {
            string result = "";
            using (var md5 = MD5.Create())
            {
                using (var stream = File.OpenRead(filepath))
                {
                    byte[] MD5 = md5.ComputeHash(stream);
                    result = BitConverter.ToString(MD5);
                    result = result.Replace("-", "").ToLower();
                }
            }
            return result;
        }



        private void FullResetupGame_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Вы уверены, что хотите переустановить игру полностью?", "Полный сброс", MessageBoxButton.OKCancel, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.OK)
            {
                try
                {
                    if (Directory.Exists("MinecraftGame")) Directory.Delete("MinecraftGame", true);
                }
                catch { MessageBox.Show("Не удалось удалить папку с игрой. Возможно какая-то программа использует её. ", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error, MessageBoxResult.OK); }
                if (MessageBox.Show("Вы хотите Сбросить файл настроек? \n Скопируйте заранее ваши аргументы, если вы не хотите их потерять!", "Полный сброс", MessageBoxButton.OKCancel, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.OK)
                {
                    try
                    {
                        Properties.Settings.Default.Reset();
                        UsernameFirstrun_Textbox.Text = "";
                        ConfigInitialize();
                    }
                    catch { MessageBox.Show("Не удалось удалить файл конфигураций. Возможно какая-то программа использует её. ", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error, MessageBoxResult.OK); }
                }
                button = ButtonStates.Setup;
                Properties.Settings.Default.IsGameSetupped = false;
                Properties.Settings.Default.IsJavaSetupped = false;
                Properties.Settings.Default.Version = "";
                Properties.Settings.Default.Save();

                Application.Current.Dispatcher.Invoke((() =>
                {
                    CheckingButtonState();
                }));
            }

        }

        private void ResetupUpdate_Click(object sender, RoutedEventArgs e)
        {
            LauncherSettingsGrid.Visibility = Visibility.Hidden;
            SettingsGrid.Visibility = Visibility.Hidden;
            MainGrid.Visibility = Visibility.Visible;

            while (Links[0].Length < 10)
            {
                Console.WriteLine("Getting links for download...");
                Links = RequestInfo("", Git_GetLinks, 15000, false, false).Split('|');
            }
            Console.WriteLine("Getting version and links...");
            UpdateVersion = RequestInfo("", Git_GetVersion, 15000, false, false).Trim();

            new Thread(() =>
            {
                button = ButtonStates.UnavailableButton;

                downloading = DownloadStates.Mods;
                Application.Current.Dispatcher.Invoke((() =>
                {
                    ProgressBarGrid.Visibility = Visibility.Visible;
                    CheckingButtonState();
                    ChangeProgressBarText();
                }));
                DownloadModifications(true);

                if (Properties.Settings.Default.Version == UpdateVersion) button = ButtonStates.Start;
                else button = ButtonStates.Update;
                Application.Current.Dispatcher.Invoke((() =>
                {
                    ProgressBarGrid.Visibility = Visibility.Hidden;
                    CheckingButtonState();
                }));
            }).Start();
        }

        private void ClearCache_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Вы точно хотите очистить кэш? Это может сделать переустановку игры дольше, но сэкономить 400 МБ места.", "Сброс кэша", MessageBoxButton.OKCancel, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.OK)
            {
                try
                {
                    if (Directory.Exists("Cache")) Directory.Delete("Cache", true);
                    MessageBox.Show("Кэш был успешно очищен.", "Кэш очищен", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                catch
                {
                    MessageBox.Show("Во время очистки кэша произошла ошибка.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void HideMainWindowWhenGameIsStarted_checkbox_Checked(object sender, RoutedEventArgs e)
        {
            if(SettingsGrid.IsVisible) Properties.Settings.Default.HideMainWindowWhenGameIsStarted = true;
        }
        private void HideMainWindowWhenGameIsStarted_checkbox_Unchecked(object sender, RoutedEventArgs e)
        {
            if (SettingsGrid.IsVisible) Properties.Settings.Default.HideMainWindowWhenGameIsStarted = false;
        }

        private void OpenFolderWithGame_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Process Folder = new Process();
                Folder.StartInfo.FileName = "explorer";
                Folder.StartInfo.Arguments = $"{Environment.CurrentDirectory}\\{MinecraftPath}";
                Folder.Start();
            }
            catch { MessageBox.Show("Невозможно открыть папку с игрой. Вероятно, она не существует."); }
        }

        private void Resolution_TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!SettingsGrid.IsVisible) return; 
            if (Resolution_TextBox == null) return;
            string output = "";
            bool xcount = false;

            foreach (char i in Resolution_TextBox.Text.Trim())
            {
                if (!Char.IsDigit(i) && !i.Equals('x'))
                {
                    continue;
                }

                else if (i == 'x')
                {
                    if (xcount == true)
                    {
                        continue;
                    };
                    xcount = true;
                    output += i;
                }
                else
                {
                    output += i;
                }
            }
            Properties.Settings.Default.Resolution = output;
            Resolution_TextBox.Text = output;
        }

        private void LauncherSettingsButton_Click(object sender, RoutedEventArgs e)
        {
            SettingsGrid.Visibility = Visibility.Hidden;
            LauncherSettingsGrid.Visibility = Visibility.Visible;
            MainGrid.Visibility = Visibility.Hidden;
        }
    }
}