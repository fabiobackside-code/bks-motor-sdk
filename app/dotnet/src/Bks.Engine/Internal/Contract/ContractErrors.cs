using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Internal.Contract;

/// <summary>Erros do contrato da mensagem: batimento, instância e schema ilegível.</summary>
internal static class ContractErrors
{
    public static BksError BodyMismatch(string divergences) =>
        new(BksErrorType.Contract, BksErrorOrigin.Engine, BksErrorCodes.BodyTypeMismatch, $"O corpo da mensagem não bate com o input_schema: {divergences}.");

    public static BksError PayloadViolation(string violation) =>
        new(BksErrorType.Contract, BksErrorOrigin.Engine, BksErrorCodes.PayloadViolatesInputSchema, $"O payload viola o input_schema: {violation}.");

    public static BksError OutputViolation(string violations) =>
        new(BksErrorType.Infrastructure, BksErrorOrigin.Engine, BksErrorCodes.OutputViolatesOutputSchema, $"A saída da spt viola o output_schema: {violations}.");

    public static BksError UnreadableSchema() =>
        new(BksErrorType.Infrastructure, BksErrorOrigin.Engine, BksErrorCodes.CatalogEntryUnreadable, "O schema do catálogo não se lê.");
}
