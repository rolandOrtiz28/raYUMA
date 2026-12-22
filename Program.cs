using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace RaYUMA
{
    [Serializable]
    public class DragStep
    {
        public int StartX = 500;
        public int StartY = 400;
        public int EndX = 650;
        public int EndY = 400;
        public int DurationMs = 350;
        public int DelayAfterMs = 250;
    }

    [Serializable]
    public class ClickPoint
    {
        public int X = 500;
        public int Y = 400;
    }

    [Serializable]
    public class AppSettings
    {
        // RepeatCount now means complete farming cycles. 0 = infinite.
        public int RepeatCount = 0;
        public DragStep[] Steps = new DragStep[]
        {
            new DragStep(),
            new DragStep { StartX = 650, StartY = 400, EndX = 500, EndY = 400 },
            new DragStep(),
            new DragStep { StartX = 500, StartY = 400, EndX = 650, EndY = 400 }
        };

        public int FarmDurationSeconds = 600;
        public int BreakDurationSeconds = 60;
        public int PreTeleportWalkSeconds = 2;
        public int OkWaitSeconds = 3;
        public int FlarisLoadingSeconds = 2;
        public int ChannelSelectSeconds = 1;
        public int FarmSiteLoadingSeconds = 2;
        public int HoldWSeconds = 5;
        public decimal HoldDSeconds = 0.5m;

        public ClickPoint FlarisPoint = new ClickPoint { X = 500, Y = 400 };
        public ClickPoint FarmSitePoint = new ClickPoint { X = 600, Y = 400 };
        public ClickPoint ChannelPoint = new ClickPoint { X = 650, Y = 450 };
        public ClickPoint BuffPoint = new ClickPoint { X = 700, Y = 400 };
        public ClickPoint OkPoint = new ClickPoint { X = 893, Y = 569 };

        // Navigation: click the game's navigation, then follow-up clicks that lead to the farm site.
        public bool UseNavigation = true;
        public decimal NavWalkSeconds = 0.5m;
        public bool UseNav2 = true, UseNav3 = false, UseNav4 = false;
        public int Nav1WaitSeconds = 5, Nav2WaitSeconds = 5, Nav3WaitSeconds = 5, Nav4WaitSeconds = 5;
        public ClickPoint Nav1Point = new ClickPoint { X = 1500, Y = 100 };
        public ClickPoint Nav2Point = new ClickPoint { X = 1500, Y = 120 };
        public ClickPoint Nav3Point = new ClickPoint { X = 1500, Y = 140 };
        public ClickPoint Nav4Point = new ClickPoint { X = 1500, Y = 160 };
        public bool UseNav5 = false, UseNav6 = false, UseNav7 = false, UseNav8 = false;
        public int Nav5WaitSeconds = 5, Nav6WaitSeconds = 5, Nav7WaitSeconds = 5, Nav8WaitSeconds = 5;
        public ClickPoint Nav5Point = new ClickPoint { X = 1500, Y = 180 };
        public ClickPoint Nav6Point = new ClickPoint { X = 1500, Y = 200 };
        public ClickPoint Nav7Point = new ClickPoint { X = 1500, Y = 220 };
        public ClickPoint Nav8Point = new ClickPoint { X = 1500, Y = 240 };
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    public sealed class MainForm : Form
    {
        [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint vk);
        [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT point);
        [DllImport("user32.dll")] private static extern bool SetCursorPos(int x, int y);
        [DllImport("user32.dll", SetLastError = true)] private static extern uint SendInput(uint count, INPUT[] inputs, int size);

        [StructLayout(LayoutKind.Sequential)] private struct POINT { public int X; public int Y; }
        [StructLayout(LayoutKind.Sequential)] private struct INPUT { public uint type; public INPUTUNION U; }
        [StructLayout(LayoutKind.Explicit)] private struct INPUTUNION
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
        }
        [StructLayout(LayoutKind.Sequential)] private struct MOUSEINPUT
        {
            public int dx, dy;
            public uint mouseData, dwFlags, time;
            public IntPtr dwExtraInfo;
        }
        [StructLayout(LayoutKind.Sequential)] private struct KEYBDINPUT
        {
            public ushort wVk, wScan;
            public uint dwFlags, time;
            public IntPtr dwExtraInfo;
        }

        private const uint INPUT_MOUSE = 0, INPUT_KEYBOARD = 1;
        private const uint LEFTDOWN = 0x0002, LEFTUP = 0x0004, RIGHTDOWN = 0x0008, RIGHTUP = 0x0010, KEYUP = 0x0002;
        private const ushort VK_SHIFT = 0x10, VK_W = 0x57, VK_ESCAPE = 0x1B, VK_D = 0x44;
        private const int HK_TOGGLE = 1, HK_STOP = 2, HK_CAPTURE = 3;

        private readonly object inputLock = new object();
        private readonly TextBox[,] dragFields = new TextBox[4, 6];
        private readonly TextBox[,] clickFields = new TextBox[13, 2];
        private readonly string[] headers = { "Start X", "Start Y", "End X", "End Y", "Drag ms", "Pause ms" };
        private readonly string[] actions = { "SHIFT + LEFT DRAG", "RIGHT DRAG LEFT", "SHIFT + LEFT DRAG", "RIGHT DRAG RIGHT" };
        private readonly string[] clickNames = { "FLARIS TELEPORT", "FARM-SITE TELEPORT", "CHANNEL SELECTION", "BUFFS", "OK BUTTON (LEAVE PROMPT)", "NAV 1 (DEFAULT NAVIGATION)", "NAV 2", "NAV 3", "NAV 4", "NAV 5", "NAV 6", "NAV 7", "NAV 8" };

        private readonly Label status = new Label();
        private readonly NumericUpDown repeat = new NumericUpDown();
        private readonly NumericUpDown farmDuration = new NumericUpDown();
        private readonly NumericUpDown breakDuration = new NumericUpDown();
        private readonly NumericUpDown preWalk = new NumericUpDown();
        private readonly NumericUpDown navWalk = new NumericUpDown();
        private readonly CheckBox[] navUse = { new CheckBox(), new CheckBox(), new CheckBox(), new CheckBox(), new CheckBox(), new CheckBox(), new CheckBox(), new CheckBox() };
        private readonly NumericUpDown[] navWait = { new NumericUpDown(), new NumericUpDown(), new NumericUpDown(), new NumericUpDown(), new NumericUpDown(), new NumericUpDown(), new NumericUpDown(), new NumericUpDown() };
        private readonly NumericUpDown okWait = new NumericUpDown();
        private readonly NumericUpDown flarisLoading = new NumericUpDown();
        private readonly NumericUpDown channelSelect = new NumericUpDown();
        private readonly NumericUpDown farmSiteLoading = new NumericUpDown();
        private readonly NumericUpDown holdW = new NumericUpDown();
        private readonly NumericUpDown holdD = new NumericUpDown();

        private readonly string settingsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "raYUMA-settings.xml");
        private AppSettings settings = new AppSettings();
        private volatile bool stopRequested = true;
        private volatile bool running = false;
        private Thread worker;

        private int captureRow = -1;
        private int captureColumn = -1;
        private int captureClickIndex = -1;

        public MainForm()
        {
            Text = "raYUMA";
            Width = 1160;
            Height = 820;
            MinimumSize = new Size(1060, 740);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(218, 229, 239);
            ForeColor = Color.FromArgb(28, 48, 70);
            Font = new Font("Segoe UI", 9F);
            BuildUi();
            LoadSettings();
            Shown += OnShown;
            FormClosing += OnFormClosing;
        }

        private void OnShown(object sender, EventArgs e)
        {
            bool a = RegisterHotKey(Handle, HK_TOGGLE, 0, (uint)Keys.F6);
            bool b = RegisterHotKey(Handle, HK_STOP, 0, (uint)Keys.F7);
            bool c = RegisterHotKey(Handle, HK_CAPTURE, 0, (uint)Keys.F8);
            if (!a || !b || !c) status.Text = "READY — one or more hotkeys are already in use";
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            StopAutomation();
            UnregisterHotKey(Handle, HK_TOGGLE);
            UnregisterHotKey(Handle, HK_STOP);
            UnregisterHotKey(Handle, HK_CAPTURE);
        }

        private void BuildUi()
        {
            TableLayoutPanel root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(16)
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 105));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 100));
            Controls.Add(root);

            Panel banner = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(24, 57, 91)
            };
            Label title = new Label
            {
                Text = "raYUMA",
                Font = new Font("Segoe UI", 29F, FontStyle.Bold),
                ForeColor = Color.FromArgb(246, 218, 145),
                AutoSize = true,
                Location = new Point(18, 5)
            };
            Label subtitle = new Label
            {
                Text = "BILLPOSTER EDITION  |  CYCLE AUTOMATION",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(218, 232, 246),
                AutoSize = true,
                Location = new Point(23, 65)
            };
            banner.Controls.Add(title);
            banner.Controls.Add(subtitle);
            root.Controls.Add(banner, 0, 0);

            TabControl tabs = new TabControl { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
            TabPage farmTab = new TabPage("FARM LOOP") { BackColor = Color.FromArgb(218, 229, 239), ForeColor = Color.FromArgb(28, 48, 70) };
            TabPage cycleTab = new TabPage("CYCLE SETTINGS") { BackColor = Color.FromArgb(218, 229, 239), ForeColor = Color.FromArgb(28, 48, 70) };
            tabs.TabPages.Add(farmTab);
            tabs.TabPages.Add(cycleTab);
            root.Controls.Add(tabs, 0, 1);

            BuildFarmTab(farmTab);
            BuildCycleTab(cycleTab);

            Panel footer = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(24, 57, 91),
                Padding = new Padding(12)
            };
            Button startButton = MakeButton("START / STOP  [F6]");
            startButton.Size = new Size(190, 36);
            startButton.Location = new Point(10, 8);
            startButton.Click += delegate { ToggleAutomation(); };
            footer.Controls.Add(startButton);

            Button stopButton = MakeButton("EMERGENCY STOP  [F7]");
            stopButton.Size = new Size(190, 36);
            stopButton.Location = new Point(210, 8);
            stopButton.BackColor = Color.FromArgb(130, 35, 48);
            stopButton.Click += delegate { StopAutomation(); };
            footer.Controls.Add(stopButton);

            status.AutoSize = true;
            status.ForeColor = Color.FromArgb(246, 218, 145);
            status.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            status.Text = "READY — F6 to start";
            status.Location = new Point(420, 10);
            footer.Controls.Add(status);

            Label keys = new Label
            {
                AutoSize = true,
                ForeColor = Color.Silver,
                Text = "F6 Start/Stop     F7 Emergency release     F8 Capture selected coordinate",
                Location = new Point(420, 43)
            };
            footer.Controls.Add(keys);
            root.Controls.Add(footer, 0, 2);
        }

        private void BuildFarmTab(TabPage tab)
        {
            TableLayoutPanel panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(8)
            };
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
            tab.Controls.Add(panel);

            Label hint = new Label
            {
                Text = "Configure the four farming drag actions. Select Set start/end, move the pointer, then press F8.",
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(45, 65, 85),
                TextAlign = ContentAlignment.MiddleLeft
            };
            panel.Controls.Add(hint, 0, 0);

            TableLayoutPanel grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 8,
                RowCount = 5,
                Padding = new Padding(4),
                CellBorderStyle = TableLayoutPanelCellBorderStyle.Single,
                BackColor = Color.FromArgb(190, 209, 225)
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 172));
            for (int i = 0; i < 6; i++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 12F));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            for (int i = 0; i < 4; i++) grid.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));

            AddGridLabel(grid, "ACTION", 0, 0, true);
            for (int c = 0; c < 6; c++) AddGridLabel(grid, headers[c], c + 1, 0, true);
            AddGridLabel(grid, "COORDINATES", 7, 0, true);

            for (int r = 0; r < 4; r++)
            {
                AddGridLabel(grid, actions[r], 0, r + 1, false);
                for (int c = 0; c < 6; c++)
                {
                    TextBox tb = MakeTextBox();
                    tb.Dock = DockStyle.Fill;
                    tb.TextAlign = HorizontalAlignment.Center;
                    tb.Margin = new Padding(4, 9, 4, 9);
                    dragFields[r, c] = tb;
                    grid.Controls.Add(tb, c + 1, r + 1);
                }

                FlowLayoutPanel buttons = new FlowLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    FlowDirection = FlowDirection.TopDown,
                    WrapContents = false,
                    Padding = new Padding(2)
                };
                Button start = MakeButton("Set start");
                start.Width = 94;
                start.Height = 27;
                int row = r;
                start.Click += delegate { captureRow = row; captureColumn = 0; captureClickIndex = -1; status.Text = "Move pointer to START position, then press F8"; };
                Button end = MakeButton("Set end");
                end.Width = 94;
                end.Height = 27;
                end.Click += delegate { captureRow = row; captureColumn = 2; captureClickIndex = -1; status.Text = "Move pointer to END position, then press F8"; };
                buttons.Controls.Add(start);
                buttons.Controls.Add(end);
                grid.Controls.Add(buttons, 7, r + 1);
            }
            panel.Controls.Add(grid, 0, 1);

            FlowLayoutPanel options = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                WrapContents = false,
                Padding = new Padding(0, 8, 0, 0)
            };
            AddInlineLabel(options, "Repeat cycles (0 = infinite):");
            ConfigureNumber(repeat, 0, 100000, 0, 100);
            options.Controls.Add(repeat);
            Button save = MakeButton("SAVE SETTINGS");
            save.Click += delegate { SaveSettings(); };
            options.Controls.Add(save);
            Button load = MakeButton("LOAD SETTINGS");
            load.Click += delegate { LoadSettings(); };
            options.Controls.Add(load);
            panel.Controls.Add(options, 0, 2);
        }

        private void BuildCycleTab(TabPage tab)
        {
            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 2,
                RowCount = 43,
                Padding = new Padding(16)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            tab.AutoScroll = true;
            tab.Controls.Add(layout);

            AddSectionLabel(layout, "FARMING & BREAK", 0);
            AddSettingRow(layout, "Farming duration (seconds)", farmDuration, 1, 1, 86400, 600);
            AddSettingRow(layout, "Break time (seconds)", breakDuration, 2, 0, 86400, 60);

            AddSectionLabel(layout, "TELEPORT & BUFF COORDINATES", 3);
            AddSettingRow(layout, "Walk W before teleport (seconds)", preWalk, 4, 0, 60, 2);
            AddClickRow(layout, 0, 5);
            AddSettingRow(layout, "Wait before clicking OK (seconds)", okWait, 6, 0, 300, 3);
            AddClickRow(layout, 4, 7);
            AddSettingRow(layout, "Wait after OK / teleport (seconds)", flarisLoading, 8, 0, 300, 2);
            AddClickRow(layout, 1, 9);
            AddSettingRow(layout, "Wait for channel tab to open (seconds)", channelSelect, 10, 0, 300, 1);
            AddClickRow(layout, 2, 11);
            AddSettingRow(layout, "Wait after farm-site loads (seconds)", farmSiteLoading, 12, 0, 300, 2);
            holdD.DecimalPlaces = 1;
            holdD.Increment = 0.1m;
            AddSettingRow(layout, "Hold D duration (seconds)", holdD, 13, 0, 60, 0.5m);
            AddClickRow(layout, 3, 14);

            AddSectionLabel(layout, "NAVIGATION TO FARM SITE", 15);
            AddCheckRow(layout, "Use navigation clicks", "instead of the D/W search", navUse[0], 16);
            AddClickRow(layout, 5, 17);
            navWalk.DecimalPlaces = 1;
            navWalk.Increment = 0.1m;
            AddSettingRow(layout, "Press D after Nav 1 (seconds)", navWalk, 18, 0, 30, 0.5m);
            AddSettingRow(layout, "Wait after Nav 1 (seconds)", navWait[0], 19, 0, 300, 5);
            AddCheckRow(layout, "Use Nav 2", "enabled", navUse[1], 20);
            AddClickRow(layout, 6, 21);
            AddSettingRow(layout, "Wait after Nav 2 (seconds)", navWait[1], 22, 0, 300, 5);
            AddCheckRow(layout, "Use Nav 3", "enabled", navUse[2], 23);
            AddClickRow(layout, 7, 24);
            AddSettingRow(layout, "Wait after Nav 3 (seconds)", navWait[2], 25, 0, 300, 5);
            AddCheckRow(layout, "Use Nav 4", "enabled", navUse[3], 26);
            AddClickRow(layout, 8, 27);
            AddSettingRow(layout, "Wait after Nav 4 (seconds)", navWait[3], 28, 0, 300, 5);

            for (int k = 4; k < 8; k++)
            {
                int baseRow = 29 + (k - 4) * 3;
                AddCheckRow(layout, "Use Nav " + (k + 1), "enabled", navUse[k], baseRow);
                AddClickRow(layout, 5 + k, baseRow + 1);
                AddSettingRow(layout, "Wait after Nav " + (k + 1) + " (seconds)", navWait[k], baseRow + 2, 0, 300, 5);
            }

            AddSectionLabel(layout, "RETURN TO FARM", 41);
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            Label wSettingLabel = new Label
            {
                Text = "Hold W duration (seconds)",
                ForeColor = Color.FromArgb(28, 48, 70),
                AutoSize = true,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
            layout.Controls.Add(wSettingLabel, 0, 42);
            Panel wPanel = new Panel { Dock = DockStyle.Fill, Height = 42 };
            ConfigureNumber(holdW, 0, 3600, 5, 110);
            holdW.Location = new Point(0, 4);
            wPanel.Controls.Add(holdW);
            layout.Controls.Add(wPanel, 1, 42);
        }

        private void AddCheckRow(TableLayoutPanel layout, string text, string boxText, CheckBox box, int row)
        {
            Label label = new Label { Text = text, ForeColor = Color.FromArgb(28, 48, 70), AutoSize = true, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
            box.Text = boxText;
            box.AutoSize = true;
            box.ForeColor = Color.FromArgb(28, 48, 70);
            box.Location = new Point(0, 10);
            Panel p = new Panel { Dock = DockStyle.Fill, Height = 42 };
            p.Controls.Add(box);
            layout.Controls.Add(label, 0, row);
            layout.Controls.Add(p, 1, row);
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        }

        private void AddClickRow(TableLayoutPanel layout, int index, int row)
        {
            Panel p = new Panel { Dock = DockStyle.Fill, Height = 42 };
            Label label = new Label
            {
                Text = clickNames[index] + "  X / Y",
                ForeColor = Color.FromArgb(28, 48, 70),
                AutoSize = true,
                Location = new Point(0, 10)
            };
            TextBox x = MakeTextBox();
            TextBox y = MakeTextBox();
            x.Width = 75; y.Width = 75;
            x.Location = new Point(270, 5);
            y.Location = new Point(355, 5);
            Button capture = MakeButton("Capture");
            capture.Size = new Size(88, 29);
            capture.Location = new Point(440, 3);
            int capturedIndex = index;
            capture.Click += delegate
            {
                captureClickIndex = capturedIndex;
                captureRow = -1;
                captureColumn = -1;
                status.Text = "Move pointer to " + clickNames[capturedIndex] + " position, then press F8";
            };
            clickFields[index, 0] = x;
            clickFields[index, 1] = y;
            p.Controls.Add(label); p.Controls.Add(x); p.Controls.Add(y); p.Controls.Add(capture);
            layout.Controls.Add(p, 1, row);
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        }

        private void AddSectionLabel(TableLayoutPanel layout, string text, int row)
        {
            Label l = new Label
            {
                Text = text,
                ForeColor = Color.FromArgb(31, 73, 111),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                AutoSize = true,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
            layout.Controls.Add(l, 0, row);
            layout.SetColumnSpan(l, 2);
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        }

        private void AddSettingRow(TableLayoutPanel layout, string text, NumericUpDown control, int row, decimal min, decimal max, decimal value)
        {
            Label label = new Label { Text = text, ForeColor = Color.FromArgb(28, 48, 70), AutoSize = true, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
            ConfigureNumber(control, min, max, value, 110);
            Panel p = new Panel { Dock = DockStyle.Fill, Height = 42 };
            control.Location = new Point(0, 4);
            p.Controls.Add(control);
            layout.Controls.Add(label, 0, row);
            layout.Controls.Add(p, 1, row);
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        }

        private void ConfigureNumber(NumericUpDown n, decimal min, decimal max, decimal value, int width)
        {
            n.Minimum = min;
            n.Maximum = max;
            n.Value = Clamp(value, min, max);
            n.Width = width;
            n.BackColor = Color.FromArgb(248, 246, 237);
            n.ForeColor = Color.FromArgb(28, 48, 70);
        }

        private static decimal Clamp(decimal value, decimal min, decimal max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        private TextBox MakeTextBox()
        {
            return new TextBox
            {
                BackColor = Color.FromArgb(248, 246, 237),
                ForeColor = Color.FromArgb(28, 48, 70),
                BorderStyle = BorderStyle.FixedSingle
            };
        }

        private Button MakeButton(string text)
        {
            Button b = new Button
            {
                Text = text,
                Height = 34,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(190, 151, 69),
                ForeColor = Color.FromArgb(32, 48, 64),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };
            b.FlatAppearance.BorderColor = Color.FromArgb(239, 211, 143);
            return b;
        }

        private void AddInlineLabel(FlowLayoutPanel panel, string text)
        {
            Label label = new Label { Text = text, AutoSize = true, ForeColor = Color.FromArgb(28, 48, 70), Padding = new Padding(0, 7, 0, 0) };
            panel.Controls.Add(label);
        }

        private void AddGridLabel(TableLayoutPanel grid, string text, int col, int row, bool header)
        {
            Label l = new Label
            {
                Text = text,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = header ? Color.FromArgb(28, 61, 94) : Color.FromArgb(35, 54, 73),
                Font = new Font("Segoe UI", 8.2F, FontStyle.Bold),
                AutoEllipsis = true
            };
            grid.Controls.Add(l, col, row);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312)
            {
                int id = m.WParam.ToInt32();
                if (id == HK_TOGGLE) ToggleAutomation();
                else if (id == HK_STOP) StopAutomation();
                else if (id == HK_CAPTURE) CapturePoint();
            }
            base.WndProc(ref m);
        }

        private void CapturePoint()
        {
            POINT p;
            if (!GetCursorPos(out p)) return;

            if (captureClickIndex >= 0)
            {
                clickFields[captureClickIndex, 0].Text = p.X.ToString();
                clickFields[captureClickIndex, 1].Text = p.Y.ToString();
                status.Text = "Captured " + clickNames[captureClickIndex] + ": (" + p.X + ", " + p.Y + ")";
                captureClickIndex = -1;
                return;
            }

            if (captureRow < 0 || captureColumn < 0)
            {
                status.Text = "Choose a coordinate Capture / Set start / Set end button first.";
                return;
            }

            dragFields[captureRow, captureColumn].Text = p.X.ToString();
            dragFields[captureRow, captureColumn + 1].Text = p.Y.ToString();
            status.Text = "Captured coordinates: (" + p.X + ", " + p.Y + ")";
            captureRow = -1;
            captureColumn = -1;
        }

        private void ToggleAutomation()
        {
            if (running) StopAutomation();
            else StartAutomation();
        }

        private void StartAutomation()
        {
            try { ReadUiSettings(); }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Invalid settings", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            stopRequested = false;
            running = true;
            status.Text = "RUNNING — F6 or F7 to stop";
            worker = new Thread(RunCycles) { IsBackground = true };
            worker.Start();
        }

        private void StopAutomation()
        {
            stopRequested = true;
            lock (inputLock) { ReleaseAllInputs(); }
            running = false;
            if (!IsDisposed && IsHandleCreated)
            {
                try { BeginInvoke((MethodInvoker)delegate
                {
                    if (!IsDisposed) status.Text = "STOPPED — all held inputs released";
                }); } catch { }
            }
        }

        private void RunCycles()
        {
            int completedCycles = 0;
            try
            {
                while (!stopRequested && (settings.RepeatCount == 0 || completedCycles < settings.RepeatCount))
                {
                    SetStatus("CYCLE " + (completedCycles + 1) + " — FARMING");
                    if (!RunFarmForDuration(settings.FarmDurationSeconds)) break;

                    SetStatus("CYCLE " + (completedCycles + 1) + " — BREAK");
                    if (!SleepCancelableSeconds(settings.BreakDurationSeconds)) break;

                    SetStatus("CYCLE " + (completedCycles + 1) + " — STOP FIGHTING (ESC + W)");
                    if (!TapKey(VK_ESCAPE)) break;
                    if (!SleepCancelable(250)) break;
                    if (settings.PreTeleportWalkSeconds > 0 && !HoldKeyForSeconds(VK_W, settings.PreTeleportWalkSeconds)) break;
                    if (!SleepCancelable(300)) break;

                    SetStatus("CYCLE " + (completedCycles + 1) + " — TELEPORT TO FLARIS");
                    if (!ClickAt(settings.FlarisPoint)) break;
                    SetStatus("CYCLE " + (completedCycles + 1) + " — WAITING FOR LEAVE PROMPT");
                    if (!SleepCancelableSeconds(settings.OkWaitSeconds)) break;

                    SetStatus("CYCLE " + (completedCycles + 1) + " — CLICK OK");
                    if (!ClickAtDialog(settings.OkPoint)) break;
                    if (!SleepCancelableSeconds(settings.FlarisLoadingSeconds)) break;

                    SetStatus("CYCLE " + (completedCycles + 1) + " — OPEN FARM-SITE CHANNELS");
                    if (!ClickAt(settings.FarmSitePoint)) break;
                    if (!SleepCancelableSeconds(settings.ChannelSelectSeconds)) break;

                    SetStatus("CYCLE " + (completedCycles + 1) + " — SELECT CHANNEL");
                    if (!ClickAt(settings.ChannelPoint)) break;
                    if (!SleepCancelableSeconds(settings.FarmSiteLoadingSeconds)) break;

                    SetStatus("CYCLE " + (completedCycles + 1) + " — BUFFS");
                    if (!ClickAt(settings.BuffPoint)) break;

                    SetStatus("CYCLE " + (completedCycles + 1) + " — MOVING TO FARM SPOT");
                    if (settings.UseNavigation)
                    {
                        // Navigation already leads to the farm site: no turning search afterwards,
                        // only an optional straight W push (0 = start attacking right away).
                        if (!RunNavigation(completedCycles + 1)) break;
                        if (settings.HoldWSeconds > 0 && !HoldKeyForSeconds(VK_W, settings.HoldWSeconds)) break;
                    }
                    else if (!WalkWithUnstick(settings.HoldWSeconds * 1000, (int)Math.Round(settings.HoldDSeconds * 1000m))) break;

                    completedCycles++;
                    SetStatus("CYCLE COMPLETED: " + completedCycles);
                }

                if (!stopRequested && !IsDisposed)
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        running = false;
                        status.Text = "COMPLETED — " + completedCycles + " full cycle(s)";
                    });
                }
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                {
                    try { BeginInvoke((MethodInvoker)delegate { MessageBox.Show(ex.Message, "Automation error"); }); }
                    catch { }
                }
            }
            finally
            {
                lock (inputLock) { ReleaseAllInputs(); }
                if (!IsDisposed)
                {
                    try { BeginInvoke((MethodInvoker)delegate
                    {
                        if (running && stopRequested)
                        {
                            running = false;
                            status.Text = "STOPPED";
                        }
                    }); } catch { }
                }
            }
        }

        private bool RunFarmForDuration(int seconds)
        {
            DateTime end = DateTime.UtcNow.AddSeconds(seconds);
            while (!stopRequested && DateTime.UtcNow < end)
            {
                for (int i = 0; i < settings.Steps.Length; i++)
                {
                    if (stopRequested) return false;
                    DragStep step = settings.Steps[i];
                    PerformDrag(step, i == 0 || i == 2, i == 1 || i == 3);
                    if (stopRequested) return false;
                    if (!SleepCancelable(step.DelayAfterMs)) return false;
                }
            }
            return !stopRequested;
        }

        // Dialog buttons need a real hover first and a slower press than normal clicks.
        private bool ClickAtDialog(ClickPoint point)
        {
            if (stopRequested) return false;
            SetCursorPos(point.X - 4, point.Y - 3);
            if (!SleepCancelable(120)) return false;
            SetCursorPos(point.X - 1, point.Y - 1);
            if (!SleepCancelable(80)) return false;
            SetCursorPos(point.X, point.Y);
            if (!SleepCancelable(250)) return false;
            lock (inputLock)
            {
                if (stopRequested) return false;
                SendMouse(LEFTDOWN);
            }
            try
            {
                return SleepCancelable(180);
            }
            finally
            {
                lock (inputLock) { SendMouse(LEFTUP); }
            }
        }

        private bool ClickAt(ClickPoint point)
        {
            if (stopRequested) return false;
            SetCursorPos(point.X, point.Y);
            if (!SleepCancelable(50)) return false;
            lock (inputLock)
            {
                if (stopRequested) return false;
                SendMouse(LEFTDOWN);
            }
            try
            {
                return SleepCancelable(60);
            }
            finally
            {
                lock (inputLock) { SendMouse(LEFTUP); }
            }
        }

        // Walks forward (W) in short bursts. After each burst the screen is compared with
        // how it looked before; if nothing moved the character is blocked (wall, tree, gate
        // edge), so it turns with D a little and tries again until it moves freely.
        private bool WalkWithUnstick(int totalMs, int turnMs)
        {
            if (turnMs < 300) turnMs = 300;
            const int burstMs = 600;
            const double movedThreshold = 10.0;   // log showed: moving = 30-45, blocked = 3-5
            const int maxConsecutiveStuck = 40;
            WalkLog("--- walk start: total " + totalMs + "ms, turn " + turnMs + "ms");

            // Only time spent really moving counts toward the W duration,
            // so turning around to find the gate never eats the walking time.
            int movedMs = 0;
            DateTime hardEnd = DateTime.UtcNow.AddMilliseconds(totalMs + 60000);
            int stuck = 0, burstNo = 0;

            while (!stopRequested && movedMs < totalMs && DateTime.UtcNow < hardEnd)
            {
                byte[] before = CaptureSignature();
                int len = Math.Min(burstMs, Math.Max(100, totalMs - movedMs));
                if (!HoldKeyForMilliseconds(VK_W, len)) return false;
                if (!SleepCancelable(80)) return false;
                byte[] after = CaptureSignature();

                burstNo++;
                double diff = (before != null && after != null) ? SignatureDifference(before, after) : -1;
                bool blocked = diff >= 0 && diff < movedThreshold;
                WalkLog("burst " + burstNo + " diff=" + diff.ToString("0.00", CultureInfo.InvariantCulture)
                    + (blocked ? " BLOCKED -> turn D" : " moving") + " movedMs=" + movedMs);

                if (blocked)
                {
                    stuck++;
                    if (stuck > maxConsecutiveStuck)
                    {
                        SetStatus("STUCK — could not find a way, continuing");
                        WalkLog("gave up");
                        return true;
                    }
                    if (!HoldKeyForMilliseconds(VK_D, turnMs)) return false;
                    if (!SleepCancelable(80)) return false;
                }
                else
                {
                    stuck = 0;
                    movedMs += len;
                }
            }
            WalkLog("walk end, movedMs=" + movedMs);
            return !stopRequested;
        }

        private void WalkLog(string line)
        {
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "raYUMA-walk-log.txt");
                FileInfo fi = new FileInfo(path);
                if (fi.Exists && fi.Length > 300000) fi.Delete();
                File.AppendAllText(path, DateTime.Now.ToString("HH:mm:ss.fff") + "  " + line + Environment.NewLine);
            }
            catch { }
        }

        // 32x32 grayscale thumbnail of the middle of the screen the cursor is on.
        private byte[] CaptureSignature()
        {
            try
            {
                Rectangle scr = Screen.FromPoint(Cursor.Position).Bounds;
                Rectangle r = new Rectangle(scr.Left + scr.Width / 4, scr.Top + scr.Height / 4, scr.Width / 2, scr.Height / 2);
                using (Bitmap full = new Bitmap(r.Width, r.Height))
                using (Bitmap small = new Bitmap(32, 32))
                {
                    using (Graphics g = Graphics.FromImage(full)) g.CopyFromScreen(r.Location, Point.Empty, r.Size);
                    using (Graphics g = Graphics.FromImage(small))
                    {
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
                        g.DrawImage(full, new Rectangle(0, 0, 32, 32));
                    }
                    byte[] sig = new byte[32 * 32];
                    for (int y = 0; y < 32; y++)
                        for (int x = 0; x < 32; x++)
                        {
                            Color c = small.GetPixel(x, y);
                            sig[y * 32 + x] = (byte)((c.R * 30 + c.G * 59 + c.B * 11) / 100);
                        }
                    return sig;
                }
            }
            catch { return null; }
        }

        private static double SignatureDifference(byte[] a, byte[] b)
        {
            long sum = 0;
            for (int i = 0; i < a.Length; i++) sum += Math.Abs(a[i] - b[i]);
            return (double)sum / a.Length;
        }

        private bool RunNavigation(int cycleNo)
        {
            ClickPoint[] pts = { settings.Nav1Point, settings.Nav2Point, settings.Nav3Point, settings.Nav4Point, settings.Nav5Point, settings.Nav6Point, settings.Nav7Point, settings.Nav8Point };
            int[] waits = { settings.Nav1WaitSeconds, settings.Nav2WaitSeconds, settings.Nav3WaitSeconds, settings.Nav4WaitSeconds, settings.Nav5WaitSeconds, settings.Nav6WaitSeconds, settings.Nav7WaitSeconds, settings.Nav8WaitSeconds };
            bool[] use = { true, settings.UseNav2, settings.UseNav3, settings.UseNav4, settings.UseNav5, settings.UseNav6, settings.UseNav7, settings.UseNav8 };
            for (int k = 0; k < 8; k++)
            {
                if (!use[k] || pts[k] == null) continue;
                SetStatus("CYCLE " + cycleNo + " — NAVIGATION " + (k + 1));
                if (!ClickAtDialog(pts[k])) return false;
                if (k == 0 && settings.NavWalkSeconds > 0)
                {
                    // Character now faces the right way, but the camera only follows once D is pressed.
                    if (!SleepCancelable(300)) return false;
                    SetStatus("CYCLE " + cycleNo + " — D (CAMERA FOLLOW)");
                    if (!HoldKeyForMilliseconds(VK_D, (int)Math.Round(settings.NavWalkSeconds * 1000m))) return false;
                }
                if (!SleepCancelableSeconds(waits[k])) return false;
            }
            return true;
        }

        private bool TapKey(ushort key)
        {
            if (stopRequested) return false;
            lock (inputLock)
            {
                if (stopRequested) return false;
                SendKey(key, false);
            }
            try { return SleepCancelable(80); }
            finally { lock (inputLock) { SendKey(key, true); } }
        }

        private bool HoldKeyForSeconds(ushort key, int seconds)
        {
            return HoldKeyForMilliseconds(key, seconds * 1000);
        }

        private bool HoldKeyForMilliseconds(ushort key, int milliseconds)
        {
            if (stopRequested) return false;
            lock (inputLock)
            {
                if (stopRequested) return false;
                SendKey(key, false);
            }
            try
            {
                return SleepCancelable(milliseconds);
            }
            finally
            {
                lock (inputLock) { SendKey(key, true); }
            }
        }

        private void PerformDrag(DragStep s, bool shift, bool right)
        {
            if (stopRequested) return;
            SetCursorPos(s.StartX, s.StartY);
            if (!SleepCancelable(40)) return;
            lock (inputLock)
            {
                if (stopRequested) return;
                if (shift) SendKey(VK_SHIFT, false);
                SendMouse(right ? RIGHTDOWN : LEFTDOWN);
            }

            try
            {
                int frames = Math.Max(1, Math.Min(500, s.DurationMs / 10));
                for (int n = 1; n <= frames; n++)
                {
                    if (stopRequested) break;
                    double t = (double)n / frames;
                    SetCursorPos(
                        (int)Math.Round(s.StartX + (s.EndX - s.StartX) * t),
                        (int)Math.Round(s.StartY + (s.EndY - s.StartY) * t));
                    if (!SleepCancelable(Math.Max(1, s.DurationMs / frames))) break;
                }
            }
            finally
            {
                lock (inputLock)
                {
                    SendMouse(right ? RIGHTUP : LEFTUP);
                    if (shift) SendKey(VK_SHIFT, true);
                }
            }
        }

        private bool SleepCancelableSeconds(int seconds)
        {
            long totalMs = (long)seconds * 1000L;
            long waited = 0;
            while (waited < totalMs && !stopRequested)
            {
                int part = (int)Math.Min(50, totalMs - waited);
                Thread.Sleep(part);
                waited += part;
            }
            return !stopRequested;
        }

        private bool SleepCancelable(int ms)
        {
            int waited = 0;
            while (waited < ms && !stopRequested)
            {
                int part = Math.Min(10, ms - waited);
                Thread.Sleep(part);
                waited += part;
            }
            return !stopRequested;
        }

        private void SetStatus(string message)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke((MethodInvoker)delegate { if (!IsDisposed) status.Text = message; }); }
            catch { }
        }

        private static void SendMouse(uint flags)
        {
            INPUT i = new INPUT();
            i.type = INPUT_MOUSE;
            i.U.mi.dwFlags = flags;
            INPUT[] a = new INPUT[] { i };
            SendInput(1, a, Marshal.SizeOf(typeof(INPUT)));
        }

        private static void SendKey(ushort key, bool up)
        {
            INPUT i = new INPUT();
            i.type = INPUT_KEYBOARD;
            i.U.ki.wVk = key;
            i.U.ki.dwFlags = up ? KEYUP : 0;
            INPUT[] a = new INPUT[] { i };
            SendInput(1, a, Marshal.SizeOf(typeof(INPUT)));
        }

        private static void ReleaseAllInputs()
        {
            SendMouse(LEFTUP);
            SendMouse(RIGHTUP);
            SendKey(VK_SHIFT, true);
            SendKey(VK_W, true);
            SendKey(VK_D, true);
        }

        private static int ParseIntField(TextBox tb, string fieldName)
        {
            int val;
            if (!int.TryParse(tb.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out val))
                throw new FormatException("Invalid integer for " + fieldName + ": \"" + tb.Text + "\"");
            return val;
        }

        private void ReadUiSettings()
        {
            if (settings.Steps == null || settings.Steps.Length != 4)
            {
                settings.Steps = new DragStep[4];
            }

            for (int r = 0; r < 4; r++)
            {
                if (settings.Steps[r] == null) settings.Steps[r] = new DragStep();
                DragStep s = settings.Steps[r];
                string rowLabel = actions[r];

                s.StartX = ParseIntField(dragFields[r, 0], rowLabel + " Start X");
                s.StartY = ParseIntField(dragFields[r, 1], rowLabel + " Start Y");
                s.EndX = ParseIntField(dragFields[r, 2], rowLabel + " End X");
                s.EndY = ParseIntField(dragFields[r, 3], rowLabel + " End Y");
                s.DurationMs = Math.Max(0, ParseIntField(dragFields[r, 4], rowLabel + " Drag ms"));
                s.DelayAfterMs = Math.Max(0, ParseIntField(dragFields[r, 5], rowLabel + " Pause ms"));
            }

            settings.RepeatCount = (int)repeat.Value;
            settings.FarmDurationSeconds = (int)farmDuration.Value;
            settings.BreakDurationSeconds = (int)breakDuration.Value;
            settings.PreTeleportWalkSeconds = (int)preWalk.Value;
            settings.OkWaitSeconds = (int)okWait.Value;
            settings.FlarisLoadingSeconds = (int)flarisLoading.Value;
            settings.ChannelSelectSeconds = (int)channelSelect.Value;
            settings.FarmSiteLoadingSeconds = (int)farmSiteLoading.Value;
            settings.HoldWSeconds = (int)holdW.Value;
            settings.HoldDSeconds = holdD.Value;

            settings.FlarisPoint = new ClickPoint
            {
                X = ParseIntField(clickFields[0, 0], clickNames[0] + " X"),
                Y = ParseIntField(clickFields[0, 1], clickNames[0] + " Y")
            };
            settings.FarmSitePoint = new ClickPoint
            {
                X = ParseIntField(clickFields[1, 0], clickNames[1] + " X"),
                Y = ParseIntField(clickFields[1, 1], clickNames[1] + " Y")
            };
            settings.ChannelPoint = new ClickPoint
            {
                X = ParseIntField(clickFields[2, 0], clickNames[2] + " X"),
                Y = ParseIntField(clickFields[2, 1], clickNames[2] + " Y")
            };
            settings.BuffPoint = new ClickPoint
            {
                X = ParseIntField(clickFields[3, 0], clickNames[3] + " X"),
                Y = ParseIntField(clickFields[3, 1], clickNames[3] + " Y")
            };
            settings.UseNavigation = navUse[0].Checked;
            settings.NavWalkSeconds = navWalk.Value;
            settings.UseNav2 = navUse[1].Checked;
            settings.UseNav3 = navUse[2].Checked;
            settings.UseNav4 = navUse[3].Checked;
            settings.Nav1WaitSeconds = (int)navWait[0].Value;
            settings.Nav2WaitSeconds = (int)navWait[1].Value;
            settings.Nav3WaitSeconds = (int)navWait[2].Value;
            settings.Nav4WaitSeconds = (int)navWait[3].Value;
            settings.UseNav5 = navUse[4].Checked;
            settings.UseNav6 = navUse[5].Checked;
            settings.UseNav7 = navUse[6].Checked;
            settings.UseNav8 = navUse[7].Checked;
            settings.Nav5WaitSeconds = (int)navWait[4].Value;
            settings.Nav6WaitSeconds = (int)navWait[5].Value;
            settings.Nav7WaitSeconds = (int)navWait[6].Value;
            settings.Nav8WaitSeconds = (int)navWait[7].Value;
            settings.Nav5Point = ReadClick(9);
            settings.Nav6Point = ReadClick(10);
            settings.Nav7Point = ReadClick(11);
            settings.Nav8Point = ReadClick(12);
            settings.Nav1Point = ReadClick(5);
            settings.Nav2Point = ReadClick(6);
            settings.Nav3Point = ReadClick(7);
            settings.Nav4Point = ReadClick(8);
            settings.OkPoint = new ClickPoint
            {
                X = ParseIntField(clickFields[4, 0], clickNames[4] + " X"),
                Y = ParseIntField(clickFields[4, 1], clickNames[4] + " Y")
            };
        }

        private ClickPoint ReadClick(int i)
        {
            return new ClickPoint
            {
                X = ParseIntField(clickFields[i, 0], clickNames[i] + " X"),
                Y = ParseIntField(clickFields[i, 1], clickNames[i] + " Y")
            };
        }

        private void ApplySettingsToUi()
        {
            if (settings.Steps == null || settings.Steps.Length != 4)
            {
                settings.Steps = new DragStep[]
                {
                    new DragStep(),
                    new DragStep { StartX = 650, StartY = 400, EndX = 500, EndY = 400 },
                    new DragStep(),
                    new DragStep { StartX = 500, StartY = 400, EndX = 650, EndY = 400 }
                };
            }

            for (int r = 0; r < 4; r++)
            {
                if (settings.Steps[r] == null) settings.Steps[r] = new DragStep();
                DragStep s = settings.Steps[r];
                dragFields[r, 0].Text = s.StartX.ToString();
                dragFields[r, 1].Text = s.StartY.ToString();
                dragFields[r, 2].Text = s.EndX.ToString();
                dragFields[r, 3].Text = s.EndY.ToString();
                dragFields[r, 4].Text = s.DurationMs.ToString();
                dragFields[r, 5].Text = s.DelayAfterMs.ToString();
            }

            repeat.Value = Clamp(settings.RepeatCount, repeat.Minimum, repeat.Maximum);
            farmDuration.Value = Clamp(settings.FarmDurationSeconds, farmDuration.Minimum, farmDuration.Maximum);
            breakDuration.Value = Clamp(settings.BreakDurationSeconds, breakDuration.Minimum, breakDuration.Maximum);
            preWalk.Value = Clamp(settings.PreTeleportWalkSeconds, preWalk.Minimum, preWalk.Maximum);
            navUse[0].Checked = settings.UseNavigation;
            navUse[4].Checked = settings.UseNav5;
            navUse[5].Checked = settings.UseNav6;
            navUse[6].Checked = settings.UseNav7;
            navUse[7].Checked = settings.UseNav8;
            navWait[4].Value = Clamp(settings.Nav5WaitSeconds, navWait[4].Minimum, navWait[4].Maximum);
            navWait[5].Value = Clamp(settings.Nav6WaitSeconds, navWait[5].Minimum, navWait[5].Maximum);
            navWait[6].Value = Clamp(settings.Nav7WaitSeconds, navWait[6].Minimum, navWait[6].Maximum);
            navWait[7].Value = Clamp(settings.Nav8WaitSeconds, navWait[7].Minimum, navWait[7].Maximum);
            navWalk.Value = Clamp(settings.NavWalkSeconds, navWalk.Minimum, navWalk.Maximum);
            navUse[1].Checked = settings.UseNav2;
            navUse[2].Checked = settings.UseNav3;
            navUse[3].Checked = settings.UseNav4;
            navWait[0].Value = Clamp(settings.Nav1WaitSeconds, navWait[0].Minimum, navWait[0].Maximum);
            navWait[1].Value = Clamp(settings.Nav2WaitSeconds, navWait[1].Minimum, navWait[1].Maximum);
            navWait[2].Value = Clamp(settings.Nav3WaitSeconds, navWait[2].Minimum, navWait[2].Maximum);
            navWait[3].Value = Clamp(settings.Nav4WaitSeconds, navWait[3].Minimum, navWait[3].Maximum);
            okWait.Value = Clamp(settings.OkWaitSeconds, okWait.Minimum, okWait.Maximum);
            flarisLoading.Value = Clamp(settings.FlarisLoadingSeconds, flarisLoading.Minimum, flarisLoading.Maximum);
            channelSelect.Value = Clamp(settings.ChannelSelectSeconds, channelSelect.Minimum, channelSelect.Maximum);
            farmSiteLoading.Value = Clamp(settings.FarmSiteLoadingSeconds, farmSiteLoading.Minimum, farmSiteLoading.Maximum);
            holdW.Value = Clamp(settings.HoldWSeconds, holdW.Minimum, holdW.Maximum);
            holdD.Value = Clamp(settings.HoldDSeconds, holdD.Minimum, holdD.Maximum);

            ClickPoint[] points = new ClickPoint[]
            {
                settings.FlarisPoint ?? new ClickPoint { X = 500, Y = 400 },
                settings.FarmSitePoint ?? new ClickPoint { X = 600, Y = 400 },
                settings.ChannelPoint ?? new ClickPoint { X = 650, Y = 450 },
                settings.BuffPoint ?? new ClickPoint { X = 700, Y = 400 },
                settings.OkPoint ?? new ClickPoint { X = 893, Y = 569 },
                settings.Nav1Point ?? new ClickPoint { X = 1500, Y = 100 },
                settings.Nav2Point ?? new ClickPoint { X = 1500, Y = 120 },
                settings.Nav3Point ?? new ClickPoint { X = 1500, Y = 140 },
                settings.Nav4Point ?? new ClickPoint { X = 1500, Y = 160 },
                settings.Nav5Point ?? new ClickPoint { X = 1500, Y = 180 },
                settings.Nav6Point ?? new ClickPoint { X = 1500, Y = 200 },
                settings.Nav7Point ?? new ClickPoint { X = 1500, Y = 220 },
                settings.Nav8Point ?? new ClickPoint { X = 1500, Y = 240 }
            };

            for (int i = 0; i < 13; i++)
            {
                clickFields[i, 0].Text = points[i].X.ToString();
                clickFields[i, 1].Text = points[i].Y.ToString();
            }
        }

        private void SaveSettings()
        {
            try
            {
                ReadUiSettings();
                XmlSerializer serializer = new XmlSerializer(typeof(AppSettings));
                using (FileStream fs = File.Create(settingsPath))
                {
                    serializer.Serialize(fs, settings);
                }
                status.Text = "SAVED — " + Path.GetFileName(settingsPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Save failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadSettings()
        {
            if (!File.Exists(settingsPath))
            {
                settings = new AppSettings();
                ApplySettingsToUi();
                return;
            }

            try
            {
                XmlSerializer serializer = new XmlSerializer(typeof(AppSettings));
                using (FileStream fs = File.OpenRead(settingsPath))
                {
                    AppSettings loaded = serializer.Deserialize(fs) as AppSettings;
                    settings = loaded ?? new AppSettings();
                }
                ApplySettingsToUi();
                status.Text = "LOADED — " + Path.GetFileName(settingsPath);
            }
            catch (Exception ex)
            {
                settings = new AppSettings();
                ApplySettingsToUi();
                MessageBox.Show("Could not load settings, using defaults.\n\n" + ex.Message, "Load warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}