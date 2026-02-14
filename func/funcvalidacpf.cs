using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System.Linq;
using System.IO;

namespace Company.Function;

public class funcvalidacpf
{
    private readonly ILogger<funcvalidacpf> _logger;

    public funcvalidacpf(ILogger<funcvalidacpf> logger)
    {
        _logger = logger;
    }

    [Function("funcvalidacpf")]
    public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Anonymous, "get", "post")] HttpRequest req)
    {
        _logger.LogInformation("Iniciando a validação de CPF...");

        string? cpf = req.Query["cpf"];

        // Lê o corpo da requisição para suportar JSON
        string requestBody = await new StreamReader(req.Body).ReadToEndAsync();
        dynamic? data = JsonConvert.DeserializeObject(requestBody);
        cpf = cpf ?? data?.cpf ?? string.Empty;

        if (string.IsNullOrEmpty(cpf))
        {
            return new BadRequestObjectResult("Por favor, informe um CPF no corpo da requisição ou na query string.");
        }

        if (!IsCpfValido(cpf))
        {
            return new BadRequestObjectResult("CPF Inválido.");
        }

        return new OkObjectResult("CPF Válido!");
    }

    // Lógica Matemática de Validação (Padrão ADS)
    private bool IsCpfValido(string cpf)
    {
        if (string.IsNullOrWhiteSpace(cpf)) return false;

        // Limpa caracteres especiais
        cpf = new string(cpf.Where(char.IsDigit).ToArray());

        if (cpf.Length != 11 || cpf.Distinct().Count() == 1) return false;

        int[] multiplicador1 = { 10, 9, 8, 7, 6, 5, 4, 3, 2 };
        int[] multiplicador2 = { 11, 10, 9, 8, 7, 6, 5, 4, 3, 2 };

        string tempCpf = cpf.Substring(0, 9);
        int soma = 0;

        for (int i = 0; i < 9; i++)
            soma += int.Parse(tempCpf[i].ToString()) * multiplicador1[i];

        int resto = soma % 11;
        resto = resto < 2 ? 0 : 11 - resto;

        string digito = resto.ToString();
        tempCpf += digito;
        soma = 0;

        for (int i = 0; i < 10; i++)
            soma += int.Parse(tempCpf[i].ToString()) * multiplicador2[i];

        resto = soma % 11;
        resto = resto < 2 ? 0 : 11 - resto;

        digito += resto.ToString();

        return cpf.EndsWith(digito);
    }
}