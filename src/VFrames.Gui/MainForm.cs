// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 dansdss

using VFrames.Core;

namespace VFrames.Gui;

public sealed class MainForm : Form
{
    private readonly string _appDirectory = AppContext.BaseDirectory;
    private readonly string _settingsPath;
    private readonly List<string> _startupWarnings = new();
    private Settings _settings;
    private Messages _messages;
    private bool _initializing = true;
    private bool _running;
    private bool _hasCustomSizeValues;
    private bool _darkTheme;
    private CancellationTokenSource? _cts;
    private readonly Dictionary<string, (int Width, int Height)> _videoSizes = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<LanguageOption> _availableLanguages = new();

    private const int DefaultCustomWidth = 1280;
    private const int DefaultCustomHeight = 720;

    private readonly Label _videosLabel = new();
    private readonly HintListBox _videoList = new();
    private readonly ThemedButton _addButton = new();
    private readonly ThemedButton _removeButton = new();
    private readonly ThemedButton _clearButton = new();
    private readonly ThemedButton _resetButton = new();
    private readonly Label _outputLabel = new();
    private readonly TextBox _outputTextBox = new();
    private readonly ThemedButton _browseOutputButton = new();
    private readonly Label _outputHint = new();
    private readonly ThemedGroupBox _optionsGroup = new();
    private readonly ThemedGroupBox _interfaceGroup = new();
    private readonly Label _modeLabel = new();
    private readonly ComboBox _modeCombo = new();
    private readonly Label _fpsLabel = new();
    private readonly ThemedNumericUpDown _fpsInput = new();
    private readonly Label _formatLabel = new();
    private readonly ComboBox _formatCombo = new();
    private readonly Label _sizeLabel = new();
    private readonly ComboBox _sizeCombo = new();
    private readonly Label _widthLabel = new();
    private readonly ThemedNumericUpDown _widthInput = new();
    private readonly Label _heightLabel = new();
    private readonly ThemedNumericUpDown _heightInput = new();
    private readonly Label _qualityLabel = new();
    private readonly ThemedNumericUpDown _qualityInput = new();
    private readonly Label _languageLabel = new();
    private readonly ComboBox _languageCombo = new();
    private readonly Label _themeLabel = new();
    private readonly ThemedButton _themeButton = new();
    private readonly ThemedButton _extractButton = new(accent: true);
    private readonly ThemedButton _cancelButton = new();
    private readonly ProgressBar _progressBar = new();
    private readonly Label _statusLabel = new();
    private readonly Label _logLabel = new();
    private readonly RichTextBox _logBox = new();
    private readonly List<(string Text, LogKind Kind)> _logEntries = new();

    private enum LogKind
    {
        Info,
        Success,
        Warning,
        Error
    }

    public MainForm()
    {
        _settingsPath = Path.Combine(_appDirectory, "settings.json");
        _settings = Settings.Load(_settingsPath, out var settingsError);
        _messages = Messages.Load(_settings.Language, _appDirectory, warning => _startupWarnings.Add(warning));

        Icon = LoadAppIcon();
        BuildUi();
        LoadSettingsIntoUi();
        ApplyTexts();
        _initializing = false;

        if (!string.IsNullOrEmpty(settingsError))
            AppendLog(_messages.Format("log.warning", ("message", _messages.Format("error.settings_load", ("message", settingsError)))), LogKind.Warning);
        foreach (var warning in _startupWarnings)
            AppendLog(_messages.Format("log.warning", ("message", warning)), LogKind.Warning);
    }

    private static Icon? LoadAppIcon()
    {
        using var stream = typeof(MainForm).Assembly.GetManifestResourceStream("VFrames.ico");
        return stream == null ? null : new Icon(stream);
    }

    private void BuildUi()
    {
        SuspendLayout();

        AutoScaleMode = AutoScaleMode.Font;
        MinimumSize = new Size(800, 680);
        Size = new Size(860, 720);
        StartPosition = FormStartPosition.CenterScreen;
        AllowDrop = true;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 8,
            Padding = new Padding(12)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        // Videos section: label and list on the left, stacked buttons on the right.
        var videosPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 2,
            Margin = new Padding(0, 0, 0, 8)
        };
        videosPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        videosPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        videosPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        videosPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 112F));

        _videosLabel.AutoSize = true;
        _videosLabel.Margin = new Padding(0, 0, 0, 4);
        videosPanel.Controls.Add(_videosLabel, 0, 0);
        videosPanel.SetColumnSpan(_videosLabel, 2);

        _videoList.Dock = DockStyle.Fill;
        _videoList.IntegralHeight = false;
        _videoList.HorizontalScrollbar = true;
        _videoList.SelectionMode = SelectionMode.MultiExtended;
        _videoList.Margin = new Padding(0, 0, 8, 0);
        _videoList.AllowDrop = true;
        videosPanel.Controls.Add(_videoList, 0, 1);

        var videoButtons = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Margin = new Padding(0),
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        foreach (var button in new[] { _addButton, _removeButton, _clearButton })
        {
            button.AutoSize = true;
            button.MinimumSize = new Size(104, 28);
            button.Margin = new Padding(0, 0, 0, 4);
            videoButtons.Controls.Add(button);
        }
        videosPanel.Controls.Add(videoButtons, 1, 1);

        // Output location section.
        var outputPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 3,
            RowCount = 2,
            Margin = new Padding(0, 0, 0, 8)
        };
        outputPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        outputPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        outputPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        outputPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        outputPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _outputLabel.AutoSize = true;
        _outputLabel.Anchor = AnchorStyles.Left;
        _outputLabel.Margin = new Padding(0, 0, 8, 0);
        _outputTextBox.Dock = DockStyle.Fill;
        _outputTextBox.Margin = new Padding(0, 2, 8, 0);
        _browseOutputButton.AutoSize = true;
        _browseOutputButton.Margin = new Padding(0);
        outputPanel.Controls.Add(_outputLabel, 0, 0);
        outputPanel.Controls.Add(_outputTextBox, 1, 0);
        outputPanel.Controls.Add(_browseOutputButton, 2, 0);

        _outputHint.AutoSize = true;
        _outputHint.ForeColor = SystemColors.GrayText;
        _outputHint.Margin = new Padding(0, 4, 0, 0);
        outputPanel.Controls.Add(_outputHint, 0, 1);
        outputPanel.SetColumnSpan(_outputHint, 3);

        // Extraction options and interface settings live in separate groups.
        var settingsRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 8)
        };
        settingsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        settingsRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        settingsRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _optionsGroup.Text = "Extraction options";
        _optionsGroup.Dock = DockStyle.Fill;
        _optionsGroup.AutoSize = true;
        _optionsGroup.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _optionsGroup.Margin = new Padding(0, 0, 8, 0);
        _optionsGroup.Padding = new Padding(8, 4, 8, 6);

        var optionsPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 6,
            Margin = new Padding(0)
        };
        optionsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        optionsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        for (var row = 0; row < 6; row++)
            optionsPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        foreach (var label in new[] { _modeLabel, _fpsLabel, _formatLabel, _sizeLabel, _widthLabel, _qualityLabel })
        {
            label.AutoSize = true;
            label.Anchor = AnchorStyles.Left;
            label.Margin = new Padding(0, 5, 12, 5);
        }

        _modeCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _modeCombo.Items.AddRange(new object[]
        {
            "Custom fps",
            "Video's own fps",
            "Auto (next unique frame)"
        });
        _modeCombo.SelectedIndex = 0;
        _modeCombo.Width = 260;
        _modeCombo.Anchor = AnchorStyles.Left;
        _modeCombo.Margin = new Padding(0, 3, 0, 3);

        _fpsInput.DecimalPlaces = 3;
        _fpsInput.Minimum = 0.001m;
        _fpsInput.Maximum = 1000m;
        _fpsInput.Increment = 0.5m;
        _fpsInput.Value = 1m;
        _fpsInput.TextAlign = HorizontalAlignment.Right;
        _fpsInput.Width = 110;
        _fpsInput.Anchor = AnchorStyles.Left;
        _fpsInput.Margin = new Padding(0, 3, 0, 3);

        _formatCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _formatCombo.Items.AddRange(new object[] { FrameFormats.DisplayName(FrameFormat.Jpg), FrameFormats.DisplayName(FrameFormat.Png) });
        _formatCombo.SelectedIndex = 0;
        _formatCombo.Width = 110;
        _formatCombo.Anchor = AnchorStyles.Left;
        _formatCombo.Margin = new Padding(0, 3, 0, 3);

        _sizeCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _sizeCombo.Items.AddRange(new object[] { "Auto (original size)", "Custom size" });
        _sizeCombo.SelectedIndex = 0;
        _sizeCombo.Width = 260;
        _sizeCombo.Anchor = AnchorStyles.Left;
        _sizeCombo.Margin = new Padding(0, 3, 0, 3);

        _widthInput.Minimum = 1m;
        _widthInput.Maximum = OutputSize.MaxDimension;
        _widthInput.Increment = 2m;
        _widthInput.Value = DefaultCustomWidth;
        _widthInput.TextAlign = HorizontalAlignment.Right;
        _widthInput.Width = 110;
        _widthInput.Anchor = AnchorStyles.Left;
        _widthInput.Margin = new Padding(0, 3, 16, 3);

        _heightLabel.AutoSize = true;
        _heightLabel.Anchor = AnchorStyles.Left;
        _heightLabel.Margin = new Padding(0, 5, 8, 5);

        _heightInput.Minimum = 1m;
        _heightInput.Maximum = OutputSize.MaxDimension;
        _heightInput.Increment = 2m;
        _heightInput.Value = DefaultCustomHeight;
        _heightInput.TextAlign = HorizontalAlignment.Right;
        _heightInput.Width = 110;
        _heightInput.Anchor = AnchorStyles.Left;
        _heightInput.Margin = new Padding(0, 3, 0, 3);

        _qualityInput.Minimum = JpegQuality.MinPercent;
        _qualityInput.Maximum = JpegQuality.MaxPercent;
        _qualityInput.Value = JpegQuality.DefaultPercent;
        _qualityInput.TextAlign = HorizontalAlignment.Right;
        _qualityInput.Width = 110;
        _qualityInput.Anchor = AnchorStyles.Left;
        _qualityInput.Margin = new Padding(0, 3, 0, 3);

        var sourceSizePanel = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0),
            Anchor = AnchorStyles.Left
        };
        sourceSizePanel.Controls.Add(_widthInput);
        sourceSizePanel.Controls.Add(_heightLabel);
        sourceSizePanel.Controls.Add(_heightInput);

        optionsPanel.Controls.Add(_modeLabel, 0, 0);
        optionsPanel.Controls.Add(_modeCombo, 1, 0);
        optionsPanel.Controls.Add(_fpsLabel, 0, 1);
        optionsPanel.Controls.Add(_fpsInput, 1, 1);
        optionsPanel.Controls.Add(_formatLabel, 0, 2);
        optionsPanel.Controls.Add(_formatCombo, 1, 2);
        optionsPanel.Controls.Add(_qualityLabel, 0, 3);
        optionsPanel.Controls.Add(_qualityInput, 1, 3);
        optionsPanel.Controls.Add(_sizeLabel, 0, 4);
        optionsPanel.Controls.Add(_sizeCombo, 1, 4);
        optionsPanel.Controls.Add(_widthLabel, 0, 5);
        optionsPanel.Controls.Add(sourceSizePanel, 1, 5);
        _optionsGroup.Controls.Add(optionsPanel);

        _interfaceGroup.Text = "Interface";
        _interfaceGroup.AutoSize = true;
        _interfaceGroup.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _interfaceGroup.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _interfaceGroup.Margin = new Padding(0);
        _interfaceGroup.Padding = new Padding(8, 4, 8, 6);

        var interfacePanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 2,
            Margin = new Padding(0)
        };
        interfacePanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        interfacePanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        interfacePanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        interfacePanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _languageLabel.AutoSize = true;
        _languageLabel.Anchor = AnchorStyles.Left;
        _languageLabel.Margin = new Padding(0, 5, 12, 5);

        _languageCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _languageCombo.Width = 150;
        _languageCombo.Anchor = AnchorStyles.Left;
        _languageCombo.Margin = new Padding(0, 3, 0, 3);

        _themeLabel.AutoSize = true;
        _themeLabel.Anchor = AnchorStyles.Left;
        _themeLabel.Margin = new Padding(0, 5, 12, 5);

        _themeButton.AutoSize = true;
        _themeButton.MinimumSize = new Size(150, 28);
        _themeButton.Anchor = AnchorStyles.Left;
        _themeButton.Margin = new Padding(0, 3, 0, 3);

        interfacePanel.Controls.Add(_languageLabel, 0, 0);
        interfacePanel.Controls.Add(_languageCombo, 1, 0);
        interfacePanel.Controls.Add(_themeLabel, 0, 1);
        interfacePanel.Controls.Add(_themeButton, 1, 1);
        _interfaceGroup.Controls.Add(interfacePanel);

        // Reset settings button stacked under the interface group.
        _resetButton.AutoSize = true;
        _resetButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _resetButton.Margin = new Padding(0, 8, 0, 0);
        _resetButton.Click += (_, _) => ResetSettingsToDefault();

        var settingsRightPanel = new TableLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0),
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        settingsRightPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        settingsRightPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        settingsRightPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        settingsRightPanel.Controls.Add(_interfaceGroup, 0, 0);
        settingsRightPanel.Controls.Add(_resetButton, 0, 1);

        settingsRow.Controls.Add(_optionsGroup, 0, 0);
        settingsRow.Controls.Add(settingsRightPanel, 1, 0);

        // Action buttons.
        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0, 0, 0, 8)
        };
        _extractButton.AutoSize = true;
        _extractButton.MinimumSize = new Size(150, 34);
        _extractButton.Margin = new Padding(0, 0, 8, 0);
        _extractButton.Padding = new Padding(8, 2, 8, 2);
        _cancelButton.AutoSize = true;
        _cancelButton.MinimumSize = new Size(100, 34);
        _cancelButton.Margin = new Padding(0);
        _cancelButton.Padding = new Padding(8, 2, 8, 2);
        _cancelButton.Enabled = false;
        buttonPanel.Controls.Add(_extractButton);
        buttonPanel.Controls.Add(_cancelButton);

        // Progress bar.
        _progressBar.Dock = DockStyle.Fill;
        _progressBar.Minimum = 0;
        _progressBar.Maximum = 100;
        _progressBar.Style = ProgressBarStyle.Continuous;
        _progressBar.Margin = new Padding(0, 0, 0, 6);

        // Status line.
        _statusLabel.AutoEllipsis = true;
        _statusLabel.Dock = DockStyle.Fill;
        _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        _statusLabel.Margin = new Padding(0, 0, 0, 6);

        // Log.
        _logLabel.AutoSize = true;
        _logLabel.Margin = new Padding(0, 0, 0, 4);
        _logBox.Dock = DockStyle.Fill;
        _logBox.Multiline = true;
        _logBox.ReadOnly = true;
        _logBox.ScrollBars = RichTextBoxScrollBars.Vertical;
        _logBox.WordWrap = false;
        _logBox.DetectUrls = false;
        _logBox.Font = new Font("Consolas", 9F);
        _logBox.Margin = new Padding(0);

        root.Controls.Add(videosPanel, 0, 0);
        root.Controls.Add(outputPanel, 0, 1);
        root.Controls.Add(settingsRow, 0, 2);
        root.Controls.Add(buttonPanel, 0, 3);
        root.Controls.Add(_progressBar, 0, 4);
        root.Controls.Add(_statusLabel, 0, 5);
        root.Controls.Add(_logLabel, 0, 6);
        root.Controls.Add(_logBox, 0, 7);
        Controls.Add(root);

        // Events.
        _addButton.Click += (_, _) => AddVideosDialog();
        _removeButton.Click += (_, _) => RemoveSelectedVideos();
        _clearButton.Click += (_, _) => ClearVideos();
        _browseOutputButton.Click += (_, _) => BrowseOutputLocation();
        _extractButton.Click += ExtractButton_Click;
        _cancelButton.Click += (_, _) => CancelExtraction();
        _videoList.SelectedIndexChanged += (_, _) =>
        {
            UpdateSizeUi();
            UpdateControlStates();
        };
        _modeCombo.SelectedIndexChanged += (_, _) => UpdateControlStates();
        _sizeCombo.SelectedIndexChanged += SizeCombo_SelectedIndexChanged;
        _formatCombo.SelectedIndexChanged += (_, _) => UpdateControlStates();
        _languageCombo.SelectedIndexChanged += LanguageCombo_SelectedIndexChanged;
        _themeButton.Click += (_, _) => ToggleTheme();

        DragEnter += DragEnterHandler;
        DragDrop += DragDropHandler;
        _videoList.DragEnter += DragEnterHandler;
        _videoList.DragDrop += DragDropHandler;

        ResumeLayout(performLayout: true);
    }

    private void LoadSettingsIntoUi()
    {
        _outputTextBox.Text = string.IsNullOrWhiteSpace(_settings.OutputLocation)
            ? OutputPaths.DefaultLocation(_appDirectory)
            : _settings.OutputLocation!;

        var modeIndex = 0;
        if (FrameRateModes.TryParse(_settings.Mode, out var mode))
            modeIndex = mode switch { FrameRateMode.Source => 1, FrameRateMode.Auto => 2, _ => 0 };
        _modeCombo.SelectedIndex = modeIndex;
        _fpsInput.Value = ClampDecimal((decimal)_settings.Fps, _fpsInput.Minimum, _fpsInput.Maximum);
        _formatCombo.SelectedIndex = FrameFormats.TryParse(_settings.Format, out var format) && format == FrameFormat.Png ? 1 : 0;
        var hasCustomSize = OutputSize.IsValidCustom(_settings.Width, _settings.Height);
        _sizeCombo.SelectedIndex = hasCustomSize ? 1 : 0;
        _hasCustomSizeValues = hasCustomSize;
        _widthInput.Value = ClampDecimal(hasCustomSize ? _settings.Width : DefaultCustomWidth, _widthInput.Minimum, _widthInput.Maximum);
        _heightInput.Value = ClampDecimal(hasCustomSize ? _settings.Height : DefaultCustomHeight, _heightInput.Minimum, _heightInput.Maximum);
        _qualityInput.Value = ClampDecimal(_settings.Quality, _qualityInput.Minimum, _qualityInput.Maximum);

        if (_settings.WindowWidth >= MinimumSize.Width && _settings.WindowHeight >= MinimumSize.Height)
            Size = new Size(_settings.WindowWidth, _settings.WindowHeight);

        _darkTheme = ResolveDarkTheme();
        ApplyTheme();
    }

    private bool ResolveDarkTheme()
    {
        var theme = ThemeModes.Normalize(_settings.Theme);
        if (theme == ThemeModes.Dark)
            return true;
        if (theme == ThemeModes.Light)
            return false;
        return SystemTheme.IsDark();
    }

    private void ToggleTheme()
    {
        if (_running)
            return;

        _darkTheme = !_darkTheme;
        _settings.Theme = _darkTheme ? ThemeModes.Dark : ThemeModes.Light;
        ApplyTheme();
    }

    private ThemePalette CurrentPalette => _darkTheme ? ThemePalette.Dark : ThemePalette.Light;

    private void ApplyTheme()
    {
        var palette = CurrentPalette;
        AppTheme.Apply(this, palette);
        _outputHint.ForeColor = palette.MutedText;
        AppTheme.ApplyWindowFrame(this, palette);
        AppTheme.ApplyNativeTheme(this, palette);
        RenderLog();
        UpdateThemeButtonText();
    }

    private void UpdateThemeButtonText()
    {
        if (!_themeButton.IsDisposed)
            _themeButton.Text = _messages.Get(_darkTheme ? "gui.theme_dark" : "gui.theme_light");
    }

    private void ApplyTexts()
    {
        Text = _messages.Get("gui.title");
        _videosLabel.Text = _messages.Get("gui.videos");
        _videoList.Hint = _messages.Get("gui.video_drop_hint");
        _addButton.Text = _messages.Get("gui.add");
        _removeButton.Text = _messages.Get("gui.remove");
        _clearButton.Text = _messages.Get("gui.clear");
        _outputLabel.Text = _messages.Get("gui.output_location");
        _browseOutputButton.Text = _messages.Get("gui.browse");
        _outputHint.Text = _messages.Get("gui.output_hint");
        _optionsGroup.Text = _messages.Get("gui.options_group");
        _interfaceGroup.Text = _messages.Get("gui.interface_group");
        _modeLabel.Text = _messages.Get("gui.mode");
        if (_modeCombo.Items.Count == 3)
        {
            _modeCombo.Items[0] = _messages.Get("gui.mode_custom");
            _modeCombo.Items[1] = _messages.Get("gui.mode_source");
            _modeCombo.Items[2] = _messages.Get("gui.mode_auto");
        }
        _fpsLabel.Text = _messages.Get("gui.fps");
        _formatLabel.Text = _messages.Get("gui.format");
        _sizeLabel.Text = _messages.Get("gui.size");
        _widthLabel.Text = _messages.Get("gui.width");
        _heightLabel.Text = _messages.Get("gui.height");
        _qualityLabel.Text = _messages.Get("gui.quality");
        _languageLabel.Text = _messages.Get("gui.language");
        _themeLabel.Text = _messages.Get("gui.theme");
        RefreshLanguageCombo();
        UpdateThemeButtonText();
        _resetButton.Text = _messages.Get("gui.reset_settings");
        _extractButton.Text = _messages.Get("gui.extract");
        _cancelButton.Text = _messages.Get("gui.cancel");
        _logLabel.Text = _messages.Get("gui.log");
        UpdateSizeUi();
        UpdateControlStates();
        if (!_running)
            UpdateIdleStatus();
    }

    private void UpdateControlStates()
    {
        var idle = !_running;
        _videoList.Enabled = idle;
        _addButton.Enabled = idle;
        _removeButton.Enabled = idle && _videoList.SelectedIndices.Count > 0;
        _clearButton.Enabled = idle && _videoList.Items.Count > 0;
        _outputTextBox.Enabled = idle;
        _browseOutputButton.Enabled = idle;
        _modeCombo.Enabled = idle;
        _fpsInput.SetActive(idle && GetSelectedMode() == FrameRateMode.Custom);
        _formatCombo.Enabled = idle;
        _sizeCombo.Enabled = idle;
        var customSize = _sizeCombo.SelectedIndex == 1;
        _widthInput.SetActive(idle && customSize);
        _heightInput.SetActive(idle && customSize);
        _qualityInput.SetActive(idle && _formatCombo.SelectedIndex == 0);
        _languageCombo.Enabled = idle;
        _themeButton.Enabled = idle;
        _resetButton.Enabled = idle;
        _extractButton.Enabled = idle;
        _cancelButton.Enabled = _running && _cts is { IsCancellationRequested: false };
    }

    private void UpdateIdleStatus()
    {
        _statusLabel.Text = _videoList.Items.Count == 0
            ? _messages.Get("gui.ready")
            : _messages.Format("gui.ready_count", ("count", _videoList.Items.Count));
    }

    private void UpdateProgress(BatchProgress progress)
    {
        if (!_running)
            return;

        var videoName = Path.GetFileName(progress.VideoPath);
        string status;
        double? fraction = progress.ProgressFraction;
        if (progress.ExpectedFrames is > 0)
        {
            fraction ??= Math.Min(1.0, (double)progress.FramesExtracted / progress.ExpectedFrames.Value);
            status = _messages.Format(
                "gui.status_extracting",
                ("video", videoName),
                ("index", progress.VideoIndex + 1),
                ("total", progress.VideoCount),
                ("frames", progress.FramesExtracted),
                ("expected", progress.ExpectedFrames.Value));
        }
        else
        {
            status = _messages.Format(
                "gui.status_extracting_unknown",
                ("video", videoName),
                ("index", progress.VideoIndex + 1),
                ("total", progress.VideoCount),
                ("frames", progress.FramesExtracted));
        }

        if (fraction is double current)
        {
            // Progress is shown for the current video only and restarts at zero for every video.
            if (_progressBar.Style != ProgressBarStyle.Continuous)
                _progressBar.Style = ProgressBarStyle.Continuous;
            _progressBar.Value = Math.Clamp((int)Math.Round(100.0 * current), 0, 100);
        }
        else
        {
            // The duration is unknown, so show an animated bar instead of a frozen one.
            if (_progressBar.Style != ProgressBarStyle.Marquee)
                _progressBar.Style = ProgressBarStyle.Marquee;
        }

        _statusLabel.Text = status;
    }

    private void AddVideosDialog()
    {
        using var dialog = new OpenFileDialog
        {
            Title = _messages.Get("gui.dialog_select_video"),
            Filter = _messages.Get("gui.video_filter"),
            Multiselect = true,
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
            AddVideos(dialog.FileNames);
    }

    private void AddVideos(IEnumerable<string> paths)
    {
        if (_running)
            return;

        var added = false;
        var addedPaths = new List<string>();
        foreach (var path in paths)
        {
            if (string.IsNullOrWhiteSpace(path))
                continue;

            string fullPath;
            try
            {
                fullPath = Path.GetFullPath(path);
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                continue;
            }

            if (!File.Exists(fullPath))
                continue;

            var exists = _videoList.Items.Cast<string>().Any(item => string.Equals(item, fullPath, StringComparison.OrdinalIgnoreCase));
            if (!exists)
            {
                _videoList.Items.Add(fullPath);
                addedPaths.Add(fullPath);
                added = true;
            }
        }

        if (added)
        {
            UpdateIdleStatus();
            UpdateSizeUi();
            _ = ProbeVideoSizesAsync(addedPaths);
        }
        UpdateControlStates();
    }

    private void RemoveSelectedVideos()
    {
        if (_running)
            return;

        var removedPaths = new List<string>();
        for (var i = _videoList.Items.Count - 1; i >= 0; i--)
        {
            if (_videoList.GetSelected(i))
            {
                removedPaths.Add((string)_videoList.Items[i]);
                _videoList.Items.RemoveAt(i);
            }
        }
        foreach (var path in removedPaths)
            _videoSizes.Remove(path);
        UpdateSizeUi();
        UpdateIdleStatus();
        UpdateControlStates();
    }

    private void ClearVideos()
    {
        if (_running)
            return;

        _videoList.Items.Clear();
        _videoSizes.Clear();
        UpdateSizeUi();
        UpdateIdleStatus();
        UpdateControlStates();
    }

    private async Task ProbeVideoSizesAsync(IReadOnlyList<string> paths)
    {
        if (paths.Count == 0)
            return;

        var ffmpegPath = FfmpegLocator.Find(null, _appDirectory);
        if (ffmpegPath == null)
            return;

        var runner = new FfmpegRunner(ffmpegPath);
        foreach (var path in paths)
        {
            try
            {
                var info = await runner.ProbeVideoInfoAsync(path);
                if (IsDisposed)
                    return;
                if (info.Width is int width && width > 0 && info.Height is int height && height > 0)
                {
                    _videoSizes[path] = (width, height);
                    UpdateSizeUi();
                }
            }
            catch (Exception)
            {
                // Video dimensions are only needed for the automatic size label.
            }
        }
    }

    private void SizeCombo_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_initializing)
            return;

        if (_sizeCombo.SelectedIndex == 1 && !_hasCustomSizeValues)
        {
            UpdateSizeUi();
            _hasCustomSizeValues = true;
        }
        UpdateControlStates();
    }

    private void UpdateSizeUi()
    {
        if (_sizeCombo.Items.Count == 2)
        {
            var autoText = GetAutoSizeText();
            if (!string.Equals(_sizeCombo.Items[0] as string, autoText, StringComparison.Ordinal))
                _sizeCombo.Items[0] = autoText;

            var customText = _messages.Get("gui.size_custom");
            if (!string.Equals(_sizeCombo.Items[1] as string, customText, StringComparison.Ordinal))
                _sizeCombo.Items[1] = customText;
        }

        if (!_hasCustomSizeValues && GetReferenceVideoSize() is { } size)
        {
            var width = ClampDecimal(size.Width, _widthInput.Minimum, _widthInput.Maximum);
            var height = ClampDecimal(size.Height, _heightInput.Minimum, _heightInput.Maximum);
            if (_widthInput.Value != width)
                _widthInput.Value = width;
            if (_heightInput.Value != height)
                _heightInput.Value = height;
        }
    }

    private string GetAutoSizeText()
    {
        var size = GetReferenceVideoSize();
        return size is { } value
            ? _messages.Format("gui.size_auto", ("width", value.Width), ("height", value.Height))
            : _messages.Get("gui.size_auto_unknown");
    }

    private (int Width, int Height)? GetReferenceVideoSize()
    {
        if (_videoList.Items.Count == 0)
            return null;

        var index = _videoList.SelectedIndex >= 0 ? _videoList.SelectedIndex : 0;
        if (_videoList.Items[index] is string path && _videoSizes.TryGetValue(path, out var size))
            return size;
        return null;
    }

    private void BrowseOutputLocation()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = _messages.Get("gui.dialog_select_output"),
            UseDescriptionForTitle = true,
            ShowNewFolderButton = true
        };
        var current = ResolveOutputLocation();
        dialog.SelectedPath = Directory.Exists(current) ? current : _appDirectory;
        if (dialog.ShowDialog(this) == DialogResult.OK)
            _outputTextBox.Text = dialog.SelectedPath;
    }

    private string ResolveOutputLocation()
    {
        var text = _outputTextBox.Text.Trim();
        return string.IsNullOrWhiteSpace(text) ? OutputPaths.DefaultLocation(_appDirectory) : text;
    }

    private void DragEnterHandler(object? sender, DragEventArgs e)
    {
        if (!_running && e.Data?.GetDataPresent(DataFormats.FileDrop) == true)
            e.Effect = DragDropEffects.Copy;
        else
            e.Effect = DragDropEffects.None;
    }

    private void DragDropHandler(object? sender, DragEventArgs e)
    {
        if (_running)
            return;

        if (e.Data?.GetData(DataFormats.FileDrop) is string[] files)
            AddVideos(files.Where(File.Exists));
    }

    private async void ExtractButton_Click(object? sender, EventArgs e)
    {
        if (_running)
            return;

        var inputs = _videoList.Items.Cast<string>().ToList();
        if (inputs.Count == 0)
        {
            ReportError(_messages.Get("error.input_required"));
            return;
        }

        foreach (var input in inputs)
        {
            if (!File.Exists(input))
            {
                ReportError(_messages.Format("error.input_not_found", ("path", input)));
                return;
            }
        }

        var ffmpegPath = FfmpegLocator.Find(null, _appDirectory);
        if (ffmpegPath == null)
        {
            ReportError(_messages.Get("error.ffmpeg_not_found"));
            return;
        }

        var mode = GetSelectedMode();
        var fps = (double)_fpsInput.Value;
        var format = _formatCombo.SelectedIndex == 1 ? FrameFormat.Png : FrameFormat.Jpg;
        var customSize = _sizeCombo.SelectedIndex == 1;
        var width = customSize ? (int)_widthInput.Value : OutputSize.Auto;
        var height = customSize ? (int)_heightInput.Value : OutputSize.Auto;
        var quality = (int)_qualityInput.Value;
        var outputLocation = ResolveOutputLocation();

        var jobs = inputs.Select(input => new ExtractionOptions
        {
            InputPath = input,
            OutputFolder = OutputPaths.ResolveFramesFolder(outputLocation, input, _appDirectory),
            Mode = mode,
            Fps = fps,
            Format = format,
            Width = width,
            Height = height,
            Quality = quality
        }).ToList();

        ClearLog();
        _progressBar.Style = ProgressBarStyle.Continuous;
        _progressBar.Value = 0;
        _running = true;
        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        UpdateControlStates();
        _statusLabel.Text = _messages.Get("gui.status_starting");
        AppendLog(_messages.Format("gui.ffmpeg_path", ("path", ffmpegPath)));

        try
        {
            var runner = new FfmpegRunner(ffmpegPath);
            var batch = new BatchRunner(runner);
            var progress = new Progress<BatchProgress>(UpdateProgress);
            var result = await batch.RunAsync(jobs, progress, token);

            var totalFrames = 0;
            var succeeded = 0;
            var anyErrors = false;
            foreach (var item in result.Items)
            {
                if (item.Cancelled)
                    continue;

                var videoName = Path.GetFileName(item.VideoPath);
                if (item.Success)
                {
                    succeeded++;
                    totalFrames += item.FrameCount;
                    AppendLog(_messages.Format("log.summary_folder", ("count", item.FrameCount), ("folder", item.OutputFolder)), LogKind.Success);
                }
                else
                {
                    anyErrors = true;
                    AppendLog(_messages.Format("log.error", ("message", FormatItemError(item, videoName))), LogKind.Error);
                }
            }

            if (result.Cancelled)
            {
                _progressBar.Style = ProgressBarStyle.Continuous;
                _progressBar.Value = 0;
                _statusLabel.Text = _messages.Get("gui.status_cancelled");
                AppendLog(_messages.Get("gui.status_cancelled"));
            }
            else if (anyErrors)
            {
                _progressBar.Style = ProgressBarStyle.Continuous;
                _progressBar.Value = 0;
                _statusLabel.Text = _messages.Get("gui.status_error");
            }
            else
            {
                // The bar is cleared after every video, including the last one.
                _progressBar.Style = ProgressBarStyle.Continuous;
                _progressBar.Value = 0;
                _statusLabel.Text = succeeded == 1
                    ? _messages.Format("gui.status_done_single", ("frames", totalFrames), ("video", Path.GetFileName(result.Items[0].VideoPath)))
                    : _messages.Format("gui.status_done", ("frames", totalFrames), ("videos", succeeded));
            }
        }
        catch (Exception ex)
        {
            AppendLog(_messages.Format("log.error", ("message", _messages.Format("error.unexpected", ("message", ex.Message)))), LogKind.Error);
            _statusLabel.Text = _messages.Get("gui.status_error");
            _progressBar.Style = ProgressBarStyle.Continuous;
            _progressBar.Value = 0;
        }
        finally
        {
            _running = false;
            _cts?.Dispose();
            _cts = null;
            UpdateControlStates();
            SaveSettings(reportErrors: true);
        }
    }

    private string FormatItemError(BatchItemResult item, string videoName)
    {
        if (item.ExitCode < 0)
            return _messages.Format("error.extraction_failed", ("video", videoName), ("message", item.ErrorDetails ?? string.Empty));

        var message = _messages.Format("error.ffmpeg_failed", ("video", videoName), ("code", item.ExitCode));
        if (!string.IsNullOrWhiteSpace(item.ErrorDetails))
            message += Environment.NewLine + item.ErrorDetails.Trim();
        return message;
    }

    private void CancelExtraction()
    {
        if (!_running || _cts == null)
            return;

        _statusLabel.Text = _messages.Get("gui.status_cancelling");
        _cts.Cancel();
        UpdateControlStates();
    }

    private void ResetSettingsToDefault()
    {
        if (_running)
            return;

        if (MessageBox.Show(
            this,
            _messages.Get("gui.reset_confirm_message"),
            _messages.Get("gui.reset_confirm_title"),
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        _settings = new Settings();
        _messages = Messages.Load(_settings.Language, _appDirectory, warning => AppendLog(_messages.Format("log.warning", ("message", warning)), LogKind.Warning));

        WindowState = FormWindowState.Normal;
        Size = new Size(860, 720);

        _initializing = true;
        try
        {
            LoadSettingsIntoUi();
        }
        finally
        {
            _initializing = false;
        }

        ApplyTexts();
        SaveSettings(reportErrors: true);
        AppendLog(_messages.Get("gui.reset_success_log"), LogKind.Success);
    }

    private void LanguageCombo_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_initializing || _running)
            return;
        var index = _languageCombo.SelectedIndex;
        if (index < 0 || index >= _availableLanguages.Count)
            return;
        var option = _availableLanguages[index];
        if (option.Code.Equals(_messages.LanguageCode, StringComparison.OrdinalIgnoreCase))
            return;

        var warnings = new List<string>();
        _messages = Messages.Load(option.Code, _appDirectory, warning => warnings.Add(warning));
        _settings.Language = _messages.LanguageCode;

        ApplyTexts();
        foreach (var warning in warnings)
            AppendLog(_messages.Format("log.warning", ("message", warning)), LogKind.Warning);
    }

    private void RefreshLanguageCombo()
    {
        var selectedCode = _messages.LanguageCode;
        _availableLanguages.Clear();
        _availableLanguages.AddRange(Messages.GetAvailableLanguages(_appDirectory));

        var wasInitializing = _initializing;
        _initializing = true;
        try
        {
            _languageCombo.BeginUpdate();
            _languageCombo.Items.Clear();
            foreach (var language in _availableLanguages)
                _languageCombo.Items.Add(_messages.GetLanguageDisplayName(language));

            var selectedIndex = _availableLanguages.FindIndex(
                language => language.Code.Equals(selectedCode, StringComparison.OrdinalIgnoreCase));
            _languageCombo.SelectedIndex = selectedIndex >= 0
                ? selectedIndex
                : (_languageCombo.Items.Count > 0 ? 0 : -1);
        }
        finally
        {
            _languageCombo.EndUpdate();
            _initializing = wasInitializing;
        }
    }

    private void ReportError(string message)
    {
        AppendLog(_messages.Format("log.error", ("message", message)), LogKind.Error);
        _statusLabel.Text = message;
    }

    private void AppendLog(string text, LogKind kind = LogKind.Info)
    {
        _logEntries.Add((text, kind));
        if (_logBox.IsDisposed || !_logBox.IsHandleCreated)
            return;

        AppendLogEntry(text, kind, _logBox.TextLength > 0);
    }

    private void ClearLog()
    {
        _logEntries.Clear();
        if (!_logBox.IsDisposed)
            _logBox.Clear();
    }

    private void RenderLog()
    {
        if (_logBox.IsDisposed || !_logBox.IsHandleCreated)
            return;

        _logBox.Clear();
        foreach (var entry in _logEntries)
            AppendLogEntry(entry.Text, entry.Kind, _logBox.TextLength > 0);
    }

    private void AppendLogEntry(string text, LogKind kind, bool newLine)
    {
        _logBox.SelectionStart = _logBox.TextLength;
        _logBox.SelectionLength = 0;
        _logBox.SelectionColor = LogColor(kind);
        _logBox.AppendText((newLine ? Environment.NewLine : string.Empty) + text);
        _logBox.SelectionStart = _logBox.TextLength;
        _logBox.SelectionLength = 0;
        _logBox.SelectionColor = LogColor(LogKind.Info);
        _logBox.ScrollToCaret();
    }

    private Color LogColor(LogKind kind) => kind switch
    {
        LogKind.Success => CurrentPalette.LogSuccess,
        LogKind.Warning => CurrentPalette.LogWarning,
        LogKind.Error => CurrentPalette.LogError,
        _ => CurrentPalette.Text
    };

    private void SaveSettings(bool reportErrors)
    {
        if (_initializing)
            return;

        _settings.OutputLocation = string.IsNullOrWhiteSpace(_outputTextBox.Text) ? null : _outputTextBox.Text.Trim();
        _settings.Mode = FrameRateModes.Code(GetSelectedMode());
        _settings.Fps = (double)_fpsInput.Value;
        _settings.Format = FrameFormats.Code(_formatCombo.SelectedIndex == 1 ? FrameFormat.Png : FrameFormat.Jpg);
        var customSize = _sizeCombo.SelectedIndex == 1;
        _settings.Width = customSize ? (int)_widthInput.Value : OutputSize.Auto;
        _settings.Height = customSize ? (int)_heightInput.Value : OutputSize.Auto;
        _settings.Quality = (int)_qualityInput.Value;
        _settings.Language = _messages.LanguageCode;

        var size = WindowState == FormWindowState.Normal ? Size : RestoreBounds.Size;
        _settings.WindowWidth = size.Width;
        _settings.WindowHeight = size.Height;
        _settings.WindowMaximized = WindowState == FormWindowState.Maximized;

        if (!_settings.TrySave(_settingsPath, out var error) && reportErrors && !string.IsNullOrEmpty(error))
            AppendLog(_messages.Format("log.error", ("message", _messages.Format("error.settings_save", ("message", error)))), LogKind.Error);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        AppTheme.ApplyWindowFrame(this, CurrentPalette);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        AppTheme.ApplyNativeTheme(this, CurrentPalette);
        RenderLog();
        if (_settings.WindowMaximized)
            WindowState = FormWindowState.Maximized;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_running && _cts != null)
        {
            e.Cancel = true;
            _statusLabel.Text = _messages.Get("gui.status_cancelling");
            _cts.Cancel();
            UpdateControlStates();
            return;
        }

        SaveSettings(reportErrors: false);
        base.OnFormClosing(e);
    }

    private FrameRateMode GetSelectedMode() => _modeCombo.SelectedIndex switch
    {
        1 => FrameRateMode.Source,
        2 => FrameRateMode.Auto,
        _ => FrameRateMode.Custom
    };

    private static decimal ClampDecimal(decimal value, decimal minimum, decimal maximum)
    {
        if (value < minimum)
            return minimum;
        if (value > maximum)
            return maximum;
        return value;
    }
}
