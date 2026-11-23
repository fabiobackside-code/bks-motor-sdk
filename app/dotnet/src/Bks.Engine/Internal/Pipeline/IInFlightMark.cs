namespace Bks.Engine.Internal.Pipeline;

/// <summary>A marca de chamada em curso da sessão.</summary>
internal interface IInFlightMark
{
    bool TryEnter();

    void Exit();
}
