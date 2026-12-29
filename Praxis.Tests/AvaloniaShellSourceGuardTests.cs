namespace Praxis.Tests;

public class AvaloniaShellSourceGuardTests
{
    [Fact]
    public void MainWindowCodeBehind_LoadsXamlDirectly()
    {
        var source = ReadRepositoryFile("Praxis.Avalonia", "Views", "MainWindow.axaml.cs");

        Assert.Contains("AvaloniaXamlLoader.Load(this);", source, StringComparison.Ordinal);
        Assert.DoesNotContain("InitializeComponent", source, StringComparison.Ordinal);
        Assert.DoesNotContain("PointerPressed", source, StringComparison.Ordinal);
        Assert.DoesNotContain("KeyDown", source, StringComparison.Ordinal);
        Assert.DoesNotContain("PropertyChanged", source, StringComparison.Ordinal);
    }

    [Fact]
    public void MainWindow_DefinesIconDragAreaAndCaptionButtons()
    {
        var xaml = ReadRepositoryFile("Praxis.Avalonia", "Views", "MainWindow.axaml");

        Assert.Contains("Icon=\"/Assets/praxis-icon.ico\"", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("praxis-title-icon", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("Text=\"Praxis\"", xaml, StringComparison.Ordinal);
        Assert.Contains("WindowDragBehavior.IsDragArea=\"True\"", xaml, StringComparison.Ordinal);
        Assert.Contains("x:Name=\"MacTitleBarDragSurface\"", xaml, StringComparison.Ordinal);
        Assert.Contains("window.FindControl<Border>(\"MacTitleBarDragSurface\")!.IsVisible = isMac;", ReadRepositoryFile("Praxis.Avalonia", "Behaviors", "MainWindowInteractionBehavior.cs"), StringComparison.Ordinal);
        Assert.Contains("NotifyMoveDragStarted", ReadRepositoryFile("Praxis.Avalonia", "Behaviors", "WindowDragBehavior.cs"), StringComparison.Ordinal);
        Assert.Contains("IsTitleBarDoubleClick", ReadRepositoryFile("Praxis.Avalonia", "Behaviors", "WindowDragBehavior.cs"), StringComparison.Ordinal);
        Assert.Contains("e.ClickCount", ReadRepositoryFile("Praxis.Avalonia", "Behaviors", "WindowDragBehavior.cs"), StringComparison.Ordinal);
        Assert.Contains("WindowState.Maximized", ReadRepositoryFile("Praxis.Avalonia", "Behaviors", "WindowDragBehavior.cs"), StringComparison.Ordinal);
        Assert.DoesNotContain("x:Name=\"MacCaptionButtons\"", xaml, StringComparison.Ordinal);
        Assert.Contains("x:Name=\"WindowsCaptionButtons\"", xaml, StringComparison.Ordinal);
        Assert.Contains("WindowChromeButtonBehavior.Action=\"Minimize\"", xaml, StringComparison.Ordinal);
        Assert.Contains("WindowChromeButtonBehavior.Action=\"ToggleMaximize\"", xaml, StringComparison.Ordinal);
        Assert.Contains("WindowChromeButtonBehavior.Action=\"Close\"", xaml, StringComparison.Ordinal);
    }

    [Fact]
    public void MainWindow_UsesSystemWindowButtonsOnMac()
    {
        var behavior = ReadRepositoryFile("Praxis.Avalonia", "Behaviors", "MainWindowInteractionBehavior.cs").ReplaceLineEndings("\n");
        var theme = ReadRepositoryFile("Praxis.Avalonia", "Themes", "PseudoAcrylicTheme.axaml");

        Assert.Contains("ApplyMacWindowChromeHints();", behavior, StringComparison.Ordinal);
        var start = behavior.IndexOf("private void ApplyMacWindowChromeHints()", StringComparison.Ordinal);
        Assert.True(start >= 0);
        var method = behavior[start..behavior.IndexOf("\n    }\n", start, StringComparison.Ordinal)];
        Assert.Contains("window.WindowDecorations = WindowDecorations.Full;", method, StringComparison.Ordinal);
        Assert.Contains("window.ExtendClientAreaToDecorationsHint = true;", method, StringComparison.Ordinal);
        Assert.DoesNotContain("MacMinimizeButton", behavior, StringComparison.Ordinal);
        Assert.Contains("ClearMacTitleBarRoles();", behavior, StringComparison.Ordinal);
        Assert.Contains("element.ClearValue(WindowDecorationProperties.ElementRoleProperty);", behavior, StringComparison.Ordinal);
        Assert.DoesNotContain("praxis-traffic", theme, StringComparison.Ordinal);
    }

    [Fact]
    public void MainWindow_WindowsHitTest_PrioritizesTopResizeBeforeCaptionDrag()
    {
        var behavior = ReadRepositoryFile("Praxis.Avalonia", "Behaviors", "MainWindowInteractionBehavior.cs");

        Assert.Contains("WindowsTopResizeHeightDip", behavior, StringComparison.Ordinal);
        Assert.Contains("WindowsWindowHitTestPolicy.ResolveTopBandHit", behavior, StringComparison.Ordinal);
        Assert.Contains("WindowsWindowHitTestZone.Top => (IntPtr)HtTop", behavior, StringComparison.Ordinal);
        Assert.Contains("WindowsWindowHitTestZone.TopLeft => (IntPtr)HtTopLeft", behavior, StringComparison.Ordinal);
        Assert.Contains("WindowsWindowHitTestZone.TopRight => (IntPtr)HtTopRight", behavior, StringComparison.Ordinal);
        Assert.Contains("WindowsWindowHitTestZone.Caption => (IntPtr)HtCaption", behavior, StringComparison.Ordinal);
    }

    [Fact]
    public void MainWindow_MacNormalMaximize_RestoresCapturedBoundsWhenReportedAsNormal()
    {
        var behavior = ReadRepositoryFile("Praxis.Avalonia", "Behaviors", "MainWindowInteractionBehavior.cs");

        Assert.Contains("IsAtMacNormalMaximizedBounds()", behavior, StringComparison.Ordinal);
        Assert.Contains("RestoreCapturedNormalMaximizeBounds();", behavior, StringComparison.Ordinal);
        Assert.DoesNotContain("else\n        {\n            RestoreFallbackMacNormalBounds();\n        }\n\n        macNormalZoomRestoreBounds = null;", behavior, StringComparison.Ordinal);
    }

    [Fact]
    public void MainWindow_UsesIconPlaceholdersAndPointerSurface()
    {
        var xaml = ReadRepositoryFile("Praxis.Avalonia", "Views", "MainWindow.axaml");
        var behavior = ReadRepositoryFile("Praxis.Avalonia", "Behaviors", "MainWindowInteractionBehavior.cs");

        Assert.Contains("MainWindowInteractionBehavior.IsEnabled=\"True\"", xaml, StringComparison.Ordinal);
        Assert.Contains("praxis-placeholder-icon", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("Content=\"&gt;\"", xaml, StringComparison.Ordinal);
        Assert.Contains("HorizontalScrollBarVisibility=\"Auto\"", xaml, StringComparison.Ordinal);
        Assert.Contains("Width=\"{Binding PlacementSurfaceWidth}\"", xaml, StringComparison.Ordinal);
        Assert.Contains("Height=\"{Binding PlacementSurfaceHeight}\"", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("MinWidth=\"1600\"", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("MinHeight=\"880\"", xaml, StringComparison.Ordinal);
        Assert.Contains("IsTabStop=\"False\"", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("PointerPressed=\"", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("KeyDown=\"", xaml, StringComparison.Ordinal);
        Assert.Contains("LauncherButton_PointerPressed", behavior, StringComparison.Ordinal);
        Assert.Contains("handledEventsToo: true", behavior, StringComparison.Ordinal);
        Assert.Contains("DockButton_PointerPressed", behavior, StringComparison.Ordinal);
        Assert.Contains("PlacementSurface_PointerPressed", behavior, StringComparison.Ordinal);
        Assert.Contains("MouseButton.Left", behavior, StringComparison.Ordinal);
        Assert.Contains("IsRightButtonPressed", behavior, StringComparison.Ordinal);
        Assert.Contains("IsMiddleButtonPressed", behavior, StringComparison.Ordinal);
        Assert.Contains("ReadClipboardTextAsync", behavior, StringComparison.Ordinal);
        Assert.Contains("clipboard.TryGetTextAsync()", behavior, StringComparison.Ordinal);
        Assert.Contains("Arguments = arguments", behavior, StringComparison.Ordinal);
    }

    [Fact]
    public void MainWindow_DefinesEditorModalAndStatusDismissHooks()
    {
        var xaml = ReadRepositoryFile("Praxis.Avalonia", "Views", "MainWindow.axaml");
        var behavior = ReadRepositoryFile("Praxis.Avalonia", "Behaviors", "MainWindowInteractionBehavior.cs");

        Assert.Contains("IsEditorOpen", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("Model.", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("xmlns:models", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("using:Praxis.Core.Models", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("DataType=\"models:", xaml, StringComparison.Ordinal);
        Assert.Contains("Text=\"GUID\"", xaml, StringComparison.Ordinal);
        Assert.Contains("IsReadOnly=\"True\"", xaml, StringComparison.Ordinal);
        Assert.Contains("Text=\"ButtonText\"", xaml, StringComparison.Ordinal);
        Assert.Contains("Text=\"Clip Word\"", xaml, StringComparison.Ordinal);
        Assert.Contains("Text=\"Note\"", xaml, StringComparison.Ordinal);
        Assert.Contains("Text=\"Invert Theme\"", xaml, StringComparison.Ordinal);
        Assert.Contains("praxis-copy-button", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("Click=\"", xaml, StringComparison.Ordinal);
        Assert.Contains("SaveEditorCommand", xaml, StringComparison.Ordinal);
        Assert.Contains("CancelEditorCommand", xaml, StringComparison.Ordinal);
        Assert.Contains("x:Name=\"StatusBar\"", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("IsVisible=\"{Binding Status.IsVisible}\"", xaml, StringComparison.Ordinal);
        Assert.Contains("DispatcherTimer", behavior, StringComparison.Ordinal);
        Assert.Contains("Key.Escape", behavior, StringComparison.Ordinal);
        Assert.Contains("Key.S", behavior, StringComparison.Ordinal);
        Assert.Contains("UndoCommand", behavior, StringComparison.Ordinal);
        Assert.Contains("ApplyThemeCommand", behavior, StringComparison.Ordinal);
    }

    [Fact]
    public void App_RestoresSavedThemeBeforeCreatingMainWindow()
    {
        var app = ReadRepositoryFile("Praxis.Avalonia", "App.axaml.cs");

        var load = app.IndexOf("Task.Run(viewModel.LoadThemeAsync)", StringComparison.Ordinal);
        var apply = app.IndexOf("RequestedThemeVariant = ToThemeVariant(viewModel.SelectedTheme);", StringComparison.Ordinal);
        var create = app.IndexOf("new MainWindow", StringComparison.Ordinal);
        Assert.True(load >= 0);
        Assert.InRange(apply, load, create);
    }

    [Fact]
    public void StatusBar_StaysInTitleBarClearOfWindowButtons()
    {
        var xaml = ReadRepositoryFile("Praxis.Avalonia", "Views", "MainWindow.axaml");
        var theme = ReadRepositoryFile("Praxis.Avalonia", "Themes", "PseudoAcrylicTheme.axaml");
        var behavior = ReadRepositoryFile("Praxis.Avalonia", "Behaviors", "MainWindowInteractionBehavior.cs");

        var statusStart = xaml.IndexOf("x:Name=\"StatusBar\"", StringComparison.Ordinal);
        Assert.InRange(
            statusStart,
            xaml.IndexOf("x:Name=\"ChromeRow\"", StringComparison.Ordinal),
            xaml.IndexOf("x:Name=\"TopInputRow\"", StringComparison.Ordinal));

        var statusTag = xaml[statusStart..xaml.IndexOf('>', statusStart)];
        Assert.Contains("Grid.ColumnSpan=\"3\"", statusTag, StringComparison.Ordinal);
        Assert.Contains("IsHitTestVisible=\"False\"", statusTag, StringComparison.Ordinal);
        Assert.DoesNotContain("Margin=", statusTag, StringComparison.Ordinal);

        var styleStart = theme.IndexOf("Selector=\"Border.praxis-status-bar\"", StringComparison.Ordinal);
        var style = theme[styleStart..theme.IndexOf("</Style>", styleStart, StringComparison.Ordinal)];
        Assert.Contains("Property=\"Margin\" Value=\"150,0\"", style, StringComparison.Ordinal);
        Assert.DoesNotContain("statusBar.Margin", behavior, StringComparison.Ordinal);

        // macOS keeps an 18px (10px in full screen) shell margin above the title row; the pill reaches into it to center on the system window buttons.
        var macStart = theme.IndexOf("Selector=\"Window.macos Border.praxis-status-bar\"", StringComparison.Ordinal);
        Assert.True(macStart >= 0);
        var macStyle = theme[macStart..theme.IndexOf("</Style>", macStart, StringComparison.Ordinal)];
        Assert.Contains("Property=\"Margin\" Value=\"150,-18,150,14\"", macStyle, StringComparison.Ordinal);
        var macFullScreenStart = theme.IndexOf("Selector=\"Window.macos.fullscreen Border.praxis-status-bar\"", StringComparison.Ordinal);
        Assert.True(macFullScreenStart >= 0);
        var macFullScreenStyle = theme[macFullScreenStart..theme.IndexOf("</Style>", macFullScreenStart, StringComparison.Ordinal)];
        Assert.Contains("Property=\"Margin\" Value=\"150,-10,150,0\"", macFullScreenStyle, StringComparison.Ordinal);
    }

    [Fact]
    public void MainWindow_RestoresCommandFocusOnWindowActivation()
    {
        var behavior = ReadRepositoryFile("Praxis.Avalonia", "Behaviors", "MainWindowInteractionBehavior.cs");

        Assert.Contains("window.Activated += WindowOnActivated;", behavior, StringComparison.Ordinal);
        Assert.Contains("window.Activated -= WindowOnActivated;", behavior, StringComparison.Ordinal);
        Assert.Contains("ScheduleCommandFocusAfterActivation", behavior, StringComparison.Ordinal);
        Assert.Contains("FocusCommandBoxAfterActivation", behavior, StringComparison.Ordinal);
        Assert.Contains("commandBox.Focus();", behavior, StringComparison.Ordinal);
        Assert.Contains("commandBox.SelectAll();", behavior, StringComparison.Ordinal);
        Assert.Contains("WindowActivationCommandFocusPolicy.ShouldFocusMainCommand", behavior, StringComparison.Ordinal);
        Assert.Contains("UiTimingPolicy.MacActivationFocusRequestCoalesceDelay", behavior, StringComparison.Ordinal);
        Assert.Contains("UiTimingPolicy.WindowsFocusRestorePrimaryDelay", behavior, StringComparison.Ordinal);
    }

    [Fact]
    public void AvaloniaTheme_EmbedsInterForWindowsAndAlignsTopBarInteractionVisuals()
    {
        var project = ReadRepositoryFile("Praxis.Avalonia", "Praxis.Avalonia.csproj");
        var theme = ReadRepositoryFile("Praxis.Avalonia", "Themes", "PseudoAcrylicTheme.axaml");
        var xaml = ReadRepositoryFile("Praxis.Avalonia", "Views", "MainWindow.axaml");
        var fontsPath = Path.Combine(ResolveRepositoryRoot(), "Praxis.Avalonia", "Assets", "Fonts");

        Assert.Contains("<AvaloniaResource Include=\"Assets\\**\" />", project, StringComparison.Ordinal);
        Assert.Contains("<FontFamily x:Key=\"PraxisWindowsUiFontFamily\">avares://Praxis/Assets/Fonts#Inter, Yu Gothic UI, Meiryo</FontFamily>", theme, StringComparison.Ordinal);
        Assert.Contains(
            """
              <Style Selector="Window.praxis-main">
                <Setter Property="Background" Value="Transparent" />
                <Setter Property="FontFamily" Value="Inter, Hiragino Sans, Yu Gothic, Meiryo, Segoe UI, -apple-system, BlinkMacSystemFont" />
                <Setter Property="Foreground" Value="{DynamicResource PraxisTextPrimaryBrush}" />
              </Style>
            """,
            theme,
            StringComparison.Ordinal);
        Assert.Contains(
            """
              <Style Selector="Window.praxis-main.windows">
                <Setter Property="FontFamily" Value="{StaticResource PraxisWindowsUiFontFamily}" />
              </Style>
            """,
            theme,
            StringComparison.Ordinal);
        Assert.Contains("<Style Selector=\"Button.praxis-create:focus\">", theme, StringComparison.Ordinal);
        Assert.Contains("<Setter Property=\"BorderBrush\" Value=\"{DynamicResource PraxisFocusBorderBrush}\" />", theme, StringComparison.Ordinal);
        Assert.Contains("<Style Selector=\"TextBlock.praxis-compact-tooltip\">", theme, StringComparison.Ordinal);
        Assert.Contains("<Setter Property=\"Margin\" Value=\"0,1,0,0\" />", theme, StringComparison.Ordinal);
        Assert.Contains("Classes=\"praxis-compact-tooltip\" Text=\"Create button\"", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("Segoe UI Variable Text", theme, StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(fontsPath, "Inter-Regular.ttf")));
        Assert.True(File.Exists(Path.Combine(fontsPath, "Inter-SemiBold.ttf")));
        Assert.True(File.Exists(Path.Combine(fontsPath, "Inter-Bold.ttf")));
        Assert.True(File.Exists(Path.Combine(fontsPath, "LICENSE.txt")));
    }

    [Fact]
    public void AvaloniaTheme_DefinesEveryColorTokenForLightAndDark()
    {
        var theme = ReadRepositoryFile("Praxis.Avalonia", "Themes", "PseudoAcrylicTheme.axaml");
        var xaml = ReadRepositoryFile("Praxis.Avalonia", "Views", "MainWindow.axaml");
        var light = ReadThemeTokens(theme, "Light");
        var dark = ReadThemeTokens(theme, "Dark");
        var used = System.Text.RegularExpressions.Regex.Matches(theme + xaml, @"\{DynamicResource (Praxis\w+)\}")
            .Select(static match => match.Groups[1].Value)
            .Distinct();

        Assert.NotEmpty(light);
        Assert.Equal(light, dark);
        Assert.All(used, token => Assert.Contains(token, light));

        // A StaticResource color would not follow the theme and can leave text unreadable.
        Assert.DoesNotContain("{StaticResource PraxisText", xaml, StringComparison.Ordinal);
    }

    private static string[] ReadThemeTokens(string theme, string variant)
    {
        var start = theme.IndexOf($"<ResourceDictionary x:Key=\"{variant}\">", StringComparison.Ordinal);
        Assert.True(start >= 0);
        var end = theme.IndexOf("</ResourceDictionary>", start, StringComparison.Ordinal);
        return System.Text.RegularExpressions.Regex.Matches(theme[start..end], "x:Key=\"(Praxis\\w+)\"")
            .Select(static match => match.Groups[1].Value)
            .Order(StringComparer.Ordinal)
            .ToArray();
    }

    [Fact]
    public void LauncherButtons_StayCheapToBuildAndDraw()
    {
        var theme = ReadRepositoryFile("Praxis.Avalonia", "Themes", "PseudoAcrylicTheme.axaml");
        var xaml = ReadRepositoryFile("Praxis.Avalonia", "Views", "MainWindow.axaml");

        // The tip content is built from the theme's template when it opens, not once per button.
        Assert.DoesNotContain("praxis-tooltip-grid", xaml, StringComparison.Ordinal);
        Assert.Equal(2, xaml.Split("ToolTip.Tip=\"{Binding}\"").Length - 1);
        Assert.Contains("Selector=\"Button.praxis-launcher ToolTip, Button.praxis-dock ToolTip\"", theme, StringComparison.Ordinal);

        // Avalonia renders every BoxShadow through an offscreen filter on every frame.
        foreach (var button in new[] { "praxis-launcher", "praxis-dock" })
        {
            var start = theme.IndexOf($"<Style Selector=\"Button.{button}\">", StringComparison.Ordinal);
            Assert.True(start >= 0);
            var style = theme[start..theme.IndexOf("</Style>", start, StringComparison.Ordinal)];
            Assert.Contains("praxis-button-shadow", style, StringComparison.Ordinal);
            Assert.DoesNotContain($"<Style Selector=\"Button.{button} /template/ Border#Chrome\">", theme, StringComparison.Ordinal);
            Assert.DoesNotContain("BoxShadow", style, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void AvaloniaTheme_KeepsWindowsAcrylicBackdropVisible()
    {
        var theme = ReadRepositoryFile("Praxis.Avalonia", "Themes", "PseudoAcrylicTheme.axaml").ReplaceLineEndings("\n");
        var behavior = ReadRepositoryFile("Praxis.Avalonia", "Behaviors", "MainWindowInteractionBehavior.cs");

        Assert.Contains("WindowTransparencyLevel.AcrylicBlur", behavior, StringComparison.Ordinal);
        Assert.DoesNotContain("GradientBrush", theme, StringComparison.Ordinal);
        foreach (var part in new[] { "Border#PART_WindowBorder", "Panel#PART_TitleBar" })
        {
            Assert.Contains(
                $"<Style Selector=\"WindowDrawnDecorations:not(.opaque) /template/ {part}\">\n    <Setter Property=\"Background\" Value=\"Transparent\" />",
                theme,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void AvaloniaTheme_ClearsLightTopHighlightOnWindows()
    {
        var theme = ReadRepositoryFile("Praxis.Avalonia", "Themes", "PseudoAcrylicTheme.axaml").ReplaceLineEndings("\n");
        var lightStart = theme.IndexOf("<Style Selector=\"Window.light Border.praxis-shell\">", StringComparison.Ordinal);
        var windowsLightStart = theme.IndexOf("<Style Selector=\"Window.windows.light Border.praxis-shell\">", StringComparison.Ordinal);

        // The Windows style must come later to override the highlight from Window.light.
        Assert.True(lightStart >= 0);
        Assert.True(windowsLightStart > lightStart);
        var windowsLightEnd = theme.IndexOf("</Style>", windowsLightStart, StringComparison.Ordinal);
        Assert.Contains(
            "<Setter Property=\"BoxShadow\" Value=\"0 0 0 0 Transparent\" />",
            theme[windowsLightStart..windowsLightEnd],
            StringComparison.Ordinal);
    }

    [Fact]
    public void AvaloniaTheme_RequestsMacAcrylicBackdropWithTranslucentShellTints()
    {
        var theme = ReadRepositoryFile("Praxis.Avalonia", "Themes", "PseudoAcrylicTheme.axaml").ReplaceLineEndings("\n");
        var behavior = ReadRepositoryFile("Praxis.Avalonia", "Behaviors", "MainWindowInteractionBehavior.cs").ReplaceLineEndings("\n");

        Assert.Contains("ApplyMacAcrylicHints();", behavior, StringComparison.Ordinal);
        Assert.Contains("ApplyMacRoundedCorners();", behavior, StringComparison.Ordinal);
        Assert.Contains("ObjCClass(\"NSVisualEffectView\")", behavior, StringComparison.Ordinal);
        Assert.Contains("ObjCSendIntPtrArg(nsWindow, ObjCSelector(\"setBackgroundColor:\"), ObjCSendIntPtr(ObjCClass(\"NSColor\"), ObjCSelector(\"clearColor\")));", behavior, StringComparison.Ordinal);
        Assert.Contains("ObjCSendIntPtrArg(view, ObjCSelector(\"setMaskImage:\"), maskImage);", behavior, StringComparison.Ordinal);
        Assert.Contains(
            "if (!OperatingSystem.IsMacOS())\n        {\n            return;\n        }\n\n        // The XAML hint lists Transparent first, which macOS grants without any blur.\n        window.TransparencyLevelHint =\n        [\n            WindowTransparencyLevel.AcrylicBlur,",
            behavior,
            StringComparison.Ordinal);
        Assert.Contains("<Style Selector=\"Window.macos Border.praxis-shell\">\n    <Setter Property=\"Background\" Value=\"{StaticResource PraxisMacShellBackground}\" />", theme, StringComparison.Ordinal);
        Assert.Contains("<Style Selector=\"Window.macos.light Border.praxis-shell\">\n    <Setter Property=\"Background\" Value=\"{StaticResource PraxisMacLightShellBackground}\" />", theme, StringComparison.Ordinal);
    }

    [Fact]
    public void AvaloniaProject_EmbedsIconAssets()
    {
        var project = ReadRepositoryFile("Praxis.Avalonia", "Praxis.Avalonia.csproj");
        var app = ReadRepositoryFile("Praxis.Avalonia", "App.axaml.cs");
        var macDockIconService = ReadRepositoryFile("Praxis.Avalonia", "Services", "MacDockIconService.cs");
        var iconPath = Path.Combine(ResolveRepositoryRoot(), "Praxis.Avalonia", "Assets", "praxis-icon.ico");
        var dockIconPath = Path.Combine(ResolveRepositoryRoot(), "Praxis.Avalonia", "Assets", "praxis-dock-icon.png");

        Assert.Contains("<ApplicationIcon>Assets/praxis-icon.ico</ApplicationIcon>", project, StringComparison.Ordinal);
        Assert.Contains("<AvaloniaResource Include=\"Assets\\**\" />", project, StringComparison.Ordinal);
        Assert.Contains("<None Update=\"Assets\\praxis-dock-icon.png\" CopyToOutputDirectory=\"PreserveNewest\" />", project, StringComparison.Ordinal);
        Assert.Contains("MacDockIconService.ApplyIfNeeded();", app, StringComparison.Ordinal);
        Assert.Contains("OperatingSystem.IsMacOS()", macDockIconService, StringComparison.Ordinal);
        Assert.Contains("setApplicationIconImage:", macDockIconService, StringComparison.Ordinal);
        Assert.True(File.Exists(iconPath));
        Assert.True(File.Exists(dockIconPath));
    }

    private static string ReadRepositoryFile(params string[] path)
        => File.ReadAllText(Path.Combine([ResolveRepositoryRoot(), .. path]));

    private static string ResolveRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (Directory.Exists(Path.Combine(current.FullName, ".github"))
                && Directory.Exists(Path.Combine(current.FullName, "Praxis.Tests")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new InvalidOperationException("Repository root could not be located from test output path.");
    }
}
