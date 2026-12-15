using System;
using System.IO;

namespace Batchup.Services
{
    // Exclusão de um .bat de backup junto com todos os seus agendamentos.
    public class BatService
    {
        private readonly ITaskSchedulerService _taskService;

        public BatService(ITaskSchedulerService taskService = null)
        {
            _taskService = taskService ?? new TaskSchedulerService();
        }

        public ServiceResult ExcluirBat(string caminhoBat)
        {
            if (string.IsNullOrWhiteSpace(caminhoBat) || !File.Exists(caminhoBat))
                return ServiceResult.Fail("Arquivo .bat não encontrado.");

            try
            {
                var removidas = _taskService.RemoverTarefasDoArquivo(caminhoBat);

                File.SetAttributes(caminhoBat, FileAttributes.Normal);
                File.Delete(caminhoBat);

                var nome = Path.GetFileName(caminhoBat);
                return ServiceResult.Ok(removidas > 0
                    ? $"{nome} excluído e {removidas} agendamento(s) removido(s)."
                    : $"{nome} excluído. Não havia agendamentos para ele.");
            }
            catch (UnauthorizedAccessException)
            {
                return ServiceResult.Fail("Sem permissão para excluir o arquivo. Execute o Batchup como administrador.");
            }
            catch (Exception ex)
            {
                return ServiceResult.Fail($"Erro ao excluir o backup: {ex.Message}");
            }
        }
    }
}
