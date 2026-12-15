using System.Threading.Tasks;
using Batchup.Models;

namespace Batchup.Services
{
    public interface ITestarConexaoService
    {
        Task<ServiceResult> TestConnectionAsync(ConfigConexaoModel config);
    }
}