namespace APBD_9.DTOs;

public class ServiceResult<T>
{
    public int StatusCode { get; set; }
    public string? ErrorMessage { get; set; }
    public T? Data { get; set; }

    public static ServiceResult<T> Success(int statusCode, T data)
    {
        return new ServiceResult<T>
        {
            StatusCode = statusCode,
            Data = data
        };
    }

    public static ServiceResult<T> Failure(int statusCode, string message)
    {
        return new ServiceResult<T>
        {
            StatusCode = statusCode,
            ErrorMessage = message
        };
    }
}