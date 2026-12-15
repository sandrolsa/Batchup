using System;
using System.Collections.Generic;
using System.Linq;
using Batchup.Models;
using Batchup.Services;
using Batchup.Interfaces;

namespace Batchup.Presenters
{
    public class AgendarPresenter
    {
        private readonly IFrmAgendar _view;
        private readonly IFileService _fileService;
        private readonly ITaskSchedulerService _taskService;
        private string _diretorio = string.Empty;
        private List<ArquivoInfoModel> _arquivosTodos = new();
        private List<TarefaAgendadaModel> _tarefas = new();

        public AgendarPresenter(IFrmAgendar view, IFileService fileService = null, ITaskSchedulerService taskService = null)
        {
            _view = view;
            _fileService = fileService ?? new FileService();
            _taskService = taskService ?? new TaskSchedulerService();
        }

        public string Diretorio => _diretorio;

        public void Carregar(string diretorio)
        {
            _diretorio = diretorio ?? string.Empty;
            Recarregar();
        }

        private void Recarregar()
        {
            try
            {
                _arquivosTodos = _fileService.ListarBat(_diretorio);
                _tarefas = _taskService.ObterTarefasAgendadas();
                AtualizarViews();
            }
            catch (Exception ex)
            {
                _view.ShowMessage($"Erro ao carregar: {ex.Message}");
            }
        }

        private void AtualizarViews()
        {
            // Disponíveis = .bat que ainda não atingiram o limite de agendamentos por dia
            var porArquivo = _tarefas
                .GroupBy(t => t.CaminhoCompleto, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);

            var disponiveis = _arquivosTodos
                .Where(a => !porArquivo.TryGetValue(a.CaminhoCompleto, out var qtd) || qtd < TaskSchedulerService.MaximoPorArquivo)
                .ToList();

            _view.SetDisponiveis(disponiveis);
            _view.SetAgendados(_tarefas);
            _view.SetAddEnabled(false);
        }

        public void OnSelectionOrTimeChanged(string selectedFilePath)
        {
            _view.SetAddEnabled(!string.IsNullOrWhiteSpace(selectedFilePath));
        }

        public void AdicionarTarefa(string nomeArquivo, string caminhoCompleto, string horario)
        {
            if (string.IsNullOrWhiteSpace(nomeArquivo) || string.IsNullOrWhiteSpace(caminhoCompleto) || string.IsNullOrWhiteSpace(horario))
            {
                _view.ShowMessage("Arquivo e horário são necessários.");
                return;
            }

            var resultado = _taskService.CriarTarefaDiaria(nomeArquivo, caminhoCompleto, horario);
            Recarregar();
            _view.ShowMessage(resultado.Message);
        }

        public void RemoverTarefa(string taskName)
        {
            var resultado = _taskService.RemoverTarefa(taskName);
            Recarregar();
            _view.ShowMessage(resultado.Message);
        }
    }
}
