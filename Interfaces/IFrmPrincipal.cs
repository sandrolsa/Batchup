using System;
using System.Windows.Forms;

namespace Batchup.Interfaces
{
    public interface IFrmPrincipal
    {
        // Eventos disparados pela View
        event EventHandler CriarBackupClicked;
        event EventHandler AgendarBackupClicked;
        event EventHandler ExcluirBackupClicked;
        event EventHandler FecharClicked;

        // Métodos que o presenter pode chamar
        void ShowForm(Form form);
        void ShowMessage(string title, string message, MessageBoxIcon icon);
        bool Confirm(string title, string message);
        string SelecionarBat(string diretorioInicial);
        void HideForm();
        void ShowView();
    }
}
