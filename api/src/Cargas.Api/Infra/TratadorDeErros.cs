using Cargas.Dominio;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cargas.Api.Infra;

/// <summary>Converte erros esperados em respostas ProblemDetails. Os demais seguem como erro 500, sem detalhes.</summary>
public class TratadorDeErros(IProblemDetailsService problemas) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception erro, CancellationToken ct)
    {
        (int status, string titulo, string detalhe)? resposta = erro switch
        {
            RegraDeNegocioException => (StatusCodes.Status422UnprocessableEntity, "Operação não permitida", erro.Message),
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "Encomenda alterada por outra pessoa",
                "Atualize a página e tente novamente."),
            _ => null
        };
        if (resposta is not { } r) return false;

        http.Response.StatusCode = r.status;
        return await problemas.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = new ProblemDetails { Status = r.status, Title = r.titulo, Detail = r.detalhe }
        });
    }
}
