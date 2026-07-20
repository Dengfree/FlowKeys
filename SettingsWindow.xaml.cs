using System.Windows;
using FlowKeys.Models;
using FlowKeys.Services;
using FlowKeys.ViewModels;

namespace FlowKeys;

public partial class SettingsWindow : Window
{
    public SettingsWindow(
        AppConfig config,
        IConfigService configService,
        FlowKeysConfigService flowKeysConfigService,
        Action<SettingsWindowViewModel>? previewChanged = null,
        Action<string, string>? colorPreviewChanged = null,
        Action? reloadConfig = null)
    {
        InitializeComponent();
        var viewModel = new SettingsWindowViewModel(config, configService, flowKeysConfigService);
        viewModel.RequestClose += result => DialogResult = result;
        if (previewChanged is not null)
            viewModel.PreviewChanged += previewChanged;
        if (colorPreviewChanged is not null)
            viewModel.ColorPreviewChanged += colorPreviewChanged;
        if (reloadConfig is not null)
            viewModel.ReloadConfigRequested += reloadConfig;
        DataContext = viewModel;
    }
}
