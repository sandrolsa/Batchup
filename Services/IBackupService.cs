using System.Threading.Tasks;
using Batchup.Models;

namespace Batchup.Services
{
    public interface IBackupService
    {
        Task<ServiceResult> CriarBackupAsync(ConfigConexaoModel configConexao, ConfigBackupModel configBackup);
    }
}
