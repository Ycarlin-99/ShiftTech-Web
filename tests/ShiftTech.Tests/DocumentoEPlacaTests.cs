namespace ShiftTech.Tests;

public class DocumentoEPlacaTests
{
    [Theory]
    [InlineData("529.982.247-25")]
    [InlineData("11144477735")]
    [InlineData("11.222.333/0001-81")]
    [InlineData("12.ABC.345/01DE-35")]
    [InlineData("12.abc.345/01de-35")]
    public void Aceita_documentos_validos(string documento) => Assert.True(Documento.EhValido(documento));

    [Theory]
    [InlineData("529.982.247-26")]
    [InlineData("111.111.111-11")]
    [InlineData("11.222.333/0001-82")]
    [InlineData("12.ABC.345/01DE-36")]
    [InlineData("5299822472A")]
    [InlineData("123")]
    [InlineData("")]
    [InlineData(null)]
    public void Recusa_documentos_invalidos(string? documento) => Assert.False(Documento.EhValido(documento));

    [Theory]
    [InlineData("52998224725", "529.982.247-25")]
    [InlineData("12ABC34501DE35", "12.ABC.345/01DE-35")]
    public void Formata_documentos(string documento, string esperado) => Assert.Equal(esperado, Documento.Formatar(documento));

    [Theory]
    [InlineData("abc-1234", true)]
    [InlineData("ABC1D23", true)]
    [InlineData("AB12345", false)]
    [InlineData("ABC1DE3", false)]
    [InlineData("", false)]
    public void Valida_placas(string placa, bool valida) => Assert.Equal(valida, Placa.EhValida(placa));

    [Theory]
    [InlineData("ABC1234", "ABC1C34")]
    [InlineData("ABC1004", "ABC1A04")]
    [InlineData("ABC1994", "ABC1J94")]
    [InlineData("ABC1C34", "ABC1C34")]
    public void Placa_antiga_vira_mercosul(string antiga, string nova) => Assert.Equal(nova, Placa.ParaMercosul(antiga));
}
