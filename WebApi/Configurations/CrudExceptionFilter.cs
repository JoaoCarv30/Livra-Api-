using System.ComponentModel.DataAnnotations;
using Domain.Repositories;
using Domain.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace WebApi.Configurations;

public sealed class CrudExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        var status = context.Exception switch
        {
            ResourceNotFoundException => 404,
            ValidationException => 400,
            ConflictException => 409,
            _ => 0
        };
        if (status == 0) return;
        context.Result = new ObjectResult(new ProblemDetails
        {
            Status = status, Title = status == 404 ? "Registro não encontrado." : context.Exception.Message
        }) { StatusCode = status };
        context.ExceptionHandled = true;
    }
}
