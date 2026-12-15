using System.Collections.Generic;
using Batchup.Models;

namespace Batchup.Interfaces
{
    public interface IFrmAgendar
    {
        void SetDisponiveis(List<ArquivoInfoModel> arquivos);
        void SetAgendados(List<TarefaAgendadaModel> tarefas);
        void SetAddEnabled(bool enabled);
        void ShowMessage(string message);
    }
}