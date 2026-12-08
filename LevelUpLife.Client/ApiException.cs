namespace LevelUpLife.Client;

/// <summary>
/// Ошибка связи с сервером: сервер недоступен, истекло время ожидания или ответ непонятен.
/// Сообщение можно показывать пользователю.
/// </summary>
public class ApiException : Exception
{
    /// <summary>
    /// Создаёт ошибку с понятным пользователю сообщением.
    /// </summary>
    /// <param name="message">Текст сообщения.</param>
    /// <param name="inner">Исходная ошибка, из-за которой возникла эта.</param>
    public ApiException(string message, Exception? inner = null) : base(message, inner)
    {
    }
}
