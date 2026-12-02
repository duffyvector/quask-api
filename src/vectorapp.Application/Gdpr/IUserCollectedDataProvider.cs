using System.Collections.Generic;
using System.Threading.Tasks;
using Abp;
using vectorapp.Dto;

namespace vectorapp.Gdpr;

public interface IUserCollectedDataProvider
{
    Task<List<FileDto>> GetFiles(UserIdentifier user);
}
