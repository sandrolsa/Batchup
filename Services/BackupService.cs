using System;
using System.IO;
using System.Threading.Tasks;
using Batchup.Models;
using Batchup.Utils.Helpers;

namespace Batchup.Services
{
    public class BackupService : IBackupService
    {
        private readonly BatchFileGenerator _batchGenerator;
        private readonly FileCopyService _fileCopyService;

        public BackupService() : this(new BatchFileGenerator(), new FileCopyService())
        {
        }

        // Construtor para injeção de dependência
        public BackupService(BatchFileGenerator batchGenerator, FileCopyService fileCopyService)
        {
            _batchGenerator = batchGenerator;
            _fileCopyService = fileCopyService;
        }

        public async Task<ServiceResult> CriarBackupAsync(ConfigConexaoModel configConexao, ConfigBackupModel configBackup)
        {
            try
            {
                // Validações
                if (configConexao == null || !configConexao.IsValid())
                    return ServiceResult.Fail("Configuração de conexão inválida");

                if (configBackup == null || !configBackup.IsValid())
                    return ServiceResult.Fail("Configuração de backup inválida");

                // Cria o diretório de backup e a subpasta BAT
                Directory.CreateDirectory(configBackup.LocalBackup);
                string pastaBat = Path.Combine(configBackup.LocalBackup, "BAT");
                Directory.CreateDirectory(pastaBat);

                // Copia os arquivos 7z e mysqldump (usados pelo .bat)
                await _fileCopyService.CopiarArquivosParaDestinoAsync(pastaBat);

                // Cria o arquivo .bat
                string destinoBat = Path.Combine(pastaBat, $"{BatchFileGenerator.NomeArquivoSeguro(configBackup.Empresa)}-CX{configBackup.Caixa}.bat");
                _batchGenerator.CriarArquivoBat(configConexao, configBackup, destinoBat);

                return ServiceResult.Ok($"Backup configurado com sucesso!\nArquivo .bat criado em: {destinoBat}", destinoBat);
            }
            catch (Exception ex)
            {
                return ServiceResult.Fail($"Erro ao criar backup: {ex.Message}");
            }
        }

    }
}
