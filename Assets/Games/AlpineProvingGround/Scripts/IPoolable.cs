namespace Multiverse.Games.AlpineProvingGround
{
    /// <summary>
    /// Kontrak reset state deterministik bagi objek yang dikelola PoolManager.
    /// </summary>
    public interface IPoolable
    {
        void OnSpawnedFromPool();
        void OnReturnedToPool();
    }
}
