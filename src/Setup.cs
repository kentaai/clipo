// Clipo installer / uninstaller. Build: build.bat
// ClipoSetup.exe            — setup wizard
// ClipoSetup.exe /S         — silent install with default options
// uninstall.exe /uninstall  — uninstall (registered in Settings → Apps), add /S for silent
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

[assembly: AssemblyTitle("Clipo Setup")]
[assembly: AssemblyProduct("Clipo")]
[assembly: AssemblyCopyright("© 2026 kentaai. MIT License")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]

namespace ClipoSetup
{
    // UI strings: { English, Russian, Chinese (Simplified) }; the language follows Windows.
    static class L
    {
        static readonly int Idx = DetectIdx();

        static int DetectIdx()
        {
            string c = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            return c == "ru" ? 1 : c == "zh" ? 2 : 0;
        }

        static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]>
        {
            { "w_install", new[] { "Clipo Setup", "Установка Clipo", "Clipo 安装程序" } },
            { "w_uninstall", new[] { "Uninstall Clipo", "Удаление Clipo", "卸载 Clipo" } },
            { "title_install", new[] { "Install Clipo", "Установка Clipo", "安装 Clipo" } },
            { "title_update", new[] { "Update Clipo", "Обновление Clipo", "更新 Clipo" } },
            { "sub", new[] { "Clipboard history on Win+V  ·  version {0}", "История буфера обмена на Win+V  ·  версия {0}", "Win+V 剪贴板历史  ·  版本 {0}" } },
            { "license", new[] { "License agreement", "Лицензионное соглашение", "许可协议" } },
            { "accept", new[] { "I accept the license terms", "Я принимаю условия лицензии", "我接受许可条款" } },
            { "options", new[] { "Options", "Параметры", "选项" } },
            { "auto", new[] { "Start with Windows", "Запускать вместе с Windows", "开机自启" } },
            { "auto_sub", new[] { "Clipo runs in the background and opens instantly with Win+V", "Clipo будет работать в фоне и сразу открываться по Win+V", "Clipo 在后台运行，按 Win+V 即可打开" } },
            { "startmenu", new[] { "Start menu shortcut", "Ярлык в меню «Пуск»", "“开始”菜单快捷方式" } },
            { "desktop", new[] { "Desktop shortcut", "Ярлык на рабочем столе", "桌面快捷方式" } },
            { "winv", new[] { "Assign Win+V to Clipo", "Назначить Win+V на Clipo", "将 Win+V 分配给 Clipo" } },
            { "winv_sub", new[] { "Turns off the built-in Windows clipboard history on this key. Explorer restarts for a couple of seconds (open folders will close)",
                "Отключает стандартный журнал буфера Windows на этой клавише. Проводник перезапустится на пару секунд (открытые папки закроются)",
                "关闭此按键上的 Windows 自带剪贴板历史。资源管理器会重启几秒钟（已打开的文件夹会关闭）" } },
            { "folder", new[] { "Folder: {0}", "Папка: {0}", "文件夹：{0}" } },
            { "cancel", new[] { "Cancel", "Отмена", "取消" } },
            { "install", new[] { "Install", "Установить", "安装" } },
            { "update", new[] { "Update", "Обновить", "更新" } },
            { "installing", new[] { "Installing Clipo…", "Устанавливаю Clipo…", "正在安装 Clipo…" } },
            { "updating", new[] { "Updating Clipo…", "Обновляю Clipo…", "正在更新 Clipo…" } },
            { "preparing", new[] { "Preparing…", "Подготовка…", "准备中…" } },
            { "st_stop", new[] { "Stopping running Clipo…", "Останавливаю запущенный Clipo…", "正在停止运行中的 Clipo…" } },
            { "st_copy", new[] { "Copying files…", "Копирую файлы…", "正在复制文件…" } },
            { "st_lnk", new[] { "Creating shortcuts…", "Создаю ярлыки…", "正在创建快捷方式…" } },
            { "st_auto", new[] { "Setting up autostart…", "Настраиваю автозапуск…", "正在设置开机自启…" } },
            { "st_winv", new[] { "Freeing Win+V and restarting Explorer…", "Освобождаю Win+V и перезапускаю Проводник…", "正在释放 Win+V 并重启资源管理器…" } },
            { "st_reg", new[] { "Registering in Apps…", "Регистрирую в «Приложениях»…", "正在注册到“应用”…" } },
            { "st_done", new[] { "Done", "Готово", "完成" } },
            { "st_stop2", new[] { "Stopping Clipo…", "Останавливаю Clipo…", "正在停止 Clipo…" } },
            { "st_unlnk", new[] { "Removing autostart and shortcuts…", "Удаляю автозапуск и ярлыки…", "正在删除开机自启和快捷方式…" } },
            { "st_restore", new[] { "Returning Win+V to the Windows clipboard…", "Возвращаю Win+V стандартному буферу Windows…", "正在将 Win+V 还给 Windows 剪贴板…" } },
            { "st_files", new[] { "Removing files…", "Удаляю файлы…", "正在删除文件…" } },
            { "done_t", new[] { "Clipo is installed", "Clipo установлен", "Clipo 已安装" } },
            { "done_s", new[] { "Press Win+V in any program to open your clipboard history. The Clipo icon lives in the tray next to the clock — settings and exit are there.\n\nYou can uninstall it in Settings → Apps.",
                "Нажмите Win+V в любой программе, чтобы открыть историю буфера обмена. Значок Clipo — в трее рядом с часами, через него настройки и выход.\n\nУдалить программу можно в «Параметры → Приложения».",
                "在任意程序中按 Win+V 打开剪贴板历史。Clipo 图标位于时钟旁的托盘中，可在那里打开设置或退出。\n\n可在“设置 → 应用”中卸载。" } },
            { "run_now", new[] { "Launch Clipo now", "Запустить Clipo сейчас", "立即启动 Clipo" } },
            { "finish", new[] { "Finish", "Готово", "完成" } },
            { "err_install", new[] { "Installation failed", "Не получилось установить", "安装失败" } },
            { "close", new[] { "Close", "Закрыть", "关闭" } },
            { "un_sub", new[] { "version {0}", "версия {0}", "版本 {0}" } },
            { "un_text", new[] { "Clipo will be removed from this computer together with its shortcuts and autostart.", "Clipo будет удалён с этого компьютера вместе с ярлыками и автозапуском.", "Clipo 及其快捷方式和开机自启将从此电脑中删除。" } },
            { "un_winv", new[] { " Win+V will open the standard Windows clipboard again (Explorer restarts for a couple of seconds).", " Win+V снова откроет стандартный буфер Windows (Проводник перезапустится на пару секунд).", " Win+V 将重新打开 Windows 自带剪贴板（资源管理器会重启几秒钟）。" } },
            { "un_data", new[] { "Also delete clipboard history and settings", "Удалить также историю буфера и настройки", "同时删除剪贴板历史和设置" } },
            { "un_data_sub", new[] { "Folder {0}. If you keep it, the history comes back after reinstalling", "Папка {0}. Если оставить — при повторной установке история вернётся", "文件夹 {0}。保留它，重新安装后历史会恢复" } },
            { "uninstall", new[] { "Uninstall", "Удалить", "卸载" } },
            { "uninstalling", new[] { "Uninstalling Clipo…", "Удаляю Clipo…", "正在卸载 Clipo…" } },
            { "un_done", new[] { "Clipo has been uninstalled", "Clipo удалён", "Clipo 已卸载" } },
            { "err_un", new[] { "Uninstall failed", "Не получилось удалить", "卸载失败" } },
            { "lnk_desc", new[] { "Clipboard history (Win+V)", "История буфера обмена (Win+V)", "剪贴板历史 (Win+V)" } },
            { "display", new[] { "Clipo — Clipboard History", "Clipo — история буфера обмена", "Clipo — 剪贴板历史" } },
        };

        public static string S(string key) { string[] v; return T.TryGetValue(key, out v) ? (v[Idx] ?? v[0]) : key; }
        public static string F(string key, params object[] a) { return string.Format(S(key), a); }
    }

    static class Info
    {
        public const string Version = "1.2.0";
        public static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Clipo");
        public static string Exe { get { return Path.Combine(Dir, "Clipo.exe"); } }
        public static string Uninst { get { return Path.Combine(Dir, "uninstall.exe"); } }
        public static string License { get { return Path.Combine(Dir, "LICENSE.txt"); } }
        public static readonly string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Clipo");
        public static string StartLnk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Clipo.lnk"); } }
        public static string DesktopLnk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Clipo.lnk"); } }
        public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public const string UninstKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Clipo";
        public const string AdvKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
    }

    // ───────────── shortcuts via IShellLink ─────────────
    [ComImport, Guid("00021401-0000-0000-C000-000000000046")] class ShellLink { }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
    interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder f, int cch, IntPtr pfd, uint flags);
        void GetIDList(out IntPtr ppidl);
        void SetIDList(IntPtr pidl);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int cch);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string s);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int cch);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string s);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int cch);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string s);
        void GetHotkey(out short k);
        void SetHotkey(short k);
        void GetShowCmd(out int c);
        void SetShowCmd(int c);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int cch, out int i);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string s, int i);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string s, uint r);
        void Resolve(IntPtr hwnd, uint flags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string s);
    }

    static class Shortcut
    {
        public static void Create(string lnk, string target, string desc)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(lnk));
            var link = (IShellLinkW)new ShellLink();
            link.SetPath(target);
            link.SetWorkingDirectory(Path.GetDirectoryName(target));
            link.SetDescription(desc);
            link.SetIconLocation(target, 0);
            ((IPersistFile)link).Save(lnk, false);
            Marshal.ReleaseComObject(link);
        }
    }

    class Options
    {
        public bool Autostart = true, StartMenu = true, Desktop = false, FreeWinV = true;
    }

    static class Engine
    {
        public static Stream Res(string name) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(name); }

        public static string ReadLicense()
        {
            using (var s = Res("LICENSE.txt"))
            using (var r = new StreamReader(s, Encoding.UTF8)) return r.ReadToEnd();
        }

        public static bool IsInstalled { get { return File.Exists(Info.Exe); } }

        static void KillClipo()
        {
            foreach (var p in Process.GetProcessesByName("Clipo"))
            {
                try { p.Kill(); p.WaitForExit(4000); } catch { }
            }
        }

        static void DeleteFile(string p) { try { if (File.Exists(p)) File.Delete(p); } catch { } }

        public static bool WinVDisabledInExplorer()
        {
            using (var k = Registry.CurrentUser.OpenSubKey(Info.AdvKey))
            {
                var v = k == null ? null : k.GetValue("DisabledHotkeys") as string;
                return v != null && v.IndexOf('V') >= 0;
            }
        }

        // Remember whether *we* disabled Win+V in Explorer, so uninstall only reverts our own change
        public static bool FreedByUs()
        {
            using (var k = Registry.CurrentUser.OpenSubKey(Info.UninstKey))
            {
                var v = k == null ? null : k.GetValue("FreedWinV");
                return v is int && (int)v == 1;
            }
        }

        static void RestartExplorer()
        {
            foreach (var p in Process.GetProcessesByName("explorer"))
            {
                try { p.Kill(); p.WaitForExit(4000); } catch { }
            }
            Thread.Sleep(2000);
            if (Process.GetProcessesByName("explorer").Length == 0)
                Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"));
            Thread.Sleep(2500); // let the taskbar come back
        }

        public static void Install(Options o, Action<string> say)
        {
            say(L.S("st_stop"));
            KillClipo();

            say(L.S("st_copy"));
            Directory.CreateDirectory(Info.Dir);
            using (var s = Res("Clipo.exe"))
            using (var f = File.Create(Info.Exe)) s.CopyTo(f);
            using (var s = Res("LICENSE.txt"))
            using (var f = File.Create(Info.License)) s.CopyTo(f);
            string self = Assembly.GetExecutingAssembly().Location;
            if (!string.Equals(Path.GetFullPath(self), Path.GetFullPath(Info.Uninst), StringComparison.OrdinalIgnoreCase))
                File.Copy(self, Info.Uninst, true);

            say(L.S("st_lnk"));
            if (o.StartMenu) Shortcut.Create(Info.StartLnk, Info.Exe, L.S("lnk_desc")); else DeleteFile(Info.StartLnk);
            if (o.Desktop) Shortcut.Create(Info.DesktopLnk, Info.Exe, L.S("lnk_desc")); else DeleteFile(Info.DesktopLnk);

            say(L.S("st_auto"));
            using (var k = Registry.CurrentUser.CreateSubKey(Info.RunKey))
            {
                if (o.Autostart) k.SetValue("Clipo", "\"" + Info.Exe + "\" --autostart");
                else k.DeleteValue("Clipo", false);
            }

            bool freedByUs = FreedByUs();
            if (o.FreeWinV && !WinVDisabledInExplorer())
            {
                say(L.S("st_winv"));
                using (var k = Registry.CurrentUser.CreateSubKey(Info.AdvKey))
                {
                    var v = k.GetValue("DisabledHotkeys") as string;
                    k.SetValue("DisabledHotkeys", (v ?? "") + "V");
                }
                freedByUs = true;
                RestartExplorer();
            }

            say(L.S("st_reg"));
            long size = new FileInfo(Info.Exe).Length + new FileInfo(Info.Uninst).Length;
            using (var k = Registry.CurrentUser.CreateSubKey(Info.UninstKey))
            {
                k.SetValue("DisplayName", L.S("display"));
                k.SetValue("DisplayVersion", Info.Version);
                k.SetValue("Publisher", "kentaai");
                k.SetValue("DisplayIcon", Info.Exe + ",0");
                k.SetValue("InstallLocation", Info.Dir);
                k.SetValue("URLInfoAbout", "https://github.com/kentaai/clipo");
                k.SetValue("UninstallString", "\"" + Info.Uninst + "\" /uninstall");
                k.SetValue("QuietUninstallString", "\"" + Info.Uninst + "\" /uninstall /S");
                k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
                k.SetValue("EstimatedSize", (int)(size / 1024), RegistryValueKind.DWord);
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                k.SetValue("FreedWinV", freedByUs ? 1 : 0, RegistryValueKind.DWord);
            }
            say(L.S("st_done"));
        }

        public static void Uninstall(bool deleteData, Action<string> say)
        {
            say(L.S("st_stop2"));
            KillClipo();

            say(L.S("st_unlnk"));
            using (var k = Registry.CurrentUser.OpenSubKey(Info.RunKey, true))
                if (k != null) k.DeleteValue("Clipo", false);
            DeleteFile(Info.StartLnk);
            DeleteFile(Info.DesktopLnk);

            if (FreedByUs())
            {
                say(L.S("st_restore"));
                using (var k = Registry.CurrentUser.OpenSubKey(Info.AdvKey, true))
                    if (k != null)
                    {
                        var v = k.GetValue("DisabledHotkeys") as string;
                        if (v != null)
                        {
                            v = v.Replace("V", "");
                            if (v.Length == 0) k.DeleteValue("DisabledHotkeys", false);
                            else k.SetValue("DisabledHotkeys", v);
                        }
                    }
                RestartExplorer();
            }
            Registry.CurrentUser.DeleteSubKeyTree(Info.UninstKey, false);

            say(L.S("st_files"));
            DeleteFile(Info.Exe);
            DeleteFile(Info.License);
            if (deleteData)
            {
                try { if (Directory.Exists(Info.DataDir)) Directory.Delete(Info.DataDir, true); } catch { }
            }
            say(L.S("st_done"));
        }

        // A running uninstall.exe cannot delete itself — do it after exit.
        // rmdir without /s only removes the folder when it is empty.
        public static void FinishUninstall()
        {
            string self = Assembly.GetExecutingAssembly().Location;
            if (string.Equals(Path.GetFullPath(self), Path.GetFullPath(Info.Uninst), StringComparison.OrdinalIgnoreCase))
            {
                string cmd = "/c ping 127.0.0.1 -n 3 >nul & del /f /q \"" + Info.Uninst + "\" & rmdir \"" + Info.Dir + "\"";
                Process.Start(new ProcessStartInfo("cmd.exe", cmd) { CreateNoWindow = true, UseShellExecute = false, WindowStyle = ProcessWindowStyle.Hidden });
            }
            else
            {
                DeleteFile(Info.Uninst);
                try { Directory.Delete(Info.Dir, false); } catch { }
            }
        }
    }

    class Check
    {
        public bool Value;
        public Action Changed;
    }

    // ───────────── wizard window ─────────────
    class SetupWindow : Window
    {
        static SolidColorBrush B(string hex) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); b.Freeze(); return b; }
        static Color C(string hex) { return (Color)ColorConverter.ConvertFromString(hex); }

        static readonly Brush ShellBg = B("#FF1B1B22");
        static readonly Brush Stroke = B("#2EFFFFFF");
        static readonly Brush CardBg = B("#FF25252D");
        static readonly Brush KeyBg = B("#FF2C2C36");
        static readonly Brush Accent = B("#FF7C6CFF");
        static readonly Brush Fg1 = B("#FFEDEDF3");
        static readonly Brush Fg2 = B("#FF9C9CAE");
        static readonly Brush Fg3 = B("#FF6E6E82");
        static readonly Brush Danger = B("#FFE5485D");
        static readonly Brush Ok = B("#FF3DD68C");
        static readonly FontFamily Mdl2 = new FontFamily("Segoe MDL2 Assets");

        const string ResXaml = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <Style TargetType='ScrollBar'>
    <Setter Property='Width' Value='6'/>
    <Setter Property='MinWidth' Value='6'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ScrollBar'>
          <Track x:Name='PART_Track' IsDirectionReversed='True' Focusable='False'>
            <Track.Thumb>
              <Thumb Focusable='False'>
                <Thumb.Template>
                  <ControlTemplate TargetType='Thumb'><Border CornerRadius='3' Background='#40FFFFFF'/></ControlTemplate>
                </Thumb.Template>
              </Thumb>
            </Track.Thumb>
          </Track>
          <ControlTemplate.Triggers>
            <Trigger Property='IsEnabled' Value='False'><Setter TargetName='PART_Track' Property='Visibility' Value='Hidden'/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
  <Style TargetType='ToolTip'>
    <Setter Property='Foreground' Value='#FFEDEDF3'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ToolTip'>
          <Border Background='#FF2C2C36' BorderBrush='#FF3C3C48' BorderThickness='1' CornerRadius='6' Padding='9,5'><ContentPresenter/></Border>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
</ResourceDictionary>";

        readonly bool uninstallMode;
        Border pageHost;
        TextBlock headTitle, headSub;
        bool busy;

        public SetupWindow(bool uninstall)
        {
            uninstallMode = uninstall;
            Title = L.S(uninstall ? "w_uninstall" : "w_install");
            Width = 500;
            Height = uninstall ? 420 : 640;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontFamily = new FontFamily("Segoe UI");
            UseLayoutRounding = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Parse(ResXaml));
            try { Icon = BitmapFrame.Create(Engine.Res("clipo.ico")); } catch { }
            Closing += (s, e) => { if (busy) e.Cancel = true; };

            var root = new Grid { Margin = new Thickness(16) };
            root.Children.Add(new Border { CornerRadius = new CornerRadius(16), Background = ShellBg,
                Effect = new DropShadowEffect { BlurRadius = 26, ShadowDepth = 6, Direction = 270, Opacity = 0.55, Color = Colors.Black } });
            var shell = new Border { CornerRadius = new CornerRadius(16), Background = ShellBg, BorderBrush = Stroke,
                BorderThickness = new Thickness(1), Padding = new Thickness(22, 18, 22, 20) };
            root.Children.Add(shell);
            var dock = new DockPanel();
            shell.Child = dock;

            // header (drag it to move the window)
            var header = new DockPanel { Background = Brushes.Transparent, Margin = new Thickness(0, 0, 0, 16) };
            header.MouseLeftButtonDown += (s, e) => { try { DragMove(); } catch { } };
            DockPanel.SetDock(header, Dock.Top);
            var logo = new Border { Width = 42, Height = 42, CornerRadius = new CornerRadius(11),
                Background = new LinearGradientBrush(C("#FF7C6CFF"), C("#FF4FC3F7"), 45), Child = Glyph("", 19, Brushes.White) };
            DockPanel.SetDock(logo, Dock.Left);
            var close = new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(8), Background = Brushes.Transparent,
                Child = Glyph("", 11, Fg2), Cursor = Cursors.Hand, VerticalAlignment = VerticalAlignment.Top };
            close.MouseEnter += (s, e) => close.Background = B("#1CFFFFFF");
            close.MouseLeave += (s, e) => close.Background = Brushes.Transparent;
            close.MouseLeftButtonDown += (s, e) => e.Handled = true;
            close.MouseLeftButtonUp += (s, e) => { if (!busy) Close(); };
            DockPanel.SetDock(close, Dock.Right);
            var titles = new StackPanel { Margin = new Thickness(13, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            headTitle = new TextBlock { FontSize = 17, FontWeight = FontWeights.SemiBold, Foreground = Fg1 };
            headSub = new TextBlock { FontSize = 12, Foreground = Fg2, Margin = new Thickness(0, 2, 0, 0) };
            titles.Children.Add(headTitle);
            titles.Children.Add(headSub);
            header.Children.Add(logo);
            header.Children.Add(close);
            header.Children.Add(titles);
            dock.Children.Add(header);

            pageHost = new Border();
            dock.Children.Add(pageHost);
            Content = root;

            if (uninstall) ShowUninstall(); else ShowMain();
        }

        // ───────── building blocks ─────────
        static TextBlock Glyph(string g, double size, Brush fg)
        {
            return new TextBlock { Text = g, FontFamily = Mdl2, FontSize = size, Foreground = fg,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        }

        static TextBlock Label(string t, double top)
        {
            return new TextBlock { Text = t.ToUpper(CultureInfo.CurrentUICulture), FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = Fg3,
                Margin = new Thickness(2, top, 0, 8) };
        }

        static Border Button(string text, bool primary, Action click, Brush color)
        {
            var b = new Border { CornerRadius = new CornerRadius(9), Padding = new Thickness(20, 8, 20, 9), Margin = new Thickness(8, 0, 0, 0),
                Cursor = Cursors.Hand, Background = primary ? (color ?? Accent) : KeyBg,
                Child = new TextBlock { Text = text, FontSize = 13, FontWeight = primary ? FontWeights.SemiBold : FontWeights.Normal,
                    Foreground = primary ? Brushes.White : Fg1 } };
            b.MouseEnter += (s, e) => { if (b.IsEnabled) b.Opacity = 0.86; };
            b.MouseLeave += (s, e) => { if (b.IsEnabled) b.Opacity = 1; };
            b.MouseLeftButtonUp += (s, e) => { if (b.IsEnabled) click(); };
            return b;
        }

        static void SetEnabled(Border b, bool on) { b.IsEnabled = on; b.Opacity = on ? 1 : 0.4; }

        static FrameworkElement CheckRow(string title, string sub, bool initial, out Check chk)
        {
            var c = new Check { Value = initial };
            var box = new Border { Width = 20, Height = 20, CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1.5),
                VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 1, 12, 0) };
            var mark = Glyph("", 11, Brushes.White);
            box.Child = mark;
            Action paint = () =>
            {
                box.Background = c.Value ? Accent : Brushes.Transparent;
                box.BorderBrush = c.Value ? Accent : B("#FF4A4A58");
                mark.Visibility = c.Value ? Visibility.Visible : Visibility.Hidden;
            };
            paint();
            var row = new DockPanel { Background = Brushes.Transparent, Cursor = Cursors.Hand, Margin = new Thickness(0, 0, 0, 11) };
            DockPanel.SetDock(box, Dock.Left);
            row.Children.Add(box);
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = title, FontSize = 13.5, Foreground = Fg1 });
            if (sub != null)
                sp.Children.Add(new TextBlock { Text = sub, FontSize = 11.5, Foreground = Fg3, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
            row.Children.Add(sp);
            row.MouseLeftButtonUp += (s, e) => { c.Value = !c.Value; paint(); if (c.Changed != null) c.Changed(); };
            chk = c;
            return row;
        }

        static DockPanel Footer(FrameworkElement left, params Border[] buttons)
        {
            var f = new DockPanel { Margin = new Thickness(0, 14, 0, 0) };
            DockPanel.SetDock(f, Dock.Bottom);
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            DockPanel.SetDock(sp, Dock.Right);
            foreach (var b in buttons) sp.Children.Add(b);
            f.Children.Add(sp);
            if (left != null) f.Children.Add(left);
            return f;
        }

        // ───────── pages ─────────
        void ShowMain()
        {
            bool upgrade = Engine.IsInstalled;
            headTitle.Text = L.S(upgrade ? "title_update" : "title_install");
            headSub.Text = L.F("sub", Info.Version);

            var page = new DockPanel();
            var body = new StackPanel();

            body.Children.Add(Label(L.S("license"), 0));
            var licText = new TextBlock { Text = Engine.ReadLicense(), TextWrapping = TextWrapping.Wrap, FontSize = 11.5, Foreground = Fg2,
                Margin = new Thickness(14, 10, 10, 10) };
            var licScroll = new ScrollViewer { Content = licText, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 0, 4, 0) };
            body.Children.Add(new Border { Height = 132, CornerRadius = new CornerRadius(10), Background = CardBg, BorderBrush = B("#FF33333E"),
                BorderThickness = new Thickness(1), Child = licScroll, Margin = new Thickness(0, 0, 0, 12) });

            Check accept, auto, start, desk, winv;
            body.Children.Add(CheckRow(L.S("accept"), null, upgrade, out accept));

            body.Children.Add(Label(L.S("options"), 8));
            body.Children.Add(CheckRow(L.S("auto"), L.S("auto_sub"), true, out auto));
            body.Children.Add(CheckRow(L.S("startmenu"), null, true, out start));
            body.Children.Add(CheckRow(L.S("desktop"), null, false, out desk));
            bool needFree = !Engine.WinVDisabledInExplorer();
            var winvRow = CheckRow(L.S("winv"), L.S("winv_sub"), needFree, out winv);
            if (needFree) body.Children.Add(winvRow); // Win+V is already free — the option is not needed

            var path = new TextBlock { Text = L.F("folder", Info.Dir), FontSize = 11, Foreground = Fg3, VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = Info.Dir, Margin = new Thickness(2, 0, 8, 0) };
            Border installBtn = null;
            installBtn = Button(L.S(upgrade ? "update" : "install"), true, async () =>
            {
                var o = new Options { Autostart = auto.Value, StartMenu = start.Value, Desktop = desk.Value, FreeWinV = winv.Value };
                TextBlock status = ShowProgress(L.S(upgrade ? "updating" : "installing"));
                busy = true;
                try
                {
                    await Task.Run(() => Engine.Install(o, s => Dispatcher.BeginInvoke(new Action(() => status.Text = s))));
                    busy = false;
                    ShowDone();
                }
                catch (Exception ex)
                {
                    busy = false;
                    ShowError(L.S("err_install"), ex.Message);
                }
            }, null);
            SetEnabled(installBtn, accept.Value);
            accept.Changed = () => SetEnabled(installBtn, accept.Value);

            page.Children.Add(Footer(path, Button(L.S("cancel"), false, Close, null), installBtn));
            page.Children.Add(body);
            pageHost.Child = page;
        }

        TextBlock ShowProgress(string title)
        {
            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 10, 40) };
            sp.Children.Add(new TextBlock { Text = title, FontSize = 18, FontWeight = FontWeights.SemiBold, Foreground = Fg1, HorizontalAlignment = HorizontalAlignment.Center });
            var status = new TextBlock { Text = L.S("preparing"), FontSize = 12.5, Foreground = Fg2, HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 22) };
            sp.Children.Add(status);
            var track = new Border { Height = 5, CornerRadius = new CornerRadius(3), Background = CardBg, ClipToBounds = true, Width = 320 };
            var tt = new TranslateTransform();
            var bar = new Border { Width = 110, Height = 5, CornerRadius = new CornerRadius(3), HorizontalAlignment = HorizontalAlignment.Left,
                Background = new LinearGradientBrush(C("#FF7C6CFF"), C("#FF4FC3F7"), 0), RenderTransform = tt };
            track.Child = bar;
            sp.Children.Add(track);
            tt.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(-110, 320, TimeSpan.FromMilliseconds(1100))
                { RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } });
            pageHost.Child = sp;
            return status;
        }

        FrameworkElement BigIcon(string glyph, Brush color)
        {
            return new Border { Width = 72, Height = 72, CornerRadius = new CornerRadius(36), Background = color,
                HorizontalAlignment = HorizontalAlignment.Center, Child = Glyph(glyph, 30, Brushes.White), Margin = new Thickness(0, 0, 0, 18) };
        }

        void ShowDone()
        {
            var page = new DockPanel();
            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 6, 10) };
            sp.Children.Add(BigIcon("", Ok));
            sp.Children.Add(new TextBlock { Text = L.S("done_t"), FontSize = 20, FontWeight = FontWeights.SemiBold, Foreground = Fg1, HorizontalAlignment = HorizontalAlignment.Center });
            sp.Children.Add(new TextBlock { Text = L.S("done_s"), FontSize = 12.5, Foreground = Fg2, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 10, 0, 26) });
            Check run;
            var runRow = CheckRow(L.S("run_now"), null, true, out run);
            runRow.HorizontalAlignment = HorizontalAlignment.Center;
            sp.Children.Add(runRow);
            page.Children.Add(Footer(null, Button(L.S("finish"), true, () =>
            {
                if (run.Value) { try { Process.Start(Info.Exe); } catch { } }
                Close();
            }, null)));
            page.Children.Add(sp);
            pageHost.Child = page;
        }

        void ShowError(string title, string msg)
        {
            var page = new DockPanel();
            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 6, 10) };
            sp.Children.Add(BigIcon("", Danger));
            sp.Children.Add(new TextBlock { Text = title, FontSize = 19, FontWeight = FontWeights.SemiBold, Foreground = Fg1, HorizontalAlignment = HorizontalAlignment.Center });
            sp.Children.Add(new TextBox { Text = msg, IsReadOnly = true, Background = Brushes.Transparent, BorderThickness = new Thickness(0), FontSize = 12.5,
                Foreground = Fg2, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0) });
            page.Children.Add(Footer(null, Button(L.S("close"), false, Close, null)));
            page.Children.Add(sp);
            pageHost.Child = page;
        }

        void ShowUninstall()
        {
            headTitle.Text = L.S("w_uninstall");
            headSub.Text = L.F("un_sub", Info.Version);
            var page = new DockPanel();
            var body = new StackPanel { Margin = new Thickness(0, 6, 0, 0) };
            body.Children.Add(new TextBlock { Text = L.S("un_text") + (Engine.FreedByUs() ? L.S("un_winv") : ""),
                FontSize = 13, Foreground = Fg2, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 18) });
            Check data;
            body.Children.Add(CheckRow(L.S("un_data"), L.F("un_data_sub", Info.DataDir), false, out data));
            page.Children.Add(Footer(null, Button(L.S("cancel"), false, Close, null), Button(L.S("uninstall"), true, async () =>
            {
                TextBlock status = ShowProgress(L.S("uninstalling"));
                busy = true;
                bool del = data.Value;
                try
                {
                    await Task.Run(() => Engine.Uninstall(del, s => Dispatcher.BeginInvoke(new Action(() => status.Text = s))));
                    busy = false;
                    var p = new DockPanel();
                    var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                    sp.Children.Add(BigIcon("", Ok));
                    sp.Children.Add(new TextBlock { Text = L.S("un_done"), FontSize = 20, FontWeight = FontWeights.SemiBold, Foreground = Fg1, HorizontalAlignment = HorizontalAlignment.Center });
                    p.Children.Add(Footer(null, Button(L.S("close"), true, Close, null)));
                    p.Children.Add(sp);
                    pageHost.Child = p;
                }
                catch (Exception ex)
                {
                    busy = false;
                    ShowError(L.S("err_un"), ex.Message);
                }
            }, Danger)));
            page.Children.Add(body);
            pageHost.Child = page;
        }
    }

    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            bool uninstall = args.Any(a => a.Equals("/uninstall", StringComparison.OrdinalIgnoreCase));
            bool silent = args.Any(a => a.Equals("/S", StringComparison.OrdinalIgnoreCase) || a.Equals("/silent", StringComparison.OrdinalIgnoreCase));

            if (silent)
            {
                try
                {
                    if (uninstall) { Engine.Uninstall(false, s => { }); Engine.FinishUninstall(); }
                    else Engine.Install(new Options(), s => { });
                    return 0;
                }
                catch { return 1; }
            }

            var app = new Application();
            app.Run(new SetupWindow(uninstall));
            if (uninstall && !Engine.IsInstalled) Engine.FinishUninstall();
            return 0;
        }
    }
}
