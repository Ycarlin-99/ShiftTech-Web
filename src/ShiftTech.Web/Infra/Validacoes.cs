using System.ComponentModel.DataAnnotations;
using ShiftTech.Core;

namespace ShiftTech.Web.Infra;

// São atributos, e não IValidatableObject, para que o erro apareça junto
// com os dos outros campos. Campo vazio fica por conta do [Required].

public class DocumentoValidoAttribute() : ValidationAttribute("CPF ou CNPJ inválido. Confira os números.")
{
    public override bool IsValid(object? valor) => valor is not string { Length: > 0 } texto || Documento.EhValido(texto);
}

public class PlacaValidaAttribute() : ValidationAttribute("Placa inválida. Use ABC1D23 ou ABC-1234.")
{
    public override bool IsValid(object? valor) => valor is not string { Length: > 0 } texto || Placa.EhValida(texto);
}

public class AnoDeVeiculoAttribute : ValidationAttribute
{
    private static int Maximo => DateTime.Today.Year + 1;

    public override bool IsValid(object? valor) => valor is not int ano || (ano >= 1950 && ano <= Maximo);

    public override string FormatErrorMessage(string nome) => $"O ano deve ficar entre 1950 e {Maximo}.";
}
