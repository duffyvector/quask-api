using System.Collections.Generic;
using System.IO;

namespace vectorapp.Storage.FileValidator;

public interface IFileValidateInput
{
    string FileName { get; }
    string ContentType { get; }
    long Length { get; }
    Stream OpenReadStream();
}

