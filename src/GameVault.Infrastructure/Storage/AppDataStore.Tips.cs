using GameVault.Core;
namespace GameVault.Infrastructure.Storage;

public sealed partial class AppDataStore
{
    private string TipsFile => Path.Combine(paths.Data, "tips.json");
    public Task<StoredDocument<TipsDocument>> LoadTipsAsync() => Run(() => documents.Read<TipsDocument>(TipsFile, TipsDocument.IsValid));
    public Task SaveTipsAsync(TipsDocument tips) => Run(() =>
    {
        if (!TipsDocument.IsValid(tips)) throw new ArgumentException("The tips are not valid.", nameof(tips));
        EnsureRoots();
        JsonDocuments.RequireWritable(documents.Read<TipsDocument>(TipsFile, TipsDocument.IsValid));
        documents.Write(TipsFile, tips, TipsDocument.IsValid);
    });
}
