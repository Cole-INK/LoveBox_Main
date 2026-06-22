namespace LoveBox.Services
{
    /// <summary>
    /// Abstraction over "generate love-message suggestions from a description".
    /// Today this is backed by the local mock (LokalniAsistent). When the real
    /// backend LLM is ready, register a GeminiPorukaGenerator implementation
    /// instead — no page code changes required.
    /// </summary>
    public interface IPorukaGenerator
    {
        Task<List<string>> GenerisiPredlogeAsync(string opisPartnera);
    }
}
