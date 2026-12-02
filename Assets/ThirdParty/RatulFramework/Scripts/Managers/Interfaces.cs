public interface ILevel
{
    public RTLevelDifficulty gBLevelDifficulty { get; }

    public ILevel ExtractData();
}