using System.Threading;
using System.Threading.Tasks;

namespace Application.Interfaces;

public interface IContentStorageService
{
    Task<bool> DeleteAsync(string objectPath, CancellationToken cancellationToken = default);
}