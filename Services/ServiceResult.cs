namespace Batchup.Services
{
    public class ServiceResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;

        // Dado opcional devolvido pela operação (ex.: caminho do arquivo criado)
        public string Data { get; set; }

        public static ServiceResult Ok(string message = "Operação realizada com sucesso!", string data = null)
        {
            return new ServiceResult { Success = true, Message = message, Data = data };
        }

        public static ServiceResult Fail(string message)
        {
            return new ServiceResult { Success = false, Message = message };
        }
    }
}
