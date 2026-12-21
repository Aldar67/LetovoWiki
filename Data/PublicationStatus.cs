namespace LetovoWiki.Data;

/// <summary>Жизненный цикл материала: черновик → на модерации → опубликован (или отклонён).</summary>
public enum PublicationStatus
{
    Draft = 0,
    Pending = 1,
    Published = 2,
    Rejected = 3
}
