using System;
using System.IO;
using System.Windows.Forms;
using Batchup.Services;
using Batchup.Interfaces;
using Batchup.Forms;

namespace Batchup.Presenters
{
    public class FrmPrincipalPresenter
    {
        private readonly IFrmPrincipal _view;
        private readonly BatService _batService;
        private FrmConexao _frmConexao;
        private FrmConexaoPresenter _frmConexaoPresenter;
        private FrmAgendar _frmAgendar;

        public FrmPrincipalPresenter(IFrmPrincipal view, BatService batService = null)
        {
            _view = view;
            _batService = batService ?? new BatService();
            SubscribeToEvents();
        }

        private void SubscribeToEvents()
        {
            _view.CriarBackupClicked += OnCriarBackupClicked;
            _view.AgendarBackupClicked += OnAgendarBackupClicked;
            _view.ExcluirBackupClicked += OnExcluirBackupClicked;
            _view.FecharClicked += OnFecharClicked;
        }

        private void OnCriarBackupClicked(object sender, EventArgs e)
        {
            if (_frmConexao == null || _frmConexao.IsDisposed)
            {
                _frmConexao = new FrmConexao();
                _frmConexaoPresenter = new FrmConexaoPresenter(_frmConexao);
                _frmConexaoPresenter.NavigatedBack += (s, args) => _view.ShowView();
                // Qualquer forma de fechar o FrmConexao (botão, Alt+F4, fluxo do FrmBackup) volta ao principal
                _frmConexao.FormClosed += (s, args) => _view.ShowView();
            }

            _view.HideForm();
            _frmConexao.Show();
        }

        private void OnAgendarBackupClicked(object sender, EventArgs e)
        {
            if (_frmAgendar == null || _frmAgendar.IsDisposed)
            {
                _frmAgendar = new FrmAgendar();
                _frmAgendar.FormClosed += (s, args) => _view.ShowView();
            }

            _view.HideForm();
            _frmAgendar.Show();
        }

        private void OnExcluirBackupClicked(object sender, EventArgs e)
        {
            var caminho = _view.SelecionarBat(Properties.Settings.Default.DiretorioBat);
            if (string.IsNullOrEmpty(caminho))
                return;

            var nome = Path.GetFileName(caminho);
            if (!_view.Confirm("Excluir Backup",
                    $"O arquivo {nome} será excluído e todos os seus agendamentos serão removidos.\n\nDeseja continuar?"))
                return;

            var resultado = _batService.ExcluirBat(caminho);
            _view.ShowMessage(resultado.Success ? "Excluir Backup" : "Erro",
                resultado.Message,
                resultado.Success ? MessageBoxIcon.Information : MessageBoxIcon.Error);
        }

        private void OnFecharClicked(object sender, EventArgs e)
        {
            Application.Exit(); // Fecha TODA a aplicação
        }
    }
}
