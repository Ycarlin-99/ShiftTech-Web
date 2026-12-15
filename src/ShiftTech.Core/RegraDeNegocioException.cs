namespace ShiftTech.Core;

/// <summary>Uma regra da oficina foi violada. A mensagem pode ser mostrada ao usuário.</summary>
public class RegraDeNegocioException(string mensagem) : Exception(mensagem);
