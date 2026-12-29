namespace Bks.Engine.Domain.Core.Contracts;

/// <summary>Os defeitos de contrato da procedure: a recusa fora do formato e a saída que não é objeto.</summary>
internal static class ProcedureRefusal
{
    public static BksError Checked(BksError refusal, string procedureName) => RefusalJson.FitsContract(refusal)
        ? refusal with { Source = procedureName }
        : BksError.Engine(
            BksErrorCodes.RefusalInvalid, "A recusa da procedure precisa de código de 61000 a 69999, tag e descrição.",
            source: $"{procedureName}: pError com code {refusal.Code}, tag '{refusal.Tag}'");

    /// <summary>A saída que não é objeto JSON, com a origem em quem a montou.</summary>
    public static BksError OutputInvalid(string source) =>
        BksError.Engine(BksErrorCodes.OutputInvalid, "A saída da transação precisa ser um objeto JSON.", source: source);
}
