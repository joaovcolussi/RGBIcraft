using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.InteropServices;
using RGBIcraft.Core;
using RGBIcraft.UI.Controls;

namespace RGBIcraft.UI;

internal sealed class MainForm : Form
{
    private const int LogicalWidth = 1180;
    private const int LogicalHeight = 760;
    private const string QuitEventName = @"Local\RGBIcraft-Quit";
    private const string ShowEventName = @"Local\RGBIcraft-Show";

    private const int WmEndSession = 0x0016;
    private const int WmPowerBroadcast = 0x0218;
    private const int PbtApmResumeAutomatic = 0x0012;

    // Uma falha isolada é repetida pelo próprio motor; só após várias seguidas
    // a sessão inteira (driver e dispositivo) é refeita.
    private const int FaultsBeforeReconnect = 5;
    private static readonly int[] RetryDelaysSeconds = [2, 4, 8, 15, 30, 60, 60, 60];

    private readonly bool _startHidden;
    private readonly LightingSettings _settings;
    private readonly Sidebar _sidebar;
    private readonly LightingPage _lightingPage;
    private readonly SettingsPage _settingsPage;
    private readonly ConnectView _connectView;
    private readonly PowerControl _powerControl;
    private readonly WindowButton _minimizeButton;
    private readonly WindowButton _closeButton;
    private readonly System.Windows.Forms.Timer _saveTimer;
    private readonly System.Windows.Forms.Timer _trimTimer;
    private readonly System.Windows.Forms.Timer _retryTimer;

    private bool _allowVisible;
    private bool _runtimeInitialized;
    private bool _connecting;
    private bool _connected;
    private bool _exiting;
    private bool _cleanedUp;
    private bool _balloonShown;
    private int _currentPage;
    private EngineStatus _engineStatus = EngineStatus.Ok;

    private int _retryAttempt;
    private int _faultCount;
    private DateTime _connectedAtUtc;
    private Task<DriverSession>? _connectTask;
    private Task? _teardownTask;

    private DriverSession? _session;
    private LightingEngine? _engine;
    private ProbeResult? _probe;
    private Icon? _appIcon;

    private NotifyIcon? _notifyIcon;
    private ContextMenuStrip? _trayMenu;
    private ToolStripMenuItem? _trayOpenItem;
    private ToolStripMenuItem? _trayOnItem;
    private ToolStripMenuItem? _trayOffItem;

    private EventWaitHandle? _quitEvent;
    private EventWaitHandle? _showEvent;
    private Thread? _signalThread;

    public MainForm(bool startHidden)
    {
        _startHidden = startHidden;
        _settings = SettingsStore.Load();
        _settings.Normalize();

        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(LogicalWidth, LogicalHeight);
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = true;
        Text = "RGBIcraft";
        BackColor = Theme.Background;
        DoubleBuffered = true;
        KeyPreview = true;

        try
        {
            _appIcon = LoadEmbeddedIcon();
            Icon = _appIcon;
        }
        catch (Exception error)
        {
            Log.Warn($"Não foi possível carregar o ícone: {error.Message}");
        }

        _sidebar = new Sidebar
        {
            Location = new Point(0, 0),
        };
        _sidebar.NavChanged += ShowPage;
        _sidebar.ExitRequested += ExitApp;
        _sidebar.DragRequested += DragWindow;
        Controls.Add(_sidebar);

        _lightingPage = new LightingPage(_settings)
        {
            Location = new Point(256, 82),
        };
        _lightingPage.SettingsChanged += OnSettingsChanged;
        Controls.Add(_lightingPage);

        _settingsPage = new SettingsPage(_settings)
        {
            Location = new Point(256, 82),
            Visible = false,
        };
        _settingsPage.SettingsChanged += OnSettingsChanged;
        Controls.Add(_settingsPage);

        _connectView = new ConnectView
        {
            Location = new Point(256, 82),
        };
        _connectView.RetryRequested += RetryNow;
        _connectView.ShowConnecting("Preparando o driver temporário…");
        Controls.Add(_connectView);

        _powerControl = new PowerControl
        {
            Location = new Point(902, 12),
            Enabled = false,
        };
        _powerControl.SetCheckedSilent(_settings.Power);
        _powerControl.CheckedChanged += OnPowerChanged;
        Controls.Add(_powerControl);

        _minimizeButton = new WindowButton(WindowButtonKind.Minimize)
        {
            Location = new Point(1088, 14),
        };
        _minimizeButton.Clicked += () => WindowState = FormWindowState.Minimized;
        Controls.Add(_minimizeButton);

        _closeButton = new WindowButton(WindowButtonKind.Close)
        {
            Location = new Point(1128, 14),
        };
        _closeButton.Clicked += Close;
        Controls.Add(_closeButton);

        _sidebar.BringToFront();
        _powerControl.BringToFront();
        _minimizeButton.BringToFront();
        _closeButton.BringToFront();

        _saveTimer = new System.Windows.Forms.Timer { Interval = 450 };
        _saveTimer.Tick += (_, _) =>
        {
            _saveTimer.Stop();
            SettingsStore.Save(_settings);
        };

        _trimTimer = new System.Windows.Forms.Timer { Interval = 1500 };
        _trimTimer.Tick += (_, _) =>
        {
            _trimTimer.Stop();
            TrimMemoryWhenIdle();
        };

        _retryTimer = new System.Windows.Forms.Timer();
        _retryTimer.Tick += (_, _) => BeginConnect();

        ShowCurrentPage();
        UpdateHeaderForPage();
        Log.Info($"Aplicativo iniciado (oculto={startHidden}).");
    }

    protected override CreateParams CreateParams
    {
        get
        {
            const int CsDropShadow = 0x00020000;
            var cp = base.CreateParams;
            cp.ClassStyle |= CsDropShadow;
            return cp;
        }
    }

    protected override void SetVisibleCore(bool value)
    {
        if (_startHidden && !_allowVisible && value)
        {
            if (!IsHandleCreated)
            {
                CreateHandle();
            }

            base.SetVisibleCore(false);
            return;
        }

        base.SetVisibleCore(value);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyRoundedCorners();
        if (!_runtimeInitialized)
        {
            BeginInvoke(new Action(InitializeRuntime));
        }
    }

    private void InitializeRuntime()
    {
        if (_runtimeInitialized || IsDisposed)
        {
            return;
        }

        _runtimeInitialized = true;
        InitializeTray();
        InitializeSignals();

        if (_settings.StartWithWindows && !_startHidden)
        {
            _ = EnsureStartupTaskAsync();
        }

        BeginConnect();
    }

    private async Task EnsureStartupTaskAsync()
    {
        var ok = await Task.Run(() => StartupManager.SetEnabled(true, out var error) ? (true, null) : (false, error));
        if (!ok.Item1)
        {
            Log.Warn($"Não foi possível atualizar a tarefa de inicialização: {ok.Item2}");
            PostToUi(() =>
            {
                if (_exiting)
                {
                    return;
                }

                _settings.StartWithWindows = false;
                _settingsPage.SyncFromSettings();
                OnSettingsChanged();
            });
        }
    }

    private void InitializeTray()
    {
        _appIcon ??= SystemIcons.Application;
        _trayMenu = new ContextMenuStrip
        {
            Renderer = new ToolStripProfessionalRenderer(new DarkColorTable()),
            ShowImageMargin = false,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular, GraphicsUnit.Point),
            BackColor = Theme.SurfaceRaised,
            ForeColor = Theme.TextPrimary,
            Padding = new Padding(4, 5, 4, 5),
        };

        _trayOpenItem = new ToolStripMenuItem("Abrir RGBIcraft");
        _trayOpenItem.Font = new Font(_trayMenu.Font, FontStyle.Bold);
        _trayOpenItem.Click += (_, _) => ShowFromTray();

        _trayOnItem = new ToolStripMenuItem("Ligar luzes");
        _trayOnItem.Click += (_, _) => SetPowerFromTray(true);

        _trayOffItem = new ToolStripMenuItem("Desligar luzes");
        _trayOffItem.Click += (_, _) => SetPowerFromTray(false);

        var exitItem = new ToolStripMenuItem("Sair");
        exitItem.Click += (_, _) => ExitApp();

        _trayMenu.Items.Add(_trayOpenItem);
        _trayMenu.Items.Add(new ToolStripSeparator());
        _trayMenu.Items.Add(_trayOnItem);
        _trayMenu.Items.Add(_trayOffItem);
        _trayMenu.Items.Add(new ToolStripSeparator());
        _trayMenu.Items.Add(exitItem);
        _trayMenu.Opening += (_, _) =>
        {
            if (_trayOpenItem is not null)
            {
                _trayOpenItem.Text = Visible ? "Mostrar RGBIcraft" : "Abrir RGBIcraft";
            }

            if (_trayOnItem is not null)
            {
                _trayOnItem.Enabled = _connected && !_settings.Power;
            }

            if (_trayOffItem is not null)
            {
                _trayOffItem.Enabled = _connected && _settings.Power;
            }
        };

        _notifyIcon = new NotifyIcon
        {
            Icon = _appIcon,
            Text = "RGBIcraft — Arc B580 iCraft",
            Visible = true,
            ContextMenuStrip = _trayMenu,
        };
        _notifyIcon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                ShowFromTray();
            }
        };
        _notifyIcon.BalloonTipClicked += (_, _) => ShowFromTray();
    }

    private void InitializeSignals()
    {
        try
        {
            _quitEvent = new EventWaitHandle(false, EventResetMode.AutoReset, QuitEventName);
            _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
            _signalThread = new Thread(() =>
            {
                try
                {
                    var handles = new WaitHandle[] { _showEvent, _quitEvent };
                    while (true)
                    {
                        var signaled = WaitHandle.WaitAny(handles);
                        if (signaled == 1)
                        {
                            PostToUi(ExitApp);
                            break;
                        }

                        if (signaled == 0)
                        {
                            PostToUi(ShowFromTray);
                        }
                    }
                }
                catch
                {
                    // Encerramento do processo.
                }
            })
            {
                IsBackground = true,
                Name = "RGBIcraft Signal Listener",
            };
            _signalThread.Start();
        }
        catch (Exception error)
        {
            Log.Warn($"Não foi possível criar os sinais do aplicativo: {error.Message}");
        }
    }

    private static Icon LoadEmbeddedIcon()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico")
                           ?? throw new InvalidOperationException("Ícone embutido não encontrado.");
        return new Icon(stream);
    }

    private void ApplyRoundedCorners()
    {
        try
        {
            var preference = 2; // DWMWCP_ROUND
            _ = DwmSetWindowAttribute(Handle, 33, ref preference, sizeof(int));
        }
        catch
        {
            // Windows 10 não suporta cantos arredondados por DWM; o app continua funcionando.
        }
    }

    private void ShowCurrentPage()
    {
        _lightingPage.Visible = _connected && _currentPage == 0;
        _settingsPage.Visible = _connected && _currentPage == 1;
        _connectView.Visible = !_connected;
        if (!_connected)
        {
            _connectView.BringToFront();
        }
    }

    private void ShowPage(int index)
    {
        _currentPage = Math.Clamp(index, 0, 1);
        _sidebar.SetPage(_currentPage);
        ShowCurrentPage();
        if (_currentPage == 1)
        {
            _settingsPage.SyncFromSettings();
        }
        else
        {
            _lightingPage.RefreshFromSettings();
        }

        UpdateHeaderForPage();
    }

    private void UpdateHeaderForPage()
    {
        Invalidate();
    }

    private async void BeginConnect()
    {
        if (_connecting || _exiting)
        {
            return;
        }

        _retryTimer.Stop();
        _connecting = true;
        _connected = false;
        _lightingPage.Visible = false;
        _settingsPage.Visible = false;
        _connectView.ShowConnecting("Preparando o driver temporário…");
        _connectView.Visible = true;
        _connectView.BringToFront();
        _powerControl.Enabled = false;
        _sidebar.SetDevice("CONECTANDO…", Theme.Warning, "preparando o controlador");
        SetTrayText("RGBIcraft — conectando…");

        DriverSession? acquired = null;
        LightingEngine? newEngine = null;
        Task<DriverSession>? connectTask = null;
        try
        {
            IProgress<string> progress = new Progress<string>(message =>
            {
                if (!_exiting)
                {
                    _connectView.SetMessage(message);
                }
            });

            connectTask = Task.Run(() => DriverSession.Acquire(message => progress.Report(message)));
            _connectTask = connectTask;
            acquired = await connectTask;
            if (_exiting || _connectTask != connectTask)
            {
                // O encerramento já assumiu (e limpou) esta sessão.
                acquired.Cleanup();
                return;
            }

            _connectTask = null;

            newEngine = new LightingEngine(acquired.Device, _settings);
            newEngine.StatusChanged += OnEngineStatusChanged;

            _session = acquired;
            _engine = newEngine;
            _probe = acquired.Probe;
            acquired = null;
            newEngine = null;

            _engineStatus = EngineStatus.Ok;
            _faultCount = 0;
            _connectedAtUtc = DateTime.UtcNow;
            _engine.Start();

            _connected = true;
            _connecting = false;
            _sidebar.SetDevice("PLACA CONECTADA", Theme.Success, $"30 LEDs · {_probe.FirmwareLabel}");
            _settingsPage.SetDeviceInfo(_probe.Signature, _probe.FirmwareLabel);
            _powerControl.SetCheckedSilent(_settings.Power);
            _powerControl.Enabled = true;
            _connectView.Visible = false;
            SetTrayText("RGBIcraft — Arc B580 iCraft");
            ShowCurrentPage();
            _lightingPage.SetEngineStatus(EngineStatus.Ok);
            Log.Info("Sessão conectada e motor de iluminação iniciado.");
            if (!Visible)
            {
                ScheduleMemoryTrim();
            }
        }
        catch (Exception error)
        {
            newEngine?.Dispose();
            if (acquired is not null)
            {
                acquired.Cleanup();
            }

            if (_exiting || (connectTask is not null && _connectTask != connectTask && _connectTask is not null))
            {
                return;
            }

            _connectTask = null;
            _connecting = false;
            _connected = false;
            var message = DescribeError(error);
            Log.Error("Falha ao conectar: " + message);
            if (ScheduleRetry() is { } delay)
            {
                message += $"\n\nNova tentativa automática em {delay} s.";
            }

            _sidebar.SetDevice("SEM CONEXÃO", Theme.Danger, "driver não carregado");
            SetTrayText("RGBIcraft — sem conexão");
            _connectView.ShowError(message);
            ShowCurrentPage();
        }
    }

    private void RetryNow()
    {
        _retryAttempt = 0;
        BeginConnect();
    }

    /// <summary>
    /// Agenda outra conexão com espera crescente e devolve o atraso, ou null
    /// quando as tentativas automáticas acabaram.
    /// </summary>
    private int? ScheduleRetry()
    {
        if (_exiting || _retryAttempt >= RetryDelaysSeconds.Length)
        {
            return null;
        }

        var delay = RetryDelaysSeconds[_retryAttempt++];
        _retryTimer.Stop();
        _retryTimer.Interval = delay * 1000;
        _retryTimer.Start();
        Log.Info($"Nova tentativa de conexão em {delay} s ({_retryAttempt}/{RetryDelaysSeconds.Length}).");
        return delay;
    }

    /// <summary>Refaz a sessão quando o dispositivo deixou de responder.</summary>
    private async void RecoverSession()
    {
        if (_connecting || _exiting || _session is null)
        {
            return;
        }

        Log.Warn("Dispositivo sem resposta; refazendo a sessão com o controlador.");
        var engine = _engine;
        var session = _session;
        _engine = null;
        _session = null;
        _connecting = true;
        _connected = false;
        if (engine is not null)
        {
            engine.StatusChanged -= OnEngineStatusChanged;
        }

        // Se a conexão durou, é uma falha nova; senão mantém a espera crescente.
        if (DateTime.UtcNow - _connectedAtUtc > TimeSpan.FromMinutes(1))
        {
            _retryAttempt = 0;
        }

        _powerControl.Enabled = false;
        _sidebar.SetDevice("RECONECTANDO", Theme.Warning, "preparando o controlador");
        SetTrayText("RGBIcraft — reconectando…");
        _connectView.ShowConnecting("Reconectando ao controlador de luz…");
        ShowCurrentPage();

        var teardownTask = Task.Run(() =>
        {
            try
            {
                engine?.Dispose();
                if (session.Cleanup() is { } warning)
                {
                    Log.Warn("Limpeza do driver: " + warning);
                }
            }
            catch (Exception error)
            {
                Log.Warn($"Falha ao encerrar a sessão anterior: {error.Message}");
            }
        });
        _teardownTask = teardownTask;
        await teardownTask;
        if (_exiting || _teardownTask != teardownTask)
        {
            // O encerramento já assumiu esta desmontagem.
            return;
        }

        _teardownTask = null;
        _connecting = false;
        if (ScheduleRetry() is null)
        {
            _sidebar.SetDevice("SEM CONEXÃO", Theme.Danger, "placa sem resposta");
            SetTrayText("RGBIcraft — sem conexão");
            _connectView.ShowError("A placa parou de responder. Clique em Tentar novamente.");
        }
    }

    private void OnSystemResumed()
    {
        if (_exiting)
        {
            return;
        }

        Log.Info("Windows voltou da suspensão; reenviando a iluminação.");
        if (_engine is not null)
        {
            _engine.RequestRefresh();
        }
        else if (!_connecting)
        {
            _retryAttempt = 0;
            ScheduleRetry();
        }
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == WmPowerBroadcast && m.WParam.ToInt64() == PbtApmResumeAutomatic)
        {
            OnSystemResumed();
        }
        else if (m.Msg == WmEndSession && m.WParam == IntPtr.Zero && _cleanedUp && !IsDisposed)
        {
            // Outro programa cancelou o desligamento depois da nossa limpeza.
            _exiting = false;
            _cleanedUp = false;
            _retryAttempt = 0;
            _lightingPage.SetPreviewActive(Visible);
            BeginConnect();
        }
    }

    private static string DescribeError(Exception error)
    {
        if (error is AggregateException aggregate && aggregate.InnerException is not null)
        {
            error = aggregate.InnerException;
        }

        if (error is TargetInvocationException invocation && invocation.InnerException is not null)
        {
            error = invocation.InnerException;
        }

        return string.IsNullOrWhiteSpace(error.Message) ? error.GetType().Name : error.Message;
    }

    private void OnSettingsChanged()
    {
        _saveTimer.Stop();
        _saveTimer.Start();
        if (_engine is not null)
        {
            _engine.Update(_settings);
        }
    }

    private void OnPowerChanged(bool value)
    {
        if (_exiting)
        {
            return;
        }

        _settings.Power = value;
        _lightingPage.RefreshFromSettings();
        OnSettingsChanged();
        Log.Info($"Luzes {(value ? "ligadas" : "desligadas")} pelo botão principal.");
    }

    private void SetPowerFromTray(bool value)
    {
        if (_exiting || _settings.Power == value)
        {
            return;
        }

        _settings.Power = value;
        _powerControl.SetCheckedSilent(value);
        _lightingPage.RefreshFromSettings();
        OnSettingsChanged();
        Log.Info($"Luzes {(value ? "ligadas" : "desligadas")} pela bandeja.");
    }

    private void OnEngineStatusChanged(EngineStatus status)
    {
        PostToUi(() =>
        {
            if (_exiting || !_connected)
            {
                return;
            }

            _engineStatus = status;
            _faultCount = status == EngineStatus.Fault ? _faultCount + 1 : 0;
            if (_faultCount >= FaultsBeforeReconnect)
            {
                _faultCount = 0;
                RecoverSession();
                return;
            }

            _lightingPage.SetEngineStatus(status);
            var suffix = _probe is not null ? $"30 LEDs · {_probe.FirmwareLabel}" : "30 LEDs";
            switch (status)
            {
                case EngineStatus.Fault:
                    _sidebar.SetDevice("SEM COMUNICAÇÃO", Theme.Danger, suffix);
                    break;
                case EngineStatus.Retrying:
                    _sidebar.SetDevice("RECONECTANDO", Theme.Warning, suffix);
                    break;
                default:
                    _sidebar.SetDevice("PLACA CONECTADA", Theme.Success, suffix);
                    break;
            }
        });
    }

    private void PostToUi(Action action)
    {
        if (IsDisposed || !IsHandleCreated)
        {
            return;
        }

        try
        {
            if (InvokeRequired)
            {
                BeginInvoke(action);
            }
            else
            {
                action();
            }
        }
        catch (InvalidOperationException)
        {
            // Formulário sendo fechado ou já descartado.
        }
    }

    private void SetTrayText(string text)
    {
        if (_notifyIcon is null)
        {
            return;
        }

        try
        {
            _notifyIcon.Text = text.Length > 63 ? text[..63] : text;
        }
        catch
        {
            // Texto inválido para o balão; ignora.
        }
    }

    private void MinimizeToTray()
    {
        Hide();
        ShowInTaskbar = false;
        _lightingPage.SetPreviewActive(false);
        ScheduleMemoryTrim();

        if (!_balloonShown && _notifyIcon is not null)
        {
            _balloonShown = true;
            _notifyIcon.ShowBalloonTip(
                4000,
                "RGBIcraft continua ativo",
                "Os efeitos seguem rodando na bandeja. Clique no ícone para reabrir ou use o menu para sair.",
                ToolTipIcon.Info);
        }
    }

    private void ShowFromTray()
    {
        if (InvokeRequired)
        {
            BeginInvoke(new Action(ShowFromTray));
            return;
        }

        if (_exiting)
        {
            return;
        }

        _allowVisible = true;
        _trimTimer.Stop();
        ShowInTaskbar = true;
        if (!Visible)
        {
            Show();
        }

        WindowState = FormWindowState.Normal;
        _lightingPage.SetPreviewActive(true);
        Activate();
        BringToFront();
        if (_connected)
        {
            _lightingPage.SetEngineStatus(_engineStatus);
        }
    }

    private void ScheduleMemoryTrim()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        _trimTimer.Stop();
        _trimTimer.Start();
    }

    /// <summary>
    /// Quando a janela está oculta, libera o heap da interface e devolve as
    /// páginas físicas do processo ao Windows. O motor de luz continua rodando.
    /// </summary>
    private void TrimMemoryWhenIdle()
    {
        if (Visible || _exiting || IsDisposed)
        {
            return;
        }

        try
        {
            GC.Collect(2, GCCollectionMode.Aggressive, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
            GC.Collect(2, GCCollectionMode.Aggressive, blocking: true, compacting: true);
            using var process = Process.GetCurrentProcess();
            _ = EmptyWorkingSet(process.Handle);
            process.Refresh();
            Log.Info($"Memória liberada em segundo plano (working set {process.WorkingSet64 / (1024 * 1024)} MB).");
        }
        catch (Exception error)
        {
            Log.Warn($"Não foi possível liberar memória em segundo plano: {error.Message}");
        }
    }

    private void ExitApp()
    {
        if (_exiting)
        {
            return;
        }

        _exiting = true;
        _allowVisible = true;
        Close();
    }

    public void ForceCleanup()
    {
        _exiting = true;
        CleanupSession(showWarning: false, quick: false);
    }

    private void CleanupSession(bool showWarning, bool quick)
    {
        if (_cleanedUp)
        {
            return;
        }

        _cleanedUp = true;
        _saveTimer.Stop();
        _retryTimer.Stop();
        SettingsStore.Save(_settings);
        AdoptPendingWork(quick ? TimeSpan.FromSeconds(3) : TimeSpan.FromSeconds(20));
        _lightingPage.SetPreviewActive(false);

        if (_engine is not null)
        {
            _engine.StatusChanged -= OnEngineStatusChanged;
            _engine.Dispose();
            _engine = null;
        }

        string? warning = null;
        if (_session is not null)
        {
            try
            {
                warning = _session.Cleanup(quick);
            }
            catch (Exception error)
            {
                warning = error.Message;
            }

            _session = null;
        }

        _connected = false;
        if (warning is not null)
        {
            Log.Warn("Limpeza do driver: " + warning);
            if (showWarning)
            {
                MessageBox.Show(
                    this,
                    "O driver temporário não pôde ser removido por completo:\n\n" + warning +
                    "\n\nEle será removido automaticamente na próxima vez que o RGBIcraft for aberto.",
                    "RGBIcraft",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }

        Log.Info("Sessão encerrada.");
    }

    /// <summary>
    /// Espera uma conexão ou desmontagem em andamento. Sem isso, sair durante a
    /// conexão encerraria o processo com o driver ainda instalado.
    /// </summary>
    private void AdoptPendingWork(TimeSpan timeout)
    {
        try
        {
            _teardownTask?.Wait(timeout);
            if (_connectTask is not null && _connectTask.Wait(timeout))
            {
                _session ??= _connectTask.Result;
            }
        }
        catch (AggregateException)
        {
            // A conexão falhou e já limpou o que havia criado.
        }

        _teardownTask = null;
        _connectTask = null;
        _connecting = false;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        var shuttingDown = e.CloseReason is CloseReason.WindowsShutDown or CloseReason.TaskManagerClosing;
        if (!_exiting && !shuttingDown && e.CloseReason == CloseReason.UserClosing && _settings.KeepInTray)
        {
            base.OnFormClosing(e);
            if (!e.Cancel)
            {
                e.Cancel = true;
                MinimizeToTray();
            }

            return;
        }

        _exiting = true;
        CleanupSession(showWarning: !shuttingDown, quick: shuttingDown);
        base.OnFormClosing(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _saveTimer.Stop();
        _saveTimer.Dispose();
        _trimTimer.Stop();
        _trimTimer.Dispose();
        _retryTimer.Dispose();
        if (_notifyIcon is not null)
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _notifyIcon = null;
        }

        _trayMenu?.Dispose();
        _trayMenu = null;
        _quitEvent?.Dispose();
        _quitEvent = null;
        _showEvent?.Dispose();
        _showEvent = null;
        base.OnFormClosed(e);
    }

    private void DragWindow()
    {
        ReleaseCapture();
        SendMessageW(Handle, 0xA1, 0x2, IntPtr.Zero);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Prepare(g, DeviceDpi / 96f);
        g.Clear(Theme.Background);

        // Brilho decorativo atrás do cabeçalho.
        Theme.DrawRadialGlow(g, new RectangleF(600f, -260f, 720f, 400f), Color.FromArgb(22, Theme.AccentViolet), Color.FromArgb(0, Theme.AccentViolet));

        var title = _currentPage == 0 ? "Iluminação" : "Ajustes";
        var subtitle = _currentPage == 0
            ? "Escolha um efeito, ajuste as cores e veja na hora."
            : "Comportamento do app, inicialização e driver.";
        Theme.DrawText(g, title, Theme.H1, Theme.TextPrimary, 256f, 11f, 620f, 36f);
        Theme.DrawText(g, subtitle, Theme.Small, Theme.TextMuted, 257f, 47f, 600f, 18f);
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessageW(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("psapi.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EmptyWorkingSet(IntPtr hProcess);

    private sealed class DarkColorTable : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => Theme.SurfaceRaised;
        public override Color MenuBorder => Theme.Border;
        public override Color MenuItemBorder => Theme.BorderStrong;
        public override Color MenuItemSelected => Color.FromArgb(0x25, 0x2E, 0x49);
        public override Color MenuItemSelectedGradientBegin => Color.FromArgb(0x25, 0x2E, 0x49);
        public override Color MenuItemSelectedGradientEnd => Color.FromArgb(0x25, 0x2E, 0x49);
        public override Color MenuItemPressedGradientBegin => Color.FromArgb(0x1D, 0x25, 0x3B);
        public override Color MenuItemPressedGradientEnd => Color.FromArgb(0x1D, 0x25, 0x3B);
        public override Color ImageMarginGradientBegin => Theme.SurfaceRaised;
        public override Color ImageMarginGradientMiddle => Theme.SurfaceRaised;
        public override Color ImageMarginGradientEnd => Theme.SurfaceRaised;
        public override Color SeparatorDark => Theme.Border;
        public override Color SeparatorLight => Theme.BorderSoft;
    }
}
