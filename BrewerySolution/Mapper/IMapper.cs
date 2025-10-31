namespace BrewerySolution.Mapper
{
    public interface IMapper<TFrom, TTo>
    {
        TTo Map(TFrom source);
    }
}
