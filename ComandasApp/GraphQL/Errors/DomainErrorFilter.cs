using ComandasApp.Domain.Common.Exceptions;
using HotChocolate;

namespace ComandasApp.GraphQL.Errors
{
    public class DomainErrorFilter : IErrorFilter
    {
        public IError OnError(IError error)
        {
            if (error.Exception is DomainException domainEx)
            {
                return ErrorBuilder.FromError(error)
                    .SetMessage(domainEx.Message)
                    .SetCode("DOMAIN_ERROR")
                    .RemoveException()
                    .Build();
            }

            return error;
        }
    }
}
