using System;
using System.IO;
using System.Threading.Tasks;

namespace Batchup.Services
{
    // Copia o mysqldump e o 7-Zip (pasta Resources ao lado do executável) para a pasta do .bat.
    public class FileCopyService
    {
        private static readonly string[] ArquivosObrigatorios = { "mysqldump.exe", "7z.exe", "7z.dll" };
        private static readonly string[] ArquivosOpcionais = { "7zx.dll" };

        public Task CopiarArquivosParaDestinoAsync(string destino)
        {
            return Task.Run(() => CopiarArquivos(destino));
        }

        public void CopiarArquivos(string destino)
        {
            Directory.CreateDirectory(destino);

            string pastaResources = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources");
            if (!Directory.Exists(pastaResources))
                throw new DirectoryNotFoundException($"Pasta Resources não encontrada em {pastaResources}.");

            foreach (string arquivo in ArquivosObrigatorios)
            {
                string origem = Path.Combine(pastaResources, arquivo);
                if (!File.Exists(origem))
                    throw new FileNotFoundException($"Arquivo {arquivo} não encontrado na pasta Resources.", origem);
                Copiar(origem, Path.Combine(destino, arquivo));
            }

            foreach (string arquivo in ArquivosOpcionais)
            {
                string origem = Path.Combine(pastaResources, arquivo);
                if (File.Exists(origem))
                    Copiar(origem, Path.Combine(destino, arquivo));
            }
        }

        private static void Copiar(string origem, string destino)
        {
            // File.Copy não sobrescreve arquivos ocultos/somente leitura: normaliza os atributos antes.
            if (File.Exists(destino))
                File.SetAttributes(destino, FileAttributes.Normal);

            File.Copy(origem, destino, true);
            File.SetAttributes(destino, FileAttributes.Hidden);
        }
    }
}
