using System.IO;
using System.Threading.Tasks;

namespace Batchup.Services
{
    // Extrai o mysqldump e o 7-Zip (embutidos no Batchup.exe) para a pasta do .bat, como arquivos ocultos.
    public class FileCopyService
    {
        private static readonly string[] Ferramentas = { "mysqldump.exe", "7z.exe", "7z.dll", "7zx.dll" };

        public Task CopiarArquivosParaDestinoAsync(string destino)
        {
            return Task.Run(() => CopiarArquivos(destino));
        }

        public void CopiarArquivos(string destino)
        {
            Directory.CreateDirectory(destino);

            var assembly = typeof(FileCopyService).Assembly;
            foreach (string arquivo in Ferramentas)
            {
                using (var origem = assembly.GetManifestResourceStream("tools." + arquivo))
                {
                    if (origem == null)
                        throw new FileNotFoundException($"A ferramenta {arquivo} não está embutida no Batchup.exe.", arquivo);

                    Extrair(origem, Path.Combine(destino, arquivo));
                }
            }
        }

        private static void Extrair(Stream origem, string destino)
        {
            // Não dá para sobrescrever um arquivo oculto/somente leitura: normaliza os atributos antes.
            if (File.Exists(destino))
                File.SetAttributes(destino, FileAttributes.Normal);

            using (var saida = new FileStream(destino, FileMode.Create, FileAccess.Write))
            {
                origem.CopyTo(saida);
            }
            File.SetAttributes(destino, FileAttributes.Hidden);
        }
    }
}
