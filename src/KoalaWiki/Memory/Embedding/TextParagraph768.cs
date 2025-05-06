using Microsoft.Extensions.VectorData;

namespace KoalaWiki.Memory.Embedding;

public class TextParagraph768 : TextParagraph
{
    /// <summary>The embedding generated from the Text.</summary>
    [VectorStoreRecordVector(768)]
    public ReadOnlyMemory<float> TextEmbedding { get; set; }
}