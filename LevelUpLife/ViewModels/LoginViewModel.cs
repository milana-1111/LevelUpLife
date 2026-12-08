using System;
using System.Windows.Input;
using LevelUpLife.Client;
using LevelUpLife.Core.Services;
using LevelUpLife.Infrastructure;
using Serilog;

namespace LevelUpLife.ViewModels;

/// <summary>
/// Окно входа и регистрации. Один и тот же экран работает в двух режимах.
/// В окне можно указать адрес сервера и проверить связь с ним.
/// </summary>
public class LoginViewModel : ViewModelBase
{
    private readonly IAuthService _auth;
    private readonly IUserContext _userContext;
    private readonly IWindowService _windows;
    private readonly IServerConnection _server;

    private string _username = string.Empty;
    private string _password = string.Empty;
    private string _displayName = string.Empty;
    private string _serverUrl;
    private string _infoMessage = string.Empty;
    private bool _isRegisterMode;

    /// <summary>
    /// Создаёт ViewModel окна входа.
    /// </summary>
    /// <param name="auth">Сервис авторизации.</param>
    /// <param name="userContext">Хранилище текущего пользователя.</param>
    /// <param name="windows">Сервис открытия окон.</param>
    /// <param name="server">Адрес сервера и проверка связи.</param>
    public LoginViewModel(IAuthService auth, IUserContext userContext, IWindowService windows, IServerConnection server)
    {
        _auth = auth;
        _userContext = userContext;
        _windows = windows;
        _server = server;
        _serverUrl = server.ServerUrl;

        SubmitCommand = new RelayCommand(Submit);
        ToggleModeCommand = new RelayCommand(ToggleMode);
        CheckCommand = new RelayCommand(CheckConnection);
    }

    /// <summary>Логин.</summary>
    public string Username
    {
        get => _username;
        set => SetProperty(ref _username, value);
    }

    /// <summary>Пароль.</summary>
    public string Password
    {
        get => _password;
        set => SetProperty(ref _password, value);
    }

    /// <summary>Имя в рейтинге (только при регистрации).</summary>
    public string DisplayName
    {
        get => _displayName;
        set => SetProperty(ref _displayName, value);
    }

    /// <summary>Адрес сервера, например «192.168.0.10» или «http://192.168.0.10:5080».</summary>
    public string ServerUrl
    {
        get => _serverUrl;
        set => SetProperty(ref _serverUrl, value);
    }

    /// <summary>Информационное сообщение (например, «Сервер доступен»).</summary>
    public string InfoMessage
    {
        get => _infoMessage;
        private set => SetProperty(ref _infoMessage, value);
    }

    /// <summary>Режим регистрации (<c>true</c>) или входа (<c>false</c>).</summary>
    public bool IsRegisterMode
    {
        get => _isRegisterMode;
        private set
        {
            if (SetProperty(ref _isRegisterMode, value))
            {
                OnPropertyChanged(nameof(SubmitText));
                OnPropertyChanged(nameof(ToggleText));
                OnPropertyChanged(nameof(HeaderText));
            }
        }
    }

    /// <summary>Заголовок окна.</summary>
    public string HeaderText => IsRegisterMode ? "Регистрация" : "Вход";

    /// <summary>Текст главной кнопки.</summary>
    public string SubmitText => IsRegisterMode ? "Зарегистрироваться" : "Войти";

    /// <summary>Текст кнопки переключения режима.</summary>
    public string ToggleText => IsRegisterMode ? "Уже есть аккаунт? Войти" : "Нет аккаунта? Зарегистрироваться";

    /// <summary>Команда «Войти» или «Зарегистрироваться».</summary>
    public ICommand SubmitCommand { get; }

    /// <summary>Команда переключения между входом и регистрацией.</summary>
    public ICommand ToggleModeCommand { get; }

    /// <summary>Команда «Проверить» связь с сервером.</summary>
    public ICommand CheckCommand { get; }

    /// <summary>
    /// Запоминает введённый адрес сервера. При ошибке показывает сообщение.
    /// </summary>
    /// <returns><c>true</c>, если адрес принят.</returns>
    private bool ApplyServerUrl()
    {
        if (!_server.TrySetUrl(ServerUrl, out string error))
        {
            ErrorMessage = error;
            return false;
        }

        ServerUrl = _server.ServerUrl;
        return true;
    }

    /// <summary>
    /// Проверяет связь с сервером по введённому адресу и показывает результат.
    /// </summary>
    private void CheckConnection()
    {
        ErrorMessage = string.Empty;
        InfoMessage = string.Empty;

        if (!ApplyServerUrl())
        {
            return;
        }

        try
        {
            if (_server.Check(out string message))
            {
                InfoMessage = message;
            }
            else
            {
                ErrorMessage = message;
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Ошибка проверки связи с сервером");
            ErrorMessage = "Не удалось проверить связь с сервером.";
        }
    }

    /// <summary>
    /// Выполняет вход или регистрацию. При успехе открывает главное окно и закрывает окно входа.
    /// </summary>
    private void Submit()
    {
        ErrorMessage = string.Empty;
        InfoMessage = string.Empty;

        if (!ApplyServerUrl())
        {
            return;
        }

        try
        {
            AuthResult result = IsRegisterMode
                ? _auth.Register(Username, Password, DisplayName)
                : _auth.Login(Username, Password);

            if (!result.IsSuccess)
            {
                ErrorMessage = result.ErrorMessage;
                return;
            }

            _userContext.Set(result.User!);
            Password = string.Empty;
            _windows.ShowMain();
            RequestClose();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Ошибка при входе или регистрации");
            ErrorMessage = "Не удалось выполнить операцию. Попробуйте ещё раз.";
        }
    }

    /// <summary>
    /// Переключает режим окна между входом и регистрацией.
    /// </summary>
    private void ToggleMode()
    {
        ErrorMessage = string.Empty;
        InfoMessage = string.Empty;
        IsRegisterMode = !IsRegisterMode;
    }
}
