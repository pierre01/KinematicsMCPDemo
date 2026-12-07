using CommunityToolkit.Maui.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RobotMcpClient.Services.Interfaces;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace RobotMcpClient.ViewModels;

public partial class MainPageViewModel : ObservableObject
{

    private int _promptIndex = -1;

    private readonly string[] _userPrompts = [
                "Move left by 5cm",
                "Retract arm by 2 inches",
                "Retract arm by 2 inches and up by 24mm",
                "Go backwards by 30 cm",
                @"remember Square(U) is a function, the parameter U is a number in centimeters. 
When I write this function (e.g. 'Square(15)'), execute the following actions in the following order:  
1) Record current arm position,
2) Retract arm by U,
3) Record new arm position,
4) Move right by U,
5) Record new arm position, 
6) Extend arm by U, 
7) Record new arm Position, 
8) move arm left by U, 
9) Record new arm Position.",
                "Square(15)",
                "Play",
                "Go up by 10cm",
                "Again",
                "Go down by 10cm",
                "Go Home",
                "Where are you?",
                "Move right by 5cm and extend by 5cm",
        ];

    //Voice Handling
    private readonly ISpeechToText _speechToText;
    private readonly IDialogService _dialogService;
    private readonly ISemanticKernelService _semanticKernelService;

    private bool _isListening = false;
    private bool _isSpeechEnabled = false;
    private ConfiguredTaskAwaitable _avaitingTask;

    public MainPageViewModel(ISpeechToText speechToText, IDialogService dialogService, ISemanticKernelService semanticKernelService)
    {
        _speechToText = speechToText;
        _dialogService = dialogService;
        _semanticKernelService = semanticKernelService;

        _avaitingTask =  _semanticKernelService.InitializeKernelAndPluginAsync().ConfigureAwait(true);
        _avaitingTask.GetAwaiter().OnCompleted(() =>
        {
            IsProgressVisible = false;
            
        });
    }


    [ObservableProperty]
    public partial string CallTextInput { get; set; }

    [ObservableProperty]
    public partial string CallTextResult { get; set; }

    [ObservableProperty]
    public partial int TotalTokens { get; set; }

    [ObservableProperty]
    public partial int RequestTokens { get; set; }

    [ObservableProperty]
    public partial int InputTokens { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SendRequestCommand))]
    public partial bool IsProgressVisible { get; set; } =true;

    [ObservableProperty]
    public partial int OutputTokens { get; set; }

    [ObservableProperty]
    public partial double TokensPerSecond { get; set; }

    [ObservableProperty]
    public partial long GenerationMilliseconds { get; set; }

    [ObservableProperty]
    public partial string ButtonImage { get; set; } = "microphone_off.png";


    [RelayCommand(CanExecute = nameof(CanSendRequest), IncludeCancelCommand = true)]
    private async Task SendRequestAsync(CancellationToken token)
    {
        IsProgressVisible = true;
        await GetResponseAsync(CallTextInput, token);

        IsProgressVisible = false;
    }

    private bool CanSendRequest()
    {
        return !IsProgressVisible;
    }


    [RelayCommand]
    private void NextPrompt()
    {
        _promptIndex++;
        if (_promptIndex >= _userPrompts.Length)
        {
            _promptIndex = 0;
        }
        CallTextInput = _userPrompts[_promptIndex];
    }

    

    [RelayCommand]
    private void PreviousPrompt()
    {
        _promptIndex--;
        if (_promptIndex < 0)
        {
            _promptIndex = _userPrompts.Length - 1;
        }
        CallTextInput = _userPrompts[_promptIndex];
    }

    #region Voice Handling
    [RelayCommand]
    private async Task ListenOrPause()
    {
        CancellationToken cancellationToken = default;
        await StartListening(cancellationToken);
    }


    private async Task StartListening(CancellationToken cancellationToken)
    {
        if (_isListening)
        {
            await StopListening();
            _isListening = false;
            ButtonImage = "microphone_off.png";
            return;
        }
        if (_isSpeechEnabled == false)
        {
            var isGranted = await _speechToText.RequestPermissions(cancellationToken);
            if (!isGranted)
            {
                await _dialogService.ShowToast("Permission not granted");
                return;
            }
        }
        _isSpeechEnabled = true;
        _isListening = true;
        CallTextInput = "";
        _speechToText.RecognitionResultUpdated += OnRecognitionTextUpdated;
        _speechToText.RecognitionResultCompleted += OnRecognitionTextCompleted;
        ButtonImage = "microphone.png";
        await _speechToText.StartListenAsync(new SpeechToTextOptions { Culture = CultureInfo.CurrentCulture, ShouldReportPartialResults = true }, CancellationToken.None);

    }

    async Task StopListening()
    {
        await _speechToText.StopListenAsync(CancellationToken.None);
        _speechToText.RecognitionResultUpdated -= OnRecognitionTextUpdated;
        _speechToText.RecognitionResultCompleted -= OnRecognitionTextCompleted;
    }

    void OnRecognitionTextUpdated(object? sender, SpeechToTextRecognitionResultUpdatedEventArgs args)
    {
        CallTextInput += args.RecognitionResult;
    }

    void OnRecognitionTextCompleted(object? sender, SpeechToTextRecognitionResultCompletedEventArgs args)
    {
        CallTextInput = args.RecognitionResult.Text ?? string.Empty;
    }
    #endregion

    public async Task GetResponseAsync(string prompt, CancellationToken cancellationToken)
    {
        var result = await _semanticKernelService.GetResponseAsync(prompt,cancellationToken);

        if (result.IsSuccess)
        {
            CallTextResult = result.Result;
            TotalTokens = result.TotalTokens;
            RequestTokens = result.RequestTokens;
            InputTokens = result.InputTokens;
            OutputTokens = result.OutputTokens;
            TokensPerSecond = result.PipelineTokensPerSecond;
            GenerationMilliseconds = result.GenerationMilliseconds;
        }
        else
        {
            CallTextResult = result.Result;
        }

    }
}

