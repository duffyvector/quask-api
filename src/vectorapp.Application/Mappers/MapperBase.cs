namespace vectorapp.Mappers;

public abstract class MapperBase<TSource, TDest>
{
    public abstract TDest Map(TSource source);
    public abstract void Map(TSource source, TDest destination);
}
