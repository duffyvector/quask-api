using System.Collections.Generic;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace vectorapp.Web.Authentication.JwtBearer;

public class AsyncJwtBearerOptions : JwtBearerOptions
{
    public readonly List<IAsyncSecurityTokenValidator> AsyncSecurityTokenValidators;

    private readonly vectorappAsyncJwtSecurityTokenHandler _defaultAsyncHandler = new vectorappAsyncJwtSecurityTokenHandler();

    public AsyncJwtBearerOptions()
    {
        AsyncSecurityTokenValidators = new List<IAsyncSecurityTokenValidator>() { _defaultAsyncHandler };
    }
}


