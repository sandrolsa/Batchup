using System.Collections.Generic;
using System.IO;
using System.Linq;
using Batchup.Models;

namespace Batchup.Services
{
    // Serviço mínimo para listar .bat em um diretório
    public interface IFileService
    {
        List<ArquivoInfoModel> ListarBat(string diretorio);
    }

    public class FileService : IFileService
    {
        public List<ArquivoInfoModel> ListarBat(string diretorio)
        {
            if (string.IsNullOrWhiteSpace(diretorio) || !Directory.Exists(diretorio))
                return new List<ArquivoInfoModel>();

            return Directory.GetFiles(diretorio, "*.bat")
                .OrderBy(f => f)
                .Select(f => new ArquivoInfoModel
                {
                    CaminhoCompleto = f,
                    Nome = Path.GetFileNameWithoutExtension(f),
                    Extensao = ".bat"
                })
                .ToList();
        }
    }
}
