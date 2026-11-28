// Clipo — clipboard history for Windows on Win+V.
// Build: build.bat (csc from .NET Framework 4, C# 5).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using WF = System.Windows.Forms;
using SD = System.Drawing;
using Ellipse = System.Windows.Shapes.Ellipse;

[assembly: System.Reflection.AssemblyTitle("Clipo — Clipboard History")]
[assembly: System.Reflection.AssemblyProduct("Clipo")]
[assembly: System.Reflection.AssemblyCopyright("© 2026 kentaai. MIT License")]
[assembly: System.Reflection.AssemblyVersion("1.2.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.2.0.0")]

namespace Clipo
{
    // ───────────────────────── localization ─────────────────────────
    // Every UI string lives here: { English, Russian, Chinese (Simplified) }.
    static class L
    {
        public static string Lang = "en";

        static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]>
        {
            { "title", new[] { "Clipboard", "Буфер обмена", "剪贴板" } },
            { "settings", new[] { "Settings", "Настройки", "设置" } },
            { "pause", new[] { "Pause recording", "Приостановить запись", "暂停记录" } },
            { "resume", new[] { "Resume recording", "Возобновить запись", "恢复记录" } },
            { "clear_tip", new[] { "Clear history (pinned items stay)", "Очистить историю (закреплённое останется)", "清除历史（保留已固定项）" } },
            { "search", new[] { "Search history…", "Поиск по истории…", "搜索历史…" } },
            { "tab_all", new[] { "All", "Все", "全部" } },
            { "tab_text", new[] { "Text", "Текст", "文本" } },
            { "tab_img", new[] { "Images", "Картинки", "图片" } },
            { "tab_pin", new[] { "Pinned", "Закреплённые", "已固定" } },
            { "tab_tip", new[] { "Tab — next tab", "Tab — следующая вкладка", "Tab — 下一个标签" } },
            { "grip_tip", new[] { "Drag to change the scale", "Потяните, чтобы изменить масштаб", "拖动以调整缩放" } },
            { "scale_n", new[] { "Scale {0}%", "Масштаб {0}%", "缩放 {0}%" } },
            { "toast_tip", new[] { "Show in folder", "Показать в папке", "在文件夹中显示" } },
            { "hint_paste", new[] { "paste", "вставить", "粘贴" } },
            { "hint_save", new[] { "to folder", "в папку", "保存" } },
            { "hint_pin", new[] { "pin", "закрепить", "固定" } },
            { "pin_tip", new[] { "Pin (Ctrl+P)", "Закрепить (Ctrl+P)", "固定 (Ctrl+P)" } },
            { "unpin_tip", new[] { "Unpin (Ctrl+P)", "Открепить (Ctrl+P)", "取消固定 (Ctrl+P)" } },
            { "save_tip", new[] { "Save to folder (Ctrl+S)", "Сохранить в папку (Ctrl+S)", "保存到文件夹 (Ctrl+S)" } },
            { "del_tip", new[] { "Delete (Del)", "Удалить (Del)", "删除 (Del)" } },
            { "and_more", new[] { "and {0} more", "и ещё {0}", "还有 {0} 个" } },
            { "chars", new[] { "{0} chars", "{0} симв.", "{0} 字符" } },
            { "just_now", new[] { "just now", "только что", "刚刚" } },
            { "min_ago", new[] { "{0} min ago", "{0} мин назад", "{0} 分钟前" } },
            { "today", new[] { "today, {0}", "сегодня, {0}", "今天 {0}" } },
            { "yesterday", new[] { "yesterday, {0}", "вчера, {0}", "昨天 {0}" } },
            { "empty_t", new[] { "Nothing here yet", "Здесь пока пусто", "暂无内容" } },
            { "empty_s", new[] { "Copy some text, an image or a file —\nit will show up in this list", "Скопируйте текст, картинку или файл —\nони появятся в этом списке", "复制文本、图片或文件，\n它们会出现在这里" } },
            { "nf_t", new[] { "Nothing found", "Ничего не найдено", "未找到" } },
            { "nf_s", new[] { "Try a different search", "Попробуйте другой запрос", "换个关键词试试" } },
            { "nopin_t", new[] { "No pinned items", "Нет закреплённых", "没有已固定的项目" } },
            { "nopin_s", new[] { "Hover an item and click the pin,\nor select it and press Ctrl+P", "Наведите на запись и нажмите булавку\nили выберите её и нажмите Ctrl+P", "将鼠标悬停在项目上并点击图钉，\n或选中后按 Ctrl+P" } },
            { "tabempty_t", new[] { "This tab is empty", "В этой вкладке пусто", "此标签为空" } },
            { "tabempty_s", new[] { "Press Tab to switch tabs", "Нажмите Tab, чтобы переключить вкладку", "按 Tab 切换标签" } },
            { "clear_again", new[] { "Click again to clear", "Нажмите ещё раз, чтобы очистить", "再次点击以清除" } },
            { "paused", new[] { "Recording paused", "Запись на паузе", "记录已暂停" } },
            { "bal_winv_t", new[] { "Win+V is taken by another program", "Win+V занят другой программой", "Win+V 已被其他程序占用" } },
            { "bal_winv_s", new[] { "Clipo opens with Ctrl+Shift+V", "Clipo открывается по Ctrl+Shift+V", "Clipo 将使用 Ctrl+Shift+V 打开" } },
            { "bal_hk_t", new[] { "Save hotkey is taken", "Клавиша сохранения занята", "保存快捷键已被占用" } },
            { "bal_hk_s", new[] { "{0} is already used by another program. Choose another one in Clipo settings.", "{0} уже используется другой программой. Выберите другую в настройках Clipo.", "{0} 已被其他程序使用。请在 Clipo 设置中选择其他快捷键。" } },
            { "bal_run_t", new[] { "Clipo is running", "Clipo работает", "Clipo 正在运行" } },
            { "bal_run_s", new[] { "Press Win+V to open your clipboard history", "Нажмите Win+V, чтобы открыть историю буфера обмена", "按 Win+V 打开剪贴板历史" } },
            { "nothing_save", new[] { "History is empty — nothing to save", "История пуста — нечего сохранять", "历史为空，没有可保存的内容" } },
            { "saved_t", new[] { "Saved to folder", "Сохранено в папку", "已保存到文件夹" } },
            { "saved_click", new[] { "Click to show", "Нажмите, чтобы показать", "点击查看" } },
            { "saved_n", new[] { "Saved: {0}", "Сохранено: {0}", "已保存：{0}" } },
            { "savefail_t", new[] { "Could not save", "Не удалось сохранить", "保存失败" } },
            { "savefail_n", new[] { "Could not save: {0}", "Не удалось сохранить: {0}", "保存失败：{0}" } },
            { "clip_fail", new[] { "Could not write to the clipboard — please try again", "Не удалось записать в буфер обмена — попробуйте ещё раз", "无法写入剪贴板，请重试" } },
            { "src_gone", new[] { "The source files no longer exist", "Исходных файлов больше нет на диске", "源文件已不存在" } },
            { "fname_text", new[] { "Text", "Текст", "文本" } },
            { "fname_img", new[] { "Image", "Картинка", "图片" } },
            { "tray_tip", new[] { "Clipo — clipboard history ({0})", "Clipo — история буфера ({0})", "Clipo — 剪贴板历史 ({0})" } },
            { "tray_paused", new[] { "Clipo — recording paused", "Clipo — запись на паузе", "Clipo — 记录已暂停" } },
            { "m_open", new[] { "Open history", "Открыть историю", "打开历史" } },
            { "m_settings", new[] { "Settings…", "Настройки…", "设置…" } },
            { "m_folder", new[] { "Open save folder", "Открыть папку сохранений", "打开保存文件夹" } },
            { "m_auto", new[] { "Start with Windows", "Запускать вместе с Windows", "开机自启" } },
            { "m_cursor", new[] { "Open near the cursor", "Открывать рядом с курсором", "在光标附近打开" } },
            { "m_clear", new[] { "Clear history (except pinned)", "Очистить историю (кроме закреплённых)", "清除历史（保留已固定）" } },
            { "m_exit", new[] { "Exit", "Выход", "退出" } },
            { "hk_off", new[] { "Off", "Выключено", "已关闭" } },
            { "key_space", new[] { "Space", "Пробел", "空格" } },
            { "pick_title", new[] { "Folder for saved clipboard items", "Папка для сохранения из буфера", "剪贴板保存文件夹" } },
            { "pick_ok", new[] { "Select folder", "Выбрать папку", "选择文件夹" } },
            { "s_wtitle", new[] { "Clipo Settings", "Настройки Clipo", "Clipo 设置" } },
            { "s_sub", new[] { "Changes apply instantly", "Изменения применяются сразу", "更改立即生效" } },
            { "s_close", new[] { "Close (Esc)", "Закрыть (Esc)", "关闭 (Esc)" } },
            { "s_lang", new[] { "Language", "Язык", "语言" } },
            { "s_save", new[] { "Save to folder", "Сохранение в папку", "保存到文件夹" } },
            { "s_openf", new[] { "Open folder", "Открыть папку", "打开文件夹" } },
            { "s_browse", new[] { "Browse…", "Обзор…", "浏览…" } },
            { "s_hotkey", new[] { "Hotkey", "Горячая клавиша", "快捷键" } },
            { "s_hk_off_tip", new[] { "Turn the hotkey off", "Выключить горячую клавишу", "关闭快捷键" } },
            { "s_hk_tip", new[] { "Click and press a new shortcut", "Нажмите и введите новое сочетание", "点击后按下新的快捷键" } },
            { "s_hk_hint", new[] { "The hotkey saves the most recently copied item. In the clipboard window use Ctrl+S or the floppy button on a card. Text is saved as .txt, images as .png, files are copied.",
                "Клавиша сохраняет последнее скопированное. В окне буфера — Ctrl+S или кнопка дискеты на карточке. Текст сохраняется в .txt, картинки — в .png, файлы копируются.",
                "快捷键会保存最近复制的内容。在剪贴板窗口中可按 Ctrl+S 或点击卡片上的保存按钮。文本保存为 .txt，图片保存为 .png，文件会被复制。" } },
            { "s_hk_press", new[] { "Press a shortcut…", "Нажмите сочетание…", "请按下快捷键…" } },
            { "s_hk_busy", new[] { "This shortcut is already used by another program — choose another one.", "Это сочетание уже занято другой программой — выберите другое.", "该快捷键已被其他程序占用，请选择其他组合。" } },
            { "s_hk_mod", new[] { "Use at least one of Ctrl, Alt or Win.", "Нужен хотя бы один из модификаторов: Ctrl, Alt или Win.", "至少需要 Ctrl、Alt 或 Win 之一。" } },
            { "s_scale", new[] { "Window scale", "Масштаб окна", "窗口缩放" } },
            { "s_scale_hint", new[] { "You can also drag the bottom-left or bottom-right corner of the clipboard window.", "Можно и мышью — потяните за уголок внизу слева или справа в окне буфера.", "也可以拖动剪贴板窗口的左下角或右下角来调整。" } },
            { "s_theme", new[] { "Appearance", "Оформление", "外观" } },
            { "s_hex_tip", new[] { "Color as #RRGGBB — type it and press Enter", "Цвет в формате #RRGGBB — введите и нажмите Enter", "以 #RRGGBB 格式输入颜色后按 Enter" } },
            { "s_bright", new[] { "Brightness", "Яркость", "亮度" } },
            { "s_dark", new[] { "Dark", "Тёмная", "深色" } },
            { "s_light", new[] { "Light", "Светлая", "浅色" } },
            { "s_presets", new[] { "Presets", "Готовые цвета", "预设颜色" } },
            { "s_reset", new[] { "Reset", "Сбросить", "重置" } },
            { "s_reset_tip", new[] { "Restore the default look", "Вернуть оформление по умолчанию", "恢复默认外观" } },
            { "s_done", new[] { "Done", "Готово", "完成" } },
        };

        static int Idx { get { return Lang == "ru" ? 1 : Lang == "zh" ? 2 : 0; } }

        public static string S(string key)
        {
            string[] v;
            if (!T.TryGetValue(key, out v)) return key;
            return v[Idx] ?? v[0];
        }

        public static string F(string key, params object[] args) { return string.Format(S(key), args); }

        public static CultureInfo Culture
        {
            get { return new CultureInfo(Lang == "ru" ? "ru-RU" : Lang == "zh" ? "zh-CN" : "en-US"); }
        }

        public static string Detect()
        {
            string c = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            return c == "ru" ? "ru" : c == "zh" ? "zh" : "en";
        }

        static string RuPlural(int n, string one, string few, string many)
        {
            int m10 = n % 10, m100 = n % 100;
            return (m10 == 1 && m100 != 11) ? one : (m10 >= 2 && m10 <= 4 && (m100 < 12 || m100 > 14)) ? few : many;
        }

        public static string Records(int n)
        {
            string num = n.ToString("N0", Culture);
            if (Lang == "ru") return num + " " + RuPlural(n, "запись", "записи", "записей");
            if (Lang == "zh") return num + " 条记录";
            return num + (n == 1 ? " item" : " items");
        }

        public static string Objects(int n)
        {
            if (Lang == "ru") return n + " " + RuPlural(n, "объект", "объекта", "объектов");
            if (Lang == "zh") return n + " 个项目";
            return n + (n == 1 ? " item" : " items");
        }

        public static string DateFormat(bool sameYear)
        {
            if (Lang == "zh") return sameYear ? "M月d日 HH:mm" : "yyyy年M月d日";
            return sameYear ? "d MMM, HH:mm" : "d MMM yyyy";
        }
    }

    static class Native
    {
        [DllImport("user32.dll", SetLastError = true)] public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool AddClipboardFormatListener(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern bool RemoveClipboardFormatListener(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool AllowSetForegroundWindow(int pid);
        [DllImport("user32.dll")] public static extern IntPtr GetClipboardOwner();
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vk);
        [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
        [DllImport("user32.dll")] public static extern bool GetGUIThreadInfo(uint tid, ref GUITHREADINFO info);
        [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr h, ref POINT p);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern uint RegisterClipboardFormat(string name);
        [DllImport("user32.dll")] public static extern bool IsClipboardFormatAvailable(uint fmt);
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
        [DllImport("user32.dll")] public static extern bool AttachThreadInput(uint a, uint b, bool attach);
        [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();

        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)]
        public struct GUITHREADINFO
        {
            public int cbSize, flags;
            public IntPtr hwndActive, hwndFocus, hwndCapture, hwndMenuOwner, hwndMoveSize, hwndCaret;
            public RECT rcCaret;
        }
    }

    [DataContract]
    public class ClipItem
    {
        [DataMember] public string Id;
        [DataMember] public int Kind;          // 0 text, 1 image, 2 files
        [DataMember] public string Text;
        [DataMember] public string[] Files;
        [DataMember] public string Hash;
        [DataMember] public DateTime Time;
        [DataMember] public string Source;
        [DataMember] public bool Pinned;
        [DataMember] public int ImgW;
        [DataMember] public int ImgH;
        public string ImagePath { get { return Path.Combine(Store.ImgDir, Id + ".png"); } }
    }

    [DataContract]
    public class Settings
    {
        [DataMember] public double UiScale;       // absolute window scale (1.2 = 120%)
        [DataMember] public bool HasPos;          // the window was dragged — reopen at the same place
        [DataMember] public double PosX, PosY;    // in DIPs
        [DataMember] public string SaveDir;       // null — Documents\Clipo
        [DataMember] public uint SaveMods;        // modifiers of the global save hotkey
        [DataMember] public uint SaveVk;          // 0 — off
        [DataMember] public double Hue, Sat, Val; // theme color (HSV)
        [DataMember] public bool Light;           // light theme
        [DataMember] public string Lang;          // "en" | "ru" | "zh"; null — system language

        public Settings() { Init(); }
        [OnDeserializing] void OnDeser(StreamingContext c) { Init(); }
        void Init()
        {
            UiScale = 1.2;
            SaveMods = 2 | 1; SaveVk = 0x53; // Ctrl+Alt+S
            Lang = null;
            ResetTheme();
        }
        public void ResetTheme() { Hue = 246; Sat = 0.58; Val = 1; Light = false; }
        public static string DefaultSaveDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Clipo"); }
        }
        public string SaveFolder { get { return string.IsNullOrWhiteSpace(SaveDir) ? DefaultSaveDir : SaveDir; } }
    }

    static class Store
    {
        // CLIPO_HOME lets you keep data elsewhere (portable use, demos)
        public static readonly string Dir = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("CLIPO_HOME"))
            ? Environment.GetEnvironmentVariable("CLIPO_HOME")
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Clipo");
        public static readonly string ImgDir = Path.Combine(Dir, "img");
        static string DbPath { get { return Path.Combine(Dir, "history.json"); } }
        static string SettingsPath { get { return Path.Combine(Dir, "settings.json"); } }

        public static Settings LoadSettings()
        {
            try
            {
                if (File.Exists(SettingsPath))
                    using (var fs = File.OpenRead(SettingsPath))
                    {
                        var s = (Settings)new DataContractJsonSerializer(typeof(Settings)).ReadObject(fs);
                        if (s != null)
                        {
                            if (s.UiScale < 0.8 || s.UiScale > 2.0) s.UiScale = 1.2;
                            return s;
                        }
                    }
            }
            catch (Exception ex) { Log("settings", ex); }
            return new Settings();
        }

        public static void SaveSettings(Settings s)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                using (var fs = File.Create(SettingsPath))
                    new DataContractJsonSerializer(typeof(Settings)).WriteObject(fs, s);
            }
            catch (Exception ex) { Log("settings-save", ex); }
        }

        public static List<ClipItem> Load()
        {
            Directory.CreateDirectory(ImgDir);
            List<ClipItem> list = null;
            try
            {
                if (File.Exists(DbPath))
                    using (var fs = File.OpenRead(DbPath))
                        list = (List<ClipItem>)new DataContractJsonSerializer(typeof(List<ClipItem>)).ReadObject(fs);
            }
            catch (Exception ex)
            {
                Log("load", ex);
                try { File.Copy(DbPath, DbPath + ".bad", true); } catch { }
                try
                {
                    if (File.Exists(DbPath + ".bak"))
                        using (var fs = File.OpenRead(DbPath + ".bak"))
                            list = (List<ClipItem>)new DataContractJsonSerializer(typeof(List<ClipItem>)).ReadObject(fs);
                }
                catch (Exception ex2) { Log("load-bak", ex2); }
            }
            if (list == null) list = new List<ClipItem>();
            list = list.Where(i => i != null && i.Id != null
                && (i.Kind != 0 || i.Text != null)
                && (i.Kind != 1 || File.Exists(i.ImagePath))
                && (i.Kind != 2 || i.Files != null)).ToList();
            var ids = new HashSet<string>(list.Select(i => i.Id));
            foreach (var f in Directory.GetFiles(ImgDir, "*.png"))
                if (!ids.Contains(Path.GetFileNameWithoutExtension(f))) { try { File.Delete(f); } catch { } }
            return list;
        }

        // Write to a temp file, flush to disk, then swap — survives a sudden reboot
        public static void Save(List<ClipItem> items)
        {
            Directory.CreateDirectory(Dir);
            string tmp = DbPath + ".tmp";
            using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                new DataContractJsonSerializer(typeof(List<ClipItem>)).WriteObject(fs, items);
                fs.Flush(true);
            }
            if (File.Exists(DbPath)) File.Replace(tmp, DbPath, DbPath + ".bak"); else File.Move(tmp, DbPath);
        }

        public static void Log(string what, Exception ex)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                string p = Path.Combine(Dir, "log.txt");
                if (File.Exists(p) && new FileInfo(p).Length > 512 * 1024) File.Delete(p);
                File.AppendAllText(p, DateTime.Now.ToString("s") + " " + what + ": " + ex + "\r\n");
            }
            catch { }
        }
    }

    static class Autostart
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        static string Exe { get { return Process.GetCurrentProcess().MainModule.FileName; } }
        public static bool IsOn
        {
            get
            {
                using (var k = Registry.CurrentUser.OpenSubKey(RunKey))
                    return k != null && k.GetValue("Clipo") != null;
            }
        }
        public static void Set(bool on)
        {
            using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (on) k.SetValue("Clipo", "\"" + Exe + "\" --autostart");
                else k.DeleteValue("Clipo", false);
            }
        }
    }

    // ───────────────────────── color & theme ─────────────────────────

    static class ColorMath
    {
        static byte B8(double x) { return (byte)Math.Max(0, Math.Min(255, Math.Round(x * 255))); }

        public static Color Hsv(double h, double s, double v)
        {
            h = ((h % 360) + 360) % 360;
            s = Math.Max(0, Math.Min(1, s)); v = Math.Max(0, Math.Min(1, v));
            double c = v * s, x = c * (1 - Math.Abs((h / 60) % 2 - 1)), m = v - c, r = 0, g = 0, b = 0;
            if (h < 60) { r = c; g = x; }
            else if (h < 120) { r = x; g = c; }
            else if (h < 180) { g = c; b = x; }
            else if (h < 240) { g = x; b = c; }
            else if (h < 300) { r = x; b = c; }
            else { r = c; b = x; }
            return Color.FromRgb(B8(r + m), B8(g + m), B8(b + m));
        }

        public static Color Hsl(double h, double s, double l)
        {
            l = Math.Max(0, Math.Min(1, l)); s = Math.Max(0, Math.Min(1, s));
            double v = l + s * Math.Min(l, 1 - l);
            double sv = v == 0 ? 0 : 2 * (1 - l / v);
            return Hsv(h, sv, v);
        }

        public static void ToHsv(Color c, out double h, out double s, out double v)
        {
            double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0;
            double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min;
            v = max;
            s = max == 0 ? 0 : d / max;
            if (d == 0) h = 0;
            else if (max == r) h = 60 * (((g - b) / d) % 6);
            else if (max == g) h = 60 * ((b - r) / d + 2);
            else h = 60 * ((r - g) / d + 4);
            if (h < 0) h += 360;
        }

        public static Color Mix(Color a, Color b, double t)
        {
            return Color.FromRgb((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
        }

        public static Color WithA(Color c, byte a) { return Color.FromArgb(a, c.R, c.G, c.B); }

        static double Lin(byte x) { double v = x / 255.0; return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4); }
        public static double Lum(Color c) { return 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B); }

        public static string Hex(Color c) { return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"); }
        public static SD.Color ToSD(Color c) { return SD.Color.FromArgb(c.A, c.R, c.G, c.B); }
    }

    // All UI brushes are shared mutable objects: Apply() changes their colors and every window repaints at once.
    static class Theme
    {
        static SolidColorBrush NB() { return new SolidColorBrush(Colors.Black); }
        public static readonly SolidColorBrush ShellBg = NB(), ShellSolid = NB(), Stroke = NB(), CardBg = NB(), CardHover = NB(), CardSel = NB(),
            Accent = NB(), AccentSoft = NB(), OnAccent = NB(), FieldFocus = NB(), FieldBorder = NB(), Fg1 = NB(), Fg2 = NB(), Fg3 = NB(),
            ChipBg = NB(), KeyBg = NB(), HoverFill = NB(), ImgBg = NB(), Thumb = NB(), Danger = NB(), Warn = NB(), Ok = NB(),
            ToastBg = NB(), ToastFg = NB(), TipBg = NB(), TipStroke = NB();
        public static Color Logo1 = Colors.Black, Logo2 = Colors.Black;
        public static double ShadowOpacity = 0.55;
        public static event Action Changed;

        // Logos get a fresh frozen gradient on every change (editing stops of a shared gradient does not always repaint).
        static readonly List<WeakReference> logos = new List<WeakReference>();
        public static void RegisterLogo(Border b) { logos.Add(new WeakReference(b)); b.Background = MakeLogoBrush(); }
        static Brush MakeLogoBrush()
        {
            var br = new LinearGradientBrush(Logo1, Logo2, 45);
            br.Freeze();
            return br;
        }
        static void RepaintLogos()
        {
            logos.RemoveAll(w => !w.IsAlive);
            var br = MakeLogoBrush();
            foreach (var w in logos) { var b = w.Target as Border; if (b != null) b.Background = br; }
        }

        static Color Rgb(byte r, byte g, byte b) { return Color.FromRgb(r, g, b); }

        // h — hue, s — saturation, v — brightness of the chosen color; light — light theme.
        // "Easy on the eyes" rules: the background is always muted (saturation ≤ 0.38 / 0.55, lightness near the ends
        // of the scale), the accent keeps a constant lightness, text is almost neutral with a slight tint.
        public static void Apply(double h, double s, double v, bool light)
        {
            double bgL, bgS, cardL, hovL, keyL;
            if (!light)
            {
                bgL = 0.075 + 0.06 * v; bgS = Math.Min(0.38, s * 0.42);
                cardL = bgL + 0.05; hovL = bgL + 0.085; keyL = bgL + 0.095;
            }
            else
            {
                bgL = 0.915 + 0.045 * v; bgS = Math.Min(0.55, s * 0.6);
                cardL = Math.Min(0.995, bgL + 0.05); hovL = cardL - 0.035; keyL = bgL - 0.075;
            }
            Color bg = ColorMath.Hsl(h, bgS, bgL);
            ShellSolid.Color = bg;
            ShellBg.Color = ColorMath.WithA(bg, 0xF7);
            CardBg.Color = ColorMath.Hsl(h, bgS * 0.9, cardL);
            CardHover.Color = ColorMath.Hsl(h, bgS * 0.9, hovL);
            ChipBg.Color = CardBg.Color;
            KeyBg.Color = ColorMath.Hsl(h, bgS * 0.8, keyL);

            double aS = s < 0.04 ? 0 : Math.Min(0.95, 0.40 + 0.55 * s);
            double aL = (light ? 0.50 : 0.67) - (1 - v) * 0.12;
            Color acc = ColorMath.Hsl(h, aS, aL);
            Accent.Color = acc;
            AccentSoft.Color = ColorMath.Hsl(h, aS, light ? aL - 0.08 : Math.Min(0.86, aL + 0.12));
            double lum = ColorMath.Lum(acc);
            OnAccent.Color = 1.05 / (lum + 0.05) >= 2.6 ? Colors.White : Rgb(0x16, 0x16, 0x1C);
            FieldFocus.Color = ColorMath.WithA(acc, 0xB4);
            CardSel.Color = ColorMath.Mix(CardBg.Color, acc, light ? 0.14 : 0.20);

            if (light)
            {
                Fg1.Color = ColorMath.Hsl(h, Math.Min(0.30, s * 0.4), 0.14);
                Fg2.Color = ColorMath.Hsl(h, Math.Min(0.14, s * 0.2), 0.38);
                Fg3.Color = ColorMath.Hsl(h, Math.Min(0.12, s * 0.16), 0.54);
                Stroke.Color = Color.FromArgb(0x26, 0, 0, 0);
                FieldBorder.Color = Color.FromArgb(0x30, 0, 0, 0);
                HoverFill.Color = Color.FromArgb(0x14, 0, 0, 0);
                ImgBg.Color = Color.FromArgb(0x10, 0, 0, 0);
                Thumb.Color = Color.FromArgb(0x48, 0, 0, 0);
                Danger.Color = Rgb(0xD3, 0x2F, 0x45); Warn.Color = Rgb(0xC2, 0x6A, 0x00); Ok.Color = Rgb(0x1E, 0x9E, 0x62);
            }
            else
            {
                Fg1.Color = ColorMath.Hsl(h, Math.Min(0.25, s * 0.3), 0.93);
                Fg2.Color = ColorMath.Hsl(h, Math.Min(0.15, s * 0.2), 0.68);
                Fg3.Color = ColorMath.Hsl(h, Math.Min(0.12, s * 0.15), 0.50);
                Stroke.Color = Color.FromArgb(0x2E, 255, 255, 255);
                FieldBorder.Color = Color.FromArgb(0x22, 255, 255, 255);
                HoverFill.Color = Color.FromArgb(0x1C, 255, 255, 255);
                ImgBg.Color = Color.FromArgb(0x14, 255, 255, 255);
                Thumb.Color = Color.FromArgb(0x40, 255, 255, 255);
                Danger.Color = Rgb(0xFF, 0x6B, 0x7A); Warn.Color = Rgb(0xFF, 0xB5, 0x47); Ok.Color = Rgb(0x3D, 0xD6, 0x8C);
            }
            ToastBg.Color = Fg1.Color;
            ToastFg.Color = bg;
            TipBg.Color = KeyBg.Color;
            TipStroke.Color = ColorMath.Mix(KeyBg.Color, Fg3.Color, 0.35);
            Logo1 = ColorMath.Hsl(h, aS, light ? 0.55 : 0.64);
            Logo2 = ColorMath.Hsl((h + 38) % 360, aS, light ? 0.55 : 0.62);
            ShadowOpacity = light ? 0.22 : 0.55;
            RepaintLogos();
            if (Changed != null) Changed();
        }
    }

    static class IconMaker
    {
        static SD.Drawing2D.GraphicsPath RoundRect(SD.RectangleF r, float rad)
        {
            var p = new SD.Drawing2D.GraphicsPath();
            float d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static SD.Bitmap Draw(int s, SD.Color c1, SD.Color c2)
        {
            var bmp = new SD.Bitmap(s, s, SD.Imaging.PixelFormat.Format32bppArgb);
            using (var g = SD.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SD.Drawing2D.SmoothingMode.AntiAlias;
                g.PixelOffsetMode = SD.Drawing2D.PixelOffsetMode.HighQuality;
                float f = s;
                using (var path = RoundRect(new SD.RectangleF(f * 0.02f, f * 0.02f, f * 0.96f, f * 0.96f), f * 0.24f))
                using (var br = new SD.Drawing2D.LinearGradientBrush(new SD.RectangleF(0, 0, f, f), c1, c2, 45f))
                    g.FillPath(br, path);
                float pw = Math.Max(1.3f, f * 0.075f);
                using (var pen = new SD.Pen(SD.Color.White, pw))
                {
                    pen.LineJoin = SD.Drawing2D.LineJoin.Round;
                    using (var board = RoundRect(new SD.RectangleF(f * 0.27f, f * 0.24f, f * 0.46f, f * 0.56f), f * 0.08f))
                        g.DrawPath(pen, board);
                    pen.StartCap = SD.Drawing2D.LineCap.Round;
                    pen.EndCap = SD.Drawing2D.LineCap.Round;
                    if (s >= 24)
                    {
                        g.DrawLine(pen, f * 0.37f, f * 0.50f, f * 0.63f, f * 0.50f);
                        g.DrawLine(pen, f * 0.37f, f * 0.64f, f * 0.55f, f * 0.64f);
                    }
                    else g.DrawLine(pen, f * 0.38f, f * 0.56f, f * 0.62f, f * 0.56f);
                }
                using (var white = new SD.SolidBrush(SD.Color.White))
                using (var clip = RoundRect(new SD.RectangleF(f * 0.37f, f * 0.15f, f * 0.26f, f * 0.16f), f * 0.05f))
                    g.FillPath(white, clip);
            }
            return bmp;
        }

        static readonly SD.Color DefA = SD.Color.FromArgb(255, 124, 108, 255), DefB = SD.Color.FromArgb(255, 79, 195, 247);

        public static SD.Icon MakeIcon(int s, SD.Color c1, SD.Color c2)
        {
            using (var b = Draw(s, c1, c2))
            {
                IntPtr h = b.GetHicon();
                var ic = (SD.Icon)SD.Icon.FromHandle(h).Clone();
                Native.DestroyIcon(h);
                return ic;
            }
        }

        // Writes a multi-size .ico (PNG-compressed entries) — used once at build time
        public static void SaveIco(string path)
        {
            int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 128, 256 };
            var pngs = new List<byte[]>();
            foreach (int sz in sizes)
                using (var b = Draw(sz, DefA, DefB))
                using (var ms = new MemoryStream())
                {
                    b.Save(ms, SD.Imaging.ImageFormat.Png);
                    pngs.Add(ms.ToArray());
                }
            using (var fs = File.Create(path))
            using (var w = new BinaryWriter(fs))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
                int offset = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++)
                {
                    byte d = (byte)(sizes[i] >= 256 ? 0 : sizes[i]);
                    w.Write(d); w.Write(d); w.Write((byte)0); w.Write((byte)0);
                    w.Write((short)1); w.Write((short)32);
                    w.Write(pngs[i].Length); w.Write(offset);
                    offset += pngs[i].Length;
                }
                foreach (var p in pngs) w.Write(p);
            }
        }
    }

    class ThemedColors : WF.ProfessionalColorTable
    {
        static SD.Color C(SolidColorBrush b) { return ColorMath.ToSD(b.Color); }
        public override SD.Color ToolStripDropDownBackground { get { return C(Theme.ShellSolid); } }
        public override SD.Color ImageMarginGradientBegin { get { return C(Theme.ShellSolid); } }
        public override SD.Color ImageMarginGradientMiddle { get { return C(Theme.ShellSolid); } }
        public override SD.Color ImageMarginGradientEnd { get { return C(Theme.ShellSolid); } }
        public override SD.Color MenuBorder { get { return C(Theme.KeyBg); } }
        public override SD.Color MenuItemBorder { get { return C(Theme.CardSel); } }
        public override SD.Color MenuItemSelected { get { return C(Theme.CardSel); } }
        public override SD.Color MenuItemSelectedGradientBegin { get { return C(Theme.CardSel); } }
        public override SD.Color MenuItemSelectedGradientEnd { get { return C(Theme.CardSel); } }
        public override SD.Color SeparatorDark { get { return C(Theme.KeyBg); } }
        public override SD.Color SeparatorLight { get { return C(Theme.ShellSolid); } }
        public override SD.Color CheckBackground { get { return C(Theme.Accent); } }
        public override SD.Color CheckSelectedBackground { get { return C(Theme.Accent); } }
        public override SD.Color CheckPressedBackground { get { return C(Theme.Accent); } }
    }

    class ThemedRenderer : WF.ToolStripProfessionalRenderer
    {
        public ThemedRenderer() : base(new ThemedColors()) { RoundedEdges = false; }
        protected override void OnRenderToolStripBackground(WF.ToolStripRenderEventArgs e)
        {
            using (var b = new SD.SolidBrush(ColorMath.ToSD(Theme.ShellSolid.Color))) e.Graphics.FillRectangle(b, e.AffectedBounds);
        }
        protected override void OnRenderItemText(WF.ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = ColorMath.ToSD((e.Item.Enabled ? Theme.Fg1 : Theme.Fg3).Color);
            base.OnRenderItemText(e);
        }
        protected override void OnRenderItemCheck(WF.ToolStripItemImageRenderEventArgs e)
        {
            var r = e.ImageRectangle;
            var g = e.Graphics;
            g.SmoothingMode = SD.Drawing2D.SmoothingMode.AntiAlias;
            using (var b = new SD.SolidBrush(ColorMath.ToSD(Theme.Accent.Color)))
                g.FillRectangle(b, r.X, r.Y, r.Width, r.Height);
            using (var p = new SD.Pen(ColorMath.ToSD(Theme.OnAccent.Color), 2f))
                g.DrawLines(p, new[] {
                    new SD.PointF(r.X + r.Width * 0.25f, r.Y + r.Height * 0.52f),
                    new SD.PointF(r.X + r.Width * 0.43f, r.Y + r.Height * 0.70f),
                    new SD.PointF(r.X + r.Width * 0.76f, r.Y + r.Height * 0.32f) });
        }
    }

    static class Hotkeys
    {
        public const uint ALT = 1, CTRL = 2, SHIFT = 4, WIN = 8;

        public static string Name(uint mods, uint vk)
        {
            if (vk == 0) return L.S("hk_off");
            var parts = new List<string>();
            if ((mods & CTRL) != 0) parts.Add("Ctrl");
            if ((mods & ALT) != 0) parts.Add("Alt");
            if ((mods & SHIFT) != 0) parts.Add("Shift");
            if ((mods & WIN) != 0) parts.Add("Win");
            parts.Add(KeyName(KeyInterop.KeyFromVirtualKey((int)vk)));
            return string.Join(" + ", parts);
        }

        public static string ModsOnly(ModifierKeys m)
        {
            var parts = new List<string>();
            if ((m & ModifierKeys.Control) != 0) parts.Add("Ctrl");
            if ((m & ModifierKeys.Alt) != 0) parts.Add("Alt");
            if ((m & ModifierKeys.Shift) != 0) parts.Add("Shift");
            if ((m & ModifierKeys.Windows) != 0) parts.Add("Win");
            return string.Join(" + ", parts);
        }

        public static bool IsModifier(Key k)
        {
            return k == Key.LeftCtrl || k == Key.RightCtrl || k == Key.LeftAlt || k == Key.RightAlt
                || k == Key.LeftShift || k == Key.RightShift || k == Key.LWin || k == Key.RWin;
        }

        public static string KeyName(Key k)
        {
            if (k >= Key.D0 && k <= Key.D9) return ((int)(k - Key.D0)).ToString();
            if (k >= Key.NumPad0 && k <= Key.NumPad9) return "Num " + (int)(k - Key.NumPad0);
            switch (k)
            {
                case Key.OemTilde: return "`";
                case Key.OemMinus: return "-";
                case Key.OemPlus: return "=";
                case Key.OemComma: return ",";
                case Key.OemPeriod: return ".";
                case Key.Oem2: return "/";
                case Key.Oem1: return ";";
                case Key.Oem7: return "'";
                case Key.OemOpenBrackets: return "[";
                case Key.Oem6: return "]";
                case Key.Oem5: return "\\";
                case Key.Space: return L.S("key_space");
                case Key.Enter: return "Enter";
                case Key.Insert: return "Ins";
                case Key.Delete: return "Del";
                case Key.Back: return "Backspace";
            }
            return k.ToString();
        }
    }

    // ───────────── folder picker (the modern Windows dialog) ─────────────
    static class FolderPicker
    {
        [ComImport, Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7")] class FileOpenDialogRCW { }

        [ComImport, Guid("42f85136-db7e-439c-85f1-e4075d135fc8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IFileDialog
        {
            [PreserveSig] int Show(IntPtr parent);
            void SetFileTypes(uint c, IntPtr f);
            void SetFileTypeIndex(uint i);
            void GetFileTypeIndex(out uint i);
            void Advise(IntPtr pfde, out uint cookie);
            void Unadvise(uint cookie);
            void SetOptions(uint fos);
            void GetOptions(out uint fos);
            void SetDefaultFolder(IShellItem psi);
            void SetFolder(IShellItem psi);
            void GetFolder(out IShellItem ppsi);
            void GetCurrentSelection(out IShellItem ppsi);
            void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string name);
            void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string name);
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
            void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
            void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string label);
            void GetResult(out IShellItem ppsi);
            void AddPlace(IShellItem psi, int fdap);
            void SetDefaultExtension([MarshalAs(UnmanagedType.LPWStr)] string ext);
            void Close(int hr);
            void SetClientGuid(ref Guid guid);
            void ClearClientData();
            void SetFilter(IntPtr pFilter);
        }

        [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellItem
        {
            void BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv);
            void GetParent(out IShellItem ppsi);
            void GetDisplayName(uint sigdn, [MarshalAs(UnmanagedType.LPWStr)] out string name);
            void GetAttributes(uint mask, out uint attribs);
            void Compare(IShellItem psi, uint hint, out int order);
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        static extern void SHCreateItemFromParsingName(string path, IntPtr pbc, ref Guid riid, out IShellItem item);

        public static string Pick(IntPtr owner, string initial)
        {
            try
            {
                var dlg = (IFileDialog)new FileOpenDialogRCW();
                uint o;
                dlg.GetOptions(out o);
                dlg.SetOptions(o | 0x20 | 0x40); // PICKFOLDERS | FORCEFILESYSTEM
                dlg.SetTitle(L.S("pick_title"));
                dlg.SetOkButtonLabel(L.S("pick_ok"));
                if (Directory.Exists(initial))
                {
                    IShellItem it;
                    Guid g = typeof(IShellItem).GUID;
                    SHCreateItemFromParsingName(initial, IntPtr.Zero, ref g, out it);
                    dlg.SetFolder(it);
                }
                if (dlg.Show(owner) != 0) return null;
                IShellItem res;
                dlg.GetResult(out res);
                string path;
                res.GetDisplayName(0x80058000, out path); // SIGDN_FILESYSPATH
                return path;
            }
            catch (Exception ex)
            {
                Store.Log("folder-picker", ex);
                using (var f = new WF.FolderBrowserDialog { SelectedPath = initial, Description = L.S("pick_title") })
                    return f.ShowDialog() == WF.DialogResult.OK ? f.SelectedPath : null;
            }
        }
    }

    // ───────────────────── shared UI pieces ─────────────────────
    static class Ui
    {
        public static readonly FontFamily Mdl2 = new FontFamily("Segoe MDL2 Assets");

        public const string ResXaml = @"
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
                  <ControlTemplate TargetType='Thumb'>
                    <Border x:Name='b' CornerRadius='3' Background='{DynamicResource ThumbBrush}'/>
                    <ControlTemplate.Triggers>
                      <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.75'/></Trigger>
                    </ControlTemplate.Triggers>
                  </ControlTemplate>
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
    <Setter Property='Foreground' Value='{DynamicResource TipFg}'/>
    <Setter Property='FontSize' Value='12'/>
    <Setter Property='HasDropShadow' Value='False'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ToolTip'>
          <Border Background='{DynamicResource TipBg}' BorderBrush='{DynamicResource TipStroke}' BorderThickness='1' CornerRadius='6' Padding='9,5'>
            <ContentPresenter/>
          </Border>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
</ResourceDictionary>";

        // Styles go to the application; theme brushes go to each window.
        public static void InstallResources(Application app)
        {
            app.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Parse(ResXaml));
        }

        // Resource dictionaries receive frozen copies that are replaced on every theme change:
        // WPF freezes brushes taken from resources by templates, so live theme brushes must not go there.
        static Brush Copy(SolidColorBrush b) { var c = new SolidColorBrush(b.Color); c.Freeze(); return c; }

        public static Action InstallBrushes(ResourceDictionary r)
        {
            Action set = () =>
            {
                r["ThumbBrush"] = Copy(Theme.Thumb);
                r["TipBg"] = Copy(Theme.TipBg);
                r["TipFg"] = Copy(Theme.Fg1);
                r["TipStroke"] = Copy(Theme.TipStroke);
            };
            set();
            Theme.Changed += set;
            return set;
        }

        public static TextBlock Glyph(string g, double size, Brush fg)
        {
            return new TextBlock { Text = g, FontFamily = Mdl2, FontSize = size, Foreground = fg,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        }

        public static Border IconButton(string glyph, string tip, double w, double h, double gsize, out TextBlock glyphOut, Action click)
        {
            var t = Glyph(glyph, gsize, Theme.Fg2);
            glyphOut = t;
            var b = new Border { Width = w, Height = h, CornerRadius = new CornerRadius(7), Background = Brushes.Transparent,
                Child = t, ToolTip = tip, Cursor = Cursors.Hand, Margin = new Thickness(2, 0, 0, 0) };
            b.MouseEnter += (s, e) => b.Background = Theme.HoverFill;
            b.MouseLeave += (s, e) => b.Background = Brushes.Transparent;
            b.MouseLeftButtonDown += (s, e) => e.Handled = true;
            b.MouseLeftButtonUp += (s, e) => { e.Handled = true; click(); };
            return b;
        }

        public static Border TextButton(string text, bool primary, Action click)
        {
            var tb = new TextBlock { Text = text, FontSize = 13, FontWeight = primary ? FontWeights.SemiBold : FontWeights.Normal,
                Foreground = primary ? Theme.OnAccent : Theme.Fg1 };
            var b = new Border { CornerRadius = new CornerRadius(9), Padding = new Thickness(16, 7, 16, 8), Cursor = Cursors.Hand,
                Background = primary ? Theme.Accent : Theme.KeyBg, Child = tb, VerticalAlignment = VerticalAlignment.Center };
            b.MouseEnter += (s, e) => b.Opacity = 0.85;
            b.MouseLeave += (s, e) => b.Opacity = 1;
            b.MouseLeftButtonDown += (s, e) => e.Handled = true;
            b.MouseLeftButtonUp += (s, e) => { e.Handled = true; click(); };
            return b;
        }

        public static TextBlock Section(string t)
        {
            return new TextBlock { Text = t.ToUpper(L.Culture), FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = Theme.Fg3,
                Margin = new Thickness(2, 18, 0, 9) };
        }

        public static Border Chip(string text)
        {
            return new Border { CornerRadius = new CornerRadius(13), Padding = new Thickness(14, 5, 14, 6), Margin = new Thickness(0, 0, 6, 0),
                Cursor = Cursors.Hand, Child = new TextBlock { Text = text, FontSize = 12.5 } };
        }

        public static void PaintChip(Border chip, bool on)
        {
            chip.Background = on ? Theme.Accent : Theme.ChipBg;
            ((TextBlock)chip.Child).Foreground = on ? Theme.OnAccent : Theme.Fg2;
        }
    }

    // 0..1 slider with custom drawing
    class Slider2 : Grid
    {
        public double Value;
        public Action<double> Changed;
        readonly Border fill;
        readonly Ellipse thumb;
        const double T = 18;

        public Slider2(Brush track, bool showFill)
        {
            Height = 24;
            Background = Brushes.Transparent;
            Cursor = Cursors.Hand;
            Children.Add(new Border { Height = 6, CornerRadius = new CornerRadius(3), Background = track, Margin = new Thickness(T / 2, 0, T / 2, 0), VerticalAlignment = VerticalAlignment.Center });
            fill = new Border { Height = 6, CornerRadius = new CornerRadius(3), Background = Theme.Accent, HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(T / 2, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Visibility = showFill ? Visibility.Visible : Visibility.Collapsed };
            Children.Add(fill);
            thumb = new Ellipse { Width = T, Height = T, Fill = Brushes.White, Stroke = Theme.Accent, StrokeThickness = 3,
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center,
                Effect = new DropShadowEffect { BlurRadius = 4, ShadowDepth = 0, Opacity = 0.35 } };
            Children.Add(thumb);
            SizeChanged += (s, e) => Position();
            MouseLeftButtonDown += (s, e) => { CaptureMouse(); Pick(e.GetPosition(this).X); e.Handled = true; };
            MouseMove += (s, e) => { if (IsMouseCaptured) Pick(e.GetPosition(this).X); };
            MouseLeftButtonUp += (s, e) => ReleaseMouseCapture();
        }

        public void SetThumbFill(Brush b) { thumb.Fill = b; }

        void Pick(double x)
        {
            double w = Math.Max(1, ActualWidth - T);
            Value = Math.Max(0, Math.Min(1, (x - T / 2) / w));
            Position();
            if (Changed != null) Changed(Value);
        }

        public void Set(double v) { Value = Math.Max(0, Math.Min(1, v)); Position(); }

        void Position()
        {
            double w = Math.Max(0, ActualWidth - T);
            thumb.Margin = new Thickness(Value * w, 0, 0, 0);
            fill.Width = Value * w + 1;
        }
    }

    // Color wheel: angle — hue, distance from the center — saturation, darkening overlay — brightness
    class ColorWheel : Grid
    {
        public double Hue, Sat, Val = 1;
        public Action Changed;
        readonly Ellipse shade, marker;
        readonly Canvas canvas;
        readonly double size;
        static BitmapSource cached;

        public ColorWheel(double size)
        {
            this.size = size;
            Width = size; Height = size;
            Background = Brushes.Transparent;
            Cursor = Cursors.Cross;
            if (cached == null) cached = Render(420);
            var img = new Image { Source = cached, Width = size, Height = size, IsHitTestVisible = false };
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
            Children.Add(img);
            shade = new Ellipse { Width = size - 1, Height = size - 1, Fill = Brushes.Black, IsHitTestVisible = false,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            Children.Add(shade);
            canvas = new Canvas { IsHitTestVisible = false };
            Children.Add(canvas);
            marker = new Ellipse { Width = 18, Height = 18, Stroke = Brushes.White, StrokeThickness = 3,
                Effect = new DropShadowEffect { BlurRadius = 5, ShadowDepth = 0, Opacity = 0.7 } };
            canvas.Children.Add(marker);
            MouseLeftButtonDown += (s, e) => { CaptureMouse(); Pick(e.GetPosition(this)); e.Handled = true; };
            MouseMove += (s, e) => { if (IsMouseCaptured) Pick(e.GetPosition(this)); };
            MouseLeftButtonUp += (s, e) => ReleaseMouseCapture();
            Update();
        }

        static BitmapSource Render(int n)
        {
            var px = new byte[n * n * 4];
            double c = n / 2.0, R = n / 2.0 - 1;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    double dx = x + 0.5 - c, dy = y + 0.5 - c, d = Math.Sqrt(dx * dx + dy * dy);
                    double a = Math.Max(0, Math.Min(1, R + 0.5 - d));
                    if (a <= 0) continue;
                    double hue = Math.Atan2(dy, dx) * 180 / Math.PI;
                    if (hue < 0) hue += 360;
                    Color col = ColorMath.Hsv(hue, Math.Min(1, d / R), 1);
                    int i = (y * n + x) * 4;
                    px[i] = col.B; px[i + 1] = col.G; px[i + 2] = col.R; px[i + 3] = (byte)(a * 255);
                }
            var bs = BitmapSource.Create(n, n, 96, 96, PixelFormats.Bgra32, null, px, n * 4);
            bs.Freeze();
            return bs;
        }

        void Pick(Point p)
        {
            double r = size / 2, dx = p.X - r, dy = p.Y - r;
            double hue = Math.Atan2(dy, dx) * 180 / Math.PI;
            if (hue < 0) hue += 360;
            Hue = hue;
            Sat = Math.Min(1, Math.Sqrt(dx * dx + dy * dy) / r);
            Update();
            if (Changed != null) Changed();
        }

        public void Set(double h, double s, double v) { Hue = h; Sat = s; Val = v; Update(); }

        public void Update()
        {
            shade.Opacity = 1 - Val;
            double r = (size / 2 - 1) * Sat, a = Hue * Math.PI / 180;
            Canvas.SetLeft(marker, size / 2 + r * Math.Cos(a) - 9);
            Canvas.SetTop(marker, size / 2 + r * Math.Sin(a) - 9);
            marker.Fill = new SolidColorBrush(ColorMath.Hsv(Hue, Sat, Val));
        }
    }

    class CardView
    {
        public ClipItem Item;
        public Border Root;
        public TextBlock Meta, Badge, PinGlyph;
        public Border PinBtn, SaveBtn, DelBtn;
        public bool Hover;
    }

    // ═══════════════════════════ clipboard window ═══════════════════════════
    public class MainWindow : Window
    {
        static readonly Regex HexRx = new Regex(@"^#?([0-9a-fA-F]{6}|[0-9a-fA-F]{3})$");

        const int MaxItems = 300, MaxImages = 60;
        const int MaxTextLen = 2000000;
        public const double MinScale = 0.8, MaxScale = 2.0;

        List<ClipItem> items;
        readonly Dictionary<string, CardView> cards = new Dictionary<string, CardView>();
        readonly List<ClipItem> visible = new List<ClipItem>();
        int sel, filter;
        IntPtr hwnd, prevHwnd;
        bool paused, clearArmed, resizing;
        DateTime ignoreUntil = DateTime.MinValue;
        DispatcherTimer readTimer, saveTimer, clearTimer, toastTimer, trayIconTimer;
        WF.NotifyIcon tray;
        WF.ToolStripMenuItem miPause, miAuto, miCursor;
        Settings settings;
        double uiF = 1;
        string hotkeyText = "Win+V";
        string lastSaved;
        double scale = 1;
        readonly int ourPid = Process.GetCurrentProcess().Id;
        readonly Dictionary<uint, string> procNames = new Dictionary<uint, string>();
        uint fmtExclude, fmtIgnore;
        SettingsWindow settingsWin;

        Grid rootGrid;
        TranslateTransform slide;
        DropShadowEffect shadowFx;
        TextBox search;
        TextBlock placeholder, subtitle, emptyTitle, emptySub, pauseGlyph, clearGlyph, toastText, toastGlyph;
        StackPanel listPanel;
        ScrollViewer scroller;
        FrameworkElement emptyState;
        Border searchBox, pauseBtn, clearBtn, toast;
        readonly List<Border> chips = new List<Border>();

        public double DpiScale { get { return scale; } }
        public Settings Settings { get { return settings; } }

        public MainWindow(bool quietStart)
        {
            Title = "Clipo";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Topmost = true;
            WindowStartupLocation = WindowStartupLocation.Manual;
            FontFamily = new FontFamily("Segoe UI");
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            Width = 404; Height = 584;
            Ui.InstallBrushes(Resources);

            items = Store.Load();
            settings = Store.LoadSettings();
            L.Lang = string.IsNullOrEmpty(settings.Lang) ? L.Detect() : settings.Lang;
            ApplyTheme();
            BuildUi();
            Theme.Changed += OnThemeChanged;

            fmtExclude = Native.RegisterClipboardFormat("ExcludeClipboardContentFromMonitorProcessing");
            fmtIgnore = Native.RegisterClipboardFormat("Clipboard Viewer Ignore");

            readTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) };
            readTimer.Tick += (s, e) => ReadClipboard();
            saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
            saveTimer.Tick += (s, e) => SaveNow();
            clearTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(2600) };
            clearTimer.Tick += (s, e) => DisarmClear();
            toastTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(3200) };
            toastTimer.Tick += (s, e) => HideToast();
            trayIconTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            trayIconTimer.Tick += (s, e) => { trayIconTimer.Stop(); UpdateTrayIcon(); };

            Deactivated += (s, e) => { if (settingsWin == null && !resizing) HideWindow(); };
            PreviewKeyDown += OnKey;

            hwnd = new WindowInteropHelper(this).EnsureHandle();
            var src = HwndSource.FromHwnd(hwnd);
            src.AddHook(WndProc);
            if (src.CompositionTarget != null) scale = src.CompositionTarget.TransformToDevice.M11;
            ApplyScale();
            Native.AddClipboardFormatListener(hwnd);

            bool hk = Native.RegisterHotKey(hwnd, 1, 0x8 | 0x4000, 0x56); // Win+V
            if (!hk)
            {
                hotkeyText = "Ctrl+Shift+V";
                Native.RegisterHotKey(hwnd, 1, 0x2 | 0x4 | 0x4000, 0x56);
            }
            SetupTray();
            bool saveOk = RegisterSaveHotkey();
            if (!hk)
                tray.ShowBalloonTip(4000, L.S("bal_winv_t"), L.S("bal_winv_s"), WF.ToolTipIcon.Warning);
            else if (!saveOk)
                tray.ShowBalloonTip(4000, L.S("bal_hk_t"), L.F("bal_hk_s", Hotkeys.Name(settings.SaveMods, settings.SaveVk)), WF.ToolTipIcon.Warning);
            else if (!quietStart)
                tray.ShowBalloonTip(3000, L.S("bal_run_t"), L.S("bal_run_s"), WF.ToolTipIcon.Info);
        }

        // ───────────────────── language, theme and scale ─────────────────────

        public void SetLanguage(string lang)
        {
            if (lang == L.Lang) return;
            settings.Lang = lang;
            L.Lang = lang;
            Store.SaveSettings(settings);
            bool reopen = settingsWin != null;
            if (reopen) settingsWin.Close();
            cards.Clear();
            chips.Clear();
            BuildUi();
            ApplyScale();
            Refresh();
            BuildTrayMenu();
            if (reopen) OpenSettings();
        }

        public void ApplyTheme() { Theme.Apply(settings.Hue, settings.Sat, settings.Val, settings.Light); }

        void OnThemeChanged()
        {
            if (shadowFx != null) shadowFx.Opacity = Theme.ShadowOpacity;
            if (trayIconTimer != null) { trayIconTimer.Stop(); trayIconTimer.Start(); }
        }

        void UpdateTrayIcon()
        {
            if (tray == null) return;
            var old = tray.Icon;
            tray.Icon = IconMaker.MakeIcon(Math.Max(16, WF.SystemInformation.SmallIconSize.Width),
                ColorMath.ToSD(Theme.Logo1), ColorMath.ToSD(Theme.Logo2));
            if (old != null) old.Dispose();
        }

        // The window is drawn at settings.UiScale regardless of the Windows display scale.
        public void ApplyScale()
        {
            uiF = settings.UiScale / scale;
            bool same = Math.Abs(uiF - 1) < 0.01;
            rootGrid.LayoutTransform = same ? Transform.Identity : new ScaleTransform(uiF, uiF);
            TextOptions.SetTextFormattingMode(this, same ? TextFormattingMode.Display : TextFormattingMode.Ideal);
            Width = 32 + 372 * uiF;
            Height = 32 + 552 * uiF;
            if (IsVisible) KeepOnScreen();
            PlaceSettings();
        }

        // After scaling up, keep the window inside the screen
        void KeepOnScreen()
        {
            var wa = WF.Screen.FromPoint(new SD.Point((int)((Left + Width / 2) * scale), (int)((Top + 20) * scale))).WorkingArea;
            double m = 16;
            double maxTop = wa.Bottom / scale - Height + m, maxLeft = wa.Right / scale - Width + m;
            if (Top > maxTop) Top = Math.Max(wa.Top / scale - m, maxTop);
            if (Left > maxLeft) Left = Math.Max(wa.Left / scale - m, maxLeft);
            if (Left < wa.Left / scale - m) Left = wa.Left / scale - m;
        }

        void StartDrag(object s, MouseButtonEventArgs e)
        {
            if (e.ButtonState != MouseButtonState.Pressed) return;
            double l = Left, t = Top;
            try { DragMove(); } catch { return; }
            if (Math.Abs(Left - l) < 1 && Math.Abs(Top - t) < 1) return; // just a click
            settings.HasPos = true;
            settings.PosX = Left;
            settings.PosY = Top;
            Store.SaveSettings(settings);
            if (miCursor != null) miCursor.Checked = false;
            PlaceSettings();
            search.Focus();
        }

        void PlaceSaved()
        {
            double x = settings.PosX, y = settings.PosY, m = 16;
            var wa = WF.Screen.FromPoint(new SD.Point((int)((x + Width / 2) * scale), (int)((y + Height / 2) * scale))).WorkingArea;
            Left = Math.Max(wa.Left / scale - m, Math.Min(x, wa.Right / scale - Width + m));
            Top = Math.Max(wa.Top / scale - m, Math.Min(y, wa.Bottom / scale - Height + m));
        }

        // Corner grip that changes the scale (bottom-left / bottom-right)
        FrameworkElement MakeGrip(bool right)
        {
            var cv = new Canvas { Width = 14, Height = 14, HorizontalAlignment = right ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Bottom };
            double[,] pts = { { 11, 11 }, { 7, 11 }, { 11, 7 }, { 3, 11 }, { 7, 7 }, { 11, 3 } };
            for (int i = 0; i < pts.GetLength(0); i++)
            {
                var d = new Ellipse { Width = 2.6, Height = 2.6, Fill = Theme.Fg3 };
                Canvas.SetLeft(d, (right ? pts[i, 0] : 14 - pts[i, 0]) - 1.3);
                Canvas.SetTop(d, pts[i, 1] - 1.3);
                cv.Children.Add(d);
            }
            var g = new Border { Width = 24, Height = 24, Background = Brushes.Transparent, Child = cv, Padding = new Thickness(5),
                Cursor = right ? Cursors.SizeNWSE : Cursors.SizeNESW,
                HorizontalAlignment = right ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(1), ToolTip = L.S("grip_tip"), Opacity = 0.75 };
            var start = new Native.POINT();
            double startScale = 1, anchorRight = 0;
            g.MouseEnter += (s, e) => g.Opacity = 1;
            g.MouseLeave += (s, e) => g.Opacity = 0.75;
            g.MouseLeftButtonDown += (s, e) =>
            {
                Native.GetCursorPos(out start);
                startScale = settings.UiScale;
                anchorRight = Left + Width;
                resizing = true;
                g.CaptureMouse();
                e.Handled = true;
            };
            g.MouseMove += (s, e) =>
            {
                if (!g.IsMouseCaptured) return;
                Native.POINT p;
                Native.GetCursorPos(out p);
                double dx = (p.X - start.X) * (right ? 1 : -1), dy = (p.Y - start.Y) * 372.0 / 552.0;
                double ns = (372 * startScale + (dx + dy) / 2) / 372;
                ns = Math.Round(Math.Max(MinScale, Math.Min(MaxScale, ns)) * 100) / 100;
                if (Math.Abs(ns - settings.UiScale) < 0.005) return;
                settings.UiScale = ns;
                ApplyScale();
                if (!right) { Left = anchorRight - Width; KeepOnScreen(); }
                subtitle.Text = L.F("scale_n", (int)Math.Round(ns * 100));
                subtitle.Foreground = Theme.Accent;
                if (settingsWin != null) settingsWin.SyncScale();
            };
            g.MouseLeftButtonUp += (s, e) =>
            {
                if (!g.IsMouseCaptured) return;
                g.ReleaseMouseCapture();
                resizing = false;
                if (settings.HasPos) { settings.PosX = Left; settings.PosY = Top; }
                Store.SaveSettings(settings);
                UpdateSubtitle();
                search.Focus();
            };
            return g;
        }

        // ───────────────────────── UI ─────────────────────────

        FrameworkElement KeyHint(string key, string label)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(6, 0, 6, 0) };
            sp.Children.Add(new Border { Background = Theme.KeyBg, CornerRadius = new CornerRadius(4), Padding = new Thickness(5, 0, 5, 1),
                Child = new TextBlock { Text = key, FontSize = 10.5, Foreground = Theme.Fg2 } });
            sp.Children.Add(new TextBlock { Text = label, FontSize = 11, Foreground = Theme.Fg3, Margin = new Thickness(5, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
            return sp;
        }

        void BuildUi()
        {
            rootGrid = new Grid { Margin = new Thickness(16) };
            slide = new TranslateTransform();
            rootGrid.RenderTransform = slide;
            shadowFx = new DropShadowEffect { BlurRadius = 26, ShadowDepth = 6, Direction = 270, Opacity = Theme.ShadowOpacity, Color = Colors.Black };
            rootGrid.Children.Add(new Border { CornerRadius = new CornerRadius(14), Background = Theme.ShellSolid, Effect = shadowFx });
            var shell = new Border { CornerRadius = new CornerRadius(14), Background = Theme.ShellBg, BorderBrush = Theme.Stroke,
                BorderThickness = new Thickness(1), Padding = new Thickness(14, 14, 14, 9) };
            rootGrid.Children.Add(shell);
            rootGrid.Children.Add(MakeGrip(false));
            rootGrid.Children.Add(MakeGrip(true));

            var g = new Grid();
            shell.Child = g;
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // header — drag it to move the window
            var header = new DockPanel { Background = Brushes.Transparent, Cursor = Cursors.SizeAll };
            header.MouseLeftButtonDown += StartDrag;
            var logo = new Border { Width = 34, Height = 34, CornerRadius = new CornerRadius(9), Child = Ui.Glyph("", 16, Brushes.White) };
            Theme.RegisterLogo(logo);
            DockPanel.SetDock(logo, Dock.Left);
            var btns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(btns, Dock.Right);
            TextBlock gearGlyph;
            var gearBtn = Ui.IconButton("", L.S("settings"), 32, 32, 13, out gearGlyph, OpenSettings);
            pauseBtn = Ui.IconButton(paused ? "" : "", L.S(paused ? "resume" : "pause"), 32, 32, 13, out pauseGlyph, TogglePause);
            if (paused) pauseGlyph.Foreground = Theme.Warn;
            clearBtn = Ui.IconButton("", L.S("clear_tip"), 32, 32, 13, out clearGlyph, ClearClicked);
            foreach (var b in new[] { gearBtn, pauseBtn, clearBtn }) { b.Cursor = Cursors.Hand; btns.Children.Add(b); }
            var grip = new System.Windows.Controls.Primitives.UniformGrid { Rows = 2, Columns = 3, Width = 18, Height = 9, Margin = new Thickness(0, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center, Opacity = 0.35, IsHitTestVisible = false };
            for (int i = 0; i < 6; i++) grip.Children.Add(new Ellipse { Width = 3, Height = 3, Fill = Theme.Fg2 });
            DockPanel.SetDock(grip, Dock.Right);
            header.MouseEnter += (s, e) => grip.Opacity = 0.9;
            header.MouseLeave += (s, e) => grip.Opacity = 0.35;
            var titles = new StackPanel { Margin = new Thickness(11, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
            titles.Children.Add(new TextBlock { Text = L.S("title"), FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = Theme.Fg1 });
            subtitle = new TextBlock { FontSize = 11.5, Foreground = Theme.Fg2, Margin = new Thickness(0, 1, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
            titles.Children.Add(subtitle);
            header.Children.Add(logo);
            header.Children.Add(btns);
            header.Children.Add(grip);
            header.Children.Add(titles);
            g.Children.Add(header);

            // search
            searchBox = new Border { CornerRadius = new CornerRadius(10), Background = Theme.CardBg, BorderBrush = Theme.FieldBorder,
                BorderThickness = new Thickness(1), Height = 38, Margin = new Thickness(0, 14, 0, 0) };
            var sg = new Grid();
            var sIcon = Ui.Glyph("", 13, Theme.Fg3);
            sIcon.HorizontalAlignment = HorizontalAlignment.Left;
            sIcon.Margin = new Thickness(12, 0, 0, 0);
            placeholder = new TextBlock { Text = L.S("search"), Foreground = Theme.Fg3, FontSize = 13.5, VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(36, 0, 0, 1), IsHitTestVisible = false };
            search = new TextBox { Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Theme.Fg1, CaretBrush = Theme.Fg1,
                SelectionBrush = Theme.Accent, FontSize = 13.5, VerticalContentAlignment = VerticalAlignment.Center,
                Margin = new Thickness(33, 0, 10, 0), Padding = new Thickness(0) };
            search.TextChanged += (s, e) =>
            {
                placeholder.Visibility = search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
                sel = 0;
                Refresh();
                scroller.ScrollToTop();
            };
            search.GotKeyboardFocus += (s, e) => searchBox.BorderBrush = Theme.FieldFocus;
            search.LostKeyboardFocus += (s, e) => searchBox.BorderBrush = Theme.FieldBorder;
            sg.Children.Add(sIcon);
            sg.Children.Add(placeholder);
            sg.Children.Add(search);
            searchBox.Child = sg;
            Grid.SetRow(searchBox, 1);
            g.Children.Add(searchBox);

            // tabs
            var chipRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 10) };
            string[] names = { L.S("tab_all"), L.S("tab_text"), L.S("tab_img"), L.S("tab_pin") };
            for (int i = 0; i < names.Length; i++)
            {
                int idx = i;
                var chip = new Border { CornerRadius = new CornerRadius(13), Padding = new Thickness(12, 4, 12, 5), Margin = new Thickness(0, 0, 6, 0),
                    Cursor = Cursors.Hand, Child = new TextBlock { Text = names[i], FontSize = 12 }, ToolTip = L.S("tab_tip") };
                chip.MouseLeftButtonUp += (s, e) => { filter = idx; sel = 0; Refresh(); scroller.ScrollToTop(); search.Focus(); };
                chips.Add(chip);
                chipRow.Children.Add(chip);
            }
            Grid.SetRow(chipRow, 2);
            g.Children.Add(chipRow);

            // list
            var listHost = new Grid();
            Grid.SetRow(listHost, 3);
            listPanel = new StackPanel { Margin = new Thickness(0, 0, 4, 0) };
            scroller = new ScrollViewer { Content = listPanel, VerticalScrollBarVisibility = ScrollBarVisibility.Visible,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false, Margin = new Thickness(0, 0, -10, 0) };
            listHost.Children.Add(scroller);
            var es = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, IsHitTestVisible = false, Margin = new Thickness(0, 0, 0, 30) };
            es.Children.Add(new Border { Width = 64, Height = 64, CornerRadius = new CornerRadius(18), Background = Theme.ChipBg, Child = Ui.Glyph("", 26, Theme.Fg3) });
            emptyTitle = new TextBlock { FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = Theme.Fg2, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 14, 0, 4) };
            emptySub = new TextBlock { FontSize = 12, Foreground = Theme.Fg3, TextAlignment = TextAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, TextWrapping = TextWrapping.Wrap };
            es.Children.Add(emptyTitle);
            es.Children.Add(emptySub);
            emptyState = es;
            listHost.Children.Add(es);

            // "Saved" toast
            toastGlyph = Ui.Glyph("", 12, Theme.ToastFg);
            toastGlyph.Margin = new Thickness(0, 1, 8, 0);
            toastText = new TextBlock { FontSize = 12, Foreground = Theme.ToastFg, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 280 };
            var tsp = new StackPanel { Orientation = Orientation.Horizontal };
            tsp.Children.Add(toastGlyph);
            tsp.Children.Add(toastText);
            toast = new Border { CornerRadius = new CornerRadius(10), Background = Theme.ToastBg, Padding = new Thickness(12, 7, 12, 8), Child = tsp,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 8),
                Visibility = Visibility.Collapsed, Cursor = Cursors.Hand, ToolTip = L.S("toast_tip"),
                Effect = new DropShadowEffect { BlurRadius = 12, ShadowDepth = 2, Opacity = 0.35 } };
            toast.MouseLeftButtonUp += (s, e) => { e.Handled = true; RevealSaved(); };
            listHost.Children.Add(toast);
            g.Children.Add(listHost);

            // key hints (between the scale grips)
            var foot = new WrapPanel { Margin = new Thickness(0, 9, 0, 0), Background = Brushes.Transparent, HorizontalAlignment = HorizontalAlignment.Center, Cursor = Cursors.SizeAll };
            foot.MouseLeftButtonDown += StartDrag;
            foot.Children.Add(KeyHint("Enter", L.S("hint_paste")));
            foot.Children.Add(KeyHint("Ctrl+S", L.S("hint_save")));
            foot.Children.Add(KeyHint("Ctrl+P", L.S("hint_pin")));
            Grid.SetRow(foot, 4);
            g.Children.Add(foot);

            Content = rootGrid;
            UpdateSubtitle();
        }

        static string KindGlyph(ClipItem it)
        {
            if (it.Kind == 1) return "";
            if (it.Kind == 2) return "";
            string t = it.Text.Trim();
            if (IsUrl(t)) return "";
            if (HexRx.IsMatch(t)) return "";
            return "";
        }

        static bool IsUrl(string t)
        {
            if (t.Length > 2000 || t.IndexOfAny(new[] { ' ', '\n', '\r', '\t' }) >= 0) return false;
            Uri u;
            return Uri.TryCreate(t, UriKind.Absolute, out u) && (u.Scheme == "http" || u.Scheme == "https");
        }

        static string Preview(string t)
        {
            if (t.Length > 800) t = t.Substring(0, 800);
            t = t.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\t", "    ");
            return t.Trim('\n', ' ');
        }

        FrameworkElement BuildContent(ClipItem it)
        {
            if (it.Kind == 1)
            {
                var img = new Image { Stretch = Stretch.Fill, HorizontalAlignment = HorizontalAlignment.Left };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                try
                {
                    var bi = new BitmapImage();
                    bi.BeginInit();
                    bi.CacheOption = BitmapCacheOption.OnLoad;
                    bi.UriSource = new Uri(it.ImagePath);
                    int want = (int)(340 * scale * MaxScale / 1.2);
                    if (it.ImgW > want) bi.DecodePixelWidth = want;
                    bi.EndInit();
                    bi.Freeze();
                    img.Source = bi;
                    double w = it.ImgW / scale, h = it.ImgH / scale;
                    if (w > 340) { h = h * 340 / w; w = 340; }
                    if (h > 150) { w = w * 150 / h; h = 150; }
                    img.Width = Math.Max(1, w); img.Height = Math.Max(1, h);
                }
                catch (Exception ex) { Store.Log("thumb", ex); }
                return new Border { CornerRadius = new CornerRadius(6), Background = Theme.ImgBg, HorizontalAlignment = HorizontalAlignment.Left, Child = img };
            }
            if (it.Kind == 2)
            {
                var sp = new StackPanel();
                int n = Math.Min(3, it.Files.Length);
                for (int i = 0; i < n; i++)
                {
                    string f = it.Files[i];
                    bool dir = false;
                    try { dir = Directory.Exists(f); } catch { }
                    var row = new DockPanel { Margin = new Thickness(0, i == 0 ? 0 : 3, 0, 0) };
                    var gl = Ui.Glyph(dir ? "" : "", 12, Theme.AccentSoft);
                    gl.Margin = new Thickness(0, 1, 8, 0);
                    DockPanel.SetDock(gl, Dock.Left);
                    row.Children.Add(gl);
                    string name = Path.GetFileName(f.TrimEnd('\\'));
                    if (string.IsNullOrEmpty(name)) name = f;
                    row.Children.Add(new TextBlock { Text = name, FontSize = 13.5, Foreground = Theme.Fg1, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = f });
                    sp.Children.Add(row);
                }
                if (it.Files.Length > 3)
                    sp.Children.Add(new TextBlock { Text = L.F("and_more", it.Files.Length - 3), FontSize = 12, Foreground = Theme.Fg2, Margin = new Thickness(20, 3, 0, 0) });
                return sp;
            }
            string trimmed = it.Text.Trim();
            var tb = new TextBlock { Text = Preview(it.Text), TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis,
                FontSize = 13.5, Foreground = Theme.Fg1, LineHeight = 19, LineStackingStrategy = LineStackingStrategy.BlockLineHeight, MaxHeight = 19 * 4 };
            if (IsUrl(trimmed)) tb.Foreground = Theme.AccentSoft;
            if (HexRx.IsMatch(trimmed))
            {
                var sp = new StackPanel { Orientation = Orientation.Horizontal };
                Brush sw = Brushes.Transparent;
                try { sw = new SolidColorBrush((Color)ColorConverter.ConvertFromString(trimmed.StartsWith("#") ? trimmed : "#" + trimmed)); } catch { }
                sp.Children.Add(new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(5), Background = sw, BorderBrush = Theme.Stroke,
                    BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 9, 0), VerticalAlignment = VerticalAlignment.Center });
                sp.Children.Add(tb);
                return sp;
            }
            return tb;
        }

        CardView GetCard(ClipItem it)
        {
            CardView cv;
            if (cards.TryGetValue(it.Id, out cv)) return cv;
            cv = new CardView { Item = it };
            var root = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(12, 10, 8, 7), Margin = new Thickness(0, 0, 0, 6),
                Background = Theme.CardBg, BorderThickness = new Thickness(1.5), BorderBrush = Brushes.Transparent, Cursor = Cursors.Hand };
            var g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var content = BuildContent(it);
            content.Margin = new Thickness(0, 0, 4, 0);
            g.Children.Add(content);

            var foot = new DockPanel { Margin = new Thickness(0, 7, 0, 0) };
            Grid.SetRow(foot, 1);
            var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, -3, 0, -3) };
            DockPanel.SetDock(actions, Dock.Right);
            TextBlock pg, sg, dg;
            cv.PinBtn = Ui.IconButton("", L.S("pin_tip"), 26, 24, 11, out pg, () => TogglePin(it));
            cv.PinGlyph = pg;
            cv.SaveBtn = Ui.IconButton("", L.S("save_tip"), 26, 24, 11, out sg, () => DoSave(it, false));
            cv.DelBtn = Ui.IconButton("", L.S("del_tip"), 26, 24, 10, out dg, () => RemoveItem(it));
            actions.Children.Add(cv.PinBtn);
            actions.Children.Add(cv.SaveBtn);
            actions.Children.Add(cv.DelBtn);
            foot.Children.Add(actions);

            cv.Badge = new TextBlock { FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = Theme.Fg2, HorizontalAlignment = HorizontalAlignment.Center };
            var badge = new Border { Background = Theme.KeyBg, CornerRadius = new CornerRadius(4), MinWidth = 16, Padding = new Thickness(4, 0, 4, 1),
                Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center, Child = cv.Badge };
            cv.Badge.Tag = badge;
            DockPanel.SetDock(badge, Dock.Left);
            foot.Children.Add(badge);
            var kind = Ui.Glyph(KindGlyph(it), 11, Theme.Fg3);
            kind.Margin = new Thickness(0, 1, 6, 0);
            DockPanel.SetDock(kind, Dock.Left);
            foot.Children.Add(kind);
            cv.Meta = new TextBlock { FontSize = 11.5, Foreground = Theme.Fg3, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            foot.Children.Add(cv.Meta);
            g.Children.Add(foot);

            root.Child = g;
            cv.Root = root;
            root.MouseEnter += (s, e) => { cv.Hover = true; Restyle(cv); };
            root.MouseLeave += (s, e) => { cv.Hover = false; Restyle(cv); };
            root.MouseLeftButtonUp += (s, e) => UseItem(it, true);
            cards[it.Id] = cv;
            return cv;
        }

        static string Ago(DateTime t)
        {
            var d = DateTime.Now - t;
            if (d.TotalSeconds < 45) return L.S("just_now");
            if (d.TotalMinutes < 60) return L.F("min_ago", Math.Max(1, (int)d.TotalMinutes));
            if (t.Date == DateTime.Today) return L.F("today", t.ToString("HH:mm"));
            if (t.Date == DateTime.Today.AddDays(-1)) return L.F("yesterday", t.ToString("HH:mm"));
            return t.ToString(L.DateFormat(t.Year == DateTime.Now.Year), L.Culture);
        }

        static string MetaText(ClipItem it)
        {
            var parts = new List<string>();
            if (!string.IsNullOrEmpty(it.Source)) parts.Add(it.Source);
            parts.Add(Ago(it.Time));
            if (it.Kind == 0 && it.Text.Length > 150) parts.Add(L.F("chars", it.Text.Length.ToString("N0", L.Culture)));
            if (it.Kind == 1) parts.Add(it.ImgW + "×" + it.ImgH);
            if (it.Kind == 2) parts.Add(L.Objects(it.Files.Length));
            return string.Join("  ·  ", parts);
        }

        bool IsSelected(ClipItem it) { return sel >= 0 && sel < visible.Count && visible[sel] == it; }

        void Restyle(CardView cv)
        {
            bool s = IsSelected(cv.Item);
            cv.Root.Background = s ? Theme.CardSel : (cv.Hover ? Theme.CardHover : Theme.CardBg);
            cv.Root.BorderBrush = s ? (Brush)Theme.Accent : Brushes.Transparent;
            bool act = s || cv.Hover;
            cv.PinBtn.Visibility = (act || cv.Item.Pinned) ? Visibility.Visible : Visibility.Hidden;
            cv.SaveBtn.Visibility = act ? Visibility.Visible : Visibility.Hidden;
            cv.DelBtn.Visibility = act ? Visibility.Visible : Visibility.Hidden;
            cv.PinGlyph.Foreground = cv.Item.Pinned ? Theme.Accent : Theme.Fg2;
            cv.PinBtn.ToolTip = L.S(cv.Item.Pinned ? "unpin_tip" : "pin_tip");
        }

        static bool Has(string hay, string q) { return hay != null && hay.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0; }

        static bool Matches(ClipItem it, string q)
        {
            if (Has(it.Source, q)) return true;
            if (it.Kind == 0) return Has(it.Text, q);
            if (it.Kind == 2) return it.Files.Any(f => Has(f, q));
            return Has("image picture screenshot картинка изображение скриншот 图片 截图", q);
        }

        void Refresh()
        {
            if (listPanel == null) return;
            string q = search.Text.Trim();
            visible.Clear();
            foreach (var it in items)
            {
                if (filter == 1 && it.Kind != 0) continue;
                if (filter == 2 && it.Kind != 1) continue;
                if (filter == 3 && !it.Pinned) continue;
                if (q.Length > 0 && !Matches(it, q)) continue;
                visible.Add(it);
            }
            if (sel >= visible.Count) sel = visible.Count - 1;
            if (sel < 0) sel = 0;

            listPanel.Children.Clear();
            for (int i = 0; i < visible.Count; i++)
            {
                var cv = GetCard(visible[i]);
                cv.Hover = false;
                cv.Meta.Text = MetaText(cv.Item);
                var badge = (Border)cv.Badge.Tag;
                if (i < 9) { cv.Badge.Text = (i + 1).ToString(); badge.Visibility = Visibility.Visible; badge.ToolTip = "Ctrl+" + (i + 1); }
                else badge.Visibility = Visibility.Collapsed;
                Restyle(cv);
                listPanel.Children.Add(cv.Root);
            }

            for (int i = 0; i < chips.Count; i++)
            {
                bool on = i == filter;
                chips[i].Background = on ? Theme.Accent : Theme.ChipBg;
                ((TextBlock)chips[i].Child).Foreground = on ? Theme.OnAccent : Theme.Fg2;
            }

            emptyState.Visibility = visible.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (items.Count == 0) { emptyTitle.Text = L.S("empty_t"); emptySub.Text = L.S("empty_s"); }
            else if (q.Length > 0) { emptyTitle.Text = L.S("nf_t"); emptySub.Text = L.S("nf_s"); }
            else if (filter == 3) { emptyTitle.Text = L.S("nopin_t"); emptySub.Text = L.S("nopin_s"); }
            else { emptyTitle.Text = L.S("tabempty_t"); emptySub.Text = L.S("tabempty_s"); }
            UpdateSubtitle();
        }

        void UpdateSubtitle()
        {
            if (subtitle == null) return;
            if (clearArmed) { subtitle.Text = L.S("clear_again"); subtitle.Foreground = Theme.Danger; return; }
            if (paused) { subtitle.Text = L.S("paused"); subtitle.Foreground = Theme.Warn; return; }
            subtitle.Text = L.Records(items.Count) + "  ·  " + hotkeyText;
            subtitle.Foreground = Theme.Fg2;
        }

        void MoveSel(int d)
        {
            if (visible.Count == 0) return;
            int old = sel;
            sel = Math.Max(0, Math.Min(visible.Count - 1, sel + d));
            if (old >= 0 && old < visible.Count) Restyle(cards[visible[old].Id]);
            var cv = cards[visible[sel].Id];
            Restyle(cv);
            if (sel == 0) scroller.ScrollToTop();
            else cv.Root.BringIntoView();
        }

        ClipItem Selected() { return (sel >= 0 && sel < visible.Count) ? visible[sel] : null; }

        void OnKey(object s, KeyEventArgs e)
        {
            var mods = Keyboard.Modifiers;
            Key k = e.Key == Key.System ? e.SystemKey : e.Key;
            bool shift = (mods & ModifierKeys.Shift) != 0;
            if (k == Key.Escape)
            {
                if (search.Text.Length > 0) search.Text = ""; else HideWindow();
                e.Handled = true;
            }
            else if (k == Key.Down) { MoveSel(1); e.Handled = true; }
            else if (k == Key.Up) { MoveSel(-1); e.Handled = true; }
            else if (k == Key.PageDown) { MoveSel(5); e.Handled = true; }
            else if (k == Key.PageUp) { MoveSel(-5); e.Handled = true; }
            else if (k == Key.Enter) { UseItem(Selected(), !shift); e.Handled = true; }
            else if (k == Key.Tab)
            {
                filter = (filter + (shift ? 3 : 1)) % 4;
                sel = 0; Refresh(); scroller.ScrollToTop();
                e.Handled = true;
            }
            else if (k == Key.P && mods == ModifierKeys.Control) { TogglePin(Selected()); e.Handled = true; }
            else if (k == Key.S && mods == ModifierKeys.Control) { DoSave(Selected(), false); e.Handled = true; }
            else if (k == Key.Delete && (search.Text.Length == 0 || shift)) { RemoveItem(Selected()); e.Handled = true; }
            else if (mods == ModifierKeys.Control && ((k >= Key.D1 && k <= Key.D9) || (k >= Key.NumPad1 && k <= Key.NumPad9)))
            {
                int n = k >= Key.NumPad1 ? k - Key.NumPad1 : k - Key.D1;
                if (n < visible.Count) UseItem(visible[n], true);
                e.Handled = true;
            }
        }

        // ───────────────────── show / hide ─────────────────────

        public void ShowPanel()
        {
            if (IsVisible) { HideWindow(); return; }
            prevHwnd = Native.GetForegroundWindow();
            if (prevHwnd == hwnd) prevHwnd = IntPtr.Zero;
            DisarmClear();
            filter = 0; sel = 0;
            if (search.Text.Length > 0) search.Text = ""; else Refresh();
            scroller.ScrollToTop();
            if (settings.HasPos) PlaceSaved(); else PositionNear();
            rootGrid.Opacity = 0;
            Show();
            Activate();
            Native.SetForegroundWindow(hwnd);
            if (Native.GetForegroundWindow() != hwnd)
            {
                // opened from the tray or a second launch — attach to the foreground thread to get focus
                IntPtr fg = Native.GetForegroundWindow();
                uint pid;
                uint fgThread = Native.GetWindowThreadProcessId(fg, out pid);
                uint me = Native.GetCurrentThreadId();
                if (fgThread != 0 && fgThread != me && Native.AttachThreadInput(me, fgThread, true))
                {
                    Native.SetForegroundWindow(hwnd);
                    Native.AttachThreadInput(me, fgThread, false);
                }
                Activate();
            }
            search.Focus();
            Keyboard.Focus(search);
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            rootGrid.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(130)));
            slide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(10, 0, TimeSpan.FromMilliseconds(190)) { EasingFunction = ease });
        }

        void HideWindow()
        {
            if (!IsVisible) return;
            HideToast();
            Hide();
        }

        // Open next to the text caret (or the mouse when the app does not expose a caret)
        void PositionNear()
        {
            var pt = new Native.POINT();
            bool got = false;
            uint pid;
            if (prevHwnd != IntPtr.Zero)
            {
                uint tid = Native.GetWindowThreadProcessId(prevHwnd, out pid);
                var gi = new Native.GUITHREADINFO();
                gi.cbSize = Marshal.SizeOf(typeof(Native.GUITHREADINFO));
                if (Native.GetGUIThreadInfo(tid, ref gi) && gi.hwndCaret != IntPtr.Zero
                    && (gi.rcCaret.Right > 0 || gi.rcCaret.Bottom > 0))
                {
                    pt.X = gi.rcCaret.Left; pt.Y = gi.rcCaret.Bottom;
                    got = Native.ClientToScreen(gi.hwndCaret, ref pt);
                }
            }
            if (!got) Native.GetCursorPos(out pt);
            var wa = WF.Screen.FromPoint(new SD.Point(pt.X, pt.Y)).WorkingArea;
            double wpx = Width * scale, hpx = Height * scale, m = 16 * scale;
            double x = pt.X - m - 4 * scale;
            double y = pt.Y - m + 8 * scale;
            if (y + hpx > wa.Bottom) y = pt.Y - hpx + m - 26 * scale;
            x = Math.Max(wa.Left - m, Math.Min(x, wa.Right - wpx + m));
            y = Math.Max(wa.Top - m, Math.Min(y, wa.Bottom - hpx + m));
            Left = x / scale;
            Top = y / scale;
        }

        // ───────────────────── settings ─────────────────────

        void OpenSettings()
        {
            if (settingsWin != null) { settingsWin.Activate(); return; }
            settingsWin = new SettingsWindow(this);
            var w = settingsWin;
            w.Closed += (s, e) =>
            {
                if (settingsWin == w) settingsWin = null;
                Store.SaveSettings(settings);
                if (IsVisible && settingsWin == null) { Activate(); search.Focus(); }
            };
            PlaceSettings();
            w.Show();
            w.Activate();
        }

        // The settings window sits next to the panel so every change is visible right away.
        void PlaceSettings()
        {
            if (settingsWin == null) return;
            double sw = settingsWin.Width, sh = settingsWin.Height;
            if (!IsVisible)
            {
                var a = WF.Screen.PrimaryScreen.WorkingArea;
                settingsWin.Left = (a.Left + a.Width / 2) / scale - sw / 2;
                settingsWin.Top = (a.Top + a.Height / 2) / scale - sh / 2;
                return;
            }
            var wa = WF.Screen.FromPoint(new SD.Point((int)((Left + Width / 2) * scale), (int)((Top + Height / 2) * scale))).WorkingArea;
            double waL = wa.Left / scale, waR = wa.Right / scale, waT = wa.Top / scale, waB = wa.Bottom / scale;
            double left = Left - sw + 20;
            if (left < waL - 16) left = Left + Width - 20;
            if (left + sw > waR + 16) left = Math.Max(waL - 16, waR + 16 - sw);
            double top = Math.Max(waT - 16, Math.Min(Top, waB + 16 - sh));
            settingsWin.Left = left;
            settingsWin.Top = top;
        }

        public bool RegisterSaveHotkey()
        {
            Native.UnregisterHotKey(hwnd, 2);
            if (settings.SaveVk == 0) return true;
            return Native.RegisterHotKey(hwnd, 2, settings.SaveMods | 0x4000, settings.SaveVk);
        }

        public void SuspendSaveHotkey() { Native.UnregisterHotKey(hwnd, 2); }

        public void OpenSaveFolder()
        {
            try
            {
                Directory.CreateDirectory(settings.SaveFolder);
                Process.Start("explorer.exe", "\"" + settings.SaveFolder + "\"");
            }
            catch (Exception ex) { Store.Log("open-folder", ex); }
        }

        // ───────────────────── save to folder ─────────────────────

        static string SafeName(string s)
        {
            s = s.Replace("\r", " ").Replace("\n", " ").Replace("\t", " ").Trim();
            foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, ' ');
            while (s.Contains("  ")) s = s.Replace("  ", " ");
            if (s.Length > 40) s = s.Substring(0, 40).Trim();
            return s.TrimEnd('.', ' ');
        }

        static string Unique(string dir, string name, string ext)
        {
            string p = Path.Combine(dir, name + ext);
            int i = 2;
            while (File.Exists(p) || Directory.Exists(p)) p = Path.Combine(dir, name + " (" + i++ + ")" + ext);
            return p;
        }

        static void CopyDir(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (var f in Directory.GetFiles(from)) File.Copy(f, Path.Combine(to, Path.GetFileName(f)));
            foreach (var d in Directory.GetDirectories(from)) CopyDir(d, Path.Combine(to, Path.GetFileName(d)));
        }

        static string SaveItem(ClipItem it, string dir, string textName, string imgName, string goneMsg)
        {
            Directory.CreateDirectory(dir);
            string stamp = DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss");
            if (it.Kind == 0)
            {
                string n = SafeName(it.Text);
                string p = Unique(dir, (n.Length > 0 ? n : textName) + " " + stamp, ".txt");
                File.WriteAllText(p, it.Text, new UTF8Encoding(true));
                return p;
            }
            if (it.Kind == 1)
            {
                string p = Unique(dir, imgName + " " + stamp, ".png");
                File.Copy(it.ImagePath, p);
                return p;
            }
            string last = null;
            foreach (var f in it.Files)
            {
                if (File.Exists(f))
                {
                    var p = Unique(dir, Path.GetFileNameWithoutExtension(f), Path.GetExtension(f));
                    File.Copy(f, p);
                    last = p;
                }
                else if (Directory.Exists(f))
                {
                    var p = Unique(dir, Path.GetFileName(f.TrimEnd('\\')), "");
                    CopyDir(f, p);
                    last = p;
                }
            }
            if (last == null) throw new IOException(goneMsg);
            return last;
        }

        async void DoSave(ClipItem it, bool fromHotkey)
        {
            if (it == null)
            {
                if (fromHotkey) tray.ShowBalloonTip(2500, "Clipo", L.S("nothing_save"), WF.ToolTipIcon.Info);
                return;
            }
            string dir = settings.SaveFolder, tn = L.S("fname_text"), imn = L.S("fname_img"), gone = L.S("src_gone");
            try
            {
                string path = await Task.Run(() => SaveItem(it, dir, tn, imn, gone));
                lastSaved = path;
                string name = Path.GetFileName(path);
                if (fromHotkey || !IsVisible)
                    tray.ShowBalloonTip(2500, L.S("saved_t"), name + "\n" + L.S("saved_click"), WF.ToolTipIcon.Info);
                else ShowToast("", L.F("saved_n", name));
            }
            catch (Exception ex)
            {
                Store.Log("save-item", ex);
                if (fromHotkey || !IsVisible) tray.ShowBalloonTip(3000, L.S("savefail_t"), ex.Message, WF.ToolTipIcon.Warning);
                else ShowToast("", L.F("savefail_n", ex.Message));
            }
        }

        void RevealSaved()
        {
            if (lastSaved == null) return;
            try { Process.Start("explorer.exe", "/select,\"" + lastSaved + "\""); } catch { }
            HideWindow();
        }

        void ShowToast(string glyph, string text)
        {
            toastGlyph.Text = glyph;
            toastText.Text = text;
            toast.Visibility = Visibility.Visible;
            toast.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(150)));
            toastTimer.Stop();
            toastTimer.Start();
        }

        void HideToast()
        {
            toastTimer.Stop();
            if (toast != null) toast.Visibility = Visibility.Collapsed;
        }

        // ───────────────────── clipboard ─────────────────────

        IntPtr WndProc(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
        {
            if (msg == 0x0011 || msg == 0x0016) // WM_QUERYENDSESSION / WM_ENDSESSION — shutdown or reboot
            {
                SaveNow();
                Store.SaveSettings(settings);
            }
            else if (msg == 0x031D) // WM_CLIPBOARDUPDATE
            {
                if (!paused && DateTime.Now >= ignoreUntil) { readTimer.Stop(); readTimer.Start(); }
            }
            else if (msg == 0x0312) // WM_HOTKEY
            {
                int id = w.ToInt32();
                if (id == 1) { ShowPanel(); handled = true; }
                else if (id == 2) { DoSave(items.FirstOrDefault(), true); handled = true; }
            }
            return IntPtr.Zero;
        }

        static string Md5(byte[] data)
        {
            using (var md5 = MD5.Create()) return BitConverter.ToString(md5.ComputeHash(data)).Replace("-", "");
        }

        // Friendly name of the app that put data on the clipboard
        string OwnerName()
        {
            try
            {
                IntPtr h = Native.GetClipboardOwner();
                if (h == IntPtr.Zero) h = Native.GetForegroundWindow();
                uint pid;
                Native.GetWindowThreadProcessId(h, out pid);
                if (pid == 0 || pid == ourPid) return null;
                string name;
                if (procNames.TryGetValue(pid, out name)) return name;
                var p = Process.GetProcessById((int)pid);
                name = p.ProcessName;
                try
                {
                    string d = p.MainModule.FileVersionInfo.FileDescription;
                    if (!string.IsNullOrWhiteSpace(d) && d.Length <= 32) name = d.Trim();
                }
                catch { }
                if (procNames.Count > 200) procNames.Clear();
                procNames[pid] = name;
                return name;
            }
            catch { return null; }
        }

        void ReadClipboard()
        {
            readTimer.Stop();
            if (paused || DateTime.Now < ignoreUntil) return;
            try
            {
                // password managers mark secrets with these formats
                if (Native.IsClipboardFormatAvailable(fmtExclude) || Native.IsClipboardFormatAvailable(fmtIgnore)) return;
                IDataObject d = null;
                for (int i = 0; i < 6 && d == null; i++)
                {
                    try { d = Clipboard.GetDataObject(); }
                    catch { Thread.Sleep(40); }
                }
                if (d == null) return;

                if (d.GetDataPresent("CanIncludeInClipboardHistory"))
                {
                    var ms = d.GetData("CanIncludeInClipboardHistory") as MemoryStream;
                    if (ms != null && ms.Length >= 4)
                    {
                        var buf = new byte[4];
                        ms.Read(buf, 0, 4);
                        if (BitConverter.ToInt32(buf, 0) == 0) return;
                    }
                }

                string source = OwnerName();
                ClipItem it = null;
                byte[] png = null;

                if (d.GetDataPresent(DataFormats.FileDrop))
                {
                    var files = d.GetData(DataFormats.FileDrop) as string[];
                    if (files != null && files.Length > 0)
                        it = new ClipItem { Kind = 2, Files = files, Hash = "F:" + Md5(Encoding.UTF8.GetBytes(string.Join("|", files))) };
                }
                if (it == null && d.GetDataPresent(DataFormats.UnicodeText))
                {
                    var t = d.GetData(DataFormats.UnicodeText) as string;
                    if (!string.IsNullOrEmpty(t) && t.Trim().Length > 0 && t.Length <= MaxTextLen)
                        it = new ClipItem { Kind = 0, Text = t, Hash = "T:" + Md5(Encoding.UTF8.GetBytes(t)) };
                }
                if (it == null)
                {
                    if (d.GetDataPresent("PNG"))
                    {
                        var ms = d.GetData("PNG") as MemoryStream;
                        if (ms != null) png = ms.ToArray();
                    }
                    if (png == null && (d.GetDataPresent(DataFormats.Bitmap) || d.GetDataPresent(DataFormats.Dib)))
                    {
                        using (var img = WF.Clipboard.GetImage())
                            if (img != null)
                                using (var ms = new MemoryStream())
                                {
                                    img.Save(ms, SD.Imaging.ImageFormat.Png);
                                    png = ms.ToArray();
                                }
                    }
                    if (png != null && png.Length > 0)
                    {
                        var frame = BitmapFrame.Create(new MemoryStream(png), BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
                        it = new ClipItem { Kind = 1, Hash = "I:" + Md5(png), ImgW = frame.PixelWidth, ImgH = frame.PixelHeight };
                    }
                }
                if (it == null) return;

                it.Time = DateTime.Now;
                it.Source = source;
                var existing = items.FirstOrDefault(x => x.Hash == it.Hash);
                if (existing != null)
                {
                    // copied again — move to the top instead of duplicating
                    items.Remove(existing);
                    existing.Time = it.Time;
                    if (source != null) existing.Source = source;
                    items.Insert(0, existing);
                }
                else
                {
                    it.Id = Guid.NewGuid().ToString("N");
                    if (it.Kind == 1) File.WriteAllBytes(it.ImagePath, png);
                    items.Insert(0, it);
                    TrimHistory();
                }
                SaveSoon();
                if (IsVisible) Refresh(); else UpdateSubtitle();
            }
            catch (Exception ex) { Store.Log("read", ex); }
        }

        void DropItem(ClipItem it)
        {
            items.Remove(it);
            cards.Remove(it.Id);
            if (it.Kind == 1) { try { File.Delete(it.ImagePath); } catch { } }
        }

        void TrimHistory()
        {
            int imgs = 0, all = 0;
            foreach (var it in items.ToList())
            {
                if (it.Pinned) continue;
                all++;
                if (it.Kind == 1) imgs++;
                if (all > MaxItems || (it.Kind == 1 && imgs > MaxImages)) DropItem(it);
            }
        }

        bool SetClipboard(ClipItem it)
        {
            ignoreUntil = DateTime.Now.AddMilliseconds(700);
            try
            {
                var data = new WF.DataObject();
                if (it.Kind == 0) data.SetText(it.Text, WF.TextDataFormat.UnicodeText);
                else if (it.Kind == 2)
                {
                    var sc = new System.Collections.Specialized.StringCollection();
                    sc.AddRange(it.Files);
                    data.SetFileDropList(sc);
                }
                else
                {
                    byte[] png = File.ReadAllBytes(it.ImagePath);
                    var bmp = new SD.Bitmap(new MemoryStream(png));
                    data.SetData(WF.DataFormats.Bitmap, true, bmp);
                    data.SetData("PNG", false, new MemoryStream(png));
                }
                WF.Clipboard.SetDataObject(data, true, 10, 60);
                return true;
            }
            catch (Exception ex)
            {
                Store.Log("set", ex);
                tray.ShowBalloonTip(2500, "Clipo", L.S("clip_fail"), WF.ToolTipIcon.Warning);
                return false;
            }
        }

        void UseItem(ClipItem it, bool paste)
        {
            if (it == null) return;
            if (!SetClipboard(it)) return;
            items.Remove(it);
            it.Time = DateTime.Now;
            items.Insert(0, it);
            SaveSoon();
            UpdateSubtitle();
            IntPtr target = prevHwnd;
            if (settingsWin != null) settingsWin.Close();
            HideWindow();
            if (!paste || target == IntPtr.Zero) return;
            Native.SetForegroundWindow(target);
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) };
            t.Tick += (s, e) => { t.Stop(); SendPaste(); };
            t.Start();
        }

        static void SendPaste()
        {
            const byte VK_SHIFT = 0x10, VK_CONTROL = 0x11, VK_MENU = 0x12, VK_V = 0x56;
            const uint UP = 2;
            if ((Native.GetAsyncKeyState(VK_SHIFT) & 0x8000) != 0) Native.keybd_event(VK_SHIFT, 0, UP, UIntPtr.Zero);
            if ((Native.GetAsyncKeyState(VK_MENU) & 0x8000) != 0) Native.keybd_event(VK_MENU, 0, UP, UIntPtr.Zero);
            Native.keybd_event(VK_CONTROL, 0, 0, UIntPtr.Zero);
            Native.keybd_event(VK_V, 0, 0, UIntPtr.Zero);
            Native.keybd_event(VK_V, 0, UP, UIntPtr.Zero);
            Native.keybd_event(VK_CONTROL, 0, UP, UIntPtr.Zero);
        }

        void TogglePin(ClipItem it)
        {
            if (it == null) return;
            it.Pinned = !it.Pinned;
            SaveSoon();
            if (filter == 3) Refresh();
            else { CardView cv; if (cards.TryGetValue(it.Id, out cv)) Restyle(cv); }
        }

        void RemoveItem(ClipItem it)
        {
            if (it == null) return;
            DropItem(it);
            SaveSoon();
            Refresh();
        }

        void TogglePause()
        {
            paused = !paused;
            pauseGlyph.Text = paused ? "" : "";
            pauseGlyph.Foreground = paused ? Theme.Warn : Theme.Fg2;
            pauseBtn.ToolTip = L.S(paused ? "resume" : "pause");
            if (miPause != null) miPause.Checked = paused;
            UpdateTrayText();
            UpdateSubtitle();
        }

        void ClearClicked()
        {
            if (!clearArmed)
            {
                clearArmed = true;
                clearGlyph.Foreground = Theme.Danger;
                clearTimer.Stop(); clearTimer.Start();
                UpdateSubtitle();
                return;
            }
            DisarmClear();
            ClearHistory();
        }

        void DisarmClear()
        {
            clearTimer.Stop();
            if (!clearArmed) return;
            clearArmed = false;
            clearGlyph.Foreground = Theme.Fg2;
            UpdateSubtitle();
        }

        void ClearHistory()
        {
            foreach (var it in items.Where(i => !i.Pinned).ToList()) DropItem(it);
            SaveNow();
            Refresh();
        }

        void SaveSoon() { saveTimer.Stop(); saveTimer.Start(); }

        public void SaveNow()
        {
            saveTimer.Stop();
            try { Store.Save(items); } catch (Exception ex) { Store.Log("save", ex); }
        }

        // ───────────────────── tray ─────────────────────

        void SetupTray()
        {
            tray = new WF.NotifyIcon();
            UpdateTrayIcon();
            tray.MouseClick += (s, e) => { if (e.Button == WF.MouseButtons.Left) Dispatcher.BeginInvoke(new Action(ShowPanel)); };
            tray.BalloonTipClicked += (s, e) => { if (lastSaved != null) { try { Process.Start("explorer.exe", "/select,\"" + lastSaved + "\""); } catch { } } };
            BuildTrayMenu();
            tray.Visible = true;
        }

        void UpdateTrayText()
        {
            string t = paused ? L.S("tray_paused") : L.F("tray_tip", hotkeyText);
            tray.Text = t.Length > 63 ? t.Substring(0, 63) : t;
        }

        void BuildTrayMenu()
        {
            var old = tray.ContextMenuStrip;
            var menu = new WF.ContextMenuStrip { Renderer = new ThemedRenderer(), ShowImageMargin = false, ShowCheckMargin = true,
                Font = new SD.Font("Segoe UI", 9.5f), Padding = new WF.Padding(2, 4, 2, 4) };
            var open = new WF.ToolStripMenuItem(L.S("m_open") + "        " + hotkeyText);
            open.Font = new SD.Font("Segoe UI", 9.5f, SD.FontStyle.Bold);
            open.Click += (s, e) => Dispatcher.BeginInvoke(new Action(ShowPanel));
            var setts = new WF.ToolStripMenuItem(L.S("m_settings"));
            setts.Click += (s, e) => Dispatcher.BeginInvoke(new Action(OpenSettings));
            var folder = new WF.ToolStripMenuItem(L.S("m_folder"));
            folder.Click += (s, e) => OpenSaveFolder();
            miPause = new WF.ToolStripMenuItem(L.S("pause")) { Checked = paused };
            miPause.Click += (s, e) => TogglePause();
            miAuto = new WF.ToolStripMenuItem(L.S("m_auto"));
            try { miAuto.Checked = Autostart.IsOn; } catch { }
            miAuto.Click += (s, e) =>
            {
                try { Autostart.Set(!miAuto.Checked); miAuto.Checked = Autostart.IsOn; }
                catch (Exception ex) { Store.Log("autostart", ex); }
            };
            miCursor = new WF.ToolStripMenuItem(L.S("m_cursor")) { Checked = !settings.HasPos };
            miCursor.Click += (s, e) =>
            {
                if (settings.HasPos) settings.HasPos = false;
                else { settings.HasPos = true; settings.PosX = Left; settings.PosY = Top; }
                miCursor.Checked = !settings.HasPos;
                Store.SaveSettings(settings);
            };
            var clear = new WF.ToolStripMenuItem(L.S("m_clear"));
            clear.Click += (s, e) => ClearHistory();
            var exit = new WF.ToolStripMenuItem(L.S("m_exit"));
            exit.Click += (s, e) => ExitApp();
            menu.Items.AddRange(new WF.ToolStripItem[] { open, setts, folder, new WF.ToolStripSeparator(), miPause, miAuto, miCursor,
                new WF.ToolStripSeparator(), clear, new WF.ToolStripSeparator(), exit });
            foreach (WF.ToolStripItem i in menu.Items) i.Padding = new WF.Padding(4, 3, 4, 3);
            tray.ContextMenuStrip = menu;
            if (old != null) old.Dispose();
            UpdateTrayText();
        }

        public void ExitApp()
        {
            SaveNow();
            Store.SaveSettings(settings);
            Native.RemoveClipboardFormatListener(hwnd);
            Native.UnregisterHotKey(hwnd, 1);
            Native.UnregisterHotKey(hwnd, 2);
            tray.Visible = false;
            tray.Dispose();
            Application.Current.Shutdown();
        }
    }

    // ═══════════════════════════ settings window ═══════════════════════════
    public class SettingsWindow : Window
    {
        static readonly string[] Presets = { "#7C6CFF", "#3D8BFF", "#14B8A6", "#22C55E", "#EAB308", "#F97316", "#EF4444", "#EC4899", "#A855F7", "#8A8F98" };
        static readonly string[] LangCodes = { "en", "ru", "zh" };
        static readonly string[] LangNames = { "English", "Русский", "中文" };

        readonly MainWindow main;
        readonly Settings st;
        TextBlock pathText, hotText, hotErr, scaleLabel;
        Border hotField, swatch, hexField;
        TextBox hexBox;
        ColorWheel wheel;
        Slider2 bright, scaleSl;
        readonly GradientStop brightEnd = new GradientStop(Colors.White, 1);
        readonly List<Border> modeChips = new List<Border>();
        readonly List<Border> langChips = new List<Border>();
        bool recording;
        readonly DropShadowEffect fx;
        readonly Action themeHandler;

        public SettingsWindow(MainWindow m)
        {
            main = m;
            st = m.Settings;
            Title = L.S("s_wtitle");
            var resHandler = Ui.InstallBrushes(Resources);
            Closed += (s, e) => Theme.Changed -= resHandler;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = true;
            Topmost = true;
            WindowStartupLocation = WindowStartupLocation.Manual;
            FontFamily = new FontFamily("Segoe UI");
            UseLayoutRounding = true;
            try
            {
                using (var b = IconMaker.Draw(64, ColorMath.ToSD(Theme.Logo1), ColorMath.ToSD(Theme.Logo2)))
                using (var ms = new MemoryStream())
                {
                    b.Save(ms, SD.Imaging.ImageFormat.Png);
                    ms.Position = 0;
                    Icon = BitmapFrame.Create(ms, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                }
            }
            catch { }

            double f = st.UiScale / m.DpiScale;
            bool same = Math.Abs(f - 1) < 0.01;
            TextOptions.SetTextFormattingMode(this, same ? TextFormattingMode.Display : TextFormattingMode.Ideal);

            var root = new Grid { Margin = new Thickness(16) };
            if (!same) root.LayoutTransform = new ScaleTransform(f, f);
            fx = new DropShadowEffect { BlurRadius = 26, ShadowDepth = 6, Direction = 270, Opacity = Theme.ShadowOpacity, Color = Colors.Black };
            root.Children.Add(new Border { CornerRadius = new CornerRadius(16), Background = Theme.ShellSolid, Effect = fx });
            var shell = new Border { CornerRadius = new CornerRadius(16), Background = Theme.ShellBg, BorderBrush = Theme.Stroke,
                BorderThickness = new Thickness(1), Padding = new Thickness(22, 18, 22, 18), Width = 452 };
            root.Children.Add(shell);
            var body = new StackPanel();
            shell.Child = body;

            BuildHeader(body);
            BuildLanguageSection(body);
            BuildSaveSection(body);
            BuildScaleSection(body);
            BuildThemeSection(body);

            var done = Ui.TextButton(L.S("s_done"), true, Close);
            done.HorizontalAlignment = HorizontalAlignment.Right;
            done.Margin = new Thickness(0, 20, 0, 0);
            body.Children.Add(done);

            Content = root;
            root.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Width = root.DesiredSize.Width + 1;
            Height = root.DesiredSize.Height + 1;

            themeHandler = () => { fx.Opacity = Theme.ShadowOpacity; PaintChips(); };
            Theme.Changed += themeHandler;
            Closed += (s, e) => Theme.Changed -= themeHandler;
            PreviewKeyDown += OnKey;
            Closing += (s, e) => { if (recording) StopRecording(); };
            SyncColorUi();
        }

        void BuildHeader(StackPanel body)
        {
            var header = new DockPanel { Background = Brushes.Transparent, Cursor = Cursors.SizeAll, Margin = new Thickness(0, 0, 0, 2) };
            header.MouseLeftButtonDown += (s, e) => { try { DragMove(); } catch { } };
            var logo = new Border { Width = 36, Height = 36, CornerRadius = new CornerRadius(10), Child = Ui.Glyph("", 16, Brushes.White) };
            Theme.RegisterLogo(logo);
            DockPanel.SetDock(logo, Dock.Left);
            TextBlock cg;
            var close = Ui.IconButton("", L.S("s_close"), 32, 32, 11, out cg, Close);
            close.Cursor = Cursors.Hand;
            DockPanel.SetDock(close, Dock.Right);
            var titles = new StackPanel { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            titles.Children.Add(new TextBlock { Text = L.S("settings"), FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = Theme.Fg1 });
            titles.Children.Add(new TextBlock { Text = L.S("s_sub"), FontSize = 11.5, Foreground = Theme.Fg3, Margin = new Thickness(0, 1, 0, 0) });
            header.Children.Add(logo);
            header.Children.Add(close);
            header.Children.Add(titles);
            body.Children.Add(header);
        }

        void BuildLanguageSection(StackPanel body)
        {
            body.Children.Add(Ui.Section(L.S("s_lang")));
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            for (int i = 0; i < LangCodes.Length; i++)
            {
                string code = LangCodes[i];
                var chip = Ui.Chip(LangNames[i]);
                chip.MouseLeftButtonUp += (s, e) => main.SetLanguage(code);
                langChips.Add(chip);
                row.Children.Add(chip);
            }
            body.Children.Add(row);
        }

        Border Field(UIElement child, double height)
        {
            return new Border { CornerRadius = new CornerRadius(9), Background = Theme.CardBg, BorderBrush = Theme.FieldBorder,
                BorderThickness = new Thickness(1), Height = height, Padding = new Thickness(12, 0, 12, 0), Child = child };
        }

        void BuildSaveSection(StackPanel body)
        {
            body.Children.Add(Ui.Section(L.S("s_save")));

            var row = new DockPanel();
            TextBlock og;
            var openBtn = Ui.IconButton("", L.S("s_openf"), 36, 36, 14, out og, main.OpenSaveFolder);
            openBtn.Cursor = Cursors.Hand;
            openBtn.Margin = new Thickness(6, 0, 0, 0);
            DockPanel.SetDock(openBtn, Dock.Right);
            var browse = Ui.TextButton(L.S("s_browse"), false, Browse);
            browse.Margin = new Thickness(8, 0, 0, 0);
            DockPanel.SetDock(browse, Dock.Right);
            pathText = new TextBlock { Text = st.SaveFolder, FontSize = 12.5, Foreground = Theme.Fg1, VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = st.SaveFolder };
            var pathRow = new DockPanel();
            var fg = Ui.Glyph("", 13, Theme.AccentSoft);
            fg.Margin = new Thickness(0, 1, 9, 0);
            DockPanel.SetDock(fg, Dock.Left);
            pathRow.Children.Add(fg);
            pathRow.Children.Add(pathText);
            row.Children.Add(openBtn);
            row.Children.Add(browse);
            row.Children.Add(Field(pathRow, 36));
            body.Children.Add(row);

            var hk = new DockPanel { Margin = new Thickness(0, 12, 0, 0) };
            var lbl = new TextBlock { Text = L.S("s_hotkey"), FontSize = 13, Foreground = Theme.Fg1, VerticalAlignment = VerticalAlignment.Center };
            TextBlock xg;
            var clearHk = Ui.IconButton("", L.S("s_hk_off_tip"), 30, 30, 10, out xg, () =>
            {
                if (recording) StopRecording();
                st.SaveVk = 0;
                main.RegisterSaveHotkey();
                hotText.Text = Hotkeys.Name(st.SaveMods, st.SaveVk);
                hotErr.Text = "";
                Store.SaveSettings(st);
            });
            clearHk.Cursor = Cursors.Hand;
            clearHk.Margin = new Thickness(4, 0, 0, 0);
            DockPanel.SetDock(clearHk, Dock.Right);
            hotText = new TextBlock { Text = Hotkeys.Name(st.SaveMods, st.SaveVk), FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = Theme.Fg1,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            hotField = Field(hotText, 34);
            hotField.MinWidth = 190;
            hotField.Cursor = Cursors.Hand;
            hotField.ToolTip = L.S("s_hk_tip");
            hotField.MouseLeftButtonUp += (s, e) => StartRecording();
            DockPanel.SetDock(hotField, Dock.Right);
            hk.Children.Add(clearHk);
            hk.Children.Add(hotField);
            hk.Children.Add(lbl);
            body.Children.Add(hk);
            hotErr = new TextBlock { FontSize = 11.5, Foreground = Theme.Danger, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(2, 4, 0, 0) };
            body.Children.Add(hotErr);
            body.Children.Add(new TextBlock { Text = L.S("s_hk_hint"), FontSize = 11.5, Foreground = Theme.Fg3, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(2, 2, 0, 0) });
        }

        void BuildScaleSection(StackPanel body)
        {
            body.Children.Add(Ui.Section(L.S("s_scale")));
            var row = new DockPanel();
            scaleLabel = new TextBlock { FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = Theme.Fg1, Width = 50, TextAlignment = TextAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(scaleLabel, Dock.Right);
            scaleSl = new Slider2(Theme.KeyBg, true);
            scaleSl.Changed = v =>
            {
                double s = Math.Round((MainWindow.MinScale + v * (MainWindow.MaxScale - MainWindow.MinScale)) * 20) / 20; // 5% steps
                if (Math.Abs(s - st.UiScale) < 0.001) return;
                st.UiScale = s;
                scaleLabel.Text = (int)Math.Round(s * 100) + "%";
                main.ApplyScale();
            };
            row.Children.Add(scaleLabel);
            row.Children.Add(scaleSl);
            body.Children.Add(row);
            body.Children.Add(new TextBlock { Text = L.S("s_scale_hint"), FontSize = 11.5, Foreground = Theme.Fg3, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(2, 4, 0, 0) });
            SyncScale();
        }

        public void SyncScale()
        {
            scaleSl.Set((st.UiScale - MainWindow.MinScale) / (MainWindow.MaxScale - MainWindow.MinScale));
            scaleLabel.Text = (int)Math.Round(st.UiScale * 100) + "%";
        }

        void BuildThemeSection(StackPanel body)
        {
            body.Children.Add(Ui.Section(L.S("s_theme")));
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            wheel = new ColorWheel(176) { VerticalAlignment = VerticalAlignment.Top };
            wheel.Changed = () => { st.Hue = wheel.Hue; st.Sat = wheel.Sat; ColorChanged(); };
            grid.Children.Add(wheel);

            var right = new StackPanel { Margin = new Thickness(20, 0, 0, 0) };
            Grid.SetColumn(right, 1);

            var top = new DockPanel();
            swatch = new Border { Width = 38, Height = 38, CornerRadius = new CornerRadius(11), BorderBrush = Theme.Stroke, BorderThickness = new Thickness(1) };
            DockPanel.SetDock(swatch, Dock.Left);
            hexBox = new TextBox { Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Theme.Fg1, CaretBrush = Theme.Fg1,
                SelectionBrush = Theme.Accent, FontSize = 13.5, FontFamily = new FontFamily("Consolas"), VerticalContentAlignment = VerticalAlignment.Center,
                Padding = new Thickness(0), MaxLength = 7 };
            hexBox.KeyDown += (s, e) => { if (e.Key == Key.Enter) { ApplyHex(); e.Handled = true; } };
            hexBox.LostKeyboardFocus += (s, e) => { ApplyHex(); hexField.BorderBrush = Theme.FieldBorder; };
            hexBox.GotKeyboardFocus += (s, e) => hexField.BorderBrush = Theme.FieldFocus;
            hexField = Field(hexBox, 38);
            hexField.Margin = new Thickness(10, 0, 0, 0);
            hexField.ToolTip = L.S("s_hex_tip");
            top.Children.Add(swatch);
            top.Children.Add(hexField);
            right.Children.Add(top);

            right.Children.Add(new TextBlock { Text = L.S("s_bright"), FontSize = 12, Foreground = Theme.Fg2, Margin = new Thickness(2, 14, 0, 2) });
            bright = new Slider2(new LinearGradientBrush(new GradientStopCollection { new GradientStop(Colors.Black, 0), brightEnd }, 0), false);
            bright.Changed = v => { st.Val = Math.Max(0.2, v); if (v < 0.2) bright.Set(0.2); ColorChanged(); };
            right.Children.Add(bright);

            var modes = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0) };
            string[] mn = { L.S("s_dark"), L.S("s_light") };
            for (int i = 0; i < 2; i++)
            {
                bool light = i == 1;
                var chip = Ui.Chip(mn[i]);
                chip.MouseLeftButtonUp += (s, e) => { st.Light = light; ColorChanged(); };
                modeChips.Add(chip);
                modes.Children.Add(chip);
            }
            right.Children.Add(modes);
            grid.Children.Add(right);
            body.Children.Add(grid);

            body.Children.Add(new TextBlock { Text = L.S("s_presets"), FontSize = 12, Foreground = Theme.Fg2, Margin = new Thickness(2, 16, 0, 8) });
            var presets = new DockPanel();
            var reset = new TextBlock { Text = L.S("s_reset"), FontSize = 12, Foreground = Theme.AccentSoft, Cursor = Cursors.Hand, VerticalAlignment = VerticalAlignment.Center,
                ToolTip = L.S("s_reset_tip") };
            reset.MouseLeftButtonUp += (s, e) => { st.ResetTheme(); SyncColorUi(); main.ApplyTheme(); };
            DockPanel.SetDock(reset, Dock.Right);
            presets.Children.Add(reset);
            var sw = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var hex in Presets)
            {
                var c = (Color)ColorConverter.ConvertFromString(hex);
                var dot = new Border { Width = 24, Height = 24, CornerRadius = new CornerRadius(12), Background = new SolidColorBrush(c), Margin = new Thickness(0, 0, 9, 0),
                    Cursor = Cursors.Hand, BorderBrush = Theme.Stroke, BorderThickness = new Thickness(1), ToolTip = hex };
                dot.MouseEnter += (s, e) => dot.BorderThickness = new Thickness(2.5);
                dot.MouseLeave += (s, e) => dot.BorderThickness = new Thickness(1);
                dot.MouseLeftButtonUp += (s, e) =>
                {
                    double h, sa, v;
                    ColorMath.ToHsv(c, out h, out sa, out v);
                    st.Hue = h; st.Sat = sa; st.Val = Math.Max(0.2, v);
                    SyncColorUi();
                    main.ApplyTheme();
                };
                sw.Children.Add(dot);
            }
            presets.Children.Add(sw);
            body.Children.Add(presets);
        }

        void ColorChanged()
        {
            SyncColorUi(false);
            main.ApplyTheme();
        }

        void SyncColorUi() { SyncColorUi(true); }

        void SyncColorUi(bool moveSlider)
        {
            Color c = ColorMath.Hsv(st.Hue, st.Sat, st.Val);
            wheel.Set(st.Hue, st.Sat, st.Val);
            if (moveSlider) bright.Set(st.Val);
            swatch.Background = new SolidColorBrush(c);
            brightEnd.Color = ColorMath.Hsv(st.Hue, st.Sat, 1);
            bright.SetThumbFill(new SolidColorBrush(c));
            if (!hexBox.IsKeyboardFocused) hexBox.Text = ColorMath.Hex(c);
            PaintChips();
        }

        void PaintChips()
        {
            for (int i = 0; i < modeChips.Count; i++) Ui.PaintChip(modeChips[i], (i == 1) == st.Light);
            for (int i = 0; i < langChips.Count; i++) Ui.PaintChip(langChips[i], LangCodes[i] == L.Lang);
        }

        void ApplyHex()
        {
            string t = hexBox.Text.Trim();
            if (!t.StartsWith("#")) t = "#" + t;
            try
            {
                if (!Regex.IsMatch(t, @"^#([0-9a-fA-F]{6}|[0-9a-fA-F]{3})$")) throw new FormatException();
                var c = (Color)ColorConverter.ConvertFromString(t);
                double h, s, v;
                ColorMath.ToHsv(c, out h, out s, out v);
                st.Hue = h; st.Sat = s; st.Val = Math.Max(0.2, v);
                SyncColorUi();
                hexBox.Text = ColorMath.Hex(ColorMath.Hsv(st.Hue, st.Sat, st.Val));
                main.ApplyTheme();
            }
            catch { hexBox.Text = ColorMath.Hex(ColorMath.Hsv(st.Hue, st.Sat, st.Val)); }
        }

        void Browse()
        {
            string p = FolderPicker.Pick(new WindowInteropHelper(this).Handle, st.SaveFolder);
            if (string.IsNullOrEmpty(p)) return;
            st.SaveDir = p;
            pathText.Text = p;
            pathText.ToolTip = p;
            Store.SaveSettings(st);
        }

        void StartRecording()
        {
            if (recording) return;
            recording = true;
            main.SuspendSaveHotkey();
            hotText.Text = L.S("s_hk_press");
            hotText.Foreground = Theme.AccentSoft;
            hotField.BorderBrush = Theme.FieldFocus;
            hotErr.Text = "";
            hotField.Focusable = true;
            Keyboard.Focus(hotField);
        }

        void StopRecording()
        {
            recording = false;
            hotField.BorderBrush = Theme.FieldBorder;
            hotText.Foreground = Theme.Fg1;
            hotText.Text = Hotkeys.Name(st.SaveMods, st.SaveVk);
            bool ok = main.RegisterSaveHotkey();
            hotErr.Text = ok ? "" : L.S("s_hk_busy");
            Store.SaveSettings(st);
        }

        void OnKey(object s, KeyEventArgs e)
        {
            Key k = e.Key == Key.System ? e.SystemKey : e.Key;
            if (!recording)
            {
                if (k == Key.Escape && !hexBox.IsKeyboardFocused) { Close(); e.Handled = true; }
                return;
            }
            e.Handled = true;
            if (k == Key.Escape) { StopRecording(); return; }
            var mods = Keyboard.Modifiers;
            if (Hotkeys.IsModifier(k)) { hotText.Text = Hotkeys.ModsOnly(mods) + " + …"; return; }
            uint m = 0;
            if ((mods & ModifierKeys.Control) != 0) m |= Hotkeys.CTRL;
            if ((mods & ModifierKeys.Alt) != 0) m |= Hotkeys.ALT;
            if ((mods & ModifierKeys.Shift) != 0) m |= Hotkeys.SHIFT;
            if ((mods & ModifierKeys.Windows) != 0) m |= Hotkeys.WIN;
            if ((m & (Hotkeys.CTRL | Hotkeys.ALT | Hotkeys.WIN)) == 0)
            {
                hotErr.Text = L.S("s_hk_mod");
                return;
            }
            st.SaveMods = m;
            st.SaveVk = (uint)KeyInterop.VirtualKeyFromKey(k);
            StopRecording();
        }
    }

    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            if (args.Length == 2 && args[0] == "--make-icon") { IconMaker.SaveIco(args[1]); return 0; }

            // one instance per data folder; a second launch just opens the panel
            string id = Math.Abs(Store.Dir.ToLowerInvariant().GetHashCode()).ToString();
            bool created;
            var mutex = new Mutex(true, @"Local\Clipo_Single_" + id, out created);
            var showEv = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\Clipo_Show_" + id);
            if (!created)
            {
                Native.AllowSetForegroundWindow(-1);
                showEv.Set();
                return 0;
            }

            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.DispatcherUnhandledException += (s, e) => { Store.Log("ui", e.Exception); e.Handled = true; };
            AppDomain.CurrentDomain.UnhandledException += (s, e) => Store.Log("fatal", e.ExceptionObject as Exception);
            Ui.InstallResources(app);

            var win = new MainWindow(args.Contains("--autostart"));
            var th = new Thread(() =>
            {
                while (true)
                {
                    showEv.WaitOne();
                    win.Dispatcher.BeginInvoke(new Action(win.ShowPanel));
                }
            });
            th.IsBackground = true;
            th.Start();
            app.SessionEnding += (s, e) => win.SaveNow();
            app.Run();
            GC.KeepAlive(mutex);
            return 0;
        }
    }
}
