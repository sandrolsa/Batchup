using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Batchup.Models;
using Microsoft.Win32.TaskScheduler;

namespace Batchup.Services
{
    // Serviço que cria / lista / remove tarefas diárias no Agendador de Tarefas do Windows.
    // O próprio Agendador é a fonte da verdade: as tarefas do Batchup são identificadas pelo prefixo do nome.
    public interface ITaskSchedulerService
    {
        List<TarefaAgendadaModel> ObterTarefasAgendadas();
        ServiceResult CriarTarefaDiaria(string nomeArquivo, string caminhoCompleto, string horario);
        ServiceResult RemoverTarefa(string taskName);
        int RemoverTarefasDoArquivo(string caminhoCompleto);
    }

    public class TaskSchedulerService : ITaskSchedulerService
    {
        public const string Prefixo = "Batchup_";
        public const int MaximoPorArquivo = 4;

        public List<TarefaAgendadaModel> ObterTarefasAgendadas()
        {
            var lista = new List<TarefaAgendadaModel>();

            using (var ts = new TaskService())
            {
                var filtro = new Regex("^" + Regex.Escape(Prefixo), RegexOptions.IgnoreCase);
                foreach (var task in ts.RootFolder.GetTasks(filtro))
                {
                    try
                    {
                        var exec = task.Definition.Actions.OfType<ExecAction>().FirstOrDefault();
                        if (exec == null || string.IsNullOrWhiteSpace(exec.Path))
                            continue;

                        var caminho = exec.Path.Trim('"');
                        var trigger = task.Definition.Triggers.OfType<DailyTrigger>().FirstOrDefault();

                        lista.Add(new TarefaAgendadaModel
                        {
                            NomeArquivo = Path.GetFileNameWithoutExtension(caminho),
                            CaminhoCompleto = caminho,
                            Horario = trigger != null ? trigger.StartBoundary.ToString("HH:mm") : "--:--",
                            TaskName = task.Name
                        });
                    }
                    catch
                    {
                        // Tarefa sem permissão de leitura ou corrompida: ignora.
                    }
                    finally
                    {
                        task.Dispose();
                    }
                }
            }

            return lista.OrderBy(t => t.NomeArquivo).ThenBy(t => t.Horario).ToList();
        }

        public ServiceResult CriarTarefaDiaria(string nomeArquivo, string caminhoCompleto, string horario)
        {
            if (string.IsNullOrWhiteSpace(caminhoCompleto) || !File.Exists(caminhoCompleto))
                return ServiceResult.Fail("Arquivo .bat não encontrado.");

            if (!TimeSpan.TryParseExact(horario, @"hh\:mm", CultureInfo.InvariantCulture, out var hora))
                return ServiceResult.Fail("Horário inválido.");

            try
            {
                var existentes = ObterTarefasAgendadas()
                    .Where(t => string.Equals(t.CaminhoCompleto, caminhoCompleto, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (existentes.Count >= MaximoPorArquivo)
                    return ServiceResult.Fail($"Limite de {MaximoPorArquivo} agendamentos por dia atingido para {nomeArquivo}.");

                if (existentes.Any(t => t.Horario == horario))
                    return ServiceResult.Fail($"{nomeArquivo} já está agendado às {horario}.");

                var taskName = $"{Prefixo}{MakeSafeTaskName(nomeArquivo)}_{hora:hh}h{hora:mm}";

                using (var ts = new TaskService())
                {
                    var td = ts.NewTask();
                    td.RegistrationInfo.Description = $"Backup automático do Batchup ({nomeArquivo}) às {horario}.";
                    td.Settings.StartWhenAvailable = true;          // roda assim que possível se o horário for perdido
                    td.Settings.DisallowStartIfOnBatteries = false;
                    td.Settings.StopIfGoingOnBatteries = false;
                    td.Settings.ExecutionTimeLimit = TimeSpan.FromHours(2);

                    td.Triggers.Add(new DailyTrigger
                    {
                        DaysInterval = 1,
                        StartBoundary = DateTime.Today.Add(hora)
                    });

                    td.Actions.Add(new ExecAction(caminhoCompleto, null, Path.GetDirectoryName(caminhoCompleto)));

                    ts.RootFolder.RegisterTaskDefinition(taskName, td);
                }

                return ServiceResult.Ok($"{nomeArquivo} agendado diariamente às {horario}.");
            }
            catch (UnauthorizedAccessException)
            {
                return ServiceResult.Fail("Sem permissão para criar a tarefa. Execute o Batchup como administrador.");
            }
            catch (Exception ex)
            {
                return ServiceResult.Fail($"Erro ao agendar {nomeArquivo}: {ex.Message}");
            }
        }

        public ServiceResult RemoverTarefa(string taskName)
        {
            if (string.IsNullOrWhiteSpace(taskName))
                return ServiceResult.Fail("Nome da tarefa inválido.");

            try
            {
                using (var ts = new TaskService())
                {
                    ts.RootFolder.DeleteTask(taskName, false);
                }
                return ServiceResult.Ok("Agendamento removido.");
            }
            catch (UnauthorizedAccessException)
            {
                return ServiceResult.Fail("Sem permissão para remover a tarefa. Execute o Batchup como administrador.");
            }
            catch (Exception ex)
            {
                return ServiceResult.Fail($"Erro ao remover o agendamento: {ex.Message}");
            }
        }

        // Remove todos os agendamentos que executam o .bat informado. Retorna quantos foram removidos.
        public int RemoverTarefasDoArquivo(string caminhoCompleto)
        {
            var removidas = 0;
            var tarefas = ObterTarefasAgendadas()
                .Where(t => string.Equals(t.CaminhoCompleto, caminhoCompleto, StringComparison.OrdinalIgnoreCase));

            foreach (var tarefa in tarefas)
            {
                if (RemoverTarefa(tarefa.TaskName).Success)
                    removidas++;
            }
            return removidas;
        }

        private static string MakeSafeTaskName(string input)
        {
            var nome = input ?? "backup";
            foreach (var c in Path.GetInvalidFileNameChars())
                nome = nome.Replace(c, '_');
            return nome.Replace(' ', '_');
        }
    }
}
