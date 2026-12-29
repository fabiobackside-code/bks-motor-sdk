namespace Bks.Engine.Domain.Core.Contracts;

/// <summary>A recusa da procedure com a origem preenchida, ou o defeito de contrato quando ela não o cumpre.</summary>
internal static class ProcedureRefusal
{
    public static BksError Checked(BksError refusal, string procedureName) => RefusalJson.FitsContract(refusal)
        ? refusal with { Source = procedureName }
        : BksError.Engine(
            BksErrorCodes.RefusalInvalid, "A recusa da procedure precisa de código de 61000 a 69999, tag e descrição.",
            source: $"{procedureName}: pError com code {refusal.Code}, tag '{refusal.Tag}'");
}
