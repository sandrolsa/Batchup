using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using Batchup.Models;
using Batchup.Interfaces;
using Batchup.Presenters;
using Batchup.Utils.Helpers;

namespace Batchup.Forms
{
    public partial class FrmAgendar : Form, IFrmAgendar
    {
        private readonly AgendarPresenter _presenter;

        public FrmAgendar() : this(Properties.Settings.Default.DiretorioBat)
        {
        }

        public FrmAgendar(string diretorioBat)
        {
            InitializeComponent();

            _presenter = new AgendarPresenter(this);

            // eventos
            listDisponiveis.SelectedIndexChanged += (s, e) => _presenter.OnSelectionOrTimeChanged(ArquivoSelecionado());
            timePicker.ValueChanged += (s, e) => _presenter.OnSelectionOrTimeChanged(ArquivoSelecionado());
            btnAdd.Click += BtnAdd_Click;
            listAgendados.DoubleClick += (s, e) => RemoverSelecionado();
            listAgendados.KeyDown += (s, e) => { if (e.KeyCode == Keys.Delete) RemoverSelecionado(); };
            lblArquivos.Click += (s, e) => SelecionarDiretorio();
            btnVoltar.Click += (s, e) => Close();
            btnAvancar.Click += (s, e) => Close();

            lblArquivos.Cursor = Cursors.Hand;
            new ToolTip().SetToolTip(lblArquivos, "Clique para escolher a pasta dos arquivos .bat");

            btnAdd.Enabled = false;
            _presenter.Carregar(diretorioBat);
        }

        // IFrmAgendar
        public void SetDisponiveis(List<ArquivoInfoModel> arquivos)
        {
            if (InvokeRequired) { Invoke(new Action(() => SetDisponiveis(arquivos))); return; }
            ListViewHelpers.PreencherDisponiveis(listDisponiveis, arquivos);
            lblArquivos.Text = $"Arquivos disponíveis ({DiretorioAbreviado(_presenter.Diretorio)})";
        }

        public void SetAgendados(List<TarefaAgendadaModel> tarefas)
        {
            if (InvokeRequired) { Invoke(new Action(() => SetAgendados(tarefas))); return; }
            ListViewHelpers.PreencherAgendados(listAgendados, tarefas);
        }

        public void SetAddEnabled(bool enabled)
        {
            if (InvokeRequired) { Invoke(new Action(() => SetAddEnabled(enabled))); return; }
            btnAdd.Enabled = enabled;
        }

        public void ShowMessage(string message)
        {
            if (InvokeRequired) { Invoke(new Action(() => ShowMessage(message))); return; }
            MessageBox.Show(this, message, "Agendar", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // Eventos da UI delegando ao presenter
        private string ArquivoSelecionado()
        {
            return listDisponiveis.SelectedItems.Count > 0 ? listDisponiveis.SelectedItems[0].Tag?.ToString() : null;
        }

        private void BtnAdd_Click(object sender, EventArgs e)
        {
            if (listDisponiveis.SelectedItems.Count == 0)
            {
                ShowMessage("Selecione um arquivo primeiro.");
                return;
            }

            var item = listDisponiveis.SelectedItems[0];
            _presenter.AdicionarTarefa(item.Text, item.Tag?.ToString(), timePicker.Value.ToString("HH:mm"));
        }

        private void RemoverSelecionado()
        {
            if (listAgendados.SelectedItems.Count == 0) return;
            var item = listAgendados.SelectedItems[0];
            var taskName = item.Tag?.ToString();
            if (string.IsNullOrWhiteSpace(taskName)) { ShowMessage("Não foi possível identificar a tarefa."); return; }

            if (MessageBox.Show(this, $"Remover o agendamento {item.Text}?", "Confirmação",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                _presenter.RemoverTarefa(taskName);
            }
        }

        private void SelecionarDiretorio()
        {
            var pasta = FolderBrowserDialogHelper.SelecionarPasta("Selecione a pasta com os arquivos .bat de backup.", _presenter.Diretorio);
            if (string.IsNullOrEmpty(pasta)) return;

            Properties.Settings.Default.DiretorioBat = pasta;
            Properties.Settings.Default.Save();
            _presenter.Carregar(pasta);
        }

        private static string DiretorioAbreviado(string diretorio)
        {
            if (string.IsNullOrWhiteSpace(diretorio)) return "nenhuma pasta";
            var limpo = diretorio.TrimEnd('\\');
            var pai = Path.GetFileName(Path.GetDirectoryName(limpo) ?? string.Empty);
            var nome = Path.GetFileName(limpo);
            return string.IsNullOrEmpty(pai) ? limpo : $"...\\{pai}\\{nome}";
        }
    }
}
