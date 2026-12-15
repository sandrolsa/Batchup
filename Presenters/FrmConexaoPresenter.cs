using System;
using System.IO;
using System.Windows.Forms;
using Batchup.Models;
using Batchup.Services;
using Batchup.Forms;
using Batchup.Interfaces;
using Batchup.Utils.Helpers;

namespace Batchup.Presenters
{
    public class FrmConexaoPresenter
    {
        // Referências a interfaces e instancia model/presenter/service
        private readonly IFrmConexao _view;
        private readonly TestarConexaoService _testarConexaoService;
        private readonly ConfigConexaoModel _config;
        private FrmBackup _frmBackup;
        private FrmBackupPresenter _frmBackupPresenter;
        // Eventos para fechar e voltar
        public event EventHandler NavigatedBack;
        public event EventHandler CloseToPrincipal;

        // Injeção das dependencias
        public FrmConexaoPresenter(IFrmConexao view)
        {
            _view = view;
            _testarConexaoService = new TestarConexaoService();
            _config = new ConfigConexaoModel();
            SubscribeToEvents();
        }

        // Assinatura de Eventos
        private void SubscribeToEvents()
        {
            _view.VoltarClicked += OnVoltarClicked;
            _view.DiretorioClicked += OnDiretorioClicked;
            _view.CarregarClicked += OnCarregarClicked;
            _view.AvancarClicked += OnAvancarClicked;
            _view.TestarClicked += OnTestarClicked;
            _view.FecharClicked += OnFecharClicked;
        }

        // Handlers
        private void OnVoltarClicked(object sender, EventArgs e)
        {
            _view.Hide();
            NavigatedBack?.Invoke(this, EventArgs.Empty); // DISPARA o evento para a interface
        }

        private void OnFecharClicked(object sender, EventArgs e)
        {
            // Valida se o Form está aberto, se sim ele fecha e volta para o FrmPrincipal
            if (_frmBackup != null && !_frmBackup.IsDisposed)
            {
                _frmBackup.Close();
                _frmBackup.Dispose();
                _frmBackup = null;
            }

            _view.Close();
            CloseToPrincipal?.Invoke(this, EventArgs.Empty); // DISPARA o evento para mostrar o FrmPrincipal
        }

        private void OnDiretorioClicked(object sender, EventArgs e)
        {
            // Abre o FileDialog para pesquisar o arquivo ini.
            using (var ofd = new OpenFileDialog())
            {
                ofd.Title = "Selecione o arquivo DbMysql para leitura";
                ofd.InitialDirectory = @"C:\Checkout_On\";
                ofd.Filter = "Arquivos INI (*.ini)|*.ini|Todos os arquivos (*.*)|*.*";
                ofd.CheckFileExists = true;
                ofd.CheckPathExists = true;

                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    _view.Diretorio = ofd.FileName;
                }
            }
        }

        private void OnCarregarClicked(object sender, EventArgs e)
        {
            // Valida se o campo está preenchido
            if (string.IsNullOrEmpty(_view.Diretorio) || !File.Exists(_view.Diretorio))
            {
                _view.ShowMessage("Por favor, selecione um arquivo .ini primeiro",
                    "Aviso", MessageBoxIcon.Warning);
                return;
            }

            try
            {
                // Carrega a classe LerIni para completar os campos
                var (servidor, porta, banco, usuario, senha) = ArquivoIniUtil.LerIni(_view.Diretorio);
                _view.Servidor = servidor;
                _view.Porta = porta;
                _view.Usuario = usuario;
                _view.Senha = senha;
                _view.Banco = banco;

                _view.ShowMessage("Dados carregados com sucesso!",
                    "Leitura Concluída", MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                _view.ShowMessage($"Erro ao ler o arquivo .ini: {ex.Message}",
                    "Erro", MessageBoxIcon.Error);
            }
        }

        private async void OnTestarClicked(object sender, EventArgs e)
        {
            // Chama a função de preenchimento de campos vazios com placeholder (valor padrão)
            (_view as FrmConexao)?.IfNullDefault();
            UpdateConfigFromView();

            if (!_config.IsValid())
            {
                _view.ShowMessage("Por favor, preencha todos os campos obrigatórios e informe uma porta válida.",
                    "Campos Obrigatórios", MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var resultado = await _testarConexaoService.TestConnectionAsync(_config);
                _view.ShowMessage(resultado.Message, "Teste de Conexão",
                    resultado.Success ? MessageBoxIcon.Information : MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                _view.ShowMessage($"Erro inesperado: {ex.Message}",
                    "Erro", MessageBoxIcon.Error);
            }
        }

        private void OnAvancarClicked(object sender, EventArgs e)
        {
            (_view as FrmConexao)?.IfNullDefault();
            UpdateConfigFromView();

            if (!_config.IsValid())
            {
                _view.ShowMessage("Por favor, preencha todos os campos obrigatórios e informe uma porta válida.", "Campos Obrigatórios", MessageBoxIcon.Warning);
                return;
            }

            try
            {
                if (_frmBackup == null || _frmBackup.IsDisposed)
                {
                    _frmBackup = new FrmBackup();
                    var backupService = new BackupService();
                    _frmBackupPresenter = new FrmBackupPresenter(_frmBackup, backupService, _config);

                    // Quando o FrmBackup quiser VOLTAR, mostra este form
                    _frmBackupPresenter.NavigatedBack += (s, args) => _view.Show();

                    // Quando o FrmBackup for fechado (botão Fechar, Alt+F4...) enquanto este form está oculto,
                    // fecha este também: o FormClosed do FrmConexao leva de volta ao FrmPrincipal.
                    _frmBackup.FormClosed += (s, args) =>
                    {
                        if (_view is Form conexao && !conexao.IsDisposed && !conexao.Visible)
                        {
                            conexao.Close();
                            CloseToPrincipal?.Invoke(this, EventArgs.Empty);
                        }
                    };
                }

                _view.Hide();
                _frmBackup.Show();
            }
            catch (Exception ex)
            {
                _view.ShowMessage($"Erro ao avançar: {ex.Message}", "Erro", MessageBoxIcon.Error);
            }
        }
        // Atualiza a Model
        private void UpdateConfigFromView()
        {
            _config.Servidor = _view.Servidor;
            _config.Porta = _view.Porta;
            _config.Usuario = _view.Usuario;
            _config.Senha = _view.Senha;
            _config.Banco = _view.Banco;
        }
    }
}