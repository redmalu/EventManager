using Microsoft.AspNetCore.Mvc;
using System.Runtime.Serialization;

namespace EventManager.Infrastructure.Middlewares
{
    [Serializable]
    public class NotFoundException : Exception
    {
        public NotFoundException()
        {
        }

        public NotFoundException(string? message) : base(message)
        {
        }
    }
}
