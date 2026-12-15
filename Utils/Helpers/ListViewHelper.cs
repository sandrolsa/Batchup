using System.Collections.Generic;
using System.Windows.Forms;
using Batchup.Models;

namespace Batchup.Utils.Helpers
{
    public static class ListViewHelpers
    {
        private const string IconeBat = "bat";
        private const string IconeAgenda = "agenda";

        public static void PreencherDisponiveis(ListView lv, List<ArquivoInfoModel> arquivos)
        {
            if (lv == null) return;
            ConfigurarIcones(lv);
            lv.BeginUpdate();
            lv.Items.Clear();
            foreach (var a in arquivos)
            {
                lv.Items.Add(new ListViewItem(a.Nome, IconeBat) { Tag = a.CaminhoCompleto });
            }
            lv.EndUpdate();
        }

        public static void PreencherAgendados(ListView lv, List<TarefaAgendadaModel> tarefas)
        {
            if (lv == null) return;
            ConfigurarIcones(lv);
            lv.BeginUpdate();
            lv.Items.Clear();
            foreach (var t in tarefas)
            {
                lv.Items.Add(new ListViewItem($"{t.Horario}  -  {t.NomeArquivo}", IconeAgenda)
                {
                    Tag = t.TaskName,
                    ToolTipText = $"{t.CaminhoCompleto}\nDuplo clique ou Delete para remover."
                });
            }
            lv.EndUpdate();
        }

        private static void ConfigurarIcones(ListView lv)
        {
            if (lv.SmallImageList != null) return;

            var imagens = new ImageList { ImageSize = new System.Drawing.Size(20, 20), ColorDepth = ColorDepth.Depth32Bit };
            imagens.Images.Add(IconeBat, Properties.Resources.bat);
            imagens.Images.Add(IconeAgenda, Properties.Resources.agenda);
            lv.SmallImageList = imagens;
            lv.ShowItemToolTips = true;
        }
    }
}
